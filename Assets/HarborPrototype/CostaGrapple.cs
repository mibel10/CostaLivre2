using UnityEngine;

namespace CostaLivre
{
    internal static class CostaGrapple
    {
        internal const float Alcance = 26f;
        internal const float Altura = 1.18f;

        private static Material materialDoCabo;

        internal static void MostrarCabo(ref LineRenderer cabo, Transform pai, Vector3 origem, Vector3 destino)
        {
            if (cabo == null)
            {
                if (materialDoCabo == null)
                {
                    Shader shader = Shader.Find("Sprites/Default");
                    if (shader == null) return;
                    materialDoCabo = new Material(shader) { color = new Color(.55f, .66f, .72f) };
                }
                var objeto = new GameObject("Cabo de parkour");
                objeto.transform.SetParent(pai, false);
                cabo = objeto.AddComponent<LineRenderer>();
                cabo.sharedMaterial = materialDoCabo;
                cabo.positionCount = 2;
                cabo.startWidth = .027f;
                cabo.endWidth = .021f;
                cabo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            cabo.enabled = true;
            cabo.SetPosition(0, origem);
            cabo.SetPosition(1, destino);
        }

        internal static bool Mirar(Vector3 pes, Vector3 rumo, out Vector3 ponto)
        {
            ponto = default;
            if (rumo.sqrMagnitude < .25f || rumo.sqrMagnitude > 2f ||
                !Physics.Raycast(pes + Vector3.up * Altura, rumo.normalized, out RaycastHit hit, Alcance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.distance < 2f || hit.point.y < pes.y + 1.8f)
                return false;
            ponto = hit.point;
            return true;
        }
    }
}
