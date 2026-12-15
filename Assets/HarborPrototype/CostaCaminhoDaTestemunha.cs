using UnityEngine;
using UnityEngine.AI;

namespace CostaLivre
{
    internal sealed class CostaCaminhoDaTestemunha
    {
        private readonly NavMeshPath caminho = new();
        private readonly Vector3[] cantos = new Vector3[48];
        private int passo, total;
        private float recalcularEm;

        internal void Limpar() { passo = total = 0; recalcularEm = 0f; }

        internal Vector3 Mover(Vector3 origem, Vector3 destino, float dt)
        {
            if (Time.unscaledTime >= recalcularEm)
            {
                recalcularEm = Time.unscaledTime + .35f;
                passo = total = 0;
                if (NavMesh.SamplePosition(origem, out var inicio, 1.6f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(destino, out var fim, 1.6f, NavMesh.AllAreas) &&
                    Mathf.Abs(inicio.position.y - origem.y) < 1.05f &&
                    Mathf.Abs(fim.position.y - destino.y) < 1.05f &&
                    NavMesh.CalculatePath(inicio.position, fim.position, NavMesh.AllAreas, caminho) &&
                    caminho.status == NavMeshPathStatus.PathComplete)
                {
                    total = caminho.GetCornersNonAlloc(cantos);
                }
            }
            while (passo < total && (cantos[passo] - origem).sqrMagnitude < .22f * .22f) passo++;
            if (passo < total)
                return Vector3.MoveTowards(origem, cantos[passo], 4.4f * dt);
            if (Mathf.Abs(origem.y - destino.y) < .45f && CostaParkour.Sweep(origem, destino))
                return Vector3.MoveTowards(origem, destino, 4.4f * dt);
            return origem;
        }
    }
}
