using System;

internal static class Mathf
{
    internal static float Clamp01(float a) => Math.Clamp(a, 0f, 1f);
    internal static float Max(float a, float b) => Math.Max(a, b);
    internal static float Min(float a, float b) => Math.Min(a, b);
    internal static float Repeat(float a, float b) => Math.Clamp(a - MathF.Floor(a / b) * b, 0f, b);
    internal static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    internal static float InverseLerp(float a, float b, float x) => a == b ? 0 : Clamp01((x-a)/(b-a));
    internal static float MoveTowards(float a, float b, float passo) =>
        MathF.Abs(b-a) <= passo ? b : a + MathF.Sign(b-a)*passo;
    internal static float SmoothStep(float a, float b, float t)
    { t = Clamp01(t); t = -2f*t*t*t + 3f*t*t; return b*t+a*(1-t); }
}

internal static class Time { internal const float deltaTime = 1f/60; }
internal sealed class Clipe
{
    internal float Duracao = 1f;
    internal long Leituras;
    internal float length { get { Leituras++; return Duracao; } }
}
internal sealed class Trilha
{
    internal bool Valida = true;
    internal double Tempo;
    internal int Tempos;
    internal bool IsValid() => Valida;
    internal void SetTime(double t) { Tempo = t; Tempos++; }
}
internal sealed class Mixer
{
    internal bool Valido;
    internal readonly float[] Pesos = new float[5];
    internal long Escritas;
    internal bool IsValid() => Valido;
    internal float GetInputWeight(int i) => Pesos[i];
    internal void SetInputWeight(int i, float valor) { Pesos[i] = valor; Escritas++; }
}
internal sealed class Acao { internal void NovaAmostra(float dt, bool snap) {} }

internal abstract class Estado
{
    internal enum Motion { Idle, Walk, Run, Jump, Roll }
    protected readonly Clipe[] clips = Enumerable.Range(0,5).Select(i=>new Clipe { Duracao = Duracoes[i] }).ToArray();
    private static readonly float[] Duracoes = Enumerable.Range(0,5).Select(i=>0.4f + i*.17f).ToArray();
    protected float[] duracoesDosClipes => Duracoes;
    protected readonly Trilha[] tracks = Enumerable.Range(0,5).Select(i=>new Trilha()).ToArray();
    protected readonly Mixer mixer = new(), rollMixer = new();
    protected readonly Trilha rollAfterBadKey = new();
    protected readonly Acao acao = new();
    protected readonly float[] phases = new float[5], blendFrom = new float[5];
    protected Motion activeMotion;
    protected float blend = 1, blendDuration, gaitSpeed = 1, cicloDeApoio;
    protected float crouchDrop,lateralLean,pitchLean,directionalBlend,gaitStride,marchaVisual,velocidadeVisual,
                    turnLean,accessoryPitch,accessoryRoll,accessPitchVelocity,accessRollVelocity;
    protected float breathOffset = .24f;
    protected bool passadasReborn, marchando, pesosPublicados;
    protected float Clock => phases[(int)activeMotion];
    internal long Escritas => mixer.Escritas;
    internal long Leituras => clips.Sum(c=>c.Leituras);
    internal void Configurar(bool reborn, bool marcha, float fase)
    { passadasReborn = reborn; marchando = marcha; cicloDeApoio = fase; }
    internal void Validar(bool salto) => tracks[(int)Motion.Jump].Valida=salto;
    protected static bool IsGait(Motion m) => m is Motion.Walk or Motion.Run;
    protected void PrepareRollTrack() => rollMixer.Valido = true;
    protected void ClearFootContacts() {}
    internal abstract void Animar(Motion motion,float cycleSpeed,float progress,bool snap,float tempoAmostrado);

    internal void Reiniciar()
    {
        activeMotion = Motion.Idle;
        blend = gaitSpeed = 1f;
        for (int i=0;i<phases.Length;i++)
        {
            phases[i]=0f;
            blendFrom[i]=i==0?1f:0f;
            mixer.SetInputWeight(i,blendFrom[i]);
        }
    }

