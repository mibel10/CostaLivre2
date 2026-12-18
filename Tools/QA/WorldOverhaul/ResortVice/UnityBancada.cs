namespace UnityEngine
{
    internal readonly record struct Vector2(float x, float y);
    internal readonly record struct Vector3(float x, float y, float z)
    {
        internal static Vector3 left => new(-1, 0, 0);
    }

    internal readonly record struct Rect(float xMin, float yMin, float width, float height)
    {
        internal Vector2 center => new(xMin + width * .5f, yMin + height * .5f);
    }

    internal readonly record struct Color(float r, float g, float b);
}

namespace CostaLivre
{
    using UnityEngine;

    internal static class CostaAcousticScene
    {
        internal enum Floor { Stone, Wood }
    }

    internal sealed class CostaWorldBuildSlice
    {
        // Inject periodic exhaustion so the production iterator exercises
        // the same continuation paths as a congested main thread.
        private int check;
        internal bool Exhausted => ++check % 2 == 0;
        internal void BeginFrame() { }
    }

    internal sealed class HarborBlockout
    {
        internal enum Finish { Standard, Glass }
        internal readonly record struct Volume(string Name, Vector3 Point, Vector3 Size, bool Solid)
        {
            internal float Left => Point.x - Size.x * .5f;
            internal float Right => Point.x + Size.x * .5f;
            internal float Front => Point.z - Size.z * .5f;
            internal float Back => Point.z + Size.z * .5f;
            internal float Bottom => Point.y - Size.y * .5f;
            internal float Top => Point.y + Size.y * .5f;
            internal bool Contains(float x, float z) =>
                Left <= x + .001f && Right >= x - .001f && Front <= z + .001f && Back >= z - .001f;
        }

        internal readonly List<Volume> Boxes = new();
        internal int Floors, Emissive, Decor, Water, Restingas;
        internal Volume Box(string name, Vector3 p, Vector3 size, Color tint, bool solid,
            string surface = null, Vector2 tiling = default)
        {
            var volume = new Volume(name, p, size, solid);
            Boxes.Add(volume);
            return volume;
        }
        internal void MarkFootFloor(Volume box, CostaAcousticScene.Floor piso) => Floors++;
        internal void BatchDecoration(Vector3 p, Vector3 size, Color tint, Finish finish = Finish.Standard, bool fine = false)
        {
            if (finish == Finish.Glass) Water++;
            Decor++;
        }
        internal void NeonTrim(Vector3 p, Vector3 size, Color tint) => Emissive++;
        internal void MarcarAbrigo(Vector3 p, float w, float d) { }
        internal void Restinga(Vector3 p, int variant) => Restingas++;
        internal void Sign(string texto, Vector3 p, float size, Color tint) { }
    }

    internal sealed partial class CostaCity
    {
        private readonly record struct Distrito(float Center);
        private static readonly Distrito[] Districts = new Distrito[3];
        private static readonly Color Brass = new(.8f, .7f, .4f);
        private static readonly Color NeonPink = new(.9f, .3f, .6f);
        private static readonly Color NeonGold = new(.9f, .6f, .2f);
        private static readonly Color Musgo = new(.2f, .4f, .2f);
        private static readonly Color LinenSign = new(.95f, .95f, .85f);

        private readonly HarborBlockout art = new();
        private readonly bool RuaLeve;
        internal readonly List<Rect> Footprints = new();
        internal int Lights, Palms;
        internal List<HarborBlockout.Volume> Boxes => art.Boxes;
        internal List<HarborBlockout.Volume> Solids => art.Boxes.FindAll(x => x.Solid);
        internal List<HarborBlockout.Volume> Structures => art.Boxes.FindAll(x => x.Solid);
        internal int Emitters => art.Emissive;
        internal int Decor => art.Decor;
        internal int Water => art.Water;
        internal int Floors => art.Floors;
        internal int Restingas => art.Restingas;

        internal CostaCity(float center, bool leve) { Districts[2] = new(center); RuaLeve = leve; }
        internal float[] Build() => MontarRemakeVice(new()).ToArray();
        private void Palm(Vector3 point, bool litoral, float giroDaCopa, float porteDaCopa) => Palms++;
        private void Lamp(Vector3 point, Vector3 arm) => Lights++;
    }
}
