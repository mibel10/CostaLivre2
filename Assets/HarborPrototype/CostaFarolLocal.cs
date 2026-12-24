using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace CostaLivre
{
    // Um emissor combinado, sem sombra e sem precisar de um Light por carro.
    // O mesmo cone físico é publicado para chuva e névoa; não criar uma luz
    // adicional no shader climático para iluminar a pista uma segunda vez.
    internal sealed class CostaFarolLocal
    {
        private const float HdrpLumenScale = 420f;
        private static Light coneAtual;
        private Light cone;
        private HDAdditionalLightData hdCone;
        private (float Alcance, float Externo, float Interno, float Intensidade) fachoAplicado;
        private bool temFachoAplicado, coneHabilitado;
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
                if (CostaHdrpRayTracing.HdrpAtivo)
                {
                    hdCone = objeto.AddComponent<HDAdditionalLightData>();
                    HDAdditionalLightData.InitDefaultHDAdditionalLightData(hdCone);
                    cone.lightUnit = LightUnit.Lumen;
                    hdCone.affectsVolumetric = true;
                    hdCone.volumetricDimmer = 1.35f;
                    hdCone.SetShadowResolution(512);
                    hdCone.numRayTracingSamples = 1;
                    hdCone.filterTracedShadow = true;
                }
                temFachoAplicado = coneHabilitado = false;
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
            AplicarFacho(ajuste.Alcance, ajuste.Externo, ajuste.Interno, ajuste.Intensidade);
            coneAtual = cone;
        }

        private void AplicarFacho(float alcance, float externo, float interno, float intensidade)
        {
            // O emissor é privado. Evite reconfigurar a luz nativa com os
            // mesmos valores; a medida e a pose continuam atuais neste quadro.
            if (!temFachoAplicado || fachoAplicado.Alcance != alcance)
                cone.range = alcance;
            if (!temFachoAplicado || fachoAplicado.Externo != externo || fachoAplicado.Interno != interno)
            {
                // O ângulo externo pode limitar o interno na Unity.
                // Continue publicando o par na mesma ordem ao mudar qualquer um.
                cone.spotAngle = externo;
                cone.innerSpotAngle = interno;
            }
            float intensidadeEfetiva = CostaHdrpRayTracing.HdrpAtivo ? intensidade * HdrpLumenScale : intensidade;
            if (!temFachoAplicado || fachoAplicado.Intensidade != intensidadeEfetiva)
                cone.intensity = intensidadeEfetiva;
            if (hdCone != null)
            {
                bool rtSombra = CostaHdrpRayTracing.RayTracingAtivo;
                LightShadows modo = rtSombra ? LightShadows.Soft : LightShadows.None;
                if (cone.shadows != modo) cone.shadows = modo;
                if (hdCone.useRayTracedShadows != rtSombra) hdCone.useRayTracedShadows = rtSombra;
                if (!hdCone.affectsVolumetric) hdCone.affectsVolumetric = true;
            }
            fachoAplicado = (alcance, externo, interno, intensidadeEfetiva);
            temFachoAplicado = true;
            if (!coneHabilitado) cone.enabled = coneHabilitado = true;
        }

        internal static bool TryCone(out Vector4 posRange, out Vector4 dirCos, out Vector4 colorEnergy)
        {
            posRange = dirCos = colorEnergy = default;
            Light luz = coneAtual;
            if (luz == null || !luz.isActiveAndEnabled) return false;
            float intensidade = CostaHdrpRayTracing.HdrpAtivo ? luz.intensity / HdrpLumenScale : luz.intensity;
            if (intensidade <= .01f) return false;
            Transform t = luz.transform;
            Vector3 pos = t.position;
            Vector3 dir = t.forward;
            Color cor = luz.color.linear;
            posRange = new Vector4(pos.x, pos.y, pos.z, luz.range);
            dirCos = new Vector4(dir.x, dir.y, dir.z, Mathf.Cos(luz.spotAngle * .5f * Mathf.Deg2Rad));
            colorEnergy = new Vector4(cor.r, cor.g, cor.b, intensidade);
            return true;
        }

        internal void Suspender()
        {
            if (cone != null && coneHabilitado) cone.enabled = false;
            coneHabilitado = false;
            if (coneAtual == cone) coneAtual = null;
            anterior = null;
        }
    }
}
