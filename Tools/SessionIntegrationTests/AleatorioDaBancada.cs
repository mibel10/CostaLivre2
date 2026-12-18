// Só a bancada .NET: o gerador nativo da Unity não roda fora do Player.
namespace UnityEngine
{
    internal static class Random
    {
        private static readonly System.Random gerador = new(28);
        internal static float value => (float)gerador.NextDouble();
        internal static int Range(int min, int max) => gerador.Next(min, max);
        internal static float Range(float min, float max) => min + (max - min) * value;
        internal static Vector2 insideUnitCircle
        {
            get
            {
                double raio = System.Math.Sqrt(gerador.NextDouble());
                double angulo = 2 * System.Math.PI * gerador.NextDouble();
                return new Vector2((float)(raio * System.Math.Cos(angulo)), (float)(raio * System.Math.Sin(angulo)));
            }
        }
    }
}
