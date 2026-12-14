using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaDesafioDeRitmo
    {
        internal enum Missao { Pose, Refrao }
        internal enum Fase { Entrada, TempoParado, Revelacao, Formacao, Bis, Resultado }
        internal const int TotalFormacoes = 3;
        internal const float RaioDaMarca = .55f;
        internal const float ManterFormacao = .65f;
        internal static readonly Rect LimitesDaPraca = new(-2.52f, -1.9f, 5.04f, 3.58f);
        internal static readonly Rect LimitesDoPalco = new(-2.12f, .15f, 4.24f, 2.20f);
        private const double DuracaoDaParada = CostaDueloDio.Duracao;
        private const float DuracaoDaRevelacao = 2.6f;
        private const float TempoResultado = 8f;

        [Serializable]
        internal sealed class Marcacao
        {
            [Tooltip("Segundos até a entrada da música, relativos ao início da cena.")]
            [Min(2f)] public float entrada = 4f;
            [Tooltip("Tempo entre batidas para a animação dos convidados.")]
            [Range(.55f, .85f)] public float intervalo = CostaBanda.Intervalo;
            [Tooltip("Em segundos, ponto de entrada na gravação.")]
            [Min(0f)] public float pontoNaFaixa;
            [Range(0f, 1f)] public float ganhoDaFaixa = .5f;
        }

        private static readonly Vector3[] Marcas =
        {
            new(0, .088f, .86f), new(-.87f, .088f, 1.48f), new(.87f, .088f, 1.19f)
        };

        internal readonly CostaDueloDio Duelo = new();
        private readonly CostaPulsoMusical pulsoMusical = new(7, 11, 15, 19, 28, 32, 36, 40, 48, 52, 56, 60, 68, 72, 76, 80);
        internal int Pontos => pulsoMusical.Pontos;
        internal int Combo => pulsoMusical.Combo;
        internal int MelhorCombo => pulsoMusical.MelhorCombo;
        internal int Acertos => pulsoMusical.Acertos;
        internal int TotalBatidas => pulsoMusical.Total;
        // A dica usa o mesmo deslocamento de latência da pontuação.
        internal double ProximaBatida => pulsoMusical.ProximoTempo + ajuste;
        internal int LampadasRecuperadas => LuzesCaidas ? Mathf.Clamp(Acertos - acertosAntesDoApagao, 0, 4) : 0;
        internal bool ReporLuz => LuzesCaidas && LampadasRecuperadas < 4;
        internal float EnergiaDoPalco => LuzesCaidas ? LampadasRecuperadas * .25f : 1f;
        internal double JanelaDeAcerto => pulsoMusical.Janela;
        private int acertosAntesDoApagao;
        private bool LuzesCaidas => Tipo == Missao.Refrao && Decorrido >= EntradaDaFaixa + 43 * intervalo;
        internal CostaPulsoMusical.Acerto MarcarBatida() =>
            Ativo && Etapa == Fase.Formacao ? pulsoMusical.Tocar(Decorrido) : CostaPulsoMusical.Acerto.Nenhum;
        private double inicioDsp, inicioReal, ultimoReal, ajuste;
        internal bool UsaDsp { get; private set; }
        private float intervalo;
        private float segurou;
        internal double Decorrido { get; private set; }
        internal float EntradaDaFaixa { get; private set; }
        private double FimDaParada => EntradaDaFaixa + DuracaoDaParada;
        private double FimDasFormacoes => EntradaDaFaixa + 85 * intervalo;
        internal double FimDaFaixa => Tipo == Missao.Pose ? FimDaParada + DuracaoDaRevelacao : EntradaDaFaixa + 89 * intervalo;
        internal float ProgressoDoBis => Mathf.Clamp01((float)((Decorrido - FimDasFormacoes) / (4d * intervalo)));
        internal string CategoriaDoShow => Acertos >= 15 && MelhorCombo >= 12 ? "S" : Acertos >= 12 ? "A" : Acertos >= 8 ? "B" : "C";
        internal Missao Tipo { get; private set; }
        internal bool Ativo { get; private set; }
        internal int Pose { get; private set; }
        internal bool NaAreaDaPose { get; private set; }
        internal int Formacoes { get; private set; }
        internal int Segundos => Mathf.CeilToInt((float)Math.Max(0, (Tipo == Missao.Pose ? FimDaParada : FimDaFaixa) - Decorrido));
        internal bool Encerrado => Decorrido >= FimDaFaixa + TempoResultado;
        internal bool Venceu => Tipo == Missao.Pose ? Duelo.Venceu :
            CostaPulsoMusical.ShowCompleto(Formacoes, Acertos, LampadasRecuperadas);
        internal float Pulso => Mathf.Repeat((float)Math.Max(0, Decorrido - EntradaDaFaixa) / intervalo, 1f);
        internal float ProgressoDaRevelacao => Mathf.Clamp01((float)(Decorrido - FimDaParada) / DuracaoDaRevelacao);
        internal float ProgressoDaMarca => Mathf.Clamp01(segurou / ManterFormacao);
        internal Vector3 MarcaAtual => Marcas[Mathf.Min(Formacoes, Marcas.Length - 1)];
        internal bool MarcaDisponivel => Etapa == Fase.Formacao && Formacoes < TotalFormacoes &&
            Decorrido >= EntradaDaFaixa + Formacoes * 12f + 2f;

        internal Fase Etapa => Decorrido >= FimDaFaixa ? Fase.Resultado : Decorrido < EntradaDaFaixa ? Fase.Entrada :
            Tipo == Missao.Refrao ? (Decorrido < FimDasFormacoes ? Fase.Formacao : Fase.Bis) : Decorrido < FimDaParada ? Fase.TempoParado : Fase.Revelacao;

        internal void Iniciar(Missao missao, Marcacao marcacao, double dsp, double real,
            CostaPulsoMusical.Nivel nivel = CostaPulsoMusical.Nivel.Padrao, int latenciaMs = 0)
        {
            Tipo = missao;
            inicioDsp = dsp;
            inicioReal = ultimoReal = real;
            UsaDsp = double.IsFinite(dsp) && dsp >= 0d;
            EntradaDaFaixa = marcacao != null && float.IsFinite(marcacao.entrada)
                ? Mathf.Clamp(marcacao.entrada, 2f, 8f) : 4f;
            intervalo = marcacao != null && float.IsFinite(marcacao.intervalo)
                ? Mathf.Clamp(marcacao.intervalo, .55f, .85f) : CostaBanda.Intervalo;
            ajuste = CostaPulsoMusical.Milissegundos(latenciaMs) / 1000d;
            pulsoMusical.Iniciar(EntradaDaFaixa, intervalo, nivel, ajuste);
            Duelo.Reiniciar();
            Pose = Formacoes = acertosAntesDoApagao = 0;
            NaAreaDaPose = false;
            segurou = 0f;
            Decorrido = 0;
            Ativo = true;
        }

        internal void UsarPistasVisuais()
        {
            // Continue do último quadro válido, não do zero nem do relógio de
            // outro dispositivo de áudio. Só uma nova tentativa retoma o DSP.
            inicioReal = ultimoReal - Decorrido;
            UsaDsp = false;
        }

        internal void Atualizar(double dsp, double real)
        {
            if (!Ativo || !double.IsFinite(real)) return;
            if (!double.IsFinite(ultimoReal)) inicioReal = ultimoReal = real;
            if (real < ultimoReal) return;
            bool antesDoApagao = !LuzesCaidas;
            // O DSP pode congelar ou reiniciar ao trocar de saída, inclusive com
            // timeScale = 0 no duelo. Uma pausa da renderização não basta: se os
            // dois relógios avançaram juntos, a faixa continua sendo a referência.
            double audio = dsp - inicioDsp;
            if (UsaDsp && (!double.IsFinite(audio) || audio < Decorrido - .05d ||
                Math.Abs(audio - (real - inicioReal)) > .5d))
                UsarPistasVisuais();
            ultimoReal = real;
            Decorrido = Math.Max(Decorrido, UsaDsp ? audio : real - inicioReal);
            if (Tipo != Missao.Refrao) return;
            if (antesDoApagao && LuzesCaidas)
                acertosAntesDoApagao = Acertos;
            pulsoMusical.Avancar(Decorrido);
        }

        internal void TrocarPose()
        {
            if (Ativo && Etapa == Fase.TempoParado)
                Pose = (Pose + 1) % 3;
        }

        internal void ObservarPose(Vector3 local)
        {
            if (!Ativo || Tipo != Missao.Pose) return;
            NaAreaDaPose = Mathf.Abs(local.y) <= .5f && LimitesDaPraca.Contains(new Vector2(local.x, local.z));
            if (Decorrido >= EntradaDaFaixa && Decorrido <= FimDaFaixa)
                Duelo.Observar(Decorrido - EntradaDaFaixa, local.x, NaAreaDaPose);
        }

        internal void OcuparMarca(Vector3 local, float dt)
        {
            Vector3 desvio = local - MarcaAtual;
            float distancia = desvio.x * desvio.x + desvio.z * desvio.z;
            if (!Ativo || !MarcaDisponivel || Mathf.Abs(desvio.y) > .35f || distancia > RaioDaMarca * RaioDaMarca)
            {
                segurou = 0f;
                return;
            }

            segurou = CostaPulsoMusical.Segurar(segurou, dt,
                Decorrido - (EntradaDaFaixa + Formacoes * 12f + 2f));
            if (segurou < ManterFormacao)
                return;
            Formacoes++;
            segurou = 0f;
        }

        // Um jogador que entrou perto do marco pode se aproximar da área sem ser puxado para dentro.
        internal static Vector3 LimitarPasso(Vector3 atual, Vector3 passo, Vector3 origem, Rect area)
        {
            Vector3 local = atual - origem;
            Vector3 destino = local + passo;
            destino.x = Mathf.Clamp(destino.x, Mathf.Min(local.x, area.xMin), Mathf.Max(local.x, area.xMax));
            destino.z = Mathf.Clamp(destino.z, Mathf.Min(local.z, area.yMin), Mathf.Max(local.z, area.yMax));
            return destino - local;
        }

        internal void Cancelar() => Ativo = false;
    }
}
