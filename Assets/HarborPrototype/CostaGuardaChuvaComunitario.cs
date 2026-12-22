using System;

namespace CostaLivre
{
    internal struct CostaGuardaChuvaComunitario
    {
        internal const float ChuvaParaEmprestar = .28f, ChuvaParaAbrir = .30f, ChuvaParaFechar = .19f;
        internal const float AbrigoParaAbrir = .30f, AbrigoParaFechar = .52f;
        internal bool Emprestado { get; private set; }
        internal bool Aberto { get; private set; }
        internal float Protecao { get; private set; }

        internal static bool PodeEmprestar(float chuva) => float.IsFinite(chuva) && chuva >= ChuvaParaEmprestar;

        internal bool Emprestar(float chuva)
        {
            if (Emprestado || !PodeEmprestar(chuva)) return false;
            Emprestado = true;
            return true;
        }

        internal void Devolver() => this = default;

        internal void Atualizar(float chuva, float abrigoReal, bool podeSegurar, float dt)
        {
            if (!Emprestado) return;
            if (!podeSegurar || !float.IsFinite(chuva) || !float.IsFinite(abrigoReal))
            { Dobrar(); return; }
            // Clima e beirais incorporam histerese separada para não piscar
            // na saída de uma marquise, em garoa ou sob uma árvore.
            if (Aberto)
            {
                if (chuva < ChuvaParaFechar || abrigoReal >= AbrigoParaFechar) Aberto = false;
            }
            else if (chuva >= ChuvaParaAbrir && abrigoReal < AbrigoParaAbrir)
                Aberto = true;
            if (!float.IsFinite(dt) || dt <= 0f) return;
            float passo = Math.Min(.10f, dt) * 4.4f;
            Protecao = Aberto ? Math.Min(1f, Protecao + passo) : Math.Max(0f, Protecao - passo);
        }

        internal void Dobrar() { Aberto = false; Protecao = 0f; }

        internal static float ChuvaNaLente(float chuva, float cobertura, float protecao)
        {
            float livre = Unidade(chuva) * (1f - Unidade(cobertura));
            return livre * (1f - .86f * Unidade(protecao));
        }

        private static float Unidade(float x) => float.IsFinite(x) ? Math.Clamp(x, 0f, 1f) : 0f;
    }
}
