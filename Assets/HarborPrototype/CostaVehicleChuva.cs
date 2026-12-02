using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        internal void EmitirSpray(ParticleSystem gotas, CostaAcousticScene acustica, float molhado, bool economico,
            System.Random acaso)
        {
            bool emRe = SignedSpeed < 0;
            Vector3 paraTras = Root.forward * (emRe ? 1 : -1);
            foreach (Transform roda in wheels)
            {
                bool dianteira = IsBike ? roda.localPosition.z < 0f : roda.localPosition.z > 0f;
                if (dianteira != emRe || !Physics.Raycast(roda.position + Vector3.up * .25f,
                    Vector3.down, out RaycastHit piso, .87f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    !acustica.EhAsfalto(piso.collider))
                    continue;
                float volume = molhado * Mathf.InverseLerp(3f, 18f, Speed);
                int quantidade = economico ? 1 : 2 + Mathf.RoundToInt(2f * volume);
                for (int i = 0; i < quantidade; i++)
                {
                    gotas.Emit(new ParticleSystem.EmitParams
                    {
                        position = piso.point + Vector3.up * .08f,
                        velocity = paraTras * (1.6f + Speed * .16f) +
                            Vector3.up * Valor(.38f, 1.3f) + Root.right * Valor(-.55f, .55f),
                        startLifetime = Valor(.18f, .39f),
                        startSize = Valor(.09f, .25f) * (.65f + volume),
                        startColor = new Color(.69f, .77f, .81f, Mathf.Lerp(.14f, .56f, volume))
                    }, 1);
                }
            }
            float Valor(float minimo, float maximo) => Mathf.Lerp(minimo, maximo, (float)acaso.NextDouble());
        }
    }
}
