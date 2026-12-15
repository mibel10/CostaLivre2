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
            if (!float.IsFinite(dt) || dt <= 0f) return origem;
            // Não saltar uma quina nem atravessar uma porta num quadro longo.
            dt = Mathf.Min(dt, .1f);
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
            {
                var proximo = Vector3.MoveTowards(origem, cantos[passo], 4.4f * dt);
                if (CostaParkour.Sweep(origem, proximo)) return proximo;
                passo = total = 0; // a porta mudou desde o cálculo da malha
            }
            if (Mathf.Abs(origem.y - destino.y) < .45f &&
                (origem.y <= CostaInteriorPlan.Hospital.Y(0) + .06f || origem.y >= CostaInteriorPlan.Hospital.Y(1) - .1f) &&
                CostaParkour.Sweep(origem, destino))
                return Vector3.MoveTowards(origem, destino, 4.4f * dt);
            return DescerPelaEscada(origem, destino, dt);
        }

        // Uma malha parcial não liga a enfermaria ao térreo. Use os dois patamares
        // e a rampa de BuildStair, nunca uma reta atravessando a laje. Escolher o
        // próximo ponto pela posição permite retomar no meio da escada sem salvar índice.
        private static Vector3 DescerPelaEscada(Vector3 origem, Vector3 destino, float dt)
        {
            var hospital = CostaInteriorPlan.Hospital;
            float alto = hospital.Y(1), baixo = hospital.Y(0);
            if (!hospital.Contains(origem) || origem.y > alto + .35f || destino.y > alto - .6f)
                return origem;
            float x = hospital.StairX, topo = hospital.StairEnd, pe = hospital.StairStart;
            Vector3 alvo;
            if (origem.y >= alto - .1f && origem.x > x + .12f)
            {
                // Contorne a guarda na ponta da laje antes de entrar na escada.
                alvo = origem.x > x + 2.15f || origem.z < topo + .65f
                    ? new Vector3(x + 2f, alto, topo + 1f)
                    : new Vector3(x, alto, topo + 1f);
            }
            else if (origem.y >= alto - .1f && origem.z > topo + .015f)
                alvo = new Vector3(x, alto, topo);
            else if (origem.y > baixo + .06f)
            {
                if (Mathf.Abs(origem.x - x) > .85f) return origem;
                alvo = new Vector3(x, baixo, pe);
            }
            else if (Mathf.Abs(origem.x - x) < 1.4f && origem.z > pe - .85f)
                alvo = new Vector3(x, baixo, pe - 1f);
            else
                alvo = new Vector3(hospital.Entry.x, baixo, pe - 1f);

            Vector3 passo = Vector3.MoveTowards(origem, alvo, 4.4f * dt);
            if (!Physics.Raycast(passo + Vector3.up * .42f, Vector3.down, out var piso, .84f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                piso.normal.y < .75f || Mathf.Abs(piso.point.y - passo.y) > .15f ||
                !CostaParkour.Sweep(origem, piso.point) || !CostaParkour.Fits(piso.point)) return origem;
            return piso.point;
        }
    }
}
