// Vector2, Vector3 e Mathf da DLL gerenciada. O resto é um dublê de hierarquia,
// não uma medição do motor. Conte só consultas provenientes do código sob teste.
using System;
using System.Diagnostics;
using CostaLivre;
using UnityEngine;
using Q = System.Numerics.Quaternion;
using V = System.Numerics.Vector3;

static class Time
{
    internal static double timeAsDouble;
    internal static float unscaledDeltaTime;
}

readonly partial record struct Quaternion(Q Valor)
{
    static V V3(Vector3 v) => new(v.x, v.y, v.z);
    internal static Quaternion Inversa(Quaternion q) => new(Q.Inverse(q.Valor));
    public static Quaternion operator *(Quaternion a, Quaternion b) => new(Q.Normalize(a.Valor * b.Valor));
    public static Vector3 operator *(Quaternion q, Vector3 v)
    {
        V p = V.Transform(V3(v), q.Valor);
        return new(p.X, p.Y, p.Z);
    }
    internal static Quaternion AngleAxis(float graus, Vector3 eixo) =>
        new(Q.CreateFromAxisAngle(V3(eixo.normalized), graus * Mathf.Deg2Rad));
    internal static Quaternion FromToRotation(Vector3 a, Vector3 b)
    {
        Vector3 eixo = Vector3.Cross(a, b);
        if (eixo.sqrMagnitude > 1e-14f)
            return AngleAxis(MathF.Atan2(eixo.magnitude, Vector3.Dot(a, b)) * Mathf.Rad2Deg, eixo);
        if (Vector3.Dot(a, b) >= 0f) return new(Q.Identity);
        return AngleAxis(180, Vector3.Cross(a, MathF.Abs(a.normalized.y) < .9f ? Vector3.up : Vector3.right));
    }
    internal static Quaternion LookRotation(Vector3 frente, Vector3 cima)
    {
        Quaternion q = FromToRotation(Vector3.forward, frente);
        return FromToRotation(q * Vector3.up, Vector3.ProjectOnPlane(cima, frente)) * q;
    }
}

sealed partial class Transform
{
    internal static int leituras, escritas;
    internal int escritasOsso;
    internal Transform pai;
    internal Vector3 local;
    internal Quaternion giro = new(Q.Identity);
    internal float escala = 1f;
    internal Transform(Transform p = null) => pai = p;
    internal Quaternion Giro => pai == null ? giro : pai.Giro * giro;
    float Escala => pai == null ? escala : pai.Escala * escala;
    internal Vector3 Ponto => pai == null ? local : pai.Ponto + pai.Giro * (local * pai.Escala);
    internal Transform parent { get { leituras++; return pai; } }
    internal Vector3 position { get { leituras++; return Ponto; } }
    internal Quaternion rotation
    {
        get { leituras++; return Giro; }
        set { escritas++; escritasOsso++; giro = pai == null ? value : Quaternion.Inversa(pai.Giro) * value; }
    }
    internal void GetPositionAndRotation(out Vector3 p, out Quaternion q)
    { leituras++; p = Ponto; q = Giro; }
    internal Vector3 up => rotation * Vector3.up;
    internal Vector3 right => rotation * Vector3.right;
    internal Vector3 TransformDirection(Vector3 v) => Giro * v;
    internal Vector3 InverseTransformDirection(Vector3 v) => Quaternion.Inversa(Giro) * v;
}

abstract class Ator
{
    protected readonly Transform Root = new(), pulso, Head, olhoE, olhoD;
    protected Transform inicio, junta, ponta;
    protected Transform rightHand, leftEye, rightEye;
    protected CostaPoloDaMao poloEsquerdo, poloDireito;
    protected uint AmostraVisual;
    protected Vector2 anguloDoOlhar;
    protected Quaternion leftEyeRest = Quaternion.AngleAxis(3, Vector3.up);
    protected Quaternion rightEyeRest = Quaternion.AngleAxis(-5, Vector3.right);
    protected Quaternion referencia = Quaternion.AngleAxis(11, Vector3.forward);
    protected readonly Quaternion[] repouso = new Quaternion[8];
    protected readonly Transform[] falanges = new Transform[8];
    protected bool esquerda, calibrada;
    protected float peso, foco;
    protected Vector3 alvo, dobra;
    readonly Transform[] ossos;
    internal abstract void Amostrar(int grupo);

