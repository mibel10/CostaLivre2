// Poses de esterço e apoio em piso plano, sem motor gráfico nem PhysX.
using UnityEngine;
using Q = System.Numerics.Quaternion;
using V = System.Numerics.Vector3;
namespace CostaLivre;

internal partial class Rodas
{
    internal readonly record struct Giro(Q Valor)
    {
        private const float Rad = MathF.PI / 180f;
        public static Giro identity => new(Q.Identity);
        public static Giro Euler(float x, float y, float z) => new(Q.CreateFromYawPitchRoll(y * Rad, x * Rad, z * Rad));
        public static Giro Inverse(Giro q) => new(Q.Inverse(q.Valor));
        public static Giro operator *(Giro a, Giro b) => new(a.Valor * b.Valor);
        public static Vector3 operator *(Giro q, Vector3 p)
        {
            V v = V.Transform(new V(p.x, p.y, p.z), q.Valor);
            return new(v.X, v.Y, v.Z);
        }
    }

    private sealed class Peca
    {
        internal int Escritas;
        internal Vector3 Centro, localScale = Vector3.one;
        internal Giro Angulo = Giro.identity;
        internal Vector3 localPosition { set { Centro = value; Escritas++; } }
        internal Giro localRotation { set { Angulo = value; Escritas++; } }
        internal void SetLocalPositionAndRotation(Vector3 p, Giro r) { Centro = p; Angulo = r; Escritas++; }
        internal void GetLocalPositionAndRotation(out Vector3 p, out Giro r) => (p, r) = (Centro, Angulo);
        internal void GetPositionAndRotation(out Vector3 p, out Giro r) => (p, r) = (Centro, Angulo);
    }

    private readonly Peca Root = new(), shell = new(), steeringPivot;
    private readonly Peca[] wheels;
    private readonly Vector3[] wheelRest;
    private readonly float[] wheelSpin;
    private readonly bool IsBike;
    private int TireMask;
    private float wheelVisualAngle;

    private Rodas(int n, bool detalhado)
    {
        IsBike = n == 2;
        if (detalhado) steeringPivot = new();
        shell.localScale = IsBike ? Vector3.one : new(.88f, 1.04f, .84f);
        wheels = new Peca[n];
        wheelRest = new Vector3[n];
        wheelSpin = new float[n];
        pontoDoPiso = new Vector3[n];
        decliveDoPiso = new Vector3[n];
        suspensao = new EstadoDaMola[n];
        for (int i = 0; i < n; i++)
        {
            wheels[i] = new();
            wheelRest[i] = new(IsBike ? 0f : i % 2 == 0 ? -.8f : .8f, .32f, i < n/2 ? -1f : 1f);
        }
    }

    internal static void Validar()
    {
        int poses = 0;
        foreach (int n in new[] { 2, 4 })
        foreach (bool detalhado in new[] { false, true })
        {
            var v = new Rodas(n, detalhado);
            var centros = new Vector3[n];
            var angulos = new Giro[n];
            for (int j = 0; j < 240; j++)
            {
                // Casos distintos: marcha, reparo sem esterço e só volante ao embarcar.
                int modo = j % 3;
                v.TireMask = j % 16;
                v.multiplicadorPneu = j % 5 == 0 ? 1.03f : 1f;
                v.shell.Centro = Vector3.up * ((j % 7 - 3) * .05f);
                v.wheelVisualAngle = j % 61 - 30;
                for (int i = 0; i < n; i++)
                    v.wheelSpin[i] = (j % 4) switch
                    {
                        0 => 0f, 1 => 239f, 2 => 21f * i, _ => i % 2 == 0 ? 36f : MathF.BitIncrement(36f)
                    };
                Giro anterior = v.steeringPivot?.Angulo ?? default;
                if (modo == 2) v.PoseSteering();
                else v.ApoiarPneus(modo == 0 ? .02f : 0f, orientarRodas: modo == 0);
                Giro frente = Giro.Euler(0f, v.wheelVisualAngle, 0f);
                Giro volante = modo == 1 ? anterior : v.IsBike ? frente : Giro.Euler(0f, 0f, -v.wheelVisualAngle * 2.9f);
                if (detalhado && v.steeringPivot.Angulo != volante)
                    throw new Exception($"Volante incorreto em {n}/{j}.");
                for (int i = 0; i < n; i++)
                {
                    var w = v.wheels[i];
                    if (modo != 1)
                        angulos[i] = (i < n/2 ? Giro.identity : frente) * Giro.Euler(v.wheelSpin[i], 0f, 0f);
                    if (w.Angulo != angulos[i]) throw new Exception($"Esterço incorreto em {n}/{j}/{i}.");
                    if (modo != 2)
                    {
                        float sy = v.shell.localScale.y;
                        float raio = .32f * v.multiplicadorPneu * ((v.TireMask & (1 << i)) == 0 ? 1f : .76f);
                        float apoio = (raio * sy - (v.shell.Centro.y + .32f * sy)) / sy;
                        centros[i] = v.wheelRest[i] + Vector3.up * apoio;
                    }
                    if (!w.Centro.Equals(centros[i])) throw new Exception($"Centro incorreto em {n}/{j}/{i}.");
                    if (w.Escritas != j + 1) throw new Exception("Esperada uma escrita por roda e passo.");
                    poses++;
                }
            }
        }
        Console.WriteLine($"Rodas: {poses} poses, uma escrita por roda e passo.");
    }
}
