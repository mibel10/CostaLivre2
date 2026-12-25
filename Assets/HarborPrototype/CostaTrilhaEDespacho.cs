using System;

namespace CostaLivre
{
    // Núcleo puro (zero-GC, NaN-safe, sem UnityEngine) para:
    // 1) Trilha Sonora Dinâmica Interativa (estilo GTA V: 5 camadas + 3 stingers + convivência com rádio)
    // 2) Rádio Policial Vivo (despacho contextual PT/EN e DTO serializável para Protocolo 62)
    // 3) Curva de câmera Xbox, trava suave opcional LT (exclusiva do solo) e máquina de desconexão segura.

    internal enum EstadoTrilhaDinamica
    {
        Inativa = 0,
        Stealth = 1,
        TensaoBusca = 2,
        PerseguicaoLeve = 3,
        AcaoPesada = 4,
        AltaVelocidade = 5
    }

    internal enum TipoStingerMusical
    {
        Nenhum = 0,
        EscapouLimpo = 1,
        EscalouPesada = 2,
        MissaoConcluida = 3
    }

    internal readonly struct EntradaTrilhaDinamica
    {
        internal readonly bool Habilitada;
        internal readonly bool Gameplay;
        internal readonly bool Furtivo;
        internal readonly int Estrelas;
        internal readonly FaseProcura Fase;
        internal readonly bool Combate;
        internal readonly bool AssaltoOuRaid;
        internal readonly bool AltaVelocidadeOuRacha;
        internal readonly bool RadioLigadoNoCarro;
        internal readonly bool PresoOuMorto;
        internal readonly bool ModoLeveAndroid;
        internal readonly float Dt;

        internal EntradaTrilhaDinamica(
            bool habilitada,
            bool gameplay,
            bool furtivo,
            int estrelas,
            FaseProcura fase,
            bool combate,
            bool assaltoOuRaid,
            bool altaVelocidadeOuRacha,
            bool radioLigadoNoCarro,
            bool presoOuMorto,
            bool modoLeveAndroid,
            float dt)
        {
            Habilitada = habilitada;
            Gameplay = gameplay;
            Furtivo = furtivo;
            Estrelas = estrelas;
            Fase = fase;
            Combate = combate;
            AssaltoOuRaid = assaltoOuRaid;
            AltaVelocidadeOuRacha = altaVelocidadeOuRacha;
            RadioLigadoNoCarro = radioLigadoNoCarro;
            PresoOuMorto = presoOuMorto;
            ModoLeveAndroid = modoLeveAndroid;
            Dt = dt;
        }
    }

    internal struct CostaTrilhaDinamicaCore
    {
        internal const int NumeroCamadas = 5; // 0=Stealth, 1=TensaoBusca, 2=PerseguicaoLeve, 3=AcaoPesada, 4=AltaVelocidade
        private const float CooldownStingerEscalou = 10f;
        private const float CooldownStingerEscapou = 8f;
        private const float GanhoRadioEmPerigo = 0.25f;

        private float w0, w1, w2, w3, w4; // pesos brutos das camadas [0..1]
        private float e0, e1, e2, e3, e4; // pesos efetivos após filtro mobile/global
        private float tempo;
        private float proximoEscalouEm;
        private float proximoEscapouEm;
        private int estrelasAnteriores;
        private TipoStingerMusical stingerPendente;
        private bool inicializado;

        internal EstadoTrilhaDinamica EstadoAtual { get; private set; }
        internal float GanhoGlobalTrilha { get; private set; }
        internal float FatorAbafamentoRadio { get; private set; }
        internal float PesoStealth => e0;
        internal float PesoTensao => e1;
        internal float PesoPerseguicao => e2;
        internal float PesoAcaoPesada => e3;
        internal float PesoVelocidade => e4;

        internal int CamadaDominante
        {
            get
            {
                int melhor = -1;
                float maior = 0.001f;
                if (e0 > maior) { maior = e0; melhor = 0; }
                if (e1 > maior) { maior = e1; melhor = 1; }
                if (e2 > maior) { maior = e2; melhor = 2; }
                if (e3 > maior) { maior = e3; melhor = 3; }
                if (e4 > maior) { melhor = 4; }
                return melhor;
            }
        }

