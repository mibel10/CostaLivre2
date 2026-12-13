using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        // O raio visual é independente da aderência e do envelope de colisão.
        // Quando furado, a redução é radial (Y e Z): elipse girando faria o
        // centro quicar uma vez a cada meia volta, mesmo parado num piso plano.
        private const float RaioFurado = .76f;
        private readonly float[] apoioVisual;
        private readonly Vector3[] pontoDoPiso, decliveDoPiso;
        private float multiplicadorPneu = 1f;

        private float RaioDaRoda(int i) =>
            wheelRest[i].y * multiplicadorPneu * ((TireMask & (1 << i)) == 0 ? 1f : RaioFurado);

        private void RestaurarSuspensao()
        {
            chassisPitch = chassisRoll = 0f;
            shell.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            System.Array.Clear(springTravel, 0, springTravel.Length);
            System.Array.Clear(springSpeed, 0, springSpeed.Length);
            System.Array.Clear(groundHeights, 0, groundHeights.Length);
            System.Array.Clear(apoioVisual, 0, apoioVisual.Length);
            System.Array.Clear(decliveDoPiso, 0, decliveDoPiso.Length);
            nextGroundSample = 0;
            apoioDePneu = null;
            UltimoRastro = -1f;
            ApoiarPneus(0f);
        }

        private static float CursoDoCubo(float piso, float raio, float altura, float unidade)
        {
            return Mathf.Clamp((piso + raio - altura) / unidade, -.32f, .32f);
        }

        // Lê os planos da sondagem que já alimenta a suspensão, sem raycasts
        // adicionais. Em uma rampa, projeta por no máximo 1,5 m entre amostras.
        private void ApoiarPneus(float dt)
        {
            Vector3 escala = shell.localScale;
            Quaternion inclinacao = shell.localRotation;
            float altura = shell.localPosition.y;
            Vector3 vertical = Quaternion.Inverse(inclinacao) * Vector3.up;
            float unidade = Mathf.Max(.5f, vertical.y * escala.y);
            float resposta = 1f - Mathf.Exp(-42f * dt);
            Vector3 origem = Root.position;
            Quaternion rumo = Root.rotation;
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 centro = Vector3.Scale(wheelRest[i], escala);
                float destino = groundHeights[i];
                if (decliveDoPiso[i].y > .5f)
                {
                    Vector3 passo = origem + rumo * centro - pontoDoPiso[i];
                    if (passo.x * passo.x + passo.z * passo.z < 2.25f)
                        destino = Mathf.Clamp(centro.y - Vector3.Dot(decliveDoPiso[i], passo), -.095f, .17f);
                }
                apoioVisual[i] = Mathf.Lerp(apoioVisual[i], destino, resposta);
                float raio = RaioDaRoda(i) * escala.y;
                float y = altura + Vector3.Dot(vertical, centro);
                // Compense a oscilação já aplicada à carroceria, em vez de somar
                // duas vezes a mesma mola. Limite o curso em saltos/colisões.
                float curso = CursoDoCubo(apoioVisual[i], raio, y, unidade);
                wheels[i].localPosition = wheelRest[i] + Vector3.up * curso;
            }
        }
    }
}
