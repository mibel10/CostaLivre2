using System;

namespace CostaLivre
{
    // Só as identidades de roteiro usam estas formas e batidas. Não é um
    // visual de jogador remoto, novo ID de rede, nem alteração de colisão.
    public enum CostaPapelDeCena { Nenhum, Calado, Lia, Duda, Rui, Rafa, Varela }

    public static class CostaElencoPrincipal
    {
        internal static CostaPapelDeCena Papel(string nome) => nome switch
        {
            "MareAlta" => CostaPapelDeCena.Calado, "Lia" => CostaPapelDeCena.Lia,
            "Duda" => CostaPapelDeCena.Duda, "Rui" => CostaPapelDeCena.Rui,
            "Rafa" => CostaPapelDeCena.Rafa, "Varela" => CostaPapelDeCena.Varela,
            _ => CostaPapelDeCena.Nenhum
        };

        public static string Canal(CostaPapelDeCena papel) => "CL2_Identidade_" + papel;
        internal static int Atlas(CostaPapelDeCena papel) => papel switch
        {
            CostaPapelDeCena.Lia => 8, CostaPapelDeCena.Duda => 14, CostaPapelDeCena.Rui => 7,
            CostaPapelDeCena.Rafa => 18, CostaPapelDeCena.Varela => 15, _ => 0
        };

        private static float Rampa(float t)
        {
            t=Math.Clamp(t,0f,1f);
            return t*t*(3f-2f*t);
        }

        public static (float x,float y,float z) Esculpir(CostaPapelDeCena papel,float x,float y,float z)
        {
            // Metros na cabeça, origem entre os olhos. Nunca mexer nos olhos
            // nem no centro da boca; o estreitamento é no maxilar e na têmpora.
            if (papel == CostaPapelDeCena.Nenhum || Math.Abs(x) >= .11f || y is < -.127f or > .118f ||
                z is < -.135f or > .070f) return default;
            var (maxilar,queixo,bochecha,perfil) = papel switch
            {
                CostaPapelDeCena.Lia => (-.145f,-.008f,.007f,-.002f),
                CostaPapelDeCena.Duda => (.145f,.004f,.011f,.004f),
                CostaPapelDeCena.Rui => (.177f,-.006f,-.005f,.007f),
                CostaPapelDeCena.Rafa => (-.085f,.007f,.006f,-.004f),
                CostaPapelDeCena.Varela => (.093f,-.006f,-.007f,.009f),
                _ => (.052f,-.003f,.004f,.0045f)
            };
            float lado=Math.Abs(x);
            float borda=Rampa((.11f-lado)/.032f) * Rampa((z+.132f)/.064f);
            float linha=borda*Rampa((-.035f-y)/.037f)*Rampa((y+.125f)/.027f)*
                Rampa((lado-.016f)/.028f);
            float baseDoQueixo=borda*Rampa((-.089f-y)/.015f)*Rampa((y+.126f)/.025f)*
                Rampa((.061f-lado)/.034f)*Rampa((z+.007f)/.015f);
            float mala=borda*Rampa((lado-.030f)/.027f)*
                Rampa((.036f-Math.Abs(y+.038f))/.021f)*Rampa((z+.029f)/.036f);
            float nariz=borda*Rampa((.022f-lado)/.015f)*
                Rampa((.026f-Math.Abs(y+.027f))/.018f)*Rampa((z-.009f)/.018f);
            return (x*maxilar*linha,queixo*baseDoQueixo,bochecha*mala+perfil*nariz);
        }

        // Variar a reação no tempo da legenda, nunca por FPS nem sorte. As
        // intenções são leitura/acolhimento, curiosidade e preocupação.
        internal static float Pulso(CostaPapelDeCena papel,float progresso,bool ouvindo)
        {
            if (!(progresso>0f && progresso<1f)) return 0f;
            float pico=papel switch
            {
                CostaPapelDeCena.Duda => .32f, CostaPapelDeCena.Lia => .56f,
                CostaPapelDeCena.Rui => .73f, CostaPapelDeCena.Rafa => .44f,
                CostaPapelDeCena.Varela => .63f, _ => .55f
            };
            if (ouvindo) pico=Math.Min(.84f,pico+.07f);
            return Rampa((.27f-Math.Abs(progresso-pico))/.23f);
        }

        internal static float TomDaEscuta(CostaPapelDeCena papel,float fala,float pulso)
        {
            float atitude=papel switch
            {
                CostaPapelDeCena.Duda => .29f, CostaPapelDeCena.Lia => .16f,
                CostaPapelDeCena.Rui => -.12f, CostaPapelDeCena.Rafa => .22f,
                CostaPapelDeCena.Varela => -.36f, _ => .06f
            };
            fala=float.IsFinite(fala)?Math.Clamp(fala,-1f,1f):0f;
            pulso=float.IsFinite(pulso)?Math.Clamp(pulso,0f,1f):0f;
            return Math.Clamp(fala*.46f+atitude*pulso,-.64f,.64f);
        }
    }
}
