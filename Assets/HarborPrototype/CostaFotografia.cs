using System;

namespace CostaLivre
{
    // Política sem dependência de Unity para validar as transições no teste local.
    internal static class CostaFotografia
    {
        internal enum Borda { Rapida, Morfologica, Temporal }
        internal enum Foco { Desligado, Fundo, Bokeh }

        internal static Foco FocoDoPlano(bool plano, bool movel, bool console, bool moderno,
            bool limitado, int perfil, int pressao)
        {
            if (!plano || limitado || perfil < 2 || pressao >= (movel ? 1 : 3) ||
                (movel || console) && perfil < 3)
                return Foco.Desligado;
            return !moderno || movel || console || pressao > 0 ? Foco.Fundo : Foco.Bokeh;
        }

        internal static bool CurvaFilmica(bool escritorioModerno, int perfil, bool extremo, bool hdrDaTela) =>
            escritorioModerno && perfil >= 3 && !extremo && !hdrDaTela;

        internal static float LimiarDoHalo(float padrao, float noite)
        {
            float tempo = float.IsFinite(noite) ? Math.Clamp(noite, 0f, 1f) : 0f;
            return Math.Max(float.IsFinite(padrao) ? padrao : 1f, 1.48f - .22f * tempo);
        }

        // Usa só Bloom/Vignette do volume já instalado. Sem LUT, câmera ou blit novo.
        internal static bool LenteDeCenaDisponivel(bool escritorio, bool limitado, bool claroes,
            bool dividido, int perfil, int pressao, int contexto) =>
            escritorio && !limitado && !claroes && !dividido && perfil >= 3 &&
            pressao == 0 && (contexto == 0 || contexto == 1);

        internal static float PesoDaLente(float atual, bool disponivel, bool cena, float delta)
        {
            if (!disponivel || !float.IsFinite(delta) || delta < 0f || delta > .14f)
                return 0f;
            atual = float.IsFinite(atual) ? Math.Clamp(atual, 0f, 1f) : 0f;
            return Math.Clamp(atual + delta * (cena ? 4f : -3f), 0f, 1f);
        }

        internal static (float Halo, float Vinheta, float Borda) Lente(float halo, float vinheta, float peso)
        {
            peso = float.IsFinite(peso) ? Math.Clamp(peso, 0f, 1f) : 0f;
            // Zero do preset/acessibilidade é absoluto, não reativa nada.
            if (halo > 0f) halo *= 1f + .26f * peso;
            if (vinheta > 0f) vinheta += .025f * peso;
            return (halo, vinheta, .51f + .12f * peso);
        }

        internal static Borda Antisserrilhado(bool escritorioModerno, bool pleno, bool telaDividida,
            bool dataCameraCompativel, int perfil, int pressao, int escala)
        {
            if (!escritorioModerno || perfil < 2 || pressao >= 3 || telaDividida || !dataCameraCompativel)
                return Borda.Rapida;
            return pleno && perfil >= 3 && pressao <= 1 && escala == 100
                ? Borda.Temporal : Borda.Morfologica;
        }

        // O RCAS já faz parte do FSR 1. Quanto mais baixa a entrada, menor o
        // contraste a recuperar com segurança, sem anéis fortes em contornos.
        internal static float NitidezFsr(int escala, bool leve)
        {
            float t = Math.Clamp((escala - 45f) / 45f, 0f, 1f);
            return (leve ? .10f : .15f) + t * (leve ? .09f : .17f);
        }

        internal static bool Corte(bool observado, float saltoQuadrado, float alinhamento, float deltaFov,
            int quadro, int anterior, float delta)
        {
            return !observado || quadro > anterior + 1 || quadro < anterior ||
                !float.IsFinite(saltoQuadrado) || saltoQuadrado > 49f ||
                !float.IsFinite(alinhamento) || alinhamento < .9659f ||
                !float.IsFinite(deltaFov) || Math.Abs(deltaFov) > 6f ||
                !float.IsFinite(delta) || delta > .14f || delta < 0f;
        }

        private static float LimitarEv(float ev) => float.IsFinite(ev) ? Math.Clamp(ev, -.24f, .26f) : 0f;

        internal static float Exposicao(float atual, float alvo, float delta, bool cena)
        {
            // Limitar também a origem: o primeiro quadro pode herdar o valor
            // do volume anterior sem ainda ter delta para corrigi-lo.
            atual = LimitarEv(atual);
            alvo = LimitarEv(alvo);
            delta = float.IsFinite(delta) ? Math.Clamp(delta, 0f, .10f) : 0f;
            // Durante o plano físico não carregar a compensação da sala anterior.
            float taxa = cena ? 8f : alvo < atual ? 7.5f : 1.30f;
            return atual + (alvo - atual) * (1f - MathF.Exp(-taxa * delta));
        }

        internal static float DesfoqueObjetos(int percent, int fps, bool ultraleve)
        {
            if (ultraleve || fps < 1) return 0f;
            // A exposição simulada nunca ultrapassa uma fração do quadro.
            return Math.Clamp(percent, 0, 100) * (fps <= 33 ? .0036f : .0048f);
        }
    }
}
