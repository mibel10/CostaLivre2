using System;
using CostaLivre;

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
    internal long Consultas;
    internal bool IsValid() { Consultas++; return Valida; }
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
    protected bool passadasReborn, marchando, pesosPublicados, misturandoPassadasLivres;
    protected float Clock => phases[(int)activeMotion];
    internal long Escritas => mixer.Escritas;
    internal long Leituras => clips.Sum(c=>c.Leituras);
    internal long Consultas => tracks.Sum(t=>t.Consultas);
    internal void Configurar(bool reborn, bool marcha, float fase)
    { passadasReborn = reborn; marchando = marcha; cicloDeApoio = fase; }
    internal void Validar(bool salto) => tracks[(int)Motion.Jump].Valida=salto;
    protected static bool IsGait(Motion m) => m is Motion.Walk or Motion.Run;
    protected void PrepareRollTrack()
    {
        rollMixer.Valido = true;
#if TRILHAS
        if (falhaMontagem) tracks[(int)Motion.Roll].Valida = false;
#endif
    }
    protected void ClearFootContacts() {}
    internal abstract void Animar(Motion motion,float cycleSpeed,float progress,bool snap,float tempoAmostrado);

    internal void Reiniciar()
    {
        activeMotion = Motion.Idle;
        misturandoPassadasLivres = false;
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
#if TRILHAS
        if (pesosPublicados != b.pesosPublicados || misturandoPassadasLivres != b.misturandoPassadasLivres ||
            !blendFrom.AsSpan().SequenceEqual(b.blendFrom)) return false;
#endif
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

    // Mede o instante realmente enviado a cada clipe; os arquivos Walker
    // não começam no mesmo pé e a versão Reborn já desconta os dois offsets.
    private float Apoio(Motion m)
    {
        float t = (float)tracks[(int)m].Tempo / duracoesDosClipes[(int)m];
        return passadasReborn ? t : CostaPassada.FaseReborn(t, m == Motion.Run);
    }

    private static void ConferirPassadas()
    {
        static float Erro(float a, float b) => Math.Abs(a - b - MathF.Round(a - b));
        int verificadas = 0;
        float salto = 0f, deriva = 0f;
        foreach (bool reborn in new[] { false, true })
        foreach (Motion origem in new[] { Motion.Walk, Motion.Run })
        foreach (float ciclo in new[] { 0f, .041f, .276f, .49f, .50f, .75f, .999f })
        foreach (int hz in new[] { 15, 30, 45, 60, 90, 120 })
        {
            Estado corpo = new Depois();
            corpo.Configurar(reborn, false, 0f);
            corpo.Animar(origem, 1f, CostaPassada.NoClipe(ciclo, origem == Motion.Run), true, 0f);
            Motion destino = origem == Motion.Walk ? Motion.Run : Motion.Walk;
            float esperado = ciclo;
            for (int i = 0; i <= hz; ++i)
            {
                // Primeira mudança sem tempo decorrido, inversão a meio da mistura,
                // depois continuidade até atingir o peso pleno da nova trilha.
                if (i == hz / 10) destino = origem;
                float dt = i == 0 ? 0f : 1f / hz;
                corpo.Animar(destino, 1f, -1f, false, dt);
                esperado = Mathf.Repeat(esperado + dt / Duracoes[(int)destino], 1f);
                float e = Erro(corpo.Apoio(destino), esperado);
                if (i == 0) salto = Math.Max(salto, e);
                else deriva = Math.Max(deriva, e);
                if (corpo.mixer.Pesos[1] > 0f && corpo.mixer.Pesos[2] > 0f)
                    deriva = Math.Max(deriva, Erro(corpo.Apoio(Motion.Walk), corpo.Apoio(Motion.Run)));
                verificadas++;
            }
            long escritas = corpo.Escritas;
            corpo.Animar(destino, 1f, -1f, false, 1f/hz);
            Exigir(corpo.Escritas == escritas, "Reescreveu os pesos estáveis da passada.");
            corpo.Animar(origem, 1f, .42f, false, .03f);
            Exigir(corpo.Clock == .42f, "Ignorou fase explícita de animação.");
            corpo.Configurar(reborn, true, ciclo);
            corpo.Animar(destino, 1f, -1f, false, .016f);
            Exigir(Erro(corpo.Apoio(destino), ciclo) < .00001f, "Ignorou o relógio espacial.");
        }
        Console.WriteLine($"Passadas: {verificadas} quadros, maior salto inicial {salto:F7}; maior deriva {deriva:F7} ciclo.");
        Exigir(salto < .00001f && deriva < .00001f, "Trocou a fase do pé ao mudar de marcha.");
    }

    private static void ConferirParadas()
    {
        static float Erro(float a, float b) => Math.Abs(a - b - MathF.Round(a - b));
        int verificadas = 0;
        float retomada = 0f, outroApoio = 0f;
        foreach (bool reborn in new[] { false, true })
        foreach (Motion origem in new[] { Motion.Walk, Motion.Run })
        foreach (Motion destino in new[] { Motion.Walk, Motion.Run })
        foreach (float ciclo in new[] { 0f, .041f, .276f, .49f, .50f, .75f, .999f })
        foreach (int hz in new[] { 15, 30, 45, 60, 90, 120 })
        foreach (float pausa in new[] { .024f, .075f, .131f })
        foreach (bool interrompeu in new[] { false, true })
        {
            Estado corpo = new Depois();
            corpo.Configurar(reborn, false, 0f);
            corpo.Animar(origem, 1f, CostaPassada.NoClipe(ciclo, origem == Motion.Run), true, 0f);
            Motion outra = origem == Motion.Walk ? Motion.Run : Motion.Walk;
            if (interrompeu)
                corpo.Animar(outra, 1f, -1f, false, .056f);
            float falta = pausa;
            while (falta > .00001f)
            {
                float dt = Math.Min(falta, 1f / hz);
                corpo.Animar(Motion.Idle, 1f, -1f, false, dt);
                falta -= dt;
            }

            bool aindaVisivel = corpo.mixer.Pesos[(int)destino] > 0f;
            Motion referencia = aindaVisivel ? destino : destino == origem ? outra : origem;
            Exigir(corpo.mixer.Pesos[(int)referencia] > 0f, "a bancada já deixou de mostrar a passada");
            float antes = corpo.Apoio(referencia);
            float peso = corpo.mixer.Pesos[(int)referencia];
            Motion contraria = destino == Motion.Run ? Motion.Walk : Motion.Run;
            float faseContraria = corpo.Apoio(contraria);
            // Com tempo zero, o peso ainda é o mesmo. Uma trilha que já
            // estava desenhada não pode voltar ao início antes da mistura.
            corpo.Animar(destino, 1f, -1f, false, 0f);
            Exigir(corpo.mixer.Pesos[(int)referencia] == peso, "reiniciou a mistura");
            retomada = Math.Max(retomada, Erro(antes, corpo.Apoio(destino)));
            if (corpo.mixer.Pesos[(int)contraria] > 0f)
                retomada = Math.Max(retomada, Erro(faseContraria, corpo.Apoio(contraria)));
            corpo.Animar(destino, 1f, -1f, false, 1f / hz);
            float previsto = Mathf.Repeat(antes + 1f / hz / Duracoes[(int)destino], 1f);
            outroApoio = Math.Max(outroApoio, Erro(previsto, corpo.Apoio(destino)));
            if (corpo.mixer.Pesos[1] > 0f && corpo.mixer.Pesos[2] > 0f)
                outroApoio = Math.Max(outroApoio, Erro(corpo.Apoio(Motion.Walk), corpo.Apoio(Motion.Run)));

            // De repouso completo a marcha começa como antes. Snap, fase
            // explícita e distância local também não herdam a fase anterior.
            corpo.Animar(Motion.Idle, 1f, -1f, false, .25f);
            Exigir(corpo.mixer.Pesos[1] == 0f && corpo.mixer.Pesos[2] == 0f, "repouso incompleto");
            corpo.Animar(destino, 1f, -1f, false, 0f);
            Exigir(corpo.Clock == 0f, "repouso completo herdou a marcha");
            corpo.Animar(origem, 1f, .52f, true, .01f);
            corpo.Animar(Motion.Idle, 1f, -1f, false, .016f);
            corpo.Animar(destino, 1f, .7f, false, .016f);
            Exigir(corpo.Clock == .7f, "fase explícita perdeu a prioridade após a pausa");
            corpo.Animar(Motion.Idle, 1f, -1f, false, .016f);
            corpo.Configurar(reborn, true, ciclo);
            corpo.Animar(destino, 1f, -1f, false, .016f);
            Exigir(Erro(corpo.Apoio(destino), ciclo) < .00001f, "distância perdeu a prioridade após a pausa");
            verificadas++;
        }
        Console.WriteLine($"Paradas breves: {verificadas} sequências. Salto máximo de retomada {retomada:F7}; " +
            $"desvio máximo após a retomada {outroApoio:F7} ciclo.");
        Exigir(retomada < .00001f && outroApoio < .00001f, "Perdeu a fase do pé ao retomar durante o repouso.");
    }

    private static void ConferirFimDoPouso()
    {
        int casos = 0, semTerminal = 0, clipesIncompletos = 0, misturasIncompletas = 0;
        float maiorTrechoOmitido = 0f;
        foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120, 144 })
        foreach (float impacto in new[] { 4.5f, 6.2f, 8.7f, 13.1f, 25f })
        foreach (bool oscilando in new[] { false, true })
        foreach (Motion volta in new[] { Motion.Walk, Motion.Run })
        {
            Estado corpo = new Depois();
            var relogio = new CostaTravessia.PousoLocal();
            float dt = 1f / hz;
            float faseAr = relogio.Avancar(false, -impacto, .1f, out bool decolou, out _);
            Exigir(decolou && faseAr < CostaTravessia.Contato, "a bancada precisa iniciar no ar");
            corpo.Animar(Motion.Jump, 1f, CostaTravessia.Clipe(faseAr), true, dt);

            float anterior = CostaTravessia.Contato;
            int terminais = 0;
            bool saiu = false;
            for (int frame = 0; frame <= hz; frame++)
            {
                float passo = oscilando ? dt * (frame % 2 == 0 ? .73f : 1.27f) : dt;
                float fase = relogio.Avancar(true, -impacto, passo, out bool novoSalto, out float compressao);
                Exigir(!novoSalto, "reentrou no salto sem perder contato");
                if (fase < 0f)
                {
                    saiu = true;
                    Exigir(compressao == 0f, "compressão residual na passada");
                    float clipe = (float)corpo.tracks[(int)Motion.Jump].Tempo / Duracoes[(int)Motion.Jump];
                    maiorTrechoOmitido = Math.Max(maiorTrechoOmitido, 1f - clipe);
                    if (terminais != 1) semTerminal++;
                    if (clipe != 1f) clipesIncompletos++;
                    corpo.Animar(volta, 1f, -1f, false, passo);
                    // A faixa de salto que está saindo não tem relógio livre.
                    // Sua última pose será a base da mistura com a passada.
                    if (corpo.mixer.Pesos[(int)Motion.Jump] > 0f &&
                        (float)corpo.tracks[(int)Motion.Jump].Tempo / Duracoes[(int)Motion.Jump] != 1f)
                        misturasIncompletas++;
                    break;
                }
                if (frame == 0) Exigir(fase == CostaTravessia.Contato && compressao == 0f, "perdeu a pose de contato");
                Exigir(fase >= anterior && fase <= 1f, "fase do pouso voltou");
                if (fase == 1f)
                {
                    terminais++;
                    Exigir(compressao == 0f, "a pose de saída ainda comprime");
                }
                corpo.Animar(Motion.Jump, 1f, CostaTravessia.Clipe(fase), false, passo);
                anterior = fase;
            }
            Exigir(saiu && relogio.Avancar(true, -1f, dt, out _, out float residual) == -1f && residual == 0f,
                "o pouso prendeu a animação de passada");

            // Um salto antes da extensão deve cortar a animação antiga. Tocar
            // um degrau sem impacto depois dele não herda um fim de pouso.
            relogio.Avancar(false, -impacto, .1f, out _, out _);
            relogio.Avancar(true, -impacto, dt, out _, out _);
            float novo = relogio.Avancar(false, 5.8f, dt * .1f, out decolou, out residual);
            Exigir(decolou && novo == 0f && residual == 0f, "novo salto não cancelou a aterrissagem");
            Exigir(relogio.Avancar(true, -1f, dt, out _, out residual) == -1f && residual == 0f,
                "fim de aterrissagem reapareceu num degrau");
            casos++;
        }
        Console.WriteLine($"Pouso P2: {casos} sequências; {semTerminal} sem amostra terminal; " +
            $"{clipesIncompletos} clipes sem extensão final; {misturasIncompletas} misturas herdaram pose incompleta; " +
            $"maior trecho omitido {maiorTrechoOmitido:F7}.");
        Exigir(semTerminal == 0 && clipesIncompletos == 0 && misturasIncompletas == 0,
            "voltou à passada antes da extensão final");
        // Um resíduo de um ULP no relógio pode já arredondar a fase
        // normalizada para 1. Consumir esse fim uma única vez.
        var preciso = new CostaTravessia.PousoLocal();
        preciso.Avancar(false, -4.5f, .1f, out _, out _);
        preciso.Avancar(true, -4.5f, .1f, out _, out _);
        float faltou = CostaTravessia.DuracaoPouso((4.5f - 3f) / 13f) - .1f;
        preciso.Avancar(true, -4.5f, MathF.BitDecrement(faltou), out _, out _);
        Exigir(preciso.Avancar(true, -1f, .01f, out _, out float carga) == 1f && carga == 0f &&
            preciso.Avancar(true, -1f, .01f, out _, out _) == -1f, "pose final duplicada por arredondamento");
    }

