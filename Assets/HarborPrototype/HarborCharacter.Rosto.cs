using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        private readonly struct CanaisFaciais
        {
            private readonly SkinnedMeshRenderer pele;
            private readonly int fala, acolher, tensao, palpebras;

            internal CanaisFaciais(SkinnedMeshRenderer renderer)
            {
                pele = renderer;
                Mesh malha = renderer != null ? renderer.sharedMesh : null;
                fala = malha != null ? malha.GetBlendShapeIndex(CostaCanaisDoRosto.Fala) : -1;
                acolher = malha != null ? malha.GetBlendShapeIndex(CostaCanaisDoRosto.Acolher) : -1;
                tensao = malha != null ? malha.GetBlendShapeIndex(CostaCanaisDoRosto.Tensao) : -1;
                palpebras = malha != null ? malha.GetBlendShapeIndex(CostaCanaisDoRosto.Palpebras) : -1;
            }

            internal bool TemFala => fala >= 0 && pele != null;

            internal void Aplicar(in CostaExpressao anterior, in CostaExpressao atual)
            {
                if (pele == null) return;
                if (fala >= 0 && anterior.Boca != atual.Boca)
                    pele.SetBlendShapeWeight(fala, 100f * atual.Boca);
                if (acolher >= 0 && anterior.Acolher != atual.Acolher)
                    pele.SetBlendShapeWeight(acolher, 100f * atual.Acolher);
                if (tensao >= 0 && anterior.Tensao != atual.Tensao)
                    pele.SetBlendShapeWeight(tensao, 100f * atual.Tensao);
                if (palpebras >= 0 && anterior.Palpebras != atual.Palpebras)
                    pele.SetBlendShapeWeight(palpebras, 100f * atual.Palpebras);
            }
        }

        internal CostaPapelDeCena PapelDeCena { get; private set; }
        internal CostaExpressao RostoDaFala => ultimaExpressao;

        internal void AssinarRosto(CostaPapelDeCena papel)
        {
            if (papel == CostaPapelDeCena.Nenhum || PapelDeCena != CostaPapelDeCena.Nenhum) return;
            PapelDeCena = papel;
            SkinnedMeshRenderer malha = papel == CostaPapelDeCena.Calado ? protagonista :
                (skinRenderers.Length == 1 ? skinRenderers[0] : null);
            if (malha == null || malha.sharedMesh == null) return;
            int canal = malha.sharedMesh.GetBlendShapeIndex(CostaElencoPrincipal.Canal(papel));
            if (canal >= 0) malha.SetBlendShapeWeight(canal, 100f);
        }

        internal void DissolverRostoDaCena(in CostaExpressao rosto)
        {
            AtualizarRosto(rosto);
            if (jaw != null) jaw.localRotation = jawRest;
        }

        private readonly CanaisFaciais rostoBase, rostoAlternativo;
        private CostaExpressao ultimaExpressao;
        private uint amostraDaFala;
        private CanaisFaciais Rosto => protagonista != null && protagonista.enabled ? rostoAlternativo : rostoBase;

        private void AtualizarRosto(in CostaExpressao nova)
        {
            Rosto.Aplicar(ultimaExpressao, nova);
            ultimaExpressao = nova;
        }

        // Capturar uma vez, não interpolar a partir da saída anterior. Assim a
        // mesma curva da câmera termina a fala também em telas de 30 ou 120 Hz.
        internal readonly struct SaidaDeFala
        {
            private readonly Quaternion cabeca, tronco, ombro, cotovelo, mao, mandibula, olhoE, olhoD;
            // O contato usa a mão livre quando a direita segura um adereço.
            private readonly Quaternion ombroE, cotoveloE, maoE;
            private readonly CostaExpressao expressao;

            private static Quaternion Giro(Transform t) => t != null ? t.localRotation : Quaternion.identity;

            internal SaidaDeFala(HarborCharacter ator)
            {
                cabeca = Giro(ator.Head);
                tronco = Giro(ator.Chest);
                ombro = Giro(ator.rightShoulder);
                cotovelo = Giro(ator.rightElbow);
                mao = Giro(ator.rightHand);
                ombroE = Giro(ator.leftShoulder);
                cotoveloE = Giro(ator.leftElbow);
                maoE = Giro(ator.leftHand);
                mandibula = Giro(ator.jaw);
                olhoE = Giro(ator.leftEye);
                olhoD = Giro(ator.rightEye);
                expressao = ator.ultimaExpressao;
            }

            internal void Misturar(HarborCharacter ator, float t, float dt)
            {
                uint anterior = ator.AmostraVisual;
                ator.Animate(Motion.Idle, tempoAmostrado: dt);
                if (anterior == ator.AmostraVisual) return;
                ator.Head.localRotation = Quaternion.Slerp(cabeca, ator.Head.localRotation, t);
                ator.Chest.localRotation = Quaternion.Slerp(tronco, ator.Chest.localRotation, t);
                ator.rightShoulder.localRotation = Quaternion.Slerp(ombro, ator.rightShoulder.localRotation, t);
                ator.rightElbow.localRotation = Quaternion.Slerp(cotovelo, ator.rightElbow.localRotation, t);
                ator.rightHand.localRotation = Quaternion.Slerp(mao, ator.rightHand.localRotation, t);
                ator.leftShoulder.localRotation = Quaternion.Slerp(ombroE, ator.leftShoulder.localRotation, t);
                ator.leftElbow.localRotation = Quaternion.Slerp(cotoveloE, ator.leftElbow.localRotation, t);
                ator.leftHand.localRotation = Quaternion.Slerp(maoE, ator.leftHand.localRotation, t);
                if (ator.jaw != null)
                    ator.jaw.localRotation = Quaternion.Slerp(mandibula, ator.jawRest, Mathf.Min(1f, t * 5f));
                if (ator.leftEye != null) ator.leftEye.localRotation = Quaternion.Slerp(olhoE, ator.leftEyeRest, t);
                if (ator.rightEye != null) ator.rightEye.localRotation = Quaternion.Slerp(olhoD, ator.rightEyeRest, t);
                ator.AtualizarRosto(expressao.Soltar(t));
                if (ator.dobras != null) ator.AtualizarDobras();
            }
        }
    }
}
