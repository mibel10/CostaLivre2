using UnityEngine;

namespace CostaLivre
{
    // Somente o thread de física do jogo. Quem chama fornece buffers exclusivos,
    // não há buffers globais nem alocações por carro ou por trecho.
    internal static class CostaVarredura
    {
        private const int Camadas = Physics.DefaultRaycastLayers;
        private const QueryTriggerInteraction Gatilhos = QueryTriggerInteraction.Ignore;

        internal static bool Livre(Vector3 de, Vector3 ate, Quaternion inicio, Quaternion fim,
            Vector3 centroLocal, Vector3 metade, Transform ignorar, Collider[] sobrepostos, RaycastHit[] impactos)
        {
            float giro = Quaternion.Angle(inicio, fim);
            int partes = Mathf.Max(1, Mathf.CeilToInt(giro / 6f));
            float raio = Mathf.Sqrt(metade.x * metade.x + metade.z * metade.z);
            float margem = CostaConducao.MargemDeGiro(raio, giro / partes);
            // Os centros dos chassis estão alinhados ao eixo Y. Não infle em
            // altura: não transforme a rua ou o meio-fio em uma parede.
            metade.x += margem;
            metade.z += margem;
            Vector3 passo = (ate - de) / partes;
            float percurso = passo.magnitude;
            Vector3 sentido = percurso > .00001f ? passo / percurso : Vector3.zero;
            for (int i = 0; i < partes; i++)
            {
                var rumo = Quaternion.Slerp(inicio, fim, (i + .5f) / partes);
                var centro = de + passo * i + rumo * centroLocal;
                // BoxCast não é suficiente para contatos já presentes em t = 0.
                int n = Physics.OverlapBoxNonAlloc(centro, metade, sobrepostos, rumo, Camadas, Gatilhos);
                if (n == sobrepostos.Length) return false;
                for (int j = 0; j < n; j++)
                    if (!sobrepostos[j].transform.IsChildOf(ignorar)) return false;
                if (percurso <= .00001f) continue;
                n = Physics.BoxCastNonAlloc(centro, metade, sentido, impactos, rumo, percurso, Camadas, Gatilhos);
                if (n == impactos.Length) return false;
                for (int j = 0; j < n; j++)
                {
                    Collider colisor = impactos[j].collider;
                    if (colisor == null || !colisor.transform.IsChildOf(ignorar)) return false;
                }
            }
            return true;
        }
    }
}
