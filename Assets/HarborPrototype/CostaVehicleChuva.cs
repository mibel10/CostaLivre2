using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private float UltimoRastro = -1f;
        private CostaClimaVisual.QuadroDeSpray quadroDoSpray;
        private readonly Vector3[] contatoAnterior = new Vector3[4];

        internal bool EmitirSpray(ParticleSystem gotas, CostaPocas avenida, CostaPocas ruas, float molhado,
            bool economico, Color tom, System.Random acaso)
        {
            if (!quadroDoSpray.Iniciar(Time.frameCount)) return false;
            float agora = Time.unscaledTime;
            float intervalo = agora - UltimoRastro;
            bool continuo = UltimoRastro >= 0f && intervalo > 0f && intervalo <= .27f;
            UltimoRastro = agora;
            float velocidade = Speed, escalaY = shell.localScale.y;
            float limite = 1.18f + velocidade * intervalo * 1.32f;
            float limite2 = limite * limite;
            bool emRe = SignedSpeed < 0;
            Vector3 paraTras = default, direita = default;
            float volume = 0f, velocidadeDoSpray = 0f;
            int quantidade = 0;
            bool emitiu = false;
            for (int j = 0; j < wheels.Length; j++)
            {
                Vector3 atual = wheels[j].position - Vector3.up * (RaioDaRoda(j) * escalaY);
                Vector3 anterior = contatoAnterior[j];
                contatoAnterior[j] = atual;
                if (!continuo || (atual-anterior).sqrMagnitude > limite2)
                    anterior = atual; // entrada no raio, reciclagem ou teleporte, não cruze o mapa
                if (!avenida.Atravessou(anterior, atual, molhado, out Vector3 agua) &&
                    !ruas.Atravessou(anterior, atual, molhado, out agua))
                    continue;
                // Sondagem só após encontrar água, nunca ao andar em asfalto apenas úmido.
                if (!Physics.Raycast(agua + Vector3.up * .16f, Vector3.down, out RaycastHit piso, .24f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    OwnsCollider(piso.collider) || piso.normal.y < .65f || Mathf.Abs(agua.y - piso.point.y) > .065f)
                    continue;
                if (!emitiu)
                {
                    paraTras = Root.forward * (emRe ? 1 : -1);
                    direita = Root.right;
                    volume = molhado * Mathf.InverseLerp(3f, 18f, velocidade);
                    quantidade = economico ? 1 : 2 + Mathf.RoundToInt(2f * volume);
                    velocidadeDoSpray = 1.6f + velocidade * .16f;
                }
                // Rodas alinhadas de motocicletas não têm lado preferencial.
                float lateral = IsBike ? 0f : Mathf.Sign(wheelRest[j].x) * .35f;
                for (int i = 0; i < quantidade; i++)
                {
                    gotas.Emit(new ParticleSystem.EmitParams
                    {
                        position = agua + Vector3.up * .05f,
                        velocity = paraTras * velocidadeDoSpray +
                            Vector3.up * Valor(.38f, 1.3f) + direita * (lateral + Valor(-.55f, .55f)),
                        startLifetime = Valor(.18f, .39f),
                        startSize = Valor(.09f, .25f) * (.65f + volume),
                        startColor = new Color(tom.r, tom.g, tom.b, Mathf.Lerp(.14f, .56f, volume))
                    }, 1);
                }
                emitiu = true;
            }
            return emitiu;

            float Valor(float minimo, float maximo) => Mathf.Lerp(minimo, maximo, (float)acaso.NextDouble());
        }
    }
}
