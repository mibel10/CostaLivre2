using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Único proprietário de malhas adicionais. Sem guarda estática: fecha a
    // oficina, sai do veículo ou desliga o HD e não sobra geometria alocada.
    [DisallowMultipleComponent]
    internal sealed class CostaMalhasVeiculoHd : MonoBehaviour
    {
        internal readonly List<Mesh> Malhas = new();
        internal readonly List<Transform> Raizes = new();
        internal void Limpar()
        {
            foreach (var raiz in Raizes)
                if (raiz != null)
                {
                    raiz.gameObject.SetActive(false);
                    Destroy(raiz.gameObject);
                }
            Raizes.Clear();
            foreach (var malha in Malhas)
                if (malha != null) Destroy(malha);
            Malhas.Clear();
        }
        private void OnDestroy() => Limpar();

        internal Transform Grupo(Transform parent, string nome, Vector3 centro)
        {
            var parte = new GameObject(nome).transform;
            parte.gameObject.layer = parent.gameObject.layer;
            parte.SetParent(parent, false);
            parte.localPosition = centro;
            Raizes.Add(parte);
            return parte;
        }

        internal Renderer Malha(Transform parent, string nome, CostaEsculturaVeicularHd.Tecido dados, Material material)
        {
            var vertices = new Vector3[dados.Pontos.Count];
            var uvs = new Vector2[dados.Uv.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                var v=dados.Pontos[i]; vertices[i]=new(v.X,v.Y,v.Z);
                var uv=dados.Uv[i]; uvs[i]=new(uv.X,uv.Y);
            }
            var mesh = new Mesh { name = nome, vertices = vertices, uv = uvs };
            Malhas.Add(mesh);
            mesh.SetTriangles(dados.Triangulos, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var parte = new GameObject(nome);
            parte.layer = parent.gameObject.layer;
            parte.transform.SetParent(parent, false);
            parte.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = parte.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
            return r;
        }
    }
}
