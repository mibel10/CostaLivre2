using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Uma unidade = um metro. A mesma referência da cápsula de HarborRun define
    // as proporções arquitetônicas; a altura do avatar animado pode variar.
    internal static class CostaEscalaHumana
    {
        internal const float Altura = 1.80f;
        internal const float Parapeito = Altura * .60f;
        internal const float VaoDaPorta = Altura + .32f;
        internal const float SobToldo = Altura + .72f;
        internal const float Assento = Altura * .25f;
    }

    internal sealed partial class CostaCity
    {
    }
}

