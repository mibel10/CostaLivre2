using System;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaGrapple
    {
        internal const float Alcance = 26f;
        internal const float Altura = 1.18f;

        private static Material materialDoCabo;

        internal static void MostrarRastro(ref TrailRenderer rastro, Transform pai, Vector3 posicao, bool ativo)
        {
            if (rastro == null)
            {
                if (!ativo || MaterialDoCabo() == null) return;
                var objeto = new GameObject("Rastro da esquiva");
                objeto.transform.SetParent(pai, false);
                objeto.transform.position = posicao;
                rastro = objeto.AddComponent<TrailRenderer>();
                rastro.sharedMaterial = materialDoCabo;
                rastro.time = .19f;
                rastro.startWidth = .22f;
                rastro.endWidth = .015f;
                rastro.startColor = new Color(.55f, .81f, 1f, .52f);
                rastro.endColor = new Color(.55f, .81f, 1f, 0f);
                rastro.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            rastro.emitting = ativo;
            if (ativo) rastro.transform.position = posicao;
        }

        private static Material MaterialDoCabo()
        {
            if (materialDoCabo == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) materialDoCabo = new Material(shader);
            }
            return materialDoCabo;
        }

        internal static void MostrarCabo(ref LineRenderer cabo, Transform pai, Vector3 origem, Vector3 destino)
        {
            if (cabo == null)
            {
                if (MaterialDoCabo() == null) return;
                var objeto = new GameObject("Cabo de parkour");
                objeto.transform.SetParent(pai, false);
                cabo = objeto.AddComponent<LineRenderer>();
                cabo.sharedMaterial = materialDoCabo;
                cabo.positionCount = 2;
                cabo.startWidth = .027f;
                cabo.endWidth = .021f;
                cabo.startColor = cabo.endColor = new Color(.55f, .66f, .72f);
                cabo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            cabo.enabled = true;
            cabo.SetPosition(0, origem);
            cabo.SetPosition(1, destino);
        }

        internal static bool Mirar(Vector3 pes, Vector3 rumo, Func<Collider, int> identificar, out Vector3 ponto, out int veiculo)
        {
            ponto = default;
            veiculo = -1;
            if (rumo.sqrMagnitude < .25f || rumo.sqrMagnitude > 2f ||
                !Physics.Raycast(pes + Vector3.up * Altura, rumo.normalized, out RaycastHit hit, Alcance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.distance < 2f)
                return false;
            veiculo = identificar(hit.collider);
            if (veiculo < 0 && hit.point.y < pes.y + 1.8f) return false;
            ponto = hit.point;
            return true;
        }
    }
}