#if TRILHAS
    private bool falhaMontagem;

    private static void ConferirTrilhas()
    {
        // Uma contribuição ínfima ainda aparece no relógio que guia o pé.
        Estado a = new Antes(), b = new Depois();
        foreach (Estado ator in new[] { a, b })
        {
            ator.Reiniciar();
            long iniciais = ator.Escritas;
            ator.Animar(Motion.Idle, 1f, -1f, false, 1f / 60f);
            Exigir(ator.Escritas - iniciais == ator.tracks.Length, "Primeira publicação incompleta");
            ator.mixer.SetInputWeight(1, 1e-7f);
        }
        for (int i = 0; i < 26; i++)
        {
            a.Animar(Motion.Run, 1f, -1f, false, 1f / 60f);
            b.Animar(Motion.Run, 1f, -1f, false, 1f / 60f);
            Exigir(a.Igual(b), "Descartou peso residual no quadro " + i);
            if (i == 0) Exigir(b.mixer.Pesos[1] > 0 && b.tracks[1].Tempos == 1, "Sem resíduo inicial");
        }
        Exigir(b.mixer.Pesos[1] == 0f, "Não concluiu a mistura");
        a.falhaMontagem = b.falhaMontagem = true;
        a.Animar(Motion.Roll, 1f, .42f, true, 1f / 60f);
        b.Animar(Motion.Roll, 1f, .42f, true, 1f / 60f);
        Exigir(a.Igual(b) && b.tracks[4].Tempos == 0, "Trilha invalidada durante a montagem");
        Console.WriteLine("Peso de 1e-7 mantido até o fim; revalidação após remontar a cambalhota.");
    }
