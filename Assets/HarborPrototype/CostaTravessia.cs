using System;

namespace CostaLivre
{
    // Relógio visual compartilhado. Não desloca a cápsula nem muda os limites
    // aceitos pelo anfitrião: [0, .77] voo, [.78, 1] pouso, -1 sem salto.
    internal static class CostaTravessia
    {
        internal const float Contato = .78f;
        private const float FimDoVoo = .77f;

        private static float Unitario(float t) => !(t > 0) ? 0f : Math.Min(1f, t);
        private static float Suave(float t)
        {
            t = Unitario(t);
            return t * t * (3f - 2f * t);
        }

        // No ápice a velocidade zera tanto na gravidade normal quanto no Caos.
        // Sair andando de um telhado já começa na descida, sem novo impulso.
        internal static float Voo(float vertical) =>
            FimDoVoo * Unitario(.5f - vertical / (2f * 5.8f));

        // Walker: descarrega o pé traseiro em ~10%, dobra máxima em ~40%.
        // Não reproduzir a antecipação sob o piso nem comprimir no ar.
        internal static float Clipe(float fase)
        {
            if (fase >= Contato)
            {
                float pouso = Unitario((fase - Contato) / (1f - Contato));
                return pouso < Pico
                    ? .66f + .166f * Suave(pouso / Pico)
                    : .826f + .174f * Suave((pouso - Pico) / (1f - Pico));
            }
            float t = Unitario(fase / FimDoVoo);
            return .10f + .56f * t + .10f * t * (1f - t);
        }

        internal static float Recolher(float fase) =>
            Suave(fase / .29f) * Suave((FimDoVoo - fase) / .40f);

        // Relógio só visual do segundo jogador, dirigido pelo contato real
        // do CharacterController. Degraus curtos não iniciam uma animação de
        // aterrissagem completa; um novo salto cancela a anterior na hora.
        internal struct PousoLocal
        {
            private bool emVoo;
            private float tempoNoAr, restante, duracao, intensidade;

            internal float Avancar(bool solo, float vertical, float dt, out bool decolou, out float compressao)
            {
                decolou = false;
                compressao = 0f;
                dt = !(dt > 0f) ? 0f : Math.Min(.1f, dt);
                if (!solo)
                {
                    decolou = !emVoo;
                    emVoo = true;
                    tempoNoAr += dt;
                    duracao = restante = 0f;
                    return Voo(vertical);
                }
                if (emVoo)
                {
                    emVoo = false;
                    if (tempoNoAr >= .055f || vertical < -3.5f)
                    {
                        intensidade = Unitario((-vertical - 3f) / 13f);
                        duracao = restante = DuracaoPouso(intensidade);
                    }
                    tempoNoAr = 0f;
                }
                if (duracao <= 0f)
                    return -1f;
                float t = 1f - restante / duracao;
                float fase = Pouso(t);
                if (fase >= 1f)
                {
                    // A faixa que sai fica no último tempo amostrado durante
                    // a mistura com a marcha. Termine a extensão uma vez,
                    // inclusive se um resíduo de tempo arredondou a fase para 1.
                    duracao = restante = 0f;
                    return fase;
                }
                restante = Math.Max(0f, restante - dt);
                compressao = Compressao(t, intensidade);
                return fase;
            }
        }

        // A mesma amostra que posiciona o corpo fornece a pose. Nunca
        // extrapolar um contato com o chão em perda de pacotes, nem lerpar
        // entre -1 e .77 fabricando um salto ao sair da animação.
        internal static float Interpolar(float a, float b, float t)
        {
            if (t >= 1f) return b;
            if (a < 0f || b < 0f || b < a) return a;
            if (a < Contato && b >= Contato)
                return a + (FimDoVoo - a) * Unitario(t);
            return a + (b - a) * Unitario(t);
        }

        // O quadro 20/24 (~.826) é a flexão máxima no Walker. O impacto
        // acontece cedo e a extensão é mais longa, sem travar o próximo input.
        private const float Pico = .31f;
        internal static float DuracaoPouso(float intensidade) => .14f + .29f * Unitario(intensidade);

        internal static float Pouso(float progresso) =>
            Contato + (1f - Contato) * Unitario(progresso);

        internal static float Compressao(float progresso, float intensidade)
        {
            if (!(progresso > 0f && progresso < 1f)) return 0f;
            float fase = progresso < Pico ? progresso / Pico : (1f - progresso) / (1f - Pico);
            return Suave(fase) * (.23f + .77f * Unitario(intensidade));
        }

        internal static float CompressaoRemota(float salto, float pressao) =>
            salto >= Contato ? Unitario(pressao) : 0f;

        // O controlador termina a subida em .62 e só então avança sobre
        // a borda. A mão solta pela altura REAL, inclusive nos obstáculos
        // baixos da travessia assistida e quando o personagem já vinha no ar.
        internal static float ApoioNaBorda(float fase, float alturaRestante, bool direita)
        {
            float inicio = direita ? .015f : .06f;
            float puxar = Suave((fase - inicio) / .115f);
            float soltar = Suave((alturaRestante - (direita ? .17f : .24f)) / .37f);
            return puxar * soltar * Suave((.68f - fase) / .19f);
        }

        internal static float PernaNaBorda(float fase, bool dianteira)
        {
            float entrada = dianteira ? .11f : .30f;
            float saida = dianteira ? .90f : .995f;
            return Suave((fase - entrada) / .30f) * Suave((saida - fase) / .24f);
        }

        internal static float ClipeDaBorda(float fase) =>
            .15f + .25f * Suave(fase / .52f) + .26f * Suave((fase - .55f) / .45f);

        internal const float DuracaoImpulso = .25f;
        internal static float FaseImpulso(float restante) => Unitario(1f - restante / DuracaoImpulso);

        internal static float SoltarParede(float fase) => 1f - Suave(fase);
        internal static float Contrapor(float fase) =>
            Suave(fase / .39f) * Suave((1f - fase) / .61f);

        // Duas passadas alternadas na janela de .67 s da parede. A fase
        // vem do percurso, não do frame rate nem do relógio da marcha.
        internal static float PassoNaParede(float fase) =>
            (float)Math.Sin((Unitario(fase) - .12f) * (2.5 * Math.PI));
    }
}
