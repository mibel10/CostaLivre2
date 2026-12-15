// Dublês exclusivos da bancada .NET. Registram os parâmetros da fronteira
// Graphics, sem simular a GPU, o descarte por câmera nem o driver da Unity.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed class CostaKnockdownProp
    {
        internal Transform transform = new();
        internal bool IsKnocked;
        internal readonly List<MeshRenderer> Partes = new();
        internal void GetComponentsInChildren(bool inativos, List<MeshRenderer> resultado)
        {
            resultado.Clear();
            resultado.AddRange(Partes);
        }
    }
}

namespace UnityEngine.Rendering
{
    internal enum GraphicsDeviceType { Null, Hardware }
    internal enum RenderQueue { GeometryLast = 2500 }
    internal enum LightProbeUsage { Off, BlendProbes, CustomProvided }
}
namespace UnityEngine
{
    internal static class SystemInfo
    {
        internal static bool supportsInstancing = true;
        internal static GraphicsDeviceType graphicsDeviceType = GraphicsDeviceType.Hardware;
    }

    internal class UnityException : Exception { }
    internal static class Debug { internal static void LogWarning(string linha) => Console.WriteLine(linha); }
    internal static class Mathf { internal static int FloorToInt(float v) => (int)MathF.Floor(v); }
    internal readonly record struct Vector3(float x, float y, float z);
    internal sealed class Transform { internal Vector3 position; }
    internal readonly record struct Matrix4x4(int Id, float determinant);
    internal sealed class GameObject { internal bool activeInHierarchy = true; internal int layer = 2; }
    internal sealed class Mesh { internal int subMeshCount = 1; }
    internal sealed class MeshFilter { internal Mesh sharedMesh; }
    internal sealed class Shader { internal bool isSupported = true; internal string name = "Universal Render Pipeline/Lit"; }
    internal sealed class Material
    {
        internal bool enableInstancing;
        internal int renderQueue = 2000;
        internal Shader shader = new();
    }

    internal sealed class MeshRenderer
    {
        internal readonly GameObject gameObject = new();
        internal readonly MeshFilter filtro = new();
        internal Matrix4x4 localToWorldMatrix;
        internal bool enabled = true, forceRenderingOff, receiveShadows = true, bloco, isPartOfStaticBatch = false;
        internal int lightmapIndex = -1, motionVectorGenerationMode = 4, reflectionProbeUsage = 8,
            rendererPriority = 3, shadowCastingMode = 2;
        internal uint renderingLayerMask = 9;
        internal Transform probeAnchor = null;
        internal LightProbeUsage lightProbeUsage = LightProbeUsage.BlendProbes;
        internal Material sharedMaterial;
        internal bool HasPropertyBlock() => bloco;
        internal bool TryGetComponent<T>(out T resultado)
        {
            resultado = (T)(object)filtro;
            return true;
        }
        internal void GetSharedMaterials(List<Material> destino)
        {
            destino.Clear();
            destino.Add(sharedMaterial);
        }
    }

    internal struct RenderParams(Material tinta)
    {
        internal Material material = tinta;
        internal object camera;
        internal int layer, motionVectorMode, reflectionProbeUsage, rendererPriority, shadowCastingMode;
        internal bool receiveShadows;
        internal LightProbeUsage lightProbeUsage;
        internal uint renderingLayerMask;
    }

    internal static class Graphics
    {
        internal static Material Falha;
        internal static int Rejeitados, Chamadas;
        internal static readonly (RenderParams Opcoes, Mesh Malha, int Quantidade, int Soma)[] Envios = new (RenderParams, Mesh, int, int)[16];
        internal static void RenderMeshInstanced(in RenderParams p, Mesh malha, int sub, Matrix4x4[] poses, int n)
        {
            if (p.material == Falha)
            {
                ++Rejeitados;
                throw new InvalidOperationException("falha injetada");
            }
            if (!p.material.enableInstancing || sub != 0 || n < 3 || n > 128 || n > poses.Length)
                throw new Exception("submissão inválida");
            int soma = 0;
            for (int i = 0; i < n; ++i) soma += poses[i].Id;
            Envios[Chamadas++] = (p, malha, n, soma);
        }
    }
}