    protected Ator()
    {
        inicio = new(Root); junta = new(inicio); pulso = ponta = new(junta);
        Head = new(Root) { local = new(0, 1.65f, 0) };
        olhoE = new(Head); olhoD = new(Head);
        ossos = new[] { Root, inicio, junta, ponta, Head, olhoE, olhoD,
            new(pulso), new(pulso), new(pulso), new(pulso), new(), new(), new(), new() };
        for (int i = 0; i < 8; i++) repouso[i] = Quaternion.AngleAxis(i + 2, Vector3.forward);
    }

    internal void Caso(int grupo, int i, int hz)
    {
        float t = i / (float)hz;
        Time.unscaledDeltaTime = 1f / hz;
        Time.timeAsDouble = t;
        AmostraVisual = (uint)(i / 2); // duas resoluções com alvos distintos por amostra
        esquerda = i % 4 < 2;
        rightHand = esquerda ? null : ponta;
        Root.local = new(.17f * t, .1f, .7f);
        Root.giro = Quaternion.AngleAxis(i * 13, new(.3f, .5f, .2f));
        Root.escala = .84f + i % 6 * .05f;
        inicio.local = new(esquerda ? -.16f : .16f, grupo == 0 ? 1.3f : .84f, .1f);
        junta.local = i % 47 == 0 ? default : new(.08f, -.31f, .04f);
        ponta.local = i % 59 == 0 ? default : new(-.08f, -.27f, -.09f);
        if (i % 2 == 0)
        {
            inicio.giro = Quaternion.AngleAxis(i % 73, Vector3.forward);
            junta.giro = Quaternion.AngleAxis(i % 41, Vector3.right);
        }
        Vector3 desvio = new(MathF.Cos(t * 4) * .46f, MathF.Sin(t * 9), MathF.Cos(t * 7) * .58f);
        alvo = grupo == 3 ? desvio : (grupo == 2 ? Head : inicio).Ponto + (i % 37 == 0 ? default : desvio);
        if (grupo == 0 && i % 31 == 0) alvo.x = float.NaN;
        dobra = i % 5 == 0 ? desvio : Root.Giro * Vector3.right;
        leftEye = i % 17 == 0 ? null : olhoE;
        rightEye = i % 11 == 0 ? null : olhoD;
        olhoE.pai = i % 13 == 0 ? null : Head;
        olhoD.pai = i % 7 == 0 ? inicio : Head;
        calibrada = i % 19 != 0;
        peso = (i % 9) / 8f; foco = (i % 12) / 11f;
        if (grupo == 3)
            for (int j = 0; j < 8; j++)
            {
                var osso = ossos[j + 7];
                osso.pai = (i + j) % 29 == 0 ? null : j < 4 ? pulso : ossos[7 + j - 4];
                falanges[j] = (i + j) % 23 == 0 ? null : osso;
            }
    }

    internal void EntradaInvalida(int caso)
    {
        Caso(0, 3, 60);
        switch (caso)
        {
            case 0: inicio = null; break;
            case 1: junta = null; break;
            case 2: ponta = null; break;
            case 3: inicio.local.x = float.NaN; break;
            case 4: junta.local.y = float.NegativeInfinity; break;
            case 5: ponta.local.z = float.PositiveInfinity; break;
            case 6: alvo.x = float.NaN; break;
            case 7: dobra.y = float.PositiveInfinity; break;
            case 8: Time.timeAsDouble = double.NaN; break;
        }
        Transform.escritas = 0;
        Amostrar(0);
        if (Transform.escritas != 0 || !poloDireito.Equals(default(CostaPoloDaMao)) ||
            !poloEsquerdo.Equals(default(CostaPoloDaMao))) throw new Exception("IK inválida: " + caso);
    }

