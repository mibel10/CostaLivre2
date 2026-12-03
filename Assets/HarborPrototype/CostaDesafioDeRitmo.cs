using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaDesafioDeRitmo
    {
        internal enum Missao { Pose, Refrao }
        internal enum Fase { Entrada, Demonstracao, Resposta, Pausa, Resultado }
        internal enum Julgamento { Pendente, Acerto, Erro }

        [Serializable]
        internal sealed class Marcacao
        {
            [Tooltip("Segundos até a primeira batida, relativos ao início da missão.")]
            [Min(2f)] public float entrada = 4f;
            [Tooltip("Segundos entre as marcações da missão.")]
            [Range(.55f, .85f)] public float intervalo = CostaBanda.Intervalo;
            [Tooltip("Tolerância anterior e posterior à batida.")]
            [Min(.05f)] public float tolerancia = .23f;
            [Range(10, 12)] public int rodadas = RodadasPadrao;
            [Tooltip("Em segundos, ponto na gravação que toca junto da primeira batida.")]
            [Min(0f)] public float pontoNaFaixa;
            [Range(0f, 1f)] public float ganhoDaFaixa = .5f;
        }

        private static readonly int[] SequenciaPose = { 0, 2, 1, 1, 0, 2, 2, 1, 0 };
        private static readonly int[] SequenciaRefrao = { 0, 1, 0, 2, 1, 2, 0, 2, 1 };
        internal const int Respostas = 3;
        private const int RodadasPadrao = 11, RodadasMaximas = 12;
        private const int BatidasPorRodada = 8;
        private const float AntesDaResposta = 3f;
        private const float TempoResultado = 5f;
        private readonly Julgamento[] julgamentos = new Julgamento[RodadasMaximas * Respostas];
        private double inicio;
        private float entrada, intervalo, tolerancia;
        private int proximaPendente;
        private double Posicao => (Decorrido - entrada) / intervalo;
        private int RodadaAtual => Mathf.Clamp((int)Math.Floor(Posicao / BatidasPorRodada), 0, Rodadas - 1);
        private double BatidaNaRodada => Posicao - RodadaAtual * BatidasPorRodada;
        internal double FimDasBatidas => entrada + Rodadas * BatidasPorRodada * intervalo;
        internal float PrimeiraBatida => entrada;
        internal int Rodadas { get; private set; } = RodadasPadrao;
        internal int AcertosParaVencer => Rodadas * 2;
        internal double Decorrido { get; private set; }
        internal bool Ativo { get; private set; }
        internal Missao Tipo { get; private set; }
        internal int Acertos { get; private set; }
        internal int Rodada => RodadaAtual + 1;
        internal int Segundos => Mathf.CeilToInt((float)Math.Max(0, FimDasBatidas - Decorrido));
        internal float AndamentoDoPulso => (float)(Posicao - Math.Floor(Posicao));
        internal bool Encerrado => Decorrido >= FimDasBatidas + TempoResultado;
        internal bool Venceu => Acertos >= AcertosParaVencer;
        internal Fase Etapa => Decorrido >= FimDasBatidas ? Fase.Resultado : Posicao < 0 ? Fase.Entrada :
            BatidaNaRodada < AntesDaResposta - tolerancia / intervalo ? Fase.Demonstracao :
            BatidaNaRodada <= AntesDaResposta + Respostas - 1 + tolerancia / intervalo ? Fase.Resposta : Fase.Pausa;

        internal int Pulso => Etapa switch
        {
            Fase.Demonstracao => Mathf.Clamp((int)Math.Floor(BatidaNaRodada), 0, Respostas - 1),
            Fase.Resposta => Mathf.Clamp((int)Math.Round(BatidaNaRodada - AntesDaResposta), 0, Respostas - 1),
            _ => -1
        };

        internal bool NaJanela => Etapa == Fase.Resposta &&
            Math.Abs(BatidaNaRodada - (AntesDaResposta + Pulso)) <= tolerancia / intervalo;

        internal void Iniciar(Missao missao, Marcacao marcacao, double agora)
        {
            Tipo = missao;
            inicio = agora;
            entrada = Mathf.Clamp(marcacao?.entrada ?? 4f, 2f, 8f);
            intervalo = Mathf.Clamp(marcacao?.intervalo ?? CostaBanda.Intervalo, .55f, .85f);
            Rodadas = Mathf.Clamp(marcacao?.rodadas ?? RodadasPadrao, 10, RodadasMaximas);
            tolerancia = Mathf.Clamp(marcacao?.tolerancia ?? .23f, .05f, intervalo * .45f);
            Array.Clear(julgamentos, 0, julgamentos.Length);
            proximaPendente = Acertos = 0;
            Decorrido = 0;
            Ativo = true;
        }

        internal void Atualizar(double agora)
        {
            Decorrido = Math.Max(Decorrido, agora - inicio);
            while (proximaPendente < Rodadas * Respostas && Centro(proximaPendente) + tolerancia < Decorrido)
            {
                if (julgamentos[proximaPendente] == Julgamento.Pendente)
                    julgamentos[proximaPendente] = Julgamento.Erro;
                proximaPendente++;
            }
        }

        internal bool Responder(int comando, double agora)
        {
            if (!Ativo || comando is < 0 or >= Respostas)
                return false;
            Atualizar(agora);
            if (!NaJanela)
                return false;
            int nota = RodadaAtual * Respostas + Pulso;
            if (julgamentos[nota] != Julgamento.Pendente)
                return false;
            bool acertou = comando == Comando(Pulso);
            julgamentos[nota] = acertou ? Julgamento.Acerto : Julgamento.Erro;
            if (acertou)
                Acertos++;
            return true;
        }

        internal int Comando(int pulso)
        {
            int[] sequencia = Tipo == Missao.Pose ? SequenciaPose : SequenciaRefrao;
            int indice = RodadaAtual * Respostas + RodadaAtual / 3;
            return sequencia[(indice + pulso) % sequencia.Length];
        }

        internal Julgamento Estado(int pulso) => julgamentos[RodadaAtual * Respostas + pulso];
        internal void Cancelar() => Ativo = false;

        private double Centro(int nota) => entrada + intervalo *
            (nota / Respostas * BatidasPorRodada + AntesDaResposta + nota % Respostas);
    }
}