        internal float PesoCamada(int indice) => indice switch
        {
            0 => e0,
            1 => e1,
            2 => e2,
            3 => e3,
            4 => e4,
            _ => 0f
        };

        internal void Atualizar(in EntradaTrilhaDinamica e)
        {
            if (!inicializado)
            {
                FatorAbafamentoRadio = 1f;
                inicializado = true;
            }

            float dt = float.IsFinite(e.Dt) && e.Dt > 0f ? Math.Min(e.Dt, 0.12f) : 0f;
            tempo += dt;
            int estrelas = Math.Clamp(e.Estrelas, 0, 6);
            bool perigoCritico = estrelas >= 3 || e.Combate || e.AssaltoOuRaid;

            EstadoTrilhaDinamica alvo;
            float alvoGlobal;
            float alvoRadio;

            if (!e.Habilitada || !e.Gameplay)
            {
                alvo = EstadoTrilhaDinamica.Inativa;
                alvoGlobal = 0f;
                alvoRadio = 1f;
            }
            else if (e.RadioLigadoNoCarro && !perigoCritico)
            {
                alvo = EstadoTrilhaDinamica.Inativa;
                alvoGlobal = 0f;
                alvoRadio = 1f;
            }
            else
            {
                alvoGlobal = 1f;
                alvoRadio = perigoCritico && e.RadioLigadoNoCarro ? GanhoRadioEmPerigo : 1f;
                if (perigoCritico)
                    alvo = EstadoTrilhaDinamica.AcaoPesada;
                else if (estrelas is 1 or 2 && e.Fase == FaseProcura.Contato)
                    alvo = EstadoTrilhaDinamica.PerseguicaoLeve;
                else if (estrelas > 0 && e.Fase is FaseProcura.Aviso or FaseProcura.Busca or FaseProcura.Refugio)
                    alvo = EstadoTrilhaDinamica.TensaoBusca;
                else if (e.Furtivo && estrelas == 0)
                    alvo = EstadoTrilhaDinamica.Stealth;
                else if (e.AltaVelocidadeOuRacha && estrelas == 0 && !e.RadioLigadoNoCarro)
                    alvo = EstadoTrilhaDinamica.AltaVelocidade;
                else
                    alvo = EstadoTrilhaDinamica.Inativa;
            }

            EstadoAtual = alvo;

            float taxaAtaque = alvo == EstadoTrilhaDinamica.AcaoPesada ? 3.2f : 2.0f;
            float kAtaque = dt > 0f ? 1f - MathF.Exp(-taxaAtaque * dt) : 0f;
            float kQueda = dt > 0f ? 1f - MathF.Exp(-1.35f * dt) : 0f;
            float kGlobal = dt > 0f ? 1f - MathF.Exp(-(alvoGlobal > GanhoGlobalTrilha ? 2.6f : 1.7f) * dt) : 0f;
            float kRadio = dt > 0f ? 1f - MathF.Exp(-3.8f * dt) : 0f;

            w0 = Aproximar(w0, alvo == EstadoTrilhaDinamica.Stealth ? 1f : 0f, kAtaque, kQueda);
            w1 = Aproximar(w1, alvo == EstadoTrilhaDinamica.TensaoBusca ? 1f : 0f, kAtaque, kQueda);
            w2 = Aproximar(w2, alvo == EstadoTrilhaDinamica.PerseguicaoLeve ? 1f : 0f, kAtaque, kQueda);
            w3 = Aproximar(w3, alvo == EstadoTrilhaDinamica.AcaoPesada ? 1f : 0f, kAtaque, kQueda);
            w4 = Aproximar(w4, alvo == EstadoTrilhaDinamica.AltaVelocidade ? 1f : 0f, kAtaque, kQueda);

            GanhoGlobalTrilha = AproximarValor(GanhoGlobalTrilha, alvoGlobal, kGlobal);
            FatorAbafamentoRadio = AproximarValor(FatorAbafamentoRadio, alvoRadio, kRadio);

            e0 = w0 * GanhoGlobalTrilha;
            e1 = w1 * GanhoGlobalTrilha;
            e2 = w2 * GanhoGlobalTrilha;
            e3 = w3 * GanhoGlobalTrilha;
            e4 = w4 * GanhoGlobalTrilha;

            if (e.ModoLeveAndroid)
                LimitarDuasMaioresVozes();

            // Stingers automáticos (com cooldowns independentes)
            if (e.Habilitada && e.Gameplay)
            {
                if (estrelasAnteriores < 3 && estrelas >= 3 && tempo >= proximoEscalouEm)
                {
                    stingerPendente = TipoStingerMusical.EscalouPesada;
                    proximoEscalouEm = tempo + CooldownStingerEscalou;
                }
                else if (estrelasAnteriores >= 1 && estrelas == 0 && !e.PresoOuMorto && tempo >= proximoEscapouEm)
                {
                    stingerPendente = TipoStingerMusical.EscapouLimpo;
                    proximoEscapouEm = tempo + CooldownStingerEscapou;
                }
            }
            estrelasAnteriores = estrelas;
        }

