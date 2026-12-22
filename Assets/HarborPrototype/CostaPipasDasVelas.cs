namespace CostaLivre
{
    // Uma puxada por rajada; soltar/segurar a tecla não duplica a pontuação.
    internal struct CostaPipasDasVelas
    {
        internal const int Total = 6;
        internal enum Resultado { Nenhum, Erro, Boa, Perfeita, AlturaAlterada }

        private float tempo;
        internal bool VooLivre { get; private set; }
        internal int AlturaEscolhida { get; private set; }
        internal float AlturaNoVoo { get; private set; }
        internal float FaseDoVoo { get; private set; }
        internal int Rajadas { get; private set; }
        internal int Pontos { get; private set; }
        internal int Perfeitas { get; private set; }
        internal Resultado Ultima { get; private set; }
        internal bool Ativa { get; private set; }
        internal bool Terminou => Rajadas == Total;
        internal float Duracao => 2.05f - Rajadas * .13f;
        internal float Centro => Rajadas switch { 0 => .55f, 1 => .70f, 2 => .42f, 3 => .74f, 4 => .53f, _ => .68f };
        internal float Janela => .15f - Rajadas * .009f;
        internal float Ponteiro => tempo / Duracao;
        internal int Premio => VooLivre || !Terminou ? 0 : Pontos >= 26 ? 125 : Pontos >= 18 ? 70 : Pontos >= 10 ? 35 : 0;

        private float Recuperacao => Rajadas == 0 ? .45f : .35f;

        internal void Iniciar(bool vooLivre = false)
        {
            this = default;
            Ativa = true;
            VooLivre = vooLivre;
            if (vooLivre)
            {
                AlturaEscolhida = 1;
                AlturaNoVoo = 1f;
            }
            else tempo = -Recuperacao;
        }

        internal void Cancelar() => this = default;

        internal Resultado Avancar(float delta)
        {
            if (!Ativa || float.IsNaN(delta) || float.IsInfinity(delta) || delta <= 0f) return Resultado.Nenhum;
            // Não cobrar do jogador quadros que o dispositivo pulou.
            float passo = System.Math.Min(delta, .1f);
            if (VooLivre)
            {
                FaseDoVoo = (FaseDoVoo + passo * .21f) % 1f;
                float diferenca = AlturaEscolhida - AlturaNoVoo;
                AlturaNoVoo += System.Math.Clamp(diferenca, -passo * 1.8f, passo * 1.8f);
                return Resultado.Nenhum;
            }
            tempo += passo;
            return tempo >= Duracao ? Finalizar(Resultado.Erro) : Resultado.Nenhum;
        }

        internal Resultado Puxar()
        {
            if (!Ativa) return Resultado.Nenhum;
            if (VooLivre)
            {
                AlturaEscolhida = (AlturaEscolhida + 1) % 3;
                return Resultado.AlturaAlterada;
            }
            if (tempo < 0f) return Resultado.Nenhum;
            float distancia = System.Math.Abs(Ponteiro - Centro);
            return Finalizar(distancia <= Janela * .46f ? Resultado.Perfeita
                : distancia <= Janela ? Resultado.Boa : Resultado.Erro);
        }

        private Resultado Finalizar(Resultado resultado)
        {
            Ultima = resultado;
            if (resultado == Resultado.Perfeita) { Pontos += 5; Perfeitas++; }
            else if (resultado == Resultado.Boa) Pontos += 3;
            Rajadas++;
            if (Terminou) Ativa = false;
            tempo = -Recuperacao;
            return resultado;
        }
    }
}
