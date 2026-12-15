using System;

namespace CostaLivre
{
    // Uma única marca por jogador. A recusa local nunca se apresenta como
    // confirmação de acerto. O relógio do HUD não desacelera em câmera lenta.
    internal struct CostaEcoDeAcao
    {
        internal enum Marca : byte { Neutra, Aguarde, Cobertura, Bloqueio, Acerto, Baixa }

        internal readonly struct Quadro
        {
            internal readonly Marca Tipo;
            internal readonly float Escala, Opacidade;

            internal Quadro(Marca tipo, float fase, bool reduzir)
            {
                Tipo = tipo;
                Escala = reduzir ? 1f : 1f + .26f * Math.Max(0f, 1f - fase * 3.8f);
                Opacidade = reduzir ? 1f : Math.Min(1f, Math.Max(0f, (1f - fase) * 3.6f));
            }
        }

        private Marca marca;
        private float inicio, duracao;

        internal readonly Marca Atual(float agora) =>
            agora >= inicio && agora < inicio + duracao ? marca : Marca.Neutra;

        internal void Registrar(Marca nova, float agora)
        {
            if (nova == Marca.Neutra) return;
            Marca atual = Atual(agora);
            // No mesmo pulso um contato secundário não apaga o principal.
            // Mensagens locais nunca se sobrepõem às respostas da partida.
            if (nova < atual && (agora - inicio < .05f || nova < Marca.Bloqueio ||
                atual == Marca.Baixa)) return;
            marca = nova;
            inicio = agora;
            duracao = marca switch
            {
                Marca.Baixa => .28f,
                Marca.Acerto => .16f,
                Marca.Bloqueio => .22f,
                _ => .24f
            };
        }

        internal readonly Quadro Amostrar(float agora, bool reduzir)
        {
            Marca atual = Atual(agora);
            return atual == Marca.Neutra ? new Quadro(Marca.Neutra, 0f, true)
                : new Quadro(atual, (agora - inicio) / duracao, reduzir);
        }
    }
}
