using CostaLivre;

static class Cortes
{
    internal static void Verificar(Action<bool, string> exigir)
    {
        exigir(!CostaPlanos.EmQuadro(3, 0, 3) && CostaPlanos.EmQuadro(3, 3, 7),
            "Um único plano no instante exato do corte seco");
        exigir(!CostaPlanos.EmQuadro(double.NaN, 0, 2), "Tempo inválido não escolhe câmera");

        var cartao = new CostaPlanos.Troca(-1, -1, 0, 1, false, true);
        var jaNoPlano = new CostaPlanos.Troca(cartao.Historico, 0, 1, .75f, true, true);
        var revelacao = new CostaPlanos.Troca(jaNoPlano.Historico, -1, 1, 1, false, false);
        var continua = new CostaPlanos.Troca(revelacao.Historico, -1, 1, 1, false, false);
        exigir(!cartao.Reiniciar && !jaNoPlano.Reiniciar && revelacao.Reiniciar && !continua.Reiniciar,
            "Só a saída efetiva do cartão inicial reinicia o histórico");

        foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120 })
        foreach (bool seco in new[] { false, true })
        foreach (int de in new[] { 0, 3, 6 }) // gameplay -> cena, cena -> cena, cena -> gameplay
        {
            int ultimo = de;
            int reinicios = 0;
            for (int i = 0; i <= hz; i++)
            {
                float fase = (float)i / hz;
                var t = new CostaPlanos.Troca(ultimo, de, de + 1, fase, seco, false);
                if (t.Reiniciar) reinicios++;
                exigir(t.Dominante == (fase < .5f ? de : de + 1), "Foco acompanha a câmera em exibição");
                exigir(t.Peso == (seco ? (fase < .5f ? 0f : 1f) : fase), "Corte não interpola o alvo entre rostos");
                ultimo = t.Historico;
            }
            exigir(reinicios == (seco ? 1 : 0), "Só reinicia no quadro do corte, sem invalidar dissoluções");
            exigir(!new CostaPlanos.Troca(ultimo, -1, de + 1, 1, false, false).Reiniciar,
                "Histórico preservado ao terminar janela observada");
        }

        var antes = new CostaPlanos.Troca(2, 2, 3, .48f, true, false);
        var apos = new CostaPlanos.Troca(antes.Historico, -1, 3, 1, false, false);
        exigir(!antes.Reiniciar && apos.Reiniciar, "Salto do host do meio do corte até o plano seguinte");
        exigir(new CostaPlanos.Troca(1, -1, 2, 1, false, false).Reiniciar,
            "Uma janela não renderizada não pode preservar histórico da câmera antiga");
        exigir(new CostaPlanos.Troca(1, 4, 5, .1f, false, false).Reiniciar,
            "Reconexão já na dissolução entre outros dois planos");
    }
}