        private void LimitarDuasMaioresVozes()
        {
            int idxA = -1, idxB = -1;
            float valA = 0f, valB = 0f;

            AvaliarVoz(0, e0, ref idxA, ref valA, ref idxB, ref valB);
            AvaliarVoz(1, e1, ref idxA, ref valA, ref idxB, ref valB);
            AvaliarVoz(2, e2, ref idxA, ref valA, ref idxB, ref valB);
            AvaliarVoz(3, e3, ref idxA, ref valA, ref idxB, ref valB);
            AvaliarVoz(4, e4, ref idxA, ref valA, ref idxB, ref valB);

            if (idxA != 0 && idxB != 0) e0 = 0f;
            if (idxA != 1 && idxB != 1) e1 = 0f;
            if (idxA != 2 && idxB != 2) e2 = 0f;
            if (idxA != 3 && idxB != 3) e3 = 0f;
            if (idxA != 4 && idxB != 4) e4 = 0f;
        }

        private static void AvaliarVoz(int idx, float val, ref int idxA, ref float valA, ref int idxB, ref float valB)
        {
            if (val <= 0f) return;
            if (val > valA)
            {
                idxB = idxA;
                valB = valA;
                idxA = idx;
                valA = val;
            }
            else if (val > valB)
            {
                idxB = idx;
                valB = val;
            }
        }

        private static float Aproximar(float atual, float alvo, float kAtaque, float kQueda)
        {
            float k = alvo > atual ? kAtaque : kQueda;
            return AproximarValor(atual, alvo, k);
        }

        private static float AproximarValor(float atual, float alvo, float k)
        {
            if (k <= 0f) return atual;
            float prox = atual + (alvo - atual) * k;
            return MathF.Abs(prox - alvo) < 0.001f ? alvo : Math.Clamp(prox, 0f, 1f);
        }

        internal void DispararStinger(TipoStingerMusical stinger)
        {
            if (stinger != TipoStingerMusical.Nenhum)
                stingerPendente = stinger;
        }

        internal TipoStingerMusical ConsumirStinger()
        {
            TipoStingerMusical s = stingerPendente;
            stingerPendente = TipoStingerMusical.Nenhum;
            return s;
        }

        internal void Reset()
        {
            this = default;
            FatorAbafamentoRadio = 1f;
            inicializado = true;
        }
    }

    internal enum EventoDespachoPolicial
    {
        Nenhum = 0,
        AlertaInicial = 1,
        ContatoVisual = 2,
        TrocaVeiculo = 3,
        PerdeuVisual = 4,
        Varredura = 5,
        ReforcoSwat = 6,
        Helicoptero = 7,
        FugaConfirmada = 8
    }

    internal enum CategoriaVeiculoDespacho
    {
        APe = 0,
        Compacto = 1,
        Seda = 2,
        Esportivo = 3,
        Moto = 4,
        Caminhao = 5,
        Ambulancia = 6,
        Utilitario = 7,
        Suv4x4 = 8
    }

    [Serializable]
    internal struct CostaDespachoNet
    {
        public int seq;
        public int evento;
        public int regiao;
        public int categoria;
        public int estrelas;
        public int flags; // bit 0: armado, bit 1: swat, bit 2: helicoptero
    }

