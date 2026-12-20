#if UNITY_EDITOR
using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // A presença de uma junta não prova que existam vértices pintados.
        // Verificar a deformação importada, sem depender de câmera ou de áudio.
        private static void TestarRostoReborn(HarborCharacter corpo, CostaNpcReactions reacao)
        {
            foreach (var caminho in new[] { "Harbor/Walker", CostaProtagonista.Recurso })
            {
                var origem = Resources.Load<GameObject>(caminho);
                Require(origem != null, "modelo facial: " + caminho);
                var teste = Object.Instantiate(origem);
                var captura = new Mesh();
                try
                {
                    var pele = teste.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    Require(pele != null && pele.sharedMesh != null, "pele: " + caminho);
                    pele.BakeMesh(captura);
                    Vector3[] baseNeutra = captura.vertices;
                    Require(baseNeutra.Length > 0, "malha neutra: " + caminho);
                    var canais = new System.Collections.Generic.List<string> { CostaCanaisDoRosto.Fala,
                        CostaCanaisDoRosto.Acolher, CostaCanaisDoRosto.Tensao, CostaCanaisDoRosto.Palpebras };
                    if (caminho == CostaProtagonista.Recurso)
                        canais.Add(CostaElencoPrincipal.Canal(CostaPapelDeCena.Calado));
                    else
                        foreach (var papel in new[] { CostaPapelDeCena.Lia, CostaPapelDeCena.Duda, CostaPapelDeCena.Rui,
                            CostaPapelDeCena.Rafa, CostaPapelDeCena.Varela })
                            canais.Add(CostaElencoPrincipal.Canal(papel));
                    foreach (var canal in canais)
                    {
                        int indice = pele.sharedMesh.GetBlendShapeIndex(canal);
                        Require(indice >= 0, caminho + ": canal " + canal);
                        pele.SetBlendShapeWeight(indice, 100f);
                        pele.BakeMesh(captura);
                        Vector3[] pontos = captura.vertices;
                        int alterados = 0;
                        Require(pontos.Length == baseNeutra.Length, caminho + ": topologia do rosto");
                        for (int i = 0; i < pontos.Length; ++i)
                        {
                            float deslocamento = pele.transform.TransformVector(pontos[i] - baseNeutra[i]).magnitude;
                            Require(float.IsFinite(deslocamento) && deslocamento <= .018f, "delta facial válido");
                            if (deslocamento > .0001f) alterados++;
                        }
                        Require(alterados > 8 && alterados < pontos.Length / 3, caminho + ": deformação local " + canal);
                        pele.SetBlendShapeWeight(indice, 0f);
                    }
                }
                finally
                {
                    Object.Destroy(captura);
                    Object.Destroy(teste);
                }
            }

            corpo.Root.gameObject.SetActive(true);
            var rosto = corpo.Root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            int fala = rosto.sharedMesh.GetBlendShapeIndex(CostaCanaisDoRosto.Fala);
            Require(fala >= 0, "canal de voz em morador");
            corpo.Animate(HarborCharacter.Motion.Idle, snap: true);
            corpo.Speak(.8f, -.6f, .5f, corpo.Head.position + corpo.Root.forward, gesticular: false);
            Require(rosto.GetBlendShapeWeight(fala) > 50f, "voz move a malha");
            corpo.LeftForearm.localRotation *= Quaternion.AngleAxis(19f, Vector3.right);
            Quaternion gestoEsquerdo = corpo.LeftForearm.localRotation;
            var saida = new HarborCharacter.SaidaDeFala(corpo);
            saida.Misturar(corpo, 0f, 1f / 60f);
            Require(Quaternion.Angle(gestoEsquerdo, corpo.LeftForearm.localRotation) < .1f,
                "pulo começa no gesto da mão livre, mesmo à esquerda");
            saida.Misturar(corpo, .5f, 1f / 60f);
            Require(rosto.GetBlendShapeWeight(fala) == 0f, "pulo de cena solta a boca");
            corpo.Animate(HarborCharacter.Motion.Idle);
            corpo.Speak(.5f, .4f, .5f, corpo.Head.position + corpo.Root.forward, gesticular: false);
            corpo.Root.gameObject.SetActive(false);
            reacao.ResetForSpawn(55f);
            Require(rosto.GetBlendShapeWeight(fala) == 0f, "reuso do corpo limpa expressão");
        }
    }
}
#endif