#endif

    internal static void Main()
    {
        ConferirPassadas();
        ConferirParadas();
        ConferirFimDoPouso();
#if !SO_TROCAS
        int verificadas=0;
        long antes=0,depois=0, leiturasAntes=0, leiturasDepois=0;
#if TRILHAS
        ConferirTrilhas();
        long consultasA=0, consultasB=0;
#endif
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
#if !TRILHAS
                // Na prova histórica de equivalência do cache, só compare
                // marchas com relógio prescrito. O relógio livre mudou de
                // propósito e é validado acima com as duas famílias de clipes.
                if (IsGait(m) && !a.marchando) progress = fase;
#endif
                a.Animar(m,speed,progress,snap,dt);
                b.Animar(m,speed,progress,snap,dt);
                Exigir(a.Igual(b),$"Mistura, fase ou avaliação divergente: caso {seed}, quadro {f}.");
                verificadas++;
            }
#if TRILHAS
            consultasA+=a.Consultas; consultasB+=b.Consultas;
#endif
            antes+=a.Escritas; depois+=b.Escritas;
            leiturasAntes+=a.Leituras; leiturasDepois+=b.Leituras;
        }
        Estado x=new Antes(),y=new Depois();
        x.Reiniciar(); y.Reiniciar();
        x.Animar(Motion.Idle,1,-1,false,1f/60);
        y.Animar(Motion.Idle,1,-1,false,1f/60);
        long x0=x.Escritas,y0=y.Escritas;
