using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal static partial class CostaRacha
    {
        internal enum Modalidade { Rua, Drift, Arrancada }
        internal enum Fase { Inativa, Alinhar, Largada, Correndo, Concluida, Falhou }
        internal enum Motivo { Nenhum, Tempo, Queimada, Fora, Carro, Cancelada, SemPontos }

        internal sealed class Pista
        {
            internal readonly Modalidade Modo;
            internal readonly string En, Pt;
            internal readonly Vector3 Quiosque, Largada;
            internal readonly Vector3[] Portoes;
            internal readonly float Rumo, Limite;
            internal readonly bool Noturna;
            internal string Nome => L(En, Pt);

            internal Pista(Modalidade modo, string en, string pt, Vector3 quiosque, Vector3 largada,
                float rumo, float limite, bool noturna, params Vector3[] portoes)
            {
                Modo = modo;
                En = en;
                Pt = pt;
                Quiosque = quiosque;
                Largada = largada;
                Rumo = rumo;
                Limite = limite;
                Noturna = noturna;
                Portoes = portoes;
            }
        }

        // A largada e as passagens são sobre o eixo pavimentado, não nos quiosques.
        internal static readonly Pista[] Pistas =
        {
            new(Modalidade.Rua, "Midnight Run · Vértice", "Corrida Noturna · Vértice", new(-42, 0, 487),
                new(-32.25f, 0, 468), 180, 92, true, new(-32.25f, 0, 425), new(-32.25f, 0, 365),
                new(-32.25f, 0, 302), new(-31, 0, 268), new(-15, 0, 262.75f), new(28, 0, 262.75f)),
            new(Modalidade.Drift, "Harbour Drift · Calado", "Desafio de Drift · Calado", new(-20, 0, 257),
                new(-29, 0, 262.75f), 90, 45, false, new(2, 0, 262.75f), new(30, 0, 266), new(0, 0, 267.25f),
                new(-26, 0, 267.25f), new(-47, 0, 265)),
            new(Modalidade.Arrancada, "120 m Dash · Highway", "Arrancada 120 m · Rodovia", new(-21.8f, 0, 350),
                new(-27.75f, 0, 350), 0, 22, false, new Vector3(-27.75f, 0, 470)),
            new(Modalidade.Rua, "Neon Sprint · Costa Rosa", "Sprint Neon · Costa Rosa", new(-41, 0, 699),
                new(-32.25f, 0, 692), 180, 85, true, new(-32.25f, 0, 643), new(-32.25f, 0, 593),
                new(-32.25f, 0, 537), new(-32.25f, 0, 506), new(-49, 0, 497.25f), new(-81, 0, 497.25f))
        };

        internal static int? DiferencaParcial(int atual, int anterior) =>
            atual is > 0 and <= 100000 && anterior is > 0 and <= 100000 ? atual - anterior : null;

        internal static int DecimosDaParcial(int diferencaMs) =>
            (int)Math.Round(diferencaMs / 100d, MidpointRounding.AwayFromZero);

        internal static bool Valida(int i) => (uint)i < (uint)Pistas.Length;
        internal static bool Aberta(Pista pista, float hora) => !pista.Noturna || hora >= 20f || hora < 5f;
        internal static int QuiosqueProximo(Vector3 ponto)
        {
            for (int i = 0; i < Pistas.Length; i++)
                if (Perto(ponto, Pistas[i].Quiosque, 6.1f))
                    return i;
            return -1;
        }
        internal static bool Perto(Vector3 a, Vector3 b, float raio) =>
            Mathf.Abs(a.y - b.y) < 2.2f && (new Vector2(a.x - b.x, a.z - b.z)).sqrMagnitude <= raio * raio;

        // Retrato compacto e privado: nunca distribuímos as tentativas de todos em um snapshot.
        [Serializable]
        internal sealed class Vista
        {
            public int id, f, g, ms, pts, cb, m, best, pay, pendente;
            internal bool Ativa => f is >= (int)Fase.Alinhar and <= (int)Fase.Correndo;
        }

        internal sealed class Tentativa
        {
            internal int Id { get; private set; } = -1;
            internal int Carro { get; private set; }
            internal Fase Estado { get; private set; }
            internal Motivo Falha { get; private set; }
            internal bool Ativa => Estado is Fase.Alinhar or Fase.Largada or Fase.Correndo;
            internal bool PagamentoPendente => Estado == Fase.Concluida && !Pago;
            internal bool Pago { get; private set; }
            internal int Resultado { get; private set; }
            internal int Recompensa { get; private set; }
            private int[] parciais;
            private bool medirParciais;
            internal int Parcial(int portaoMedido) => medirParciais && parciais != null &&
                (uint)portaoMedido < (uint)portao && (uint)portaoMedido < (uint)parciais.Length
                ? parciais[portaoMedido] : 0;

            internal int[] CopiarParciaisCompletas()
            {
                if (!medirParciais || Estado != Fase.Concluida || parciais == null ||
                    portao != parciais.Length || parciais[^1] != Resultado) return null;
                int anterior = 0;
                foreach (int tempo in parciais)
                {
                    if (tempo <= 0 || tempo < anterior) return null;
                    anterior = tempo;
                }
                return (int[])parciais.Clone();
            }

            private int portao, combo;
            private float ate, sinal, anteriorEm, foraDesde, deslizeEm, deslizeDist, pontos, dano;
            private Vector3 anterior;

            internal bool Iniciar(int id, int carro, Vector3 pos, float agora, float hora, bool registrarParciais = false)
            {
                if (Ativa || PagamentoPendente || !Valida(id) || carro < 0 ||
                    !float.IsFinite(agora) || agora < 0f || !float.IsFinite(hora) ||
                    !Perto(pos, Pistas[id].Quiosque, 6.1f) || !Aberta(Pistas[id], hora))
                    return false;
                Id = id;
                Carro = carro;
                Estado = Fase.Alinhar;
                Falha = Motivo.Nenhum;
                Pago = false;
                Resultado = Recompensa = portao = combo = 0;
                medirParciais = registrarParciais && Pistas[id].Modo == Modalidade.Rua;
                if (medirParciais)
                {
                    int total = Pistas[id].Portoes.Length;
                    if (parciais == null || parciais.Length != total) parciais = new int[total];
                    else Array.Clear(parciais, 0, parciais.Length);
                }
                foraDesde = deslizeEm = -1f;
                deslizeDist = pontos = dano = 0f;
                sinal = 0f;
                anterior = pos;
                anteriorEm = agora;
                ate = agora + 42f;
                return true;
            }

            internal void Cancelar()
            {
                if (Ativa) Encerrar(Motivo.Cancelada);
            }

            internal void ConfirmarPagamento() => Pago = Estado == Fase.Concluida;

            private void Encerrar(Motivo motivo)
            {
                Estado = Fase.Falhou;
                Falha = motivo;
            }

            private static Vector3 Direcao(float rumo)
            {
                float rad = rumo * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad));
            }

            private static bool EmFaixa(Vector3 anterior, Vector3 pos, Vector3 alvo, Vector3 sentido, float meia)
            {
                float de = Vector3.Dot(anterior - alvo, sentido), para = Vector3.Dot(pos - alvo, sentido);
                if (de >= 0 || para < 0) return false;
                Vector3 cruzou = Vector3.LerpUnclamped(anterior, pos, -de / (para - de));
                return Perto(cruzou, alvo, meia);
            }

            internal void Avancar(int carro, bool valido, Vector3 pos, float rumo, float velocidade,
                float danoAtual, float agora, bool freioDeMao = false)
            {
                if (!Ativa) return;
                // Não converter relógio inválido ou regressivo em recorde.
                if (!float.IsFinite(agora) || agora < anteriorEm)
                {
                    Encerrar(Motivo.Tempo);
                    return;
                }
                if (!valido || carro != Carro || !float.IsFinite(pos.sqrMagnitude) ||
                    !float.IsFinite(rumo) || !float.IsFinite(velocidade) || !float.IsFinite(danoAtual))
                {
                    Encerrar(Motivo.Carro);
                    return;
                }

                Pista pista = Pistas[Id];
                Vector3 frenteLargada = Direcao(pista.Rumo);
                if (Estado == Fase.Alinhar)
                {
                    if (agora >= ate)
                        Encerrar(Motivo.Tempo);
                    else if (Perto(pos, pista.Largada, pista.Modo == Modalidade.Arrancada ? 1.85f : 3.8f) &&
                        Mathf.Abs(velocidade) < .8f && Mathf.Abs(Mathf.DeltaAngle(rumo, pista.Rumo)) < 37f)
                    {
                        Estado = Fase.Largada;
                        sinal = agora + 3f;
                        anterior = pos;
                        anteriorEm = agora;
                        dano = danoAtual;
                    }
                    return;
                }

                if (Estado == Fase.Largada)
                {
                    // Cruzar antes do sinal é falha; posição e tempo vêm do mesmo relógio.
                    if (agora < sinal)
                    {
                        if (!Perto(pos, anterior, 1.20f) || Mathf.Abs(velocidade) > 2.6f)
                            Encerrar(Motivo.Queimada);
                        return;
                    }
                    Estado = Fase.Correndo;
                    ate = sinal + pista.Limite;
                    anteriorEm = sinal;
                }

                if (agora >= ate)
                {
                    if (pista.Modo == Modalidade.Drift && pontos >= 65f)
                        Completar(Mathf.RoundToInt(pontos), pista);
                    else
                        Encerrar(pista.Modo == Modalidade.Drift ? Motivo.SemPontos : Motivo.Tempo);
                    return;
                }

                Vector3 passo = pos - anterior;
                passo.y = 0;
                float distancia = passo.magnitude;
                float janela = Mathf.Max(.02f, agora - anteriorEm);
                if (distancia > 5f + janela * 85f)
                {
                    Encerrar(Motivo.Fora);
                    return;
                }

                if (pista.Modo == Modalidade.Arrancada)
                {
                    // Faixa própria: cruzar a chegada pelo acostamento ou na contramão não conta.
                    var trajeto = pos - pista.Largada;
                    float lateral = Mathf.Abs(trajeto.x), trecho = Vector3.Dot(trajeto, frenteLargada);
                    if (lateral > 2.24f || trecho < -2.6f || pos.y > 1.4f || pos.y < -1.2f || velocidade < -1.3f ||
                        Mathf.Abs(Mathf.DeltaAngle(rumo, pista.Rumo)) > 38f)
                    {
                        Encerrar(Motivo.Fora);
                        return;
                    }
                    if (EmFaixa(anterior, pos, pista.Portoes[0], frenteLargada, 2.24f))
                    {
                        float proporcao = (pista.Portoes[0].z - anterior.z) / (pos.z - anterior.z);
                        Completar(Mathf.Max(1, Mathf.RoundToInt((anteriorEm + Mathf.Max(0f, agora - anteriorEm) * proporcao - sinal) * 1000f)), pista);
                        return;
                    }
                }
                else if (pista.Modo == Modalidade.Drift)
                    PontuarDrift(pista, pos, rumo, velocidade, danoAtual, passo, distancia, agora, freioDeMao);
                else
                {
                    Vector3 gate = pista.Portoes[portao];
                    Vector3 desde = portao == 0 ? pista.Largada : pista.Portoes[portao - 1];
                    Vector3 sentido = (gate - desde).normalized;
                    if (EmFaixa(anterior, pos, gate, sentido, 6.75f))
                    {
                        bool chegou = portao + 1 == pista.Portoes.Length;
                        int tempo = medirParciais || chegou ? Mathf.Max(1, Mathf.RoundToInt((agora - sinal) * 1000f)) : 0;
                        if (medirParciais) parciais[portao] = tempo;
                        portao++;
                        if (chegou)
                        {
                            Completar(tempo, pista);
                            return;
                        }
                    }
                }

                anterior = pos;
                anteriorEm = agora;
                dano = danoAtual;
            }

            private void PontuarDrift(Pista pista, Vector3 pos, float rumo, float velocidade,
                float danoAtual, Vector3 passo, float distancia, float agora, bool freioDeMao)
            {
                bool dentro = pos.x is >= -55f and <= 41f && pos.z is >= 251f and <= 280f &&
                    pos.y is >= -1f and <= 1.35f;
                if (!dentro)
                {
                    if (foraDesde < 0f) foraDesde = agora;
                    else if (agora - foraDesde >= 4f) Encerrar(Motivo.Fora);
                    combo = 0;
                    deslizeDist = 0f;
                    return;
                }
                foraDesde = -1f;
                if (danoAtual > dano + .035f)
                {
                    deslizeEm = -1f;
                    deslizeDist = 0f;
                    combo = 0;
                    return;
                }
                if (distancia >= .035f)
                {
                    Vector3 frente = Direcao(rumo);
                    Vector3 vetor = passo / distancia;
                    float angulo = Vector3.Dot(vetor, frente);
                    // A física atual limita a deriva na rede a ~20–26 graus.
                    // Exigir freio + deslizamento evita premiar direção normal.
                    if (freioDeMao && velocidade is > 7f and < 34f && angulo is > .69f and < .9877f)
                    {
                        deslizeEm = agora;
                        deslizeDist += distancia;
                        combo = Mathf.Min(5, 1 + Mathf.FloorToInt(deslizeDist / 11f));
                        float fator = Mathf.Clamp01((.989f - angulo) * 8.5f);
                        pontos = Mathf.Min(24000, pontos + distancia * (4.0f + 6.5f * fator) * (1f + (combo - 1) * .27f));
                        if (Perto(pos, pista.Portoes[portao], 6.3f))
                        {
                            portao = (portao + 1) % pista.Portoes.Length;
                            pontos = Mathf.Min(24000, pontos + 70);
                        }
                    }
                }
                if (agora - deslizeEm > .85f)
                {
                    combo = 0;
                    deslizeDist = 0f;
                }
            }

            private void Completar(int valor, Pista pista)
            {
                Resultado = valor;
                Estado = Fase.Concluida;
                Recompensa = Premio(pista, valor);
            }

            internal void Preencher(Vista vista, float agora, int melhor)
            {
                if (!float.IsFinite(agora) || agora < anteriorEm) agora = anteriorEm;
                vista.id = Id;
                vista.f = (int)Estado;
                vista.g = portao;
                vista.m = (int)Falha;
                vista.best = melhor;
                vista.pay = Pago ? Recompensa : 0;
                vista.pendente = PagamentoPendente ? 1 : 0;
                vista.cb = combo;
                vista.pts = Mathf.RoundToInt(pontos);
                vista.ms = Estado switch
                {
                    Fase.Alinhar => Mathf.Max(0, Mathf.CeilToInt((ate - agora) * 1000f)),
                    Fase.Largada => Mathf.Max(0, Mathf.CeilToInt((sinal - agora) * 1000f)),
                    Fase.Correndo when Pistas[Id].Modo == Modalidade.Drift => Mathf.Max(0, Mathf.CeilToInt((ate - agora) * 1000f)),
                    Fase.Correndo => Mathf.Clamp(Mathf.RoundToInt((agora - sinal) * 1000f), 0, 100000),
                    Fase.Concluida => Resultado,
                    _ => 0
                };
            }
        }

        internal static bool ResultadoValido(Pista pista, int resultado) => resultado > 0 &&
            (pista.Modo == Modalidade.Drift ? resultado is >= 65 and <= 24000 : resultado <= pista.Limite * 1000f);
        internal static int Premio(Pista pista, int resultado) => pista.Modo switch
        {
            Modalidade.Drift => 200 + Mathf.Min(2100, resultado / 3),
            Modalidade.Arrancada => resultado <= 7200 ? 1350 : resultado <= 10000 ? 950 : 550,
            _ => resultado <= 26500 ? 1800 : resultado <= 38000 ? 1250 : 700
        };

        internal static Vector3? Destino(Vista vista)
        {
            if (vista == null || !vista.Ativa || !Valida(vista.id)) return null;
            var pista = Pistas[vista.id];
            if (vista.f != (int)Fase.Correndo) return pista.Largada;
            return (uint)vista.g < (uint)pista.Portoes.Length ? pista.Portoes[vista.g] : null;
        }

        internal static string Marca(Pista pista, int valor) => valor <= 0 ? "—" :
            pista.Modo == Modalidade.Drift ? L($"{valor} pts", $"{valor} pontos") : $"{valor / 1000f:F2}s";
    }
}
