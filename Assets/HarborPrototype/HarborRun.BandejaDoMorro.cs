using UnityEngine;
using static CostaLivre.CostaText;
using Bandeja = CostaLivre.CostaBandejaDoMorro;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Bandeja bandejaDoMorro;
        private CostaLedger.Account contaDaBandeja;
        private int slotDaBandeja;
        private Transform visualDaBandeja;
        private readonly GameObject[] coposDaBandeja = new GameObject[Bandeja.Total];
        private string textoDaBandeja;
        private bool portuguesDaBandeja, bandejaAgitouNoAr;
        private static readonly Vector3 BaseDaBandeja = ComoVetor(Bandeja.Saida);
        private static readonly Vector3 BalcaoDaBandeja = ComoVetor(Bandeja.Destino);
        private static Vector3 ComoVetor((float x, float y, float z) p) => new(p.x, p.y, p.z);

        private bool ContextoDaBandeja => Lazer22Livre && !AberturaAtiva && !UsandoPlanoSolo && !photoActive &&
            cinematics?.Active != true && car == null && !usandoJet && !BecoAtivo && !EventoSantaLuzAtivo &&
            !circuitoDoMorro31.Ativo && !mototaxiDaMare.Ativo && !pipasDasVelas.Ativa && !mostrandoRegata &&
            !boliche22.Ativo && !ceu22.Ativo && copaDaMare == null && !pursuit && wantedLevel == 0 &&
            !trocandoSlot && !worldLoadFailed && jobs?.Account != null;
        private Vector3? AlvoDaBandeja
        {
            get
            {
                if (!bandejaDoMorro.Ativa) return null;
                var p = player.transform.position;
                return ComoVetor(Bandeja.PontoGuia(p.x, p.y, p.z));
            }
        }

        private void MontarPontosDaBandeja()
        {
            Placa("CALDO DA MARÉ", BaseDaBandeja + new Vector3(-1.60f, 1.03f, .5f));
            Placa("ENTREGA DO CALDO", BalcaoDaBandeja + new Vector3(1.50f, 1.03f, .52f));
            void Placa(string placa, Vector3 p)
            {
                harbor.Part(transform, PrimitiveType.Cube, "Suporte " + placa, p - Vector3.up * .43f,
                    new(.095f, .9f, .095f), new Color(.24f, .23f, .20f));
                harbor.Part(transform, PrimitiveType.Cube, "Letreiro " + placa, p,
                    new(1.48f, .37f, .085f), new Color(.19f, .33f, .28f));
                harbor.Sign(placa, p + Vector3.forward * .049f, .074f, new Color(.96f, .91f, .72f), yaw: 180f);
            }
        }

        private bool PertoDaBandeja(Vector3 pos) => Bandeja.Perto(Bandeja.Saida, pos.x, pos.y, pos.z, 1.57f);
        private bool PertoDoBalcao(Vector3 pos) => Bandeja.Perto(Bandeja.Destino, pos.x, pos.y, pos.z, 2.23f);
        private string DicaBandeja(Vector3 pos, string usar)
        {
            bool naBanca = PertoDaBandeja(pos);
            if ((!naBanca && (!bandejaDoMorro.Ativa || !PertoDoBalcao(pos))) ||
                !ContextoDaBandeja || !grounded || rollClock > 0 || Sliding) return "";
            if (naBanca)
                return bandejaDoMorro.Ativa
                    ? textoConducao.Acao(usar, L("Put the tray back", "Devolver a bandeja"))
                    : arsenal.Armed ? L("Broth run · Holster your weapon first", "Caldo da Maré · Guarde a arma")
                    : textoConducao.Acao(usar, L("Carry the broth tray", "Pegar a bandeja de caldo"));
            return textoConducao.Acao(usar, L("Hand over the tray", "Entregar a bandeja"));
        }

        private bool UsarBandeja()
        {
            if (!ContextoDaBandeja || !grounded || rollClock > 0 || Sliding) return false;
            Vector3 pos = player.transform.position;
            if (PertoDaBandeja(pos))
            {
                if (bandejaDoMorro.Ativa)
                {
                    EncerrarBandeja();
                    ShowWorldNotice(L("Tray returned.", "Bandeja devolvida."));
                    return true;
                }
                if (arsenal.Armed)
                {
                    ShowWorldNotice(L("Holster your weapon to take the tray.", "Guarde a arma para pegar a bandeja."));
                    return true;
                }
                bandejaDoMorro.Iniciar();
                sprintToggled = false;
                contaDaBandeja = jobs.Account;
                slotDaBandeja = CostaSlots.Atual;
                ConstruirBandeja();
                AtualizarCoposDaBandeja();
                visualDaBandeja.gameObject.SetActive(true);
                AtualizarTextoDaBandeja();
                ShowWorldNotice(L("Deliver 4 cups to the lookout · Walk, no jumps or sprints.",
                    "Leve 4 copos ao mirante · Caminhe, sem pular nem correr."));
                return true;
            }
            if (!bandejaDoMorro.Ativa || !PertoDoBalcao(pos)) return false;
            int copos = bandejaDoMorro.Copos;
            if (bandejaDoMorro.Entregar(ReceberGorjeta)) EncerrarBandeja();
            return true;

            bool ReceberGorjeta(int premio) => TryRewardWorldActivity(premio,
                L($"Broth delivered · {copos}/4 cups · +{Money(premio)}",
                    $"Caldo entregue · {copos}/4 copos · +{Money(premio)}"));
        }

        private void AtualizarBandejaDoMorro()
        {
            if (!bandejaDoMorro.Ativa) return;
            if (trocandoSlot || worldLoading || blockingWorldLoad || !enteredRun ||
                !ReferenceEquals(contaDaBandeja, jobs?.Account) || slotDaBandeja != CostaSlots.Atual)
            { EncerrarBandeja(); return; }
            if ((inMenu && pauseMenu) || photoActive || pausedForFocus || aplicativoSuspenso || overlay == FieldOverlay.Map)
            { bandejaDoMorro.PausarAmostra(); return; }
            var pos = player.transform.position;
            if (!ContextoDaBandeja || arsenal.Armed || !CostaCity.AreaMorroDaMare.Contains(new Vector2(pos.x, pos.z)))
            {
                EncerrarBandeja();
                if (!inMenu && !deathScreen.BlocksGameplay)
                    ShowWorldNotice(L("Broth delivery canceled.", "Entrega do caldo cancelada."));
            }
        }

        private void PassoComBandeja(float dt, Vector3 velocidade, bool impacto)
        {
            if (arsenal.Armed) return;
            // O ápice da mesma trajetória não pode transformar um salto em dois impactos.
            if (grounded) bandejaAgitouNoAr = false;
            else if (Mathf.Abs(verticalSpeed) > 2.5f) bandejaAgitouNoAr = true;
            var resp = bandejaDoMorro.Avancar(dt, velocidade.x, velocidade.z, impacto || bandejaAgitouNoAr);
            if (resp == Bandeja.Desfecho.Acabou)
            {
                EncerrarBandeja();
                ShowWorldNotice(L("All the broth spilled. Grab a new tray at the stall.",
                    "O caldo derramou todo. Pegue outra bandeja na banca."));
            }
            else if (resp == Bandeja.Desfecho.Derramou)
            {
                AtualizarCoposDaBandeja();
                AtualizarTextoDaBandeja();
                ShowWorldNotice(L("A cup spilled · Slow down", "Derramou um copo · Vá mais devagar"));
            }
        }

        private void AtualizarTextoDaBandeja()
        {
            portuguesDaBandeja = Portuguese;
            textoDaBandeja = L($"Broth run · {bandejaDoMorro.Copos}/4 cups · Lookout",
                $"Caldo da Maré · {bandejaDoMorro.Copos}/4 copos · Mirante");
        }

        private string StatusDaBandeja()
        {
            if (portuguesDaBandeja != Portuguese) AtualizarTextoDaBandeja();
            return textoDaBandeja;
        }

        private void ConstruirBandeja()
        {
            if (visualDaBandeja != null) return;
            visualDaBandeja = new GameObject("Bandeja do Morro").transform;
            visualDaBandeja.SetParent(playerModel, false);
            visualDaBandeja.localPosition = new Vector3(0f, .98f, .48f);
            harbor.Part(visualDaBandeja, PrimitiveType.Cube, "Madeira da bandeja", Vector3.zero,
                new(.52f, .032f, .28f), new Color(.39f, .238f, .143f));
            for (int i = 0; i < coposDaBandeja.Length; i++)
            {
                Vector3 p = new((i % 2 - .5f) * .205f, .061f, (i / 2 - .5f) * .12f);
                coposDaBandeja[i] = harbor.Part(visualDaBandeja, PrimitiveType.Cylinder, "Copo de caldo", p,
                    new(.087f, .054f, .087f), new Color(.91f, .84f, .63f));
            }
        }

        private void AtualizarCoposDaBandeja()
        {
            for (int i = 0; i < coposDaBandeja.Length; i++) coposDaBandeja[i].SetActive(i < bandejaDoMorro.Copos);
        }

        private void ApresentarBandeja()
        {
            if (visualDaBandeja == null || !bandejaDoMorro.Ativa) return;
            bool pronta = !inMenu && overlay == FieldOverlay.None && !photoActive && !pausedForFocus &&
                !aplicativoSuspenso && !arsenal.Armed && !deathScreen.BlocksGameplay && car == null;
            if (visualDaBandeja.gameObject.activeSelf != pronta) visualDaBandeja.gameObject.SetActive(pronta);
            if (!pronta) return;
            float tremor = Mathf.Sin(Time.time * 14.5f) * 12f * bandejaDoMorro.Risco;
            visualDaBandeja.localRotation = Quaternion.Euler(0f, 0f, tremor);
            playerBody.PosaParaBandeja(visualDaBandeja.TransformPoint(new Vector3(-.2f, -.031f, -.055f)),
                visualDaBandeja.TransformPoint(new Vector3(.2f, -.031f, -.055f)));
        }

        private void EncerrarBandeja()
        {
            bandejaDoMorro.Cancelar();
            contaDaBandeja = null;
            bandejaAgitouNoAr = false;
            if (visualDaBandeja != null) visualDaBandeja.gameObject.SetActive(false);
        }
    }

    internal sealed partial class HarborCharacter
    {
        internal void PosaParaBandeja(Vector3 esquerda, Vector3 direita)
        {
            AlignArm(leftShoulder, leftElbow, leftHand, esquerda, -Root.right);
            AlignArm(rightShoulder, rightElbow, rightHand, direita, Root.right);
        }
    }
}
