using UnityEngine;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;
using Alameda = CostaLivre.CostaAlamedaDoMirante;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Transform caminhoDoMirante;
        private float apagarAlamedaEm;
        private CostaLedger.Account contaDaAlameda;
        private int slotDaAlameda;

        private bool AlamedaAcesa => caminhoDoMirante != null && caminhoDoMirante.gameObject.activeSelf;
        private bool ContextoDaAlameda => Lazer22Livre && car == null && !photoActive && !usandoJet &&
            !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot && !worldLoadFailed &&
            !pursuit && wantedLevel == 0 && jobs?.Account != null;

        private bool PodeUsarAlameda(Vector3 p) => Alameda.PertoDaEntrada(p.x, p.y, p.z) &&
            ContextoDaAlameda && grounded && !Sliding && rollClock <= 0f;

        private string DicaAlameda(Vector3 p, string usar) => !PodeUsarAlameda(p) ? "" :
            textoConducao.Acao(usar, AlamedaAcesa
                ? L("Turn off path markers", "Apagar setas do passeio")
                : L("Show the route to the Ferris wheel", "Acender caminho da roda-gigante"));

        private bool UsarAlameda()
        {
            if (!PodeUsarAlameda(player.transform.position)) return false;
            if (AlamedaAcesa)
            {
                EncerrarAlameda();
                return true;
            }
            if (caminhoDoMirante == null) MontarSetasDaAlameda();
            contaDaAlameda = jobs.Account;
            slotDaAlameda = CostaSlots.Atual;
            apagarAlamedaEm = Time.unscaledTime + Alameda.Duracao;
            caminhoDoMirante.gameObject.SetActive(true);
            ShowWorldNotice(L("Follow the yellow arrows to the Ferris wheel.", "Siga as setas amarelas até a roda-gigante."));
            return true;
        }

        private void MontarSetasDaAlameda()
        {
            caminhoDoMirante = new GameObject("Setas do Parque Mirante").transform;
            caminhoDoMirante.SetParent(transform, false);
            // Passeio de pedra de CostaCity.BuildPark: topo y=.0455. Setas sem colisores, luz real ou sombra.
            for (int i = 0; i < Alameda.Total; ++i)
            {
                var de = Alameda.Marco(i);
                var para = Alameda.Marco(i + 1);
                var frente = new Vector3(para.x-de.x, 0f, para.z-de.z).normalized;
                var lateral = new Vector3(frente.z, 0f, -frente.x);
                var ponta = new Vector3(de.x, .062f, de.z);
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    var extremo = ponta - frente * .35f + lateral * (lado * .36f);
                    var braco = harbor.Part(caminhoDoMirante, PrimitiveType.Cube, "Seta do passeio",
                        (ponta+extremo) * .5f, new(.12f, .022f, .55f), new Color(1f, .82f, .22f));
                    braco.transform.localRotation = Quaternion.LookRotation(ponta-extremo);
                    if (braco.TryGetComponent<Renderer>(out var r))
                    {
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                }
            }
        }

        private void AtualizarAlameda()
        {
            if (!AlamedaAcesa) return;
            if (player == null || !ContextoDaAlameda || !ReferenceEquals(contaDaAlameda, jobs.Account) ||
                slotDaAlameda != CostaSlots.Atual || !Alameda.Acesa(Time.unscaledTime, apagarAlamedaEm))
            {
                EncerrarAlameda();
                return;
            }
            Vector3 p = player.transform.position;
            if (grounded && Alameda.Chegou(p.x, p.y, p.z))
            {
                EncerrarAlameda();
                ShowWorldNotice(L("Parque Mirante · Ferris wheel", "Parque Mirante · Roda-gigante"));
            }
            else if (!Alameda.NoPasseio(p.x, p.y, p.z)) EncerrarAlameda();
        }

        private void EncerrarAlameda()
        {
            if (AlamedaAcesa) caminhoDoMirante.gameObject.SetActive(false);
            contaDaAlameda = null;
            apagarAlamedaEm = 0f;
        }
    }
}
