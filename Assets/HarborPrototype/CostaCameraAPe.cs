using System;

namespace CostaLivre
{
    internal struct CostaCameraAPe
    {
        private float ultimaAltura, correcao, proximaSonda, bloquearAte, candidatoDesde;
        private bool apoiado;
        private int preferencia, candidato;

        internal int Preferencia => preferencia == 0 ? 1 : preferencia;

        internal int Trocar(float agora, float atual)
        {
            preferencia = atual < 0f ? 1 : -1;
            candidato = 0;
            bloquearAte = agora + 1.6f;
            return preferencia;
        }

        internal bool Sondar(float agora, bool celular, bool fixar)
        {
            if (fixar || agora < bloquearAte)
            {
                candidato = 0;
                return false;
            }
            if (agora < proximaSonda) return false;
            proximaSonda = agora + (celular ? .10f : .065f);
            return true;
        }

        // Uma quina curta não troca o ombro. Quando o caminho volta a
        // ficar livre, retorne à preferência manual sem oscilar no limite.
        internal float Escolher(float agora, float atual, bool bloqueado, bool opostoBloqueado)
        {
            int lado = atual < 0f ? -1 : 1;
            int alvo = !bloqueado ? Preferencia : !opostoBloqueado ? -Preferencia : lado;
            if (lado == alvo)
            {
                candidato = 0;
                return lado;
            }
            if (candidato != alvo)
            {
                candidato = alvo;
                candidatoDesde = agora;
            }
            float atraso = bloqueado ? .08f : .33f;
            if (agora - candidatoDesde < atraso) return lado;
            candidato = 0;
            bloquearAte = agora + .28f;
            return alvo;
        }

        // Corrija só a descontinuidade de pequenos degraus no foco visual.
        // Não filtre X/Z, saltos, correções grandes de rede ou cortes de câmera.
        internal float Nivelar(float altura, bool noPiso, float dt, bool corte)
        {
            float delta = altura - ultimaAltura;
            if (corte || !noPiso || !apoiado || Math.Abs(delta) > .30f)
                correcao = 0f;
            else
                correcao = Math.Clamp(correcao - delta, -.21f, .21f) *
                    (float)Math.Exp(-16f * Math.Max(0f, dt));
            ultimaAltura = altura;
            apoiado = noPiso;
            return correcao;
        }

        internal static float Aproximar(float atual, float alvo, float taxa, float dt)
        {
            if (!float.IsFinite(atual) || !float.IsFinite(alvo) || !float.IsFinite(taxa) || !float.IsFinite(dt) ||
                taxa <= 0f)
                return float.IsFinite(alvo) ? alvo : 0f;
            float resultado = alvo + (atual - alvo) * (float)Math.Exp(-taxa * Math.Max(0f, dt));
            return float.IsFinite(resultado) ? resultado : alvo;
        }

        internal static float Braco(float atual, float desejado, float livre, float dt, bool mira, bool corte,
            float margem)
        {
            float limite = Math.Min(desejado, livre);
            if (corte) return limite;
            float alvo = Math.Min(desejado, Math.Max(.14f, livre - margem));
            float taxa = alvo < atual ? (mira ? 24f : 19f) : (mira ? 12f : 6f);
            return Math.Min(limite, alvo + (atual - alvo) * (float)Math.Exp(-dt * taxa));
        }
    }
}
