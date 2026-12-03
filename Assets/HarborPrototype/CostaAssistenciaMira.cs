using UnityEngine;

namespace CostaLivre
{
    internal struct CostaAssistenciaMira
    {
        private const float DistanciaMaxima = 32f;
        private const float Cone = .99452f; // 6 graus.
        private readonly Transform vista;
        private readonly Vector2 entrada;
        private float melhor, proximidade;

        internal CostaAssistenciaMira(Transform vista, Vector2 entrada)
        {
            this.vista = vista;
            this.entrada = entrada;
            melhor = Cone;
            proximidade = 0f;
        }

        internal void Considerar(Collider alvo)
        {
            if (alvo == null || !alvo.enabled || !alvo.gameObject.activeInHierarchy)
                return;
            Vector3 origem = vista.position;
            Vector3 vetor = alvo.bounds.center - origem;
            float distancia2 = vetor.sqrMagnitude;
            if (distancia2 < 1f || distancia2 > DistanciaMaxima * DistanciaMaxima)
                return;
            Vector3 rumo = vetor / Mathf.Sqrt(distancia2);
            float enquadramento = Vector3.Dot(vista.forward, rumo);
            if (enquadramento <= melhor)
                return;
            Vector2 naTela = new(Vector3.Dot(vista.right, rumo), Vector3.Dot(vista.up, rumo));
            // Nunca desacelera o movimento que está tirando a mira do alvo.
            if (Vector2.Dot(entrada, naTela) <= 0f)
                return;
            if (Physics.Linecast(origem, origem + vetor, out RaycastHit obstaculo,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && obstaculo.collider != alvo)
                return;
            melhor = enquadramento;
            proximidade = Mathf.InverseLerp(Cone, 1f, enquadramento);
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
    }
}
