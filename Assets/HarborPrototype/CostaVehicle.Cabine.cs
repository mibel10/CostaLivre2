using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        internal Material VidroProximoDoTrafego() =>
            SolidMaterial(new Color(.13f, .22f, .25f, .31f), Finish.VidroTransparente);
    }

    internal sealed partial class CostaVehicle
    {
        private Material vidroDistante, vidroProximo;
        private bool trafegoVisivel;
        private ShadowCastingMode sombraOriginal;
        private bool recebeSombra;
        private bool portasDaOrla;
        private Vector4 janelas = Vector4.zero;
        private static readonly int JanelasDaPorta = Shader.PropertyToID("_CostaJanelas");

        private void RecolherJanela(int indice, float abertura)
        {
            if (!portasDaOrla || glassRenderers == null) return;
            float baixa = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .46f, abertura));
            if (janelas[indice] == baixa) return;
            janelas[indice] = baixa;
            foreach (var vidro in glassRenderers)
            {
                if (vidro == null) continue;
                vidro.GetPropertyBlock(paintBlock);
                paintBlock.SetVector(JanelasDaPorta, janelas);
                vidro.SetPropertyBlock(paintBlock);
            }
            paintBlock.Clear();
        }

    }
}
