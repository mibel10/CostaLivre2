using System;

namespace CostaLivre
{
    internal sealed class CostaUltimoDepositoRules
    {
        internal enum Fase { Pistas, Cofre, Carga, Fuga, Concluida, Revanche }
        [Flags] internal enum CargaTipo { Nenhuma = 0, Dinheiro = 1, Livro = 2, Ambos = 3 }
        internal enum Saida { Saguao, Servico }
        internal const int QuantidadeSimbolos = 6;
        internal const int Duracao = 420;
        private readonly float[,] suspeita = new float[2, 3];
        private readonly int[] anel = new int[2], alvo = new int[2], voto = { -1, -1 };
        private readonly CargaTipo[] cargas = new CargaTipo[2];
        private readonly bool[] saiu = new bool[2];
        private readonly int malote, selo, seloA;
        private int observou, confirmou;
        private double restante = Duracao;
        internal Fase Stage { get; private set; }
        internal float SegundosRestantes => (float)restante;
        internal bool AvisoFechamento => restante <= 60 && EmCurso;
        internal bool Alarme { get; private set; }
        internal bool SaidaServico => Alarme || restante <= 35 || Pico() >= 60;
        internal CargaTipo Resgatado { get; private set; }
        internal bool FinalPerfeito => Stage == Fase.Concluida && saiu[0] && saiu[1] && Resgatado == CargaTipo.Ambos && !Alarme;
        internal bool EmCurso => Stage < Fase.Concluida;
        internal bool AmbosLeram => observou == 3;
        internal bool Observou(int i) => Jogador(i) && (observou & (1 << i)) != 0;
        internal bool Confirmou(int i) => Jogador(i) && (confirmou & (1 << i)) != 0;
        internal int Voto(int i) => Jogador(i) ? voto[i] : -1;

        internal CostaUltimoDepositoRules(int seed)
        {
            uint s = unchecked((uint)seed + 0x9e3779b9u);
            if (s == 0) s = 1;
            int Sorteio(int limite) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (int)(s % (uint)limite); }
            selo = Sorteio(2);
            malote = Sorteio(2);
            seloA = malote == 0 ? selo : 1 - selo;
            for (int i = 0; i < 2; ++i)
            {
                alvo[i] = Sorteio(QuantidadeSimbolos);
                anel[i] = (alvo[i] + 1 + Sorteio(QuantidadeSimbolos - 1)) % QuantidadeSimbolos;
            }
        }

        private static bool Jogador(int i) => (uint)i < 2;
        private static bool Setor(int i) => (uint)i < 3;
        private static bool Item(CargaTipo c) => c == CargaTipo.Dinheiro || c == CargaTipo.Livro;
        internal int SeloDaPista(int i) => Observou(i) ? i == 0 ? selo : seloA : -1;
        internal int Anel(int i) => Jogador(i) ? anel[i] : -1;
        internal int Simbolo(int i) => Jogador(i) ? alvo[1 - i] : -1;
        internal CargaTipo Carga(int i) => Jogador(i) ? cargas[i] : CargaTipo.Nenhuma;
        internal bool Saiu(int i) => Jogador(i) && saiu[i];
        internal float Suspeita(int i, int setor) => Jogador(i) && Setor(setor) ? suspeita[i, setor] : 0;
        private float Pico()
        {
            float pico = 0;
            for (int i = 0; i < 2; ++i)
            for (int s = 0; s < 3; ++s) pico = Math.Max(pico, suspeita[i, s]);
            return pico;
        }

        internal void Suspeitar(int i, int setor, float quantidade)
        {
            if (!EmCurso || !Jogador(i) || saiu[i] || !Setor(setor) || !float.IsFinite(quantidade) || quantidade <= 0) return;
            suspeita[i, setor] = Math.Min(100, suspeita[i, setor] + quantidade);
            Alarme |= suspeita[i, setor] >= 100;
        }
        internal void Tick(float segundos)
        {
            if (!EmCurso || !float.IsFinite(segundos) || segundos <= 0) return;
            restante = Math.Max(0, restante - segundos);
            for (int i = 0; i < 2; ++i)
            for (int s = 0; s < 3; ++s) suspeita[i, s] = Math.Max(0, suspeita[i, s] - segundos * 2f);
            if (restante <= 0) Desistir();
        }
        internal bool Observar(int i)
        {
            if (Stage != Fase.Pistas || !Jogador(i) || Observou(i)) return false;
            observou |= 1 << i;
            return true;
        }
        internal bool EscolherMalote(int i, int indice)
        {
            if (Stage != Fase.Pistas || !Jogador(i) || (uint)indice >= 2 || !AmbosLeram || voto[i] == indice) return false;
            voto[i] = indice;
            if (voto[0] < 0 || voto[1] < 0 || voto[0] != voto[1]) return true;
            if (voto[0] == malote) Stage = Fase.Cofre;
            else { Suspeitar(0, 0, 18); Suspeitar(1, 1, 18); }
            voto[0] = voto[1] = -1;
            return true;
        }
        internal bool Girar(int i, int passo)
        {
            if (Stage != Fase.Cofre || !Jogador(i) || (passo != -1 && passo != 1)) return false;
            anel[i] = (anel[i] + passo + QuantidadeSimbolos) % QuantidadeSimbolos;
            confirmou = 0;
            return true;
        }
        internal bool Confirmar(int i)
        {
            if (Stage != Fase.Cofre || !Jogador(i) || Confirmou(i)) return false;
            confirmou |= 1 << i;
            if (confirmou == 3)
            {
                if (anel[0] == alvo[0] && anel[1] == alvo[1]) Stage = Fase.Carga;
                else { Suspeitar(0, 2, 25); Suspeitar(1, 2, 25); }
                confirmou = 0;
            }
            return true;
        }
        internal bool Pegar(int i, CargaTipo carga)
        {
            if ((Stage != Fase.Carga && Stage != Fase.Fuga) || !Jogador(i) || saiu[i] || !Item(carga) || cargas[i] != CargaTipo.Nenhuma || cargas[1-i] == carga)
                return false;
            cargas[i] = carga;
            return true;
        }
        internal bool Largou(int i, CargaTipo carga)
        {
            if ((Stage != Fase.Carga && Stage != Fase.Fuga) || !Jogador(i) || saiu[i] || !Item(carga) || cargas[i] != carga) return false;
            cargas[i] = CargaTipo.Nenhuma;
            return true;
        }
        internal bool PodeSair(int i, Saida rota) => Jogador(i) && !saiu[i] &&
            (Stage == Fase.Carga || Stage == Fase.Fuga) &&
            (rota == Saida.Servico || rota == Saida.Saguao && !SaidaServico);

        internal bool Sair(int i, Saida rota)
        {
            if (!PodeSair(i, rota)) return false;
            Stage = Fase.Fuga;
            saiu[i] = true;
            Resgatado |= cargas[i];
            if (saiu[0] && saiu[1]) Desistir();
            return true;
        }
        internal void Desistir()
        {
            if (EmCurso) Stage = Resgatado == CargaTipo.Nenhuma ? Fase.Revanche : Fase.Concluida;
        }
    }
}
