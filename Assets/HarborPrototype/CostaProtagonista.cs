using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaProtagonista
    {
        internal const string Recurso = "Harbor/ProtagonistaCalado";

        // O FBX visual foi exportado no bind pose do Walker. Só a malha é usada;
        // ossos, grafo, mãos, câmera, mochila e volumes continuam os do jogo.
        internal static SkinnedMeshRenderer Montar(GameObject prefab, Transform rig, Transform[] ossosOriginais)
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

            Material[] materiais = origem.sharedMaterials;
            if (materiais.Length != origem.sharedMesh.subMeshCount)
                return null;
            foreach (Material material in materiais)
                if (material == null)
                    return null;

            var visual = new GameObject("Protagonista Calado");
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
            return renderer;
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
