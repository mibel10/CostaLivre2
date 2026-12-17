using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Contrato profissional privado: tanto o solo como o anfitrião consomem
    // as mesmas posições, o relógio da partida e o veículo em uso.
    internal static class CostaCargas21
    {
        internal const int Frete = 0, Guincho = 1;
        internal const float RaioDaBase = 4.5f;
        internal enum Fase { Nenhuma, Coleta, Preparar, Transporte, Entrega, Conferir, Concluido, Falhou }
        internal enum Falha { Nenhuma, Tempo, Veiculo, Carga, Percurso, Cancelado }

        internal sealed class Rota
        {
            internal readonly Vector3 Base, Coleta, Destino;
            internal readonly float Rumo, LimiteVelocidade;
            internal readonly Vector3[] Marcos;
            internal readonly int Piso, Bonus;
            internal Rota(Vector3 origem, Vector3 coleta, Vector3 destino, float rumo, float limite,
                int piso, int bonus, params Vector3[] marcos)
            {
                Base = origem; Coleta = coleta; Destino = destino; Rumo = rumo; LimiteVelocidade = limite;
                Piso = piso; Bonus = bonus; Marcos = marcos;
            }
        }

        // Acostamentos separados das faixas de trânsito; marcos cobrem pista
        // + acostamento no próprio lado, não pedem manobra contra o fluxo.
        internal static readonly Rota[] Rotas =
        {
            new(new(-24.2f, 0, 188), new(-24.2f, 0, 230), new(-24.2f, 0, 464),
                0, 18f, 380, 220, new(-26f, 0, 304), new(-26f, 0, 390)),
            new(new(-35.8f, 0, 558), new(-35.8f, 0, 406), new(-35.8f, 0, 244),
                180, 13.5f, 490, 290, new(-34f, 0, 354), new(-34f, 0, 302))
        };

        internal static bool Valida(int id) => (uint)id < (uint)Rotas.Length;
        internal static bool Utilitario(int id) => id is CostaVehicle.DunaIndex or CostaVehicle.SerraIndex;
        internal static bool VeiculoDeCarga(int id, bool online) => Utilitario(id) ||
            id == CostaGuinchoReal.SlotCaminhao(online) || CostaGuinchoReal.EhGuincho(id, online);
        internal static bool VeiculoDoContrato(int contrato, int id, bool online) => Utilitario(id) ||
            (contrato == Guincho ? CostaGuinchoReal.EhGuincho(id, online) :
                contrato == Frete && id == CostaGuinchoReal.SlotCaminhao(online));
        internal static string Nome(int id) => id == Guincho ? L("Tow service", "Guincho") : L("Light freight", "Caminhoneiro · carga leve");
        internal static bool Perto(Vector3 a, Vector3 b, float alcance) =>
            Mathf.Abs(a.y - b.y) <= 1.15f && new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude <= alcance * alcance;
        internal static bool Parada(Vector3 ponto, float rumo, float velocidade, Vector3 alvo, float alinhar) =>
            Perto(ponto, alvo, 3.1f) && Mathf.Abs(velocidade) <= .85f && Mathf.Abs(Mathf.DeltaAngle(rumo, alinhar)) <= 31f;

        [Serializable]
        internal sealed class Vista
        {
            public int id, f, m, g, s, q, pay, p, veiculo;
            internal bool Ativa => f is >= (int)Fase.Coleta and <= (int)Fase.Conferir;
        }

        internal static Vector3? Objetivo(Vista vista)
        {
            if (vista?.Ativa != true || !Valida(vista.id)) return null;
            var rota = Rotas[vista.id];
            return (Fase)vista.f switch
            {
                Fase.Coleta or Fase.Preparar => rota.Coleta,
                Fase.Transporte when (uint)vista.g < (uint)rota.Marcos.Length => rota.Marcos[vista.g],
                _ => rota.Destino
            };
        }

        internal sealed class Contrato
        {
            internal int Id { get; private set; } = -1;
            internal int Veiculo { get; private set; } = -1;
            internal Fase Estado { get; private set; }
            internal Falha Motivo { get; private set; }
            internal float Qualidade { get; private set; }
            internal int Recompensa { get; private set; }
            internal bool Pago { get; private set; }
            internal bool Ativo => Estado is >= Fase.Coleta and <= Fase.Conferir;
            internal bool Pendente => Estado == Fase.Concluido && !Pago;
            private int marco;
            private float fim, estacaoAte, amostraEm, dano, distancia;
            private Vector3 anterior;

            internal bool Iniciar(int id, int veiculo, Vector3 pos, float velocidade, float agora, bool online = false)
            {
                if (Ativo || Pendente || !Valida(id) || !VeiculoDoContrato(id, veiculo, online) || !float.IsFinite(agora) ||
                    !Perto(pos, Rotas[id].Base, RaioDaBase) || !(Mathf.Abs(velocidade) <= .85f))
                    return false;
                Id = id; Veiculo = veiculo; Estado = Fase.Coleta; Motivo = Falha.Nenhuma;
                Pago = false; Qualidade = 100f; marco = Recompensa = 0;
                anterior = pos; amostraEm = agora; fim = agora + 145f;
                distancia = dano = 0f;
                return true;
            }

            internal void Cancelar()
            {
                if (Ativo) Encerrar(Falha.Cancelado);
            }

            private void Encerrar(Falha causa)
            {
                Motivo = causa; Estado = Fase.Falhou;
            }

            internal bool Usar(int veiculo, Vector3 ponto, float rumo, float velocidade, float agora)
            {
                if (!Ativo || agora >= fim || veiculo != Veiculo) return false;
                var rota = Rotas[Id];
                if (Estado == Fase.Coleta && Parada(ponto, rumo, velocidade, rota.Coleta, rota.Rumo) && distancia >= 22f)
                {
                    Estado = Fase.Preparar;
                    estacaoAte = agora + (Id == Guincho ? 3.5f : 2.2f);
                    return true;
                }
                if (Estado == Fase.Entrega && Parada(ponto, rumo, velocidade, rota.Destino, rota.Rumo))
                {
                    Estado = Fase.Conferir;
                    estacaoAte = agora + 2.4f;
                    return true;
                }
                return false;
            }

            internal void Amostrar(int veiculo, bool valido, Vector3 pos, float rumo, float velocidade, float danoAtual, float agora)
            {
                if (!Ativo) return;
                if (!valido || Veiculo != veiculo || !float.IsFinite(pos.sqrMagnitude) ||
                    !float.IsFinite(rumo) || !float.IsFinite(velocidade) || !float.IsFinite(danoAtual))
                {
                    Encerrar(Falha.Veiculo);
                    return;
                }
                if (agora >= fim) { Encerrar(Falha.Tempo); return; }

                var rota = Rotas[Id];
                float dt = Mathf.Max(0f, agora - amostraEm);
                if (dt < .025f) return;
                float passo = new Vector2(pos.x - anterior.x, pos.z - anterior.z).magnitude;
                if (passo > 3.6f + Mathf.Min(dt, 1.25f) * Mathf.Clamp(Mathf.Abs(velocidade) + 6f, 10f, 60f))
                {
                    Encerrar(Falha.Percurso);
                    return;
                }
                distancia += passo;

                switch (Estado)
                {
                    case Fase.Preparar:
                        if (!Parada(pos, rumo, velocidade, rota.Coleta, rota.Rumo)) Estado = Fase.Coleta;
                        else if (agora >= estacaoAte)
                        {
                            Estado = Fase.Transporte;
                            fim = agora + 175f;
                            distancia = 0f;
                        }
                        break;
                    case Fase.Transporte:
                    case Fase.Entrega:
                    case Fase.Conferir:
                        Qualidade = Mathf.Max(0f, Qualidade -
                            Mathf.Max(0f, Mathf.Abs(velocidade) - rota.LimiteVelocidade) * Mathf.Min(dt, .5f) * .78f -
                            Mathf.Max(0f, danoAtual - dano) * 67f);
                        if (Qualidade <= 0f) { Encerrar(Falha.Carga); return; }
                        if (Estado == Fase.Transporte && Passou(anterior, pos, rota.Marcos[marco], rota.Rumo))
                        {
                            marco++;
                            if (marco >= rota.Marcos.Length) Estado = Fase.Entrega;
                        }
                        else if (Estado == Fase.Conferir)
                        {
                            if (!Parada(pos, rumo, velocidade, rota.Destino, rota.Rumo)) Estado = Fase.Entrega;
                            else if (agora >= estacaoAte)
                            {
                                Estado = Fase.Concluido;
                                Recompensa = rota.Piso + Mathf.RoundToInt(rota.Bonus * (Qualidade / 100f));
                            }
                        }
                        break;
                }
                dano = danoAtual;
                anterior = pos;
                amostraEm = agora;
            }

            private static bool Passou(Vector3 de, Vector3 para, Vector3 alvo, float rumo)
            {
                float sinal = rumo == 180f ? -1f : 1f;
                float a = (de.z - alvo.z) * sinal, b = (para.z - alvo.z) * sinal;
                return a < 0f && b >= 0f && Perto(Vector3.LerpUnclamped(de, para, -a / (b - a)), alvo, 4.05f);
            }

            // O serial não vem do cliente: a trava é a própria transição do
            // contrato. Falha de disco não altera saldo e mantém para tentar de novo.
            internal bool Depositar(CostaLedger livro, CostaLedger.Account conta)
            {
                if (!Pendente || livro?.Apply(conta, CostaLedger.Operation.Payroll, Recompensa) != true)
                    return false;
                Pago = true;
                return true;
            }

            internal void Preencher(Vista vista, float agora)
            {
                vista.id = Id; vista.veiculo = Veiculo; vista.f = (int)Estado; vista.m = (int)Motivo;
                vista.g = marco; vista.q = Mathf.CeilToInt(Qualidade);
                vista.s = Ativo ? Mathf.Max(0, Mathf.CeilToInt(fim - agora)) : 0;
                vista.p = Pendente ? 1 : 0; vista.pay = Pago ? Recompensa : 0;
            }
        }
    }
}
