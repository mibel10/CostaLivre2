using UnityEngine;

namespace CostaLivre
{
    internal struct CostaAssistenciaMira
    {
        private const float DistanciaMaxima = 32f;
        private const float Cone = .99452f; // 6 graus.
        private const float DistanciaTrava = 28f;
        private const float ConeTrava = .98769f; // 9 graus.
        private readonly Transform vista;
        private readonly Vector2 entrada;
        private readonly bool modoTrava;
        private float melhor, proximidade;
        private bool encontrou;
        private float erroYaw, erroPitch;

        internal CostaAssistenciaMira(Transform vista, Vector2 entrada)
        {
            this.vista = vista;
            this.entrada = entrada;
            modoTrava = false;
            melhor = Cone;
            proximidade = 0f;
            encontrou = false;
            erroYaw = 0f;
            erroPitch = 0f;
        }

        internal CostaAssistenciaMira(Transform vista)
        {
            this.vista = vista;
            entrada = Vector2.zero;
            modoTrava = true;
            melhor = ConeTrava;
            proximidade = 0f;
            encontrou = false;
            erroYaw = 0f;
            erroPitch = 0f;
        }

        internal void Considerar(Collider alvo)
        {
            if (alvo == null || !alvo.enabled || !alvo.gameObject.activeInHierarchy)
                return;
            Vector3 origem = vista.position;
            Vector3 vetor = alvo.bounds.center - origem;
            float distancia2 = vetor.sqrMagnitude;
            float distMax = modoTrava ? DistanciaTrava : DistanciaMaxima;
            if (distancia2 < 1f || distancia2 > distMax * distMax)
                return;
            Vector3 rumo = vetor / Mathf.Sqrt(distancia2);
            float enquadramento = Vector3.Dot(vista.forward, rumo);
            if (enquadramento <= melhor)
                return;
            if (!modoTrava)
            {
                Vector2 naTela = new(Vector3.Dot(vista.right, rumo), Vector3.Dot(vista.up, rumo));
                // Nunca desacelera o movimento que está tirando a mira do alvo.
                if (Vector2.Dot(entrada, naTela) <= 0f)
                    return;
            }
            if (Physics.Linecast(origem, origem + vetor, out RaycastHit obstaculo,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && obstaculo.collider != alvo)
                return;
            melhor = enquadramento;
            if (modoTrava)
            {
                encontrou = true;
                erroYaw = Mathf.Atan2(Vector3.Dot(vista.right, rumo), enquadramento) * Mathf.Rad2Deg;
                erroPitch = Mathf.Asin(Mathf.Clamp(Vector3.Dot(vista.up, rumo), -1f, 1f)) * Mathf.Rad2Deg;
            }
            else
            {
                proximidade = Mathf.InverseLerp(Cone, 1f, enquadramento);
            }
        }

        internal bool ResultadoTrava(out float dy, out float dp)
        {
            dy = erroYaw;
            dp = erroPitch;
            return encontrou;
        }

        internal Vector2 Aplicar(float forca) => entrada * (1f - .22f * Mathf.Clamp01(forca) * proximidade);
    }

    public sealed partial class HarborRun
    {
        private Vector2 AplicarAssistenciaMira(Vector2 entrada, Transform vista)
        {
            if (entrada.sqrMagnitude <= .0001f || menu.AssistenciaMira <= 0f ||
                session.Online || session.Hosting || session.Connecting)
                return entrada;
            var assistencia = new CostaAssistenciaMira(vista, entrada);
            encounter?.BuscarAlvoDeMira(ref assistencia);
            campaignRunner?.BuscarAlvoDeMira(ref assistencia);
            if (pursuit && wantedLevel > 0)
                policeSystem?.BuscarAlvoDeMira(ref assistencia);
            return assistencia.Aplicar(menu.AssistenciaMira);
        }

        private bool BuscarMelhorAlvoTrava(Transform vista, out float erroYaw, out float erroPitch)
        {
            erroYaw = 0f;
            erroPitch = 0f;
            if (vista == null || !menu.TravaMiraSolo ||
                session.Online || session.Hosting || session.Connecting)
                return false;
            var trava = new CostaAssistenciaMira(vista);
            encounter?.BuscarAlvoDeMira(ref trava);
            campaignRunner?.BuscarAlvoDeMira(ref trava);
            if (pursuit && wantedLevel > 0)
                policeSystem?.BuscarAlvoDeMira(ref trava);
            return trava.ResultadoTrava(out erroYaw, out erroPitch);
        }
    }
}
