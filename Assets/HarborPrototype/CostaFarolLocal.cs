using UnityEngine;

namespace CostaLivre
{
    // Um emissor combinado, sem sombra e sem precisar de um Light por carro.
    // O mesmo cone físico é publicado para chuva e névoa; não criar uma luz
    // adicional no shader climático para iluminar a pista uma segunda vez.
    internal sealed class CostaFarolLocal
    {
        private static Light coneAtual;
        private Light cone;
        private int nivelDaLente = -1;
        private float mistura;
        private CostaVehicle anterior;
        private float checarPistaEm;
        private bool pistaLivre;
        private readonly RaycastHit[] obstaculos = new RaycastHit[8];

        internal void Atualizar(Transform pai, CostaVehicle veiculo, float noite, float chuva,
            int perfil, bool movel, bool opcional, float tempo, float dt)
        {
            if (veiculo == null || veiculo.Wrecked || noite <= .17f || perfil < (movel ? 2 : 1))
            {
                Suspender();
                return;
            }
            if (veiculo != anterior)
            {
                mistura = 0f;
                checarPistaEm = tempo;
                pistaLivre = false;
                anterior = veiculo;
            }

            Transform raiz = veiculo.Root;
            Vector3 frente = raiz.forward;
            Vector3 origem = raiz.TransformPoint(new Vector3(0f, veiculo.IsBike ? .92f : .68f,
                veiculo.BodyLength * .53f));
            if (!movel && opcional && tempo >= checarPistaEm)
            {
                checarPistaEm = tempo + .17f;
                int encontrados = Physics.RaycastNonAlloc(origem + Vector3.up * .22f, frente, obstaculos,
                    35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                pistaLivre = encontrados < obstaculos.Length;
                for (int i = 0; i < encontrados && pistaLivre; i++)
                    if (obstaculos[i].collider != null && !veiculo.OwnsCollider(obstaculos[i].collider))
                        pistaLivre = false;
            }

            bool alto = opcional && !movel && perfil >= 3 && pistaLivre &&
                CostaLuzDetalhe.FarolAlto(veiculo.SignedSpeed, chuva, mistura > .45f);
            mistura = Mathf.MoveTowards(mistura, alto ? 1f : 0f, Mathf.Max(0f, dt) * 2.5f);
            var ajuste = CostaLuzDetalhe.Facho(mistura, movel, noite, chuva);
            if (cone == null)
            {
                var objeto = new GameObject("Facho local dos faróis");
                objeto.transform.SetParent(pai, false);
                cone = objeto.AddComponent<Light>();
                cone.type = LightType.Spot;
                cone.shadows = LightShadows.None;
                nivelDaLente = -1;
            }
            int nivel = veiculo.NivelDoFarol;
            if (nivel != nivelDaLente)
            {
                cone.color = CostaLuzDetalhe.TomDoFarol(nivel).Facho;
                nivelDaLente = nivel;
            }
            // Projetar para baixo, acompanhando o aclive real; a abertura de
            // núcleo menor e o menor pitch mantêm o alto mais estreito e longo.
            cone.transform.SetPositionAndRotation(origem,
                Quaternion.LookRotation(frente - raiz.up * ajuste.Inclinacao, raiz.up));
            cone.range = ajuste.Alcance;
            cone.spotAngle = ajuste.Externo;
            cone.innerSpotAngle = ajuste.Interno;
            cone.intensity = ajuste.Intensidade;
            cone.enabled = true;
            coneAtual = cone;
        }

        internal static bool TryCone(out Vector4 posRange, out Vector4 dirCos, out Vector4 colorEnergy)
        {
            posRange = dirCos = colorEnergy = default;
            if (coneAtual == null || !coneAtual.isActiveAndEnabled || coneAtual.intensity <= .01f)
                return false;
            Vector3 pos = coneAtual.transform.position;
            Vector3 dir = coneAtual.transform.forward;
            Color cor = coneAtual.color.linear;
            posRange = new Vector4(pos.x, pos.y, pos.z, coneAtual.range);
            dirCos = new Vector4(dir.x, dir.y, dir.z, Mathf.Cos(coneAtual.spotAngle * .5f * Mathf.Deg2Rad));
            colorEnergy = new Vector4(cor.r, cor.g, cor.b, coneAtual.intensity);
            return true;
        }

        internal void Suspender()
        {
            if (cone != null) cone.enabled = false;
            if (coneAtual == cone) coneAtual = null;
            anterior = null;
        }
    }
}
