using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaProtagonista
    {
        internal const string Recurso = "Harbor/ProtagonistaCalado";
        internal const string RecursoDio = "Harbor/ProtagonistaDio";
        internal const string RecursoMaterialDio = "Harbor/ProtagonistaDioAnime";
        private static readonly int Liso = Shader.PropertyToID("_Smoothness");
        private static readonly int LisoLegado = Shader.PropertyToID("_Glossiness");
        private static readonly int Metal = Shader.PropertyToID("_Metallic");
        private static readonly int Relevo = Shader.PropertyToID("_BumpScale");

        // O FBX visual foi exportado no bind pose do Walker. Só a malha é usada;
        // ossos, grafo, mãos, câmera, mochila e volumes continuam os do jogo.
        internal static SkinnedMeshRenderer Montar(GameObject prefab, Transform rig, Transform[] ossosOriginais, Material materialVisual = null)
        {
            if (prefab == null)
                return null;

            var origem = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (origem == null || origem.sharedMesh == null || origem.rootBone == null)
                return null;

            var porNome = new Dictionary<string, Transform>(ossosOriginais.Length);
            foreach (Transform osso in ossosOriginais)
                if (!porNome.ContainsKey(osso.name))
                    porNome.Add(osso.name, osso);
            if (!porNome.TryGetValue(origem.rootBone.name, out Transform raiz))
                return null;

            Transform[] origemOssos = origem.bones;
            if (origemOssos.Length == 0 || origemOssos.Length != origem.sharedMesh.bindposeCount)
                return null;

            var alvos = new Transform[origemOssos.Length];
            for (int i = 0; i < alvos.Length; i++)
                if (origemOssos[i] == null || !porNome.TryGetValue(origemOssos[i].name, out alvos[i]))
                    return null;

            Material[] materiais;
            if (materialVisual != null)
            {
                // Uma malha/slot com paleta por vértice: sem texturas e sem duplicar materiais por roupa.
                if (origem.sharedMesh.subMeshCount != 1 ||
                    !origem.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                    return null;
                materiais = new[] { materialVisual };
            }
            else
            {
                materiais = origem.sharedMaterials;
                if (materiais.Length != origem.sharedMesh.subMeshCount)
                    return null;
                foreach (Material material in materiais)
                    if (material == null)
                        return null;
            }

            var visual = new GameObject(materialVisual != null ? "Protagonista Dio" : "Protagonista Calado");
            visual.layer = rig.gameObject.layer;
            visual.transform.SetParent(rig, false);
            visual.transform.localPosition = prefab.transform.InverseTransformPoint(origem.transform.position);
            visual.transform.localRotation = Quaternion.Inverse(prefab.transform.rotation) * origem.transform.rotation;
            Vector3 escala = prefab.transform.lossyScale;
            Vector3 escalaDaMalha = origem.transform.lossyScale;
            visual.transform.localScale = new Vector3(escalaDaMalha.x / escala.x, escalaDaMalha.y / escala.y, escalaDaMalha.z / escala.z);
            var renderer = visual.AddComponent<SkinnedMeshRenderer>();
            renderer.enabled = false;
            renderer.sharedMesh = origem.sharedMesh;
            renderer.sharedMaterials = materiais;
            renderer.bones = alvos;
            renderer.rootBone = raiz;
            renderer.localBounds = origem.localBounds;
            if (materialVisual == null)
                AplicarRespostaDoRosto(renderer, materiais);
            return renderer;
        }

        private static void AplicarRespostaDoRosto(SkinnedMeshRenderer renderer, Material[] materiais)
        {
            // Somente slots faciais identificáveis. Não troca pigmentação, malha ou texturas importadas.
            MaterialPropertyBlock resposta = null;
            for (int i = 0; i < materiais.Length; i++)
            {
                var mat = materiais[i];
                string id = mat.name.ToLowerInvariant();
                bool iris = id.Contains("íris") || id.Contains("iris");
                bool branco = id.Contains("sclera") || id.Contains("eyeball") || id.Contains("olho") ||
                    id == "eyes" || id == "eye";
                bool labio = id.Contains("lábio") || id.Contains("labio") || id.Contains("lip");
                bool pele = id.Contains("skin") || id.Contains("pele") || id.Contains("face") ||
                    id.Contains("rosto") || id.Contains("head");
                if (!iris && !branco && !labio && !pele)
                    continue;
                resposta ??= new MaterialPropertyBlock();
                renderer.GetPropertyBlock(resposta, i);
                float brilho = iris ? .60f : branco ? .42f : labio ? .34f : .29f;
                if (mat.HasProperty(Metal)) resposta.SetFloat(Metal, 0f);
                if (mat.HasProperty(Liso)) resposta.SetFloat(Liso, brilho);
                if (mat.HasProperty(LisoLegado)) resposta.SetFloat(LisoLegado, brilho);
                if (pele && mat.HasProperty(Relevo))
                    resposta.SetFloat(Relevo, Mathf.Clamp(mat.GetFloat(Relevo), .5f, .82f));
                renderer.SetPropertyBlock(resposta, i);
            }
        }

        // Curvas das tomadas Idle_Urbano, Walk_Urbano e Run_Urbano retargetadas
        // como camada aditiva: direção, IK, mira e gestos continuam autoritativos.
        internal static void Amostrar(HarborCharacter.Motion movimento, float fase,
            out float coxa, out float joelhoE, out float joelhoD, out float braco,
            out float peito, out float cabeca, out float quadril)
        {
            float t = fase * Mathf.PI * 2f;
            float seno = Mathf.Sin(t), cosseno = Mathf.Cos(t);
            bool corre = movimento == HarborCharacter.Motion.Run;
            bool parado = movimento == HarborCharacter.Motion.Idle;
            coxa = seno * (parado ? .008f : corre ? .64f : .36f) * Mathf.Rad2Deg;
            float flexao = (parado ? .012f : corre ? 1.06f : .58f) * Mathf.Rad2Deg;
            joelhoE = Mathf.Max(0, cosseno) * flexao;
            joelhoD = Mathf.Max(0, -cosseno) * flexao;
            braco = seno * (parado ? .022f : corre ? .62f : .31f) * Mathf.Rad2Deg;
            float giro = seno * (parado ? .021f : corre ? .121f : .083f) * Mathf.Rad2Deg;
            peito = -1.45f * giro;
            cabeca = .27f * giro;
            quadril = -Mathf.Cos(2f * t) * (parado ? .003f : corre ? .059f : .024f);
        }
    }
}
