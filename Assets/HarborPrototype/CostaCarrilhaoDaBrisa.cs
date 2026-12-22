using System;

namespace CostaLivre
{
    internal struct CostaCarrilhaoDaBrisa
    {
        internal const int Frases = 4, Teclas = 4;
        private const float Pulso = .86f, Brilho = .59f;
        internal enum Fase { Inativa, Ouvindo, Tocando, Premio, Livre }
        internal enum Resposta { Ignorou, Acertou, Errou, Frase, Ganhou }
        internal Fase Estado { get; private set; }
        internal bool Ativo => Estado != Fase.Inativa;
        internal int Frase { get; private set; }
        internal int Notas => Frase + 1;
        internal int Posicao { get; private set; }
        internal int Erros { get; private set; }
        internal int Premio => Estado == Fase.Livre ? 0 : Erros == 0 ? 100 : Erros <= 2 ? 70 : 35;
        internal bool PodeTocar => Estado is Fase.Tocando or Fase.Livre;
        private uint partitura;
        private int batida;
        private float relogio;
        internal int NotaAcesa => Estado == Fase.Ouvindo && relogio is >= 0f and < Brilho ? Nota(batida) : -1;

        internal void Iniciar(uint semente)
        {
            this = default;
            Frase = 1;
            // PRNG local de gameplay, sem alterar a aleatoriedade de outros sistemas.
            uint x = semente == 0 ? 0x6d2b79f5u : semente;
            int anterior = -1;
            for (int i = 0; i <= Frases; ++i)
            {
                x ^= x << 13; x ^= x >> 17; x ^= x << 5;
                int nota = anterior < 0 ? (int)(x % 4u) : (int)(x % 3u);
                if (anterior >= 0 && nota >= anterior) nota++;
                partitura |= (uint)nota << (i * 2);
                anterior = nota;
            }
            Demonstrar(.55f);
        }

        internal void Parar() => this = default;
        internal void IniciarLivre() { this = default; Estado = Fase.Livre; }
        internal int Nota(int i) => (int)((partitura >> (i * 2)) & 3u);

        private void Demonstrar(float atraso)
        {
            batida = Posicao = 0;
            relogio = -atraso;
            Estado = Fase.Ouvindo;
        }

        internal void Avancar(float dt)
        {
            if (Estado != Fase.Ouvindo || !float.IsFinite(dt) || dt <= 0f) return;
            relogio += Math.Min(.10f, dt);
            if (relogio < Pulso) return;
            relogio -= Pulso;
            if (++batida >= Notas) Estado = Fase.Tocando;
        }

        internal Resposta Tocar(int tecla)
        {
            if (!PodeTocar || tecla < 0 || tecla >= Teclas) return Resposta.Ignorou;
            if (Estado == Fase.Livre) return Resposta.Acertou;
            if (Nota(Posicao) != tecla)
            {
                if (Erros < int.MaxValue) Erros++;
                Demonstrar(.67f);
                return Resposta.Errou;
            }
            if (++Posicao < Notas) return Resposta.Acertou;
            if (Frase == Frases)
            {
                Estado = Fase.Premio;
                return Resposta.Ganhou;
            }
            Frase++;
            Demonstrar(1.04f);
            return Resposta.Frase;
        }

        internal bool Creditar(Func<int, bool> gravar)
        {
            if (Estado != Fase.Premio || gravar == null || !gravar(Premio)) return false;
            Parar();
            return true;
        }
    }
}