    internal bool Igual(Estado b)
    {
        if (activeMotion != b.activeMotion || blend!=b.blend || gaitSpeed!=b.gaitSpeed ||
            rollMixer.Valido!=b.rollMixer.Valido ||
            rollAfterBadKey.Tempo!=b.rollAfterBadKey.Tempo || rollAfterBadKey.Tempos!=b.rollAfterBadKey.Tempos)
            return false;
        for (int i=0;i<tracks.Length;i++)
            if (mixer.Pesos[i]!=b.mixer.Pesos[i] || rollMixer.Pesos[i]!=b.rollMixer.Pesos[i] ||
                phases[i]!=b.phases[i] || tracks[i].Tempo!=b.tracks[i].Tempo || tracks[i].Tempos!=b.tracks[i].Tempos)
                return false;
        return true;
    }

    private static void Exigir(bool ok, string mensagem)
    {
        if (!ok) throw new Exception(mensagem);
    }

    internal static void Main()
    {
        int verificadas=0;
        long antes=0,depois=0, leiturasAntes=0, leiturasDepois=0;
        for (int seed=0;seed<12;seed++)
        {
            var rng=new Random(881+seed);
            Estado a=new Antes(), b=new Depois();
            a.Validar(seed%2==0); b.Validar(seed%2==0);
            if (seed % 2 == 0) { a.Reiniciar(); b.Reiniciar(); }
            Motion m=Motion.Idle;
            for (int f=0;f<10000;f++)
            {
                if (f>0 && f%211==0) { a.Reiniciar(); b.Reiniciar(); }
                if (f%53==0 || f%337 is > 240 and < 260) m=(Motion)rng.Next(5);
                float dt=f%7==0 ? 0 : f%5==0 ? .041f : 1f/60;
                bool snap=f%71==0;
                float fase=(f%127)/126f;
                a.Configurar(seed%3==0,f%31>7,fase);
                b.Configurar(seed%3==0,f%31>7,fase);
                float speed=.5f+(f%27)/21f;
                float progress=m>=Motion.Jump ? fase : f%3==0 ? -1 : fase;
                a.Animar(m,speed,progress,snap,dt);
                b.Animar(m,speed,progress,snap,dt);
                Exigir(a.Igual(b),$"Mistura, fase ou avaliação divergente: caso {seed}, quadro {f}.");
                verificadas++;
            }
            antes+=a.Escritas; depois+=b.Escritas;
            leiturasAntes+=a.Leituras; leiturasDepois+=b.Leituras;
        }
        Estado x=new Antes(),y=new Depois();
        x.Reiniciar(); y.Reiniciar();
        x.Animar(Motion.Idle,1,-1,false,1f/60);
        y.Animar(Motion.Idle,1,-1,false,1f/60);
        long x0=x.Escritas,y0=y.Escritas;
        for (int i=0;i<6000;i++)
        {
            x.Animar(Motion.Idle,1,-1,false,1f/60);
            y.Animar(Motion.Idle,1,-1,false,1f/60);
        }
        Exigir(x.Igual(y),"Relógio de repouso divergiu.");
        Exigir(x.Escritas-x0==30000 && y.Escritas-y0==0,"Chamadas redundantes no estado estável.");
        Exigir(depois<antes,"A nova mistura não reduziu escritas.");
        Exigir(leiturasAntes>0 && leiturasDepois==0,"A duração é lida uma vez por asset, fora da amostra.");
        Console.WriteLine($"Durações: {leiturasAntes:N0} → {leiturasDepois:N0} leituras na amostra.");
        Console.WriteLine($"Mistura: {verificadas} quadros iguais; {antes:N0} → {depois:N0} chamadas de escrita de peso.");
        Console.WriteLine($"Repouso: {x.Escritas-x0:N0} → {y.Escritas-y0:N0} escritas em 6.000 quadros; fases/tempos iguais.");
        Console.WriteLine("Laço real em .NET com dublê de Playables; não mede CPU, pixels ou FPS do Unity.");
    }
}
