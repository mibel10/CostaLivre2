using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre.Editor
{
    internal sealed class CostaImportarEspessuraDaPele : AssetPostprocessor
    {
        private const string Modelo = "Assets/HarborPrototype/Resources/Harbor/ProtagonistaDio.fbx";
        public override uint GetVersion() => 1;

        private void OnPostprocessModel(GameObject modelo)
        {
            if (!string.Equals(assetPath, Modelo, StringComparison.Ordinal))
                return;
            var corpo = modelo.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Mesh malha = corpo != null ? corpo.sharedMesh : null;
            if (malha == null || !malha.HasVertexAttribute(VertexAttribute.Color))
                return;
            Transform cabeca = Array.Find(corpo.bones,
                osso => osso != null && string.Equals(osso.name, "head", StringComparison.OrdinalIgnoreCase));
            if (cabeca == null)
                return;
            Vector3[] posicoes = malha.vertices;
            Vector3 origem = modelo.transform.InverseTransformPoint(cabeca.position);
            Matrix4x4 doModelo = modelo.transform.worldToLocalMatrix * corpo.transform.localToWorldMatrix;
            // A = 0….78 é a espessura pintada. A = 1 no FBX original é o
            // marcador de "não importado"; o shader mantém o visual anterior.
            // Usar a mesma precisão de RGB do importador e manter índices,
            // pesos, blend shapes, UV e normais exatamente como chegaram.
            if (malha.GetVertexAttributeFormat(VertexAttribute.Color) == VertexAttributeFormat.UNorm8)
            {
                Color32[] cores = malha.colors32;
                if (cores.Length != posicoes.Length) return;
                for (int i = 0; i < cores.Length; i++)
                {
                    Vector3 p = doModelo.MultiplyPoint3x4(posicoes[i]) - origem;
                    cores[i].a = (byte)Mathf.RoundToInt(198f *
                        CostaEspessuraDaPele.Mascara(p.x, p.y, p.z,
                            cores[i].r / 255f, cores[i].g / 255f, cores[i].b / 255f));
                }
                malha.colors32 = cores;
            }
            else
            {
                Color[] cores = malha.colors;
                if (cores.Length != posicoes.Length) return;
                for (int i = 0; i < cores.Length; i++)
                {
                    Vector3 p = doModelo.MultiplyPoint3x4(posicoes[i]) - origem;
                    cores[i].a = .78f * CostaEspessuraDaPele.Mascara(p.x, p.y, p.z, cores[i].r, cores[i].g, cores[i].b);
                }
                malha.colors = cores;
            }
        }
    }
}
