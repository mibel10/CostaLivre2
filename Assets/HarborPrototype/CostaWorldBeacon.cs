using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaWorldBeacon
    {
        private static readonly Color Tint = new(0.96f, 0.68f, 0.36f);
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private readonly Transform root;
        private readonly Transform beam;
        private readonly Transform ring;
        private readonly Material material;
        private bool visible;

        internal CostaWorldBeacon(Transform parent)
        {
            root = new GameObject("Objective beacon").transform;
            root.SetParent(parent, false);
            // A redução vale para a geometria inteira (pulso inclusive), não
            // para o raio da missão, que pertence ao simulador.
            root.localScale = Vector3.one * .40f;
            Shader shader = Resources.Load<Shader>("Harbor/CostaBeacon");
            material = new Material(shader != null ? shader : Shader.Find("Sprites/Default"))
            {
                name = "Objective beacon material"
            };
            if (material.HasProperty(ColorId))
                material.SetColor(ColorId, new Color(Tint.r, Tint.g, Tint.b, .44f));
            beam = Primitive("Beacon beam", PrimitiveType.Cylinder, new Vector3(0, 3.4f, 0),
                new Vector3(0.72f, 3.4f, 0.72f));
            ring = Primitive("Beacon ring", PrimitiveType.Cylinder, new Vector3(0, 0.07f, 0),
                new Vector3(4.4f, 0.012f, 4.4f));
            root.gameObject.SetActive(false);
        }

        internal void Set(Vector3? point)
        {
            visible = point.HasValue;
            if (!visible)
            {
                root.gameObject.SetActive(false);
                return;
            }
            root.position = point.Value + Vector3.up * 0.02f;
            root.gameObject.SetActive(true);
        }

        internal void Update(float time)
        {
            if (!visible)
                return;
            float pulse = .5f + .5f * Mathf.Sin(time * 2.8f);
            if (material.HasProperty(ColorId))
                material.SetColor(ColorId, new Color(Tint.r, Tint.g, Tint.b, .20f + pulse * .26f));
            beam.localScale = new Vector3(.58f + pulse * .18f, 3.4f, .58f + pulse * .18f);
            beam.Rotate(0f, 24f * Time.deltaTime, 0f, Space.Self);
            ring.localScale = new Vector3(3.6f + pulse * 1.6f, .012f, 3.6f + pulse * 1.6f);
        }

        internal void Dispose()
        {
            if (root != null)
                Object.Destroy(root.gameObject);
            if (material != null)
                Object.Destroy(material);
        }

        private Transform Primitive(string name, PrimitiveType type, Vector3 localPosition, Vector3 scale)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(root, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }
    }
}
