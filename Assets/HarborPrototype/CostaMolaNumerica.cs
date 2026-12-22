using System;

namespace CostaLivre
{
    // Modo vertical da carroceria: a transferência existente entre eixos
    // dá a inclinação mas as quatro molas, somadas, se anulam numa rua plana.
    // Comprimir só a apresentação, sem descer a colisão, os pneus ou a pose de rede.
    internal struct CostaAssentamento
    {
        private float curso, taxa;

        internal float Avancar(float dt, float velocidade, float aceleracao, float mola, float amortecedor,
            bool apoiado)
        {
            if (!apoiado || !float.IsFinite(dt + velocidade + aceleracao + mola + amortecedor))
            {
                this = default;
                return 0f;
            }
            // Não confundir o arrasto natural nem uma pequena correção em ré com uma freada.
            float alvo = 0f;
            if (aceleracao < -6f && velocidade > 0f)
            {
                float freio = Math.Clamp((-aceleracao - 6f) / 14f, 0f, 1f);
                float movimento = Math.Clamp(velocidade / 3f, 0f, 1f);
                alvo = Math.Min(.032f, 2.99f / Math.Max(80f, mola)) * freio * movimento;
            }
            if (alvo == 0f && curso == 0f && taxa == 0f) return 0f;
            CostaMolaNumerica.Avancar(ref curso, ref taxa, alvo, dt, mola, amortecedor);
            if (alvo == 0f && Math.Abs(curso) < .0001f && Math.Abs(taxa) < .001f)
                this = default;
            return Math.Clamp(curso, -.005f, .037f);
        }
    }

    internal static class CostaMolaNumerica
    {
        internal static void Avancar(ref float curso, ref float velocidade, float alvo, float passo, float mola, float amortecedor,
            bool progressiva = false)
        {
            if (!(passo > 0f)) return;
            // Ponto médio implícito: menos dissipação artificial em 15/30 Hz
            // do que Euler para trás. Só a matemática de mola é subdividida.
            passo = Math.Min(passo, .12f);
            int n = Math.Max(1, (int)MathF.Ceiling(passo * 60f - .0001f));
            float dt = passo / n;
            float rigidez = .25f * mola * dt * dt;
            float ganhoPadrao = progressiva ? 0f : 1f / (1f + .5f * amortecedor * dt + rigidez);
            float? ganhoSemBatente = null, ganhoRetornoSemBatente = null;
            for (int i = 0; i < n; i++)
            {
                float ganho = ganhoPadrao;
                if (progressiva)
                {
                    // Retorno contido e amortecimento progressivo perto dos
                    // batentes, sem adicionar energia nem mover o colisor.
                    // O ajuste da oficina e o perfil de cada carro continuam
                    // governando mola e amortecedor originais.
                    float absCurso = Math.Abs(curso);
                    bool retorno = velocidade < 0f;
                    if (absCurso <= .12f)
                    {
                        ganho = retorno ? (ganhoRetornoSemBatente ??= 1f / (1f + .5f * (amortecedor * 1.16f) * dt + rigidez))
                            : (ganhoSemBatente ??= 1f / (1f + .5f * amortecedor * dt + rigidez));
                    }
                    else
                    {
                        float fim = Math.Clamp((absCurso - .12f) / .10f, 0f, 1f);
                        float amortecimento = amortecedor * (retorno ? 1.16f : 1f) * (1f + .65f * fim);
                        ganho = 1f / (1f + .5f * amortecimento * dt + rigidez);
                    }
                }
                float media = (velocidade + .5f * dt * mola * (alvo - curso)) * ganho;
                velocidade = 2f * media - velocidade;
                curso += media * dt;
                float contido = Math.Clamp(curso, -.19f, .25f);
                if (curso != contido)
                {
                    curso = contido;
                    velocidade = 0f;
                }
            }
        }
    }
}
