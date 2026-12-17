using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Regras dos serviços compartilhadas pelo Modo Livre local e anfitrião. O
    // cliente nunca fornece saldo, veículo, posição, cronômetro ou estado final.
    internal static class CostaServicos21
    {
        internal const int Mecanica = 0, Emergencia = 1;
        internal const int PremioMecanica = 185, PremioEmergencia = 310;
        private const int DesgasteMinimo = 66;  // cerca de 1,6% na mesma escala do snapshot
        internal static bool PrecisaMecanica(CostaCondicaoVeicular.Estado condicao) =>
            (condicao.Nivel() & 0xfff) >= DesgasteMinimo;
        private const float Parado = 1.2f;
        private static readonly Vector3 BaseDoHospital = new(15.75f, 0f, CostaInteriorPlan.Hospital.Entry.z);
        internal static Vector3 VagaDaAmbulancia21 => BaseDoHospital + new Vector3(4.4f, 0f, -2f);
        // Pontos sobre faixas do sistema que já despacha o resgate local. O
        // passageiro espera na calçada adjacente, não no centro da faixa.
        private static readonly Vector3[] Chamados =
        {
            new(-32.25f, 0f, 61f), new(20.25f, 0f, 108f), new(-81.25f, 0f, 98f)
        };

        internal enum Fase { Inativa, EmCurso, Pagando, Concluida, Falhou }
        internal enum Motivo { Nenhum, Cancelou, Tempo, Veiculo, Conducao }

        internal static string Nome(int tipo) => tipo == Mecanica ? L("Fleet mechanic", "Mecânico de frota") :
            L("Emergency services", "Serviços de emergência");
        internal static Vector3 Base(int tipo, int regiao = 0)
        {
            if (tipo == Emergencia) return BaseDoHospital;
            var vaga = CostaEnderecos.Postos[Math.Clamp(regiao, 0, CostaEnderecos.Postos.Length - 1)].Cobertas[1];
            return new(vaga.X, 0f, vaga.Z);
        }

        internal static int RegiaoDaOficina(Vector3 posicao)
        {
            for (int i = 0; i < CostaEnderecos.Postos.Length; i++)
                if (Perto(posicao, Base(Mecanica, i), 2.15f)) return i;
            return -1;
        }

        private static bool Perto(Vector3 a, Vector3 b, float raio) =>
            Mathf.Abs(a.y - b.y) <= 1f && (a - b).sqrMagnitude <= raio * raio;

        internal static bool NaBaseDoHospital(Vector3 p, float raio = 5.1f) => Perto(p, BaseDoHospital, raio);

        internal static Vector3 Alvo(int tipo, int rota, int etapa)
        {
            if (tipo == Emergencia)
                return etapa < 2 ? Chamados[Math.Clamp(rota, 0, Chamados.Length - 1)] : BaseDoHospital;
            var regiao = CostaCity.Districts[Math.Clamp(rota, 0, CostaCity.Districts.Length - 1)];
            return etapa switch
            {
                1 => new(-84f, 0f, regiao.Center - 2.25f),
                2 => new(-53f, 0f, regiao.Center - 2.25f),
                _ => Base(Mecanica, rota)
            };
        }

        internal static Vector3 Paciente(int rota) => Alvo(Emergencia, rota, 0) + Vector3.left * 4.7f;

        [Serializable]
        internal sealed class Vista
        {
            public int t = -1, r, e, f, s, a, m;
            internal bool EmCurso => f == (int)Fase.EmCurso;
        }

        internal sealed class Trabalho
        {
            internal int Tipo { get; private set; } = -1;
            internal int Rota { get; private set; }
            internal int Etapa { get; private set; }
            internal int Veiculo { get; private set; } = -1;
            internal Fase Estado { get; private set; }
            internal Motivo Saida { get; private set; }
            internal bool Ocupado => Estado is Fase.EmCurso or Fase.Pagando;
            internal bool Pronto { get; private set; }
            internal int Premio => Tipo == Mecanica ? PremioMecanica : PremioEmergencia;
            private float prazo, ultimo, estabilidade, ausencia, choqueInicial, excessoDeVelocidade;
            private int chamado;

            internal bool Iniciar(int tipo, int veiculo, Vector3 posicao, float velocidade, float dano, float agora)
            {
                if (Ocupado || (uint)tipo > Emergencia || veiculo < 0 || !float.IsFinite(agora) ||
                    !float.IsFinite(velocidade) || !float.IsFinite(dano) || Mathf.Abs(velocidade) > Parado)
                    return false;
                int rota = tipo == Mecanica ? RegiaoDaOficina(posicao) : (NaBaseDoHospital(posicao) ? chamado : -1);
                if (rota < 0) return false;
                if (tipo == Emergencia) chamado = (chamado + 1) % Chamados.Length;
                Tipo = tipo;
                Rota = rota;
                Veiculo = veiculo;
                Estado = Fase.EmCurso;
                Saida = Motivo.Nenhum;
                Etapa = 0;
                Pronto = false;
                ausencia = estabilidade = excessoDeVelocidade = 0f;
                choqueInicial = dano;
                ultimo = agora;
                prazo = agora + (tipo == Mecanica ? 155f : 125f);
                return true;
            }

            private bool NestaEtapa(Vector3 posicao, float velocidade)
            {
                float raio = Tipo == Mecanica ? (Etapa is 0 or 3 ? 2.15f : 5.6f) : (Etapa < 2 ? 5.2f : 5.1f);
                float v = Mathf.Abs(velocidade);
                bool rodagem = Tipo == Mecanica && Etapa is 1 or 2;
                return Perto(posicao, Alvo(Tipo, Rota, Etapa), raio) &&
                    (rodagem ? v is >= 1.8f and <= 13f : v <= Parado);
            }

            internal void Atualizar(int veiculo, bool piloto, Vector3 posicao, float velocidade, float dano, float agora)
            {
                if (Estado != Fase.EmCurso || !float.IsFinite(agora) || agora < ultimo) return;
                if (agora >= prazo) { Falhar(Motivo.Tempo); return; }
                float dt = Math.Min(agora - ultimo, .22f);
                ultimo = agora;
                if (!piloto || veiculo != Veiculo || !float.IsFinite(dano) || !float.IsFinite(velocidade))
                {
                    ausencia += dt;
                    Pronto = false;
                    estabilidade = 0;
                    if (ausencia >= 10f) Falhar(Motivo.Veiculo);
                    return;
                }
                ausencia = 0f;
                if (dano - choqueInicial >= (Tipo == Emergencia ? .33f : .45f))
                {
                    Falhar(Motivo.Conducao);
                    return;
                }
                if (Tipo == Emergencia && Etapa == 2 && Mathf.Abs(velocidade) > 24f)
                {
                    excessoDeVelocidade += dt;
                    if (excessoDeVelocidade >= 3.5f) { Falhar(Motivo.Conducao); return; }
                }
                else excessoDeVelocidade = Math.Max(0f, excessoDeVelocidade - dt * .5f);
                if (!NestaEtapa(posicao, velocidade))
                {
                    estabilidade = 0;
                    Pronto = false;
                    return;
                }
                estabilidade += dt;
                if (Tipo == Mecanica && Etapa is 1 or 2)
                {
                    if (estabilidade >= .25f) Avancar();
                }
                else Pronto = estabilidade >= (Tipo == Emergencia && Etapa == 0 ? 1.45f : .85f);
            }

            internal bool Interagir(int etapa, int veiculo, bool piloto, Vector3 posicao, float velocidade)
            {
                if (Estado != Fase.EmCurso || etapa != Etapa || !Pronto || veiculo != Veiculo || !piloto ||
                    !NestaEtapa(posicao, velocidade)) return false;
                Avancar();
                return true;
            }

            private void Avancar()
            {
                Pronto = false;
                estabilidade = 0;
                if (++Etapa > (Tipo == Mecanica ? 3 : 2))
                    Estado = Fase.Pagando;
            }

            internal void Confirmar() { if (Estado == Fase.Pagando) Estado = Fase.Concluida; }
            internal void Cancelar() { if (Estado == Fase.EmCurso) Falhar(Motivo.Cancelou); }
            private void Falhar(Motivo motivo)
            {
                Estado = Fase.Falhou;
                Saida = motivo;
                Pronto = false;
            }

            internal void Preencher(Vista vista, float agora)
            {
                vista.t = Tipo; vista.r = Rota; vista.e = Etapa; vista.f = (int)Estado;
                vista.s = Estado == Fase.EmCurso ? Mathf.Max(0, Mathf.CeilToInt(prazo - agora)) : 0;
                vista.a = Pronto ? 1 : 0; vista.m = (int)Saida;
            }
        }
    }
}
