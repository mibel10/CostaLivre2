// Substitutos mínimos para avaliar a geometria emitida sem Unity Player.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine
{
    internal readonly record struct Vector3(float x, float y, float z);
    internal readonly record struct Vector2(float x, float y);
    internal readonly record struct Color(float r, float g, float b);
    internal readonly record struct Rect(float xMin, float yMin, float width, float height)
    {
        internal bool Contains(Vector2 p) => p.x >= xMin && p.x < xMin + width && p.y >= yMin && p.y < yMin + height;
        internal bool Overlaps(Rect b) => xMin + width > b.xMin && b.xMin + b.width > xMin &&
            yMin + height > b.yMin && b.yMin + b.height > yMin;
    }
    internal static class Mathf
    {
        internal static int Max(int a, int b) => Math.Max(a, b);
        internal static int CeilToInt(float a) => (int)Math.Ceiling(a);
    }
}

namespace CostaLivre
{
    internal sealed class CostaWorldBuildSlice
    {
        internal bool Exhausted => true;
        internal int Reinicios;
        internal void BeginFrame() => Reinicios++;
    }

    internal sealed class CostaAcousticScene
    {
        internal enum Floor { Stone }
    }

    internal sealed class HarborBlockout
    {
        internal enum Finish { Standard, Metal }
        internal readonly record struct Caixa(string Nome, Vector3 P, Vector3 Size, bool Solid);
        internal readonly List<Caixa> Caixas = new();
        internal int Detalhes, Emissores;
        internal Caixa Box(string name, Vector3 position, Vector3 size, Color color, bool solid = false,
            string surface = null, Vector2 tiling = default, bool bake = true, Finish finish = Finish.Standard)
        {
            var c = new Caixa(name, position, size, solid);
            Caixas.Add(c);
            return c;
        }
        internal void MarkFootFloor(Caixa parte, CostaAcousticScene.Floor piso) {}
        internal void BatchDecoration(Vector3 position, Vector3 size, Color color, Finish finish = Finish.Standard,
            bool fine = false) => Detalhes++;
        internal void TravessaLitoral(Vector3 inicio, Vector3 fim, float largura, float espessura, Color cor) => Detalhes++;
        internal void NeonTrim(Vector3 position, Vector3 size, Color cor) => Emissores++;
        internal void Sign(string caption, Vector3 position, float size, Color color, float yaw = 0, bool raised = false) {}
    }

    internal sealed partial class CostaCity
    {
        internal sealed class Distrito { internal float Center; }
        internal const int RegiaoCalado = 0;
        internal static readonly Distrito[] Districts = { new() };
        private readonly HarborBlockout art = new();
        private readonly bool RuaLeve;
        private static readonly Color Zinco = new(.6f, .6f, .6f), LinenSign = new(.9f, .85f, .8f);
        internal readonly List<Rect> Footprints = new();
        internal CostaCity(bool leve) => RuaLeve = leve;
        internal IEnumerable<float> MontarNoTeste(CostaWorldBuildSlice fatia) => MontarRemakeCalado(fatia);
        internal HarborBlockout ArteNoTeste => art;
    }
}
