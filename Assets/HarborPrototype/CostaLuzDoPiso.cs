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

        internal struct Memoria
        {
            private CostaClimaVisual.ValorVisual<(Vector4,Vector4,Vector4,Vector4,Vector4,Vector4)> valores;
            internal bool Mudou(Vector4 fachada, Vector4 dia, Vector4 posA, Vector4 corA, Vector4 posB, Vector4 corB) =>
                valores.Mudou((fachada,dia,posA,corA,posB,corB));
        }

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
            float entradaDiurna, Color corDaFachada, ref Memoria memoria)
        {
            if (r == null) return;
            float entrada = entradaDiurna * planta.AberturaDaFachada;
            bool acesaA = ativo && luzes[0].enabled, acesaB = ativo && luzes[1].enabled;
            bool visivel = CostaLuzDetalhe.PisoIluminado(ativo, entrada, acesaA, acesaB);
            if (r.enabled != visivel) r.enabled = visivel;
            if (!visivel) return;
            // A luz diurna permanece mesmo com ambas desligadas. Guarde o
            // conjunto completo por piso; nenhuma tolerância ou redução visual.
            Vector4 fachada = new(planta.Entry.x,planta.Front,2f/planta.Width,2.8f/planta.Depth);
            Vector4 dia = corDaFachada.linear * (entrada * .09f);
            (Vector4 pos,Vector4 cor) a = Dados(luzes[0], acesaA), b = Dados(luzes[1], acesaB);
            if (!memoria.Mudou(fachada,dia,a.pos,a.cor,b.pos,b.cor)) return;
            bloco.SetVector(Fachada, fachada);
            bloco.SetVector(CorDaFachada, dia);
            bloco.SetVector(LampadaA, a.pos);
            bloco.SetVector(CorA, a.cor);
            bloco.SetVector(LampadaB, b.pos);
            bloco.SetVector(CorB, b.cor);
            r.SetPropertyBlock(bloco);

            static (Vector4,Vector4) Dados(Light luz, bool ligada)
            {
                Vector3 pos = luz.transform.position;
                Color cor = luz.color.linear * (ligada ? luz.intensity * .032f : 0f);
                return (new Vector4(pos.x,pos.z,.95f/Mathf.Min(luz.range,7f),0f),cor);
            }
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