    internal struct CostaDespachoPolicial
    {
        internal const int FlagArmado = 1;
        internal const int FlagSwat = 2;
        internal const int FlagHelicoptero = 4;
        private const float CooldownCritico = 3.2f;
        private const float CooldownPeriodico = 12.0f;

        private int seqAtual;
        private int ultimasEstrelas;
        private FaseProcura ultimaFase;
        private CategoriaVeiculoDespacho ultimaCategoria;
        private bool ultimaSwat;
        private bool ultimoHeli;
        private float proximoCritico;
        private float proximoPeriodico;

        internal CostaDespachoNet Atual { get; private set; }

        internal bool Atualizar(
            int estrelas,
            FaseProcura fase,
            int regiao,
            CategoriaVeiculoDespacho categoria,
            bool armado,
            bool swatAtiva,
            bool heliAtivo,
            float agora,
            bool presoOuMorto = false)
        {
            if (!float.IsFinite(agora))
                return false;

            estrelas = Math.Clamp(estrelas, 0, 6);
            regiao = Math.Clamp(regiao, 0, 5);
            int catInt = Math.Clamp((int)categoria, 0, 8);
            var cat = (CategoriaVeiculoDespacho)catInt;

            EventoDespachoPolicial evento = EventoDespachoPolicial.Nenhum;

            if (ultimasEstrelas >= 1 && estrelas == 0)
            {
                if (!presoOuMorto)
                    evento = EventoDespachoPolicial.FugaConfirmada;
                ultimasEstrelas = 0;
                ultimaFase = FaseProcura.Nenhuma;
                ultimaCategoria = cat;
                ultimaSwat = false;
                ultimoHeli = false;
                proximoCritico = 0f;
                proximoPeriodico = 0f;
            }
            else if (estrelas >= 1)
            {
                if (!ultimoHeli && heliAtivo && estrelas >= 5)
                    evento = EventoDespachoPolicial.Helicoptero;
                else if (!ultimaSwat && swatAtiva && estrelas >= 4)
                    evento = EventoDespachoPolicial.ReforcoSwat;
                else if (ultimasEstrelas == 0)
                    evento = EventoDespachoPolicial.AlertaInicial;
                else if (fase == FaseProcura.Contato && cat != ultimaCategoria && agora >= proximoCritico)
                    evento = EventoDespachoPolicial.TrocaVeiculo;
                else if (fase == FaseProcura.Contato && ultimaFase != FaseProcura.Contato && agora >= proximoCritico)
                    evento = EventoDespachoPolicial.ContatoVisual;
                else if (fase == FaseProcura.Busca && ultimaFase == FaseProcura.Contato && agora >= proximoCritico)
                    evento = EventoDespachoPolicial.PerdeuVisual;
                else if (fase is FaseProcura.Busca or FaseProcura.Refugio && agora >= proximoPeriodico)
                    evento = EventoDespachoPolicial.Varredura;
                else if (fase == FaseProcura.Contato && agora >= proximoPeriodico)
                    evento = EventoDespachoPolicial.ContatoVisual;

                ultimasEstrelas = estrelas;
                ultimaFase = fase;
                ultimaCategoria = cat;
                ultimaSwat = swatAtiva;
                ultimoHeli = heliAtivo;
            }
            else
            {
                ultimasEstrelas = 0;
                ultimaFase = fase;
                ultimaCategoria = cat;
                ultimaSwat = false;
                ultimoHeli = false;
            }

            if (evento == EventoDespachoPolicial.Nenhum)
                return false;

            seqAtual++;
            if (seqAtual <= 0) seqAtual = 1;
            int flags = (armado ? FlagArmado : 0) | (swatAtiva ? FlagSwat : 0) | (heliAtivo ? FlagHelicoptero : 0);

            Atual = new CostaDespachoNet
            {
                seq = seqAtual,
                evento = (int)evento,
                regiao = regiao,
                categoria = catInt,
                estrelas = estrelas,
                flags = flags
            };

            proximoCritico = agora + CooldownCritico;
            proximoPeriodico = agora + CooldownPeriodico;
            return true;
        }