#if TRILHAS
        long c0=x.Consultas,c1=y.Consultas;
#endif
        for (int i=0;i<6000;i++)
        {
            x.Animar(Motion.Idle,1,-1,false,1f/60);
            y.Animar(Motion.Idle,1,-1,false,1f/60);
        }
        Exigir(x.Igual(y),"Relógio de repouso divergiu.");
        Exigir(depois<antes,"A nova mistura não reduziu escritas.");
#if TRILHAS
        Exigir(x.Escritas==x0 && y.Escritas==y0 && leiturasAntes==0 && leiturasDepois==0,"Regressão no cache.");
        Exigir(x.Consultas-c0==12000 && y.Consultas-c1==6000 && consultasB<consultasA,"Validação duplicada ou ausente.");
        Console.WriteLine($"Trilhas: {consultasA:N0} → {consultasB:N0} consultas de validade; repouso estável 12.000 → 6.000.");
#else
        Exigir(x.Escritas-x0==30000 && y.Escritas-y0==0,"Chamadas redundantes no estado estável.");
        Exigir(leiturasAntes>0 && leiturasDepois==0,"A duração é lida uma vez por asset, fora da amostra.");
#endif
        Console.WriteLine($"Durações: {leiturasAntes:N0} → {leiturasDepois:N0} leituras na amostra.");
        Console.WriteLine($"Mistura: {verificadas} quadros iguais; {antes:N0} → {depois:N0} chamadas de escrita de peso.");
        Console.WriteLine($"Repouso: {x.Escritas-x0:N0} → {y.Escritas-y0:N0} escritas em 6.000 quadros; fases/tempos iguais.");
        Console.WriteLine("Laço real em .NET com dublê de Playables; não mede CPU, pixels ou FPS do Unity.");
#endif
    }
}