    internal void Comparar(Ator outro, int grupo, int i)
    {
        if (!anguloDoOlhar.Equals(outro.anguloDoOlhar) || !poloDireito.Equals(outro.poloDireito) ||
            !poloEsquerdo.Equals(outro.poloEsquerdo)) throw new Exception("Estado diferente.");
        for (int j = 0; j < ossos.Length; j++)
        {
            var a = ossos[j]; var b = outro.ossos[j];
            if (a.escritasOsso != b.escritasOsso || !a.giro.Equals(b.giro) || !a.Ponto.Equals(b.Ponto) ||
                !float.IsFinite(a.giro.Valor.LengthSquared()) || !CostaPoloDaMao.Finito(a.Ponto))
                throw new Exception($"Divergência na operação {grupo}, caso {i}, junta {j}");
        }
    }
}

static class Programa
{
    static void Exercitar(Ator ator)
    {
        for (int grupo = 0; grupo < 4; grupo++)
        for (int i = 0; i < 3000; i++)
        {
            ator.Caso(grupo, i, 60);
            ator.Amostrar(grupo);
        }
    }

    static (long tempo, long bytes) Medir(Action teste)
    {
        long inicio = Stopwatch.GetTimestamp();
        long alocado = GC.GetAllocatedBytesForCurrentThread();
        teste();
        return (Stopwatch.GetTimestamp() - inicio, GC.GetAllocatedBytesForCurrentThread() - alocado);
    }

    static void Main()
    {
        if (Environment.GetEnvironmentVariable("COSTA_QA_SOMENTE_RUA") == "1")
        {
            Rua.Comparar(exigirReducao: false);
            Rua.Microcenas();
            return;
        }
        for (int i = 0; i < 9; i++)
        {
            new Antes().EntradaInvalida(i);
            new Depois().EntradaInvalida(i);
        }
        Console.WriteLine("9 entradas inválidas recusadas sem escritas nem mudança do polo.");
        var grupos = new[] { "braço", "perna", "olhar", "dedos" };
        // Duas fases de três juntas; cabeça, raiz e olhos; dois acessos por falange.
        int[] limites = { 6, 6, 7, 16 };
        for (int grupo = 0; grupo < grupos.Length; grupo++)
        {
            int antes = 0, depois = 0, escritas = 0, casos = 0;
            foreach (int hz in new[] { 10, 15, 30, 45, 60, 90, 120, 144 })
            {
                Ator a = new Antes(), b = new Depois();
                for (int i = 0; i < 768; i++)
                {
                    a.Caso(grupo, i, hz); b.Caso(grupo, i, hz);
                    Transform.leituras = Transform.escritas = 0;
                    a.Amostrar(grupo);
                    int n = Transform.leituras, m = Transform.escritas;
                    Transform.leituras = Transform.escritas = 0;
                    b.Amostrar(grupo);
                    if (Transform.escritas != m || Transform.leituras > n || Transform.leituras > limites[grupo])
                        throw new Exception($"Escritas ou limite de leituras: {grupos[grupo]}, caso {i}");
                    a.Comparar(b, grupo, i);
                    antes += n; depois += Transform.leituras;
                    escritas += m; casos++;
                }
            }
            if (escritas <= casos || depois >= antes) throw new Exception("Sem cobertura/redução.");
            Console.WriteLine($"{grupos[grupo]}: {casos} poses iguais, {escritas} escritas, leituras {antes} -> {depois}");
        }
        Rua.Comparar();
        Rua.Microcenas();
        Ator x = new Antes(), y = new Depois();
        MedirPares("12 mil operações de juntas", () => Exercitar(x), () => Exercitar(y));
    }

    internal static void MedirPares(string nome, Action x, Action y)
    {
        Medir(x); Medir(y);
        long[] A = new long[12], B = new long[12];
        for (int par = 0; par < A.Length; par++)
        {
            bool ab = par % 2 == 0;
            var um = Medir(ab ? x : y);
            var dois = Medir(ab ? y : x);
            if (um.bytes != 0 || dois.bytes != 0) throw new Exception("Alocação recorrente.");
            A[par] = ab ? um.tempo : dois.tempo;
            B[par] = ab ? dois.tempo : um.tempo;
        }
        Array.Sort(A); Array.Sort(B);
        double Mediana(long[] t) => (t[5] + t[6]) * 500d / Stopwatch.Frequency;
        Console.WriteLine($"12 pares AB/BA de {nome} com preparo dos casos; 0 B gerenciados. " +
            $"Medianas .NET {Mediana(A):F3} -> {Mediana(B):F3} ms; não é tempo de CPU no Player.");
    }
}
