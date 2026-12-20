using System;

namespace CostaLivre
{
    // Contrato entre o pós-processador no Editor e os renderers no Player.
    public static class CostaCanaisDoRosto
    {
        public const string Fala = "CL2_Fala", Acolher = "CL2_Acolher",
            Tensao = "CL2_Tensao", Palpebras = "CL2_Palpebras";
    }

    internal readonly struct CostaExpressao
    {
        internal readonly float Boca, Acolher, Tensao, Palpebras, Peso;
        private CostaExpressao(float boca, float acolher, float tensao, float palpebras, float peso)
        {
            Boca = boca;
            Acolher = acolher;
            Tensao = tensao;
            Palpebras = palpebras;
            Peso = peso;
        }

        // No relógio da fala, não no número de frames: 15 Hz, 120 Hz e um
        // seek para o meio da legenda chegam à mesma intenção. Não inventar
        // abertura de boca para texto, rádio fora de quadro ou silêncio.
        internal static CostaExpressao Ler(float volume, float tom, float fase, float foco,
            float segundos, bool leve)
        {
            if (!float.IsFinite(tom) || !(fase > 0f && fase < 1f) || !float.IsFinite(foco)) return default;
            float peso = Math.Clamp(foco, 0f, 1f) * CostaPlanos.Entrada(Math.Min(fase, 1f - fase) * 24f);
            float boca = float.IsFinite(volume) ? Math.Clamp(volume, 0f, 1f) * peso : 0f;
            float acento = .74f + .26f * CostaPlanos.Enfase(fase, 1f);
            float expressao = Math.Clamp(tom, -1f, 1f) * acento * peso;
            float olhos = 0f;
            if (!leve && segundos > 0f && float.IsFinite(segundos))
            {
                float t = (segundos + (tom < 0f ? .23f : 0f)) % 3.78f;
                olhos = CostaPlanos.Entrada((t - .96f) / .074f) * CostaPlanos.Entrada((1.16f - t) / .11f) * peso;
            }
            return new CostaExpressao(boca, Math.Max(0f, expressao), Math.Max(0f, -expressao), olhos, peso);
        }

        internal static CostaExpressao EmCena(CostaPapelDeCena papel, float volume, float tom,
            float fase, float foco, float segundos, bool ouvindo)
        {
            float pulso = CostaElencoPrincipal.Pulso(papel, fase, ouvindo);
            float atitude = ouvindo ? CostaElencoPrincipal.TomDaEscuta(papel,tom,pulso) :
                TomSeguro(tom) * (.81f + pulso * .24f);
            return Ler(ouvindo ? 0f : volume, atitude, fase, foco,
                segundos + (int)papel * .109f, false);

            static float TomSeguro(float valor) => float.IsFinite(valor) ? Math.Clamp(valor,-1f,1f) : 0f;
        }

        internal static CostaExpressao EntreFalas(in CostaExpressao anterior,in CostaExpressao agora,float curso)
        {
            float t = CostaPlanos.Entrada(curso);
            // Bochecha/testa transicionam, mas nem um frame do lábio
            // do falante anterior deve aparecer no ouvinte atual.
            return new CostaExpressao(agora.Boca,misturar(anterior.Acolher,agora.Acolher),
                misturar(anterior.Tensao,agora.Tensao),misturar(anterior.Palpebras,agora.Palpebras),
                misturar(anterior.Peso,agora.Peso));
            float misturar(float a,float b) => a+(b-a)*t;
        }

        internal CostaExpressao Soltar(float saida)
        {
            if (!(saida >= 0f && saida < 1f)) return default;
            float peso = 1f - saida;
            float boca = Math.Max(0f, 1f - 5f * saida);
            return new CostaExpressao(Boca * boca, Acolher * peso, Tensao * peso, Palpebras * boca, Peso * peso);
        }
    }
}
