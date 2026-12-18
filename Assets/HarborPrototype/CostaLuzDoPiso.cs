using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed class CostaLuzDoPiso
    {
        private static readonly int Resposta = Shader.PropertyToID("_Resposta");
        private static readonly int LampadaA = Shader.PropertyToID("_LampadaA");
        private static readonly int LampadaB = Shader.PropertyToID("_LampadaB");
        private static readonly int CorA = Shader.PropertyToID("_CorA");
        private static readonly int CorB = Shader.PropertyToID("_CorB");
        private static readonly int Fachada = Shader.PropertyToID("_Fachada");
        private static readonly int CorDaFachada = Shader.PropertyToID("_CorDaFachada");
        private readonly MaterialPropertyBlock bloco = new();
        private Material material;
        private bool carregou;

        internal MeshRenderer Montar(Transform pai, CostaInteriorPlan planta, int nivel)
        {
            // Só aplicar em andares que têm uma laje garantida do próprio
            // gerador. Os térreos legados têm alturas/pisos diferentes.
            if (nivel <= 0 || !planta.Vertical) return null;
            if (!carregou)
            {
                carregou = true;
                Shader shader = Resources.Load<Shader>("Harbor/CostaLuzDoPiso");
                Texture2D resposta = Resources.Load<Texture2D>("Harbor/LuzDoPisoAssada");
                if (shader != null && shader.isSupported && resposta != null)
                {
                    material = new Material(shader) { hideFlags = HideFlags.DontSave };
                    material.SetTexture(Resposta, resposta);
                }
            }
            if (material == null) return null;
            var vertices = new System.Collections.Generic.List<Vector3>(20);
            var indices = new System.Collections.Generic.List<int>(30);
            // Laje original termina .004m abaixo da referência; pequeno
            // offset positivo evita z-fighting sem iluminar piso superior.
            float altura = planta.Y(nivel) + .010f;
            CostaInteriors.LerPartesDaLaje(planta, (x0, x1, z0, z1) =>
            {
                int i = vertices.Count;
                vertices.Add(pai.InverseTransformPoint(new Vector3(x0, altura, z0)));
                vertices.Add(pai.InverseTransformPoint(new Vector3(x0, altura, z1)));
                vertices.Add(pai.InverseTransformPoint(new Vector3(x1, altura, z1)));
                vertices.Add(pai.InverseTransformPoint(new Vector3(x1, altura, z0)));
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
            });
            if (indices.Count == 0) return null;
            var mesh = new Mesh { name = "Planta da resposta luminosa assada" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0, true);
            mesh.UploadMeshData(true);
            var objeto = new GameObject("Resposta pré-calculada das luminárias");
            objeto.transform.SetParent(pai, false);
            objeto.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = objeto.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            return renderer;
        }

        internal void Aplicar(MeshRenderer r, Light[] luzes, bool ativo, CostaInteriorPlan planta,
            float entradaDiurna, Color corDaFachada)
        {
            if (r == null) return;
            float entrada = entradaDiurna * planta.AberturaDaFachada;
            bool visivel = CostaLuzDetalhe.PisoIluminado(ativo, entrada,
                ativo && luzes[0].enabled, ativo && luzes[1].enabled);
            if (r.enabled != visivel) r.enabled = visivel;
            if (!visivel) return;
            // Mesma malha e mesma passagem; o termo da fachada continua
            // visível de dia mesmo com os dois interruptores desligados.
            bloco.SetVector(Fachada, new Vector4(planta.Entry.x, planta.Front, 2f / planta.Width, 2.8f / planta.Depth));
            bloco.SetVector(CorDaFachada, corDaFachada.linear * (entrada * .09f));
            for (int i = 0; i < 2; ++i)
            {
                Light luz = luzes[i];
                Vector3 pos = luz.transform.position;
                Color cor = luz.color.linear * (luz.enabled ? luz.intensity * .032f : 0f);
                bloco.SetVector(i == 0 ? CorA : CorB, cor);
                bloco.SetVector(i == 0 ? LampadaA : LampadaB, new Vector4(pos.x, pos.z,
                    .95f / Mathf.Min(luz.range, 7f), 0f));
            }
            r.SetPropertyBlock(bloco);
        }

        internal static void LiberarPiso(MeshRenderer r)
        {
            if (r != null && r.TryGetComponent<MeshFilter>(out var filtro))
                Object.Destroy(filtro.sharedMesh);
        }

        internal void Liberar()
        {
            if (material != null) Object.Destroy(material);
        }
    }
}