        internal static bool ValidarDespachoNet(in CostaDespachoNet d) =>
            d.seq >= 0 &&
            d.evento is >= 0 and <= 8 &&
            d.regiao is >= 0 and <= 5 &&
            d.categoria is >= 0 and <= 8 &&
            d.estrelas is >= 0 and <= 6 &&
            d.flags is >= 0 and <= 7;

        internal static string NomeRegiao(int regiao, bool pt) => regiao switch
        {
            0 => "Calado",
            1 => "Vértice",
            2 => "Costa Rosa",
            3 => pt ? "Rodovia Costeira" : "Coastal Highway",
            5 => pt ? "Ilha das Garças" : "Heron Island",
            _ => "Santa Luz"
        };

        internal static string NomeCategoria(CategoriaVeiculoDespacho cat, bool armado, bool pt)
        {
            string baseNome = cat switch
            {
                CategoriaVeiculoDespacho.Compacto => pt ? "em compacto" : "in a compact",
                CategoriaVeiculoDespacho.Seda => pt ? "em sedã" : "in a sedan",
                CategoriaVeiculoDespacho.Esportivo => pt ? "em esportivo" : "in a sports car",
                CategoriaVeiculoDespacho.Moto => pt ? "de moto" : "on a motorcycle",
                CategoriaVeiculoDespacho.Caminhao => pt ? "em caminhão" : "in a truck",
                CategoriaVeiculoDespacho.Ambulancia => pt ? "em ambulância" : "in an ambulance",
                CategoriaVeiculoDespacho.Utilitario => pt ? "em utilitário" : "in a van",
                CategoriaVeiculoDespacho.Suv4x4 => pt ? "em 4x4" : "in a 4x4 SUV",
                _ => pt ? "a pé" : "on foot"
            };
            if (!armado) return baseNome;
            return pt ? baseNome + ", armado" : baseNome + ", armed";
        }

        internal static string FormatarTexto(in CostaDespachoNet d, bool portugues)
        {
            if (d.evento == (int)EventoDespachoPolicial.Nenhum)
                return string.Empty;

            string setor = NomeRegiao(d.regiao, portugues);
            bool armado = (d.flags & FlagArmado) != 0;
            string alvo = NomeCategoria((CategoriaVeiculoDespacho)Math.Clamp(d.categoria, 0, 8), armado, portugues);
            int stars = Math.Clamp(d.estrelas, 0, 6);

            return (EventoDespachoPolicial)d.evento switch
            {
                EventoDespachoPolicial.AlertaInicial => portugues
                    ? $"10-31 em {setor} · Suspeito {alvo} ({stars}★)"
                    : $"10-31 in {setor} · Suspect {alvo} ({stars}★)",
                EventoDespachoPolicial.ContatoVisual => portugues
                    ? $"Visual em {setor} · Suspeito {alvo} ({stars}★)"
                    : $"Visual in {setor} · Suspect {alvo} ({stars}★)",
                EventoDespachoPolicial.TrocaVeiculo => portugues
                    ? $"Atenção · Trocou para {alvo} em {setor}"
                    : $"Update · Switched to {alvo} in {setor}",
                EventoDespachoPolicial.PerdeuVisual => portugues
                    ? $"Perdeu visual em {setor} · Cercar perímetro"
                    : $"Visual lost in {setor} · Lock perimeter",
                EventoDespachoPolicial.Varredura => portugues
                    ? $"Varredura ativa em {setor} · Alvo {alvo}"
                    : $"Active sweep in {setor} · Target {alvo}",
                EventoDespachoPolicial.ReforcoSwat => portugues
                    ? $"CÓDIGO 3 · SWAT deslocada para {setor}"
                    : $"CODE 3 · SWAT inbound to {setor}",
                EventoDespachoPolicial.Helicoptero => portugues
                    ? $"APOIO AÉREO · Helicóptero sobre {setor}"
                    : $"AIR SUPPORT · Chopper over {setor}",
                EventoDespachoPolicial.FugaConfirmada => portugues
                    ? $"Código 4 em {setor} · Alvo fora de vista"
                    : $"Code 4 in {setor} · Suspect clear",
                _ => string.Empty
            };
        }

        internal void Reset() => this = default;
    }

    internal enum CurvaCameraControle
    {
        Linear = 0,
        Precisa = 1,
        Agil = 2
    }

    internal static class CostaControleXbox
    {
        private const float ConeMaximoTravaGraus = 9f;
        private const float PassoMaximoTravaGraus = 4.5f;

        internal static CurvaCameraControle CurvaValida(int valor) =>
            valor is >= (int)CurvaCameraControle.Linear and <= (int)CurvaCameraControle.Agil
                ? (CurvaCameraControle)valor
                : CurvaCameraControle.Precisa;

        internal static string NomeCurva(CurvaCameraControle curva, bool portugues) => curva switch
        {
            CurvaCameraControle.Linear => "Linear",
            CurvaCameraControle.Agil => portugues ? "Ágil" : "Snappy",
            _ => portugues ? "Precisa" : "Precise"
        };

        internal static (float X, float Y) ModelarCamera(float x, float y, float zonaMorta, CurvaCameraControle curva)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y))
                return (0f, 0f);

            float inner = float.IsFinite(zonaMorta) ? Math.Clamp(zonaMorta, 0.03f, 0.35f) : 0.16f;
            const float outer = 0.96f;
            float mag = MathF.Sqrt(x * x + y * y);
            if (!float.IsFinite(mag) || mag <= inner)
                return (0f, 0f);

            float range = Math.Clamp((mag - inner) / (outer - inner), 0f, 1f);
            float outMag = curva switch
            {
                CurvaCameraControle.Linear => range * (0.85f + 0.15f * range),
                CurvaCameraControle.Agil => MathF.Pow(range, 1.22f),
                _ => MathF.Pow(range, 1.85f) * 0.86f + range * 0.14f
            };
            float escala = outMag / mag;
            return (x * escala, y * escala);
        }

        internal static (float DeltaYaw, float DeltaPitch) CalcularTravaSuave(
            float erroYawGraus,
            float erroPitchGraus,
            float dt,
            float restante,
            bool online,
            bool habilitada)
        {
            if (online || !habilitada ||
                !float.IsFinite(erroYawGraus) || !float.IsFinite(erroPitchGraus) ||
                !float.IsFinite(dt) || !float.IsFinite(restante) ||
                restante <= 0f || dt <= 0f)
                return (0f, 0f);

            float distSq = erroYawGraus * erroYawGraus + erroPitchGraus * erroPitchGraus;
            if (distSq > ConeMaximoTravaGraus * ConeMaximoTravaGraus || distSq < 0.0001f)
                return (0f, 0f);

            float fator = 1f - MathF.Exp(-14f * Math.Min(dt, 0.05f));
            float dy = erroYawGraus * fator;
            float dp = erroPitchGraus * fator;
            float passo = MathF.Sqrt(dy * dy + dp * dp);
            if (passo > PassoMaximoTravaGraus)
            {
                float k = PassoMaximoTravaGraus / passo;
                dy *= k;
                dp *= k;
            }
            return (dy, dp);
        }
    }

    internal struct CostaDesconexaoControle
    {
        internal bool Ativo { get; private set; }
        internal bool PausaAutomatica { get; private set; }
        internal bool AguardandoNeutro { get; private set; }

        internal void AoDesconectar(bool online)
        {
            Ativo = true;
            PausaAutomatica = !online;
            AguardandoNeutro = true;
        }

        internal bool AtualizarReconexao(bool conectado, bool neutro, bool confirmou, bool online)
        {
            if (!Ativo)
                return false;

            if (online)
            {
                PausaAutomatica = false;
                if (conectado && neutro)
                {
                    this = default;
                    return true;
                }
                return false;
            }

            PausaAutomatica = true;
            if (!conectado)
            {
                AguardandoNeutro = true;
                return false;
            }
            if (AguardandoNeutro)
            {
                if (neutro)
                    AguardandoNeutro = false;
                return false;
            }
            if (confirmou)
            {
                this = default;
                return true;
            }
            return false;
        }

        internal void Reset() => this = default;
    }
}
