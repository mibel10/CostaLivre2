using UnityEngine;
using static CostaLivre.CostaText;
using Bandeja = CostaLivre.CostaBandejaDoMorro;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Bandeja bandejaDoMorro;
        private CostaApoioDaBandeja apoioDaBandeja;
        private static readonly Vector3 AlturaBandejaNasMaos = new(0f,.98f,.48f);
        private bool BandejaNasMaos => bandejaDoMorro.Ativa && !apoioDaBandeja.Ativo;
        private CostaLedger.Account contaDaBandeja;
        private int slotDaBandeja;
        private Transform visualDaBandeja;
        private readonly GameObject[] coposDaBandeja = new GameObject[Bandeja.Total];
        private string textoDaBandeja;
        private bool portuguesDaBandeja, bandejaAgitouNoAr, alertaDaBandeja;
        private float ultimoTremorDaBandeja;
        private static readonly Vector3 BaseDaBandeja = ComoVetor(Bandeja.Saida);
        private static readonly Vector3 BalcaoDaBandeja = ComoVetor(Bandeja.Destino);
        private static Vector3 ComoVetor((float x, float y, float z) p) => new(p.x, p.y, p.z);

        private bool ContextoDaBandeja => Lazer22Livre && LazerExclusivoDisponivel(LazerAtividade.Bandeja) && !AberturaAtiva && !UsandoPlanoSolo && !photoActive &&
            cinematics?.Active != true && car == null && !usandoJet && !BecoAtivo && !EventoSantaLuzAtivo &&
            !circuitoDoMorro31.Ativo && !mototaxiDaMare.Ativo && !pipasDasVelas.Ativa && !mostrandoRegata &&
            !boliche22.Ativo && !ceu22.Ativo && copaDaMare == null && !pursuit && wantedLevel == 0 &&
            !trocandoSlot && !worldLoadFailed && jobs?.Account != null;
        private Vector3? AlvoDaBandeja
        {
            get
            {
                if (!bandejaDoMorro.Ativa) return null;
                if (apoioDaBandeja.Ativo) return ComoVetor(CostaApoioDaBandeja.Pe(apoioDaBandeja.Indice));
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
            int apoio = bandejaDoMorro.Ativa ? CostaApoioDaBandeja.Perto(pos.x,pos.y,pos.z) : -1;
            if ((!naBanca && apoio < 0 && (!BandejaNasMaos || !PertoDoBalcao(pos))) ||
                !ContextoDaBandeja || !grounded || rollClock > 0 || Sliding) return "";
            if (naBanca && apoioDaBandeja.Ativo) return "";
            if (apoio >= 0 && !arsenal.Armed)
                return apoioDaBandeja.Ativo
                    ? apoioDaBandeja.Indice == apoio ? textoConducao.Acao(usar,L("Pick up your tray","Pegar a bandeja de volta")) : ""
                    : groundVelocity.sqrMagnitude <= .72f ? textoConducao.Acao(usar,L("Rest tray on the ledge","Apoiar bandeja na mureta")) : "";
            if (naBanca)
                return bandejaDoMorro.Ativa
                    ? textoConducao.Acao(usar, L("Put the tray back", "Devolver a bandeja"))
                    : arsenal.Armed ? L("Broth run · Holster your weapon first", "Caldo da Maré · Guarde a arma")
                    : crouching ? textoConducao.Acao(usar,L("Tray practice","Treino da bandeja"))
                    : textoConducao.Acao(usar, L("Carry tray · Crouch to practice", "Pegar bandeja · Agache para treinar"));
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
                    if (apoioDaBandeja.Ativo) return false;
                    EncerrarBandeja();
                    ShowWorldNotice(L("Tray returned.", "Bandeja devolvida."));
                    return true;
                }
                if (arsenal.Armed)
                {
                    ShowWorldNotice(L("Holster your weapon to take the tray.", "Guarde a arma para pegar a bandeja."));
                    return true;
                }
                bool treino = crouching;
                if (!treino && (CostaSlots.SelecaoInsegura || !jobs.PodeAbrirSlot))
                {
                    ShowWorldNotice(L("Confirm a save slot before paid deliveries.", "Confirme um espaço salvo antes de entregar por dinheiro."));
                    return true;
                }
                bandejaDoMorro.Iniciar(treino);
                alertaDaBandeja = false;
                sprintToggled = false;
                contaDaBandeja = jobs.Account;
                slotDaBandeja = CostaSlots.Atual;
                ConstruirBandeja();
                PorBandejaNasMaos();
                AtualizarCoposDaBandeja();
                visualDaBandeja.gameObject.SetActive(true);
                AtualizarTextoDaBandeja();
                ShowWorldNotice(treino ? L("Practice · Carry 4 cups to the lookout, no reward.",
                    "Treino · Leve 4 copos ao mirante, sem recompensa.") :
                    L("Deliver 4 cups to the lookout · Walk, no jumps or sprints.",
                    "Leve 4 copos ao mirante · Caminhe, sem pular nem correr."));
                return true;
            }
            if (bandejaDoMorro.Ativa && UsarApoioDaBandeja(pos)) return true;
            if (!BandejaNasMaos || !PertoDoBalcao(pos)) return false;
            int copos = bandejaDoMorro.Copos;
            bool treinoAtivo = bandejaDoMorro.Treino;
            if (bandejaDoMorro.Entregar(ReceberGorjeta))
            {
                EncerrarBandeja();
                if (treinoAtivo) ShowWorldNotice(L($"Practice complete · {copos}/4 cups", $"Treino concluído · {copos}/4 copos"));
            }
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
            if (apoioDaBandeja.Abandonou(pos.x,pos.y,pos.z,Time.time))
            {
                EncerrarBandeja();
                ShowWorldNotice(L("The tray was returned to the stall.","A bandeja voltou para a banca."));
                return;
            }
            if (!ContextoDaBandeja || arsenal.Armed || !CostaCity.AreaMorroDaMare.Contains(new Vector2(pos.x, pos.z)))
            {
                EncerrarBandeja();
                if (!inMenu && !deathScreen.BlocksGameplay)
                    ShowWorldNotice(L("Broth delivery canceled.", "Entrega do caldo cancelada."));
            }
        }

        private void PassoComBandeja(float dt, Vector3 velocidade, bool impacto)
        {
            if (arsenal.Armed || apoioDaBandeja.Ativo) return;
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
            textoDaBandeja = bandejaDoMorro.Treino
                ? L($"Practice · {bandejaDoMorro.Copos}/4 cups · Lookout", $"Treino · {bandejaDoMorro.Copos}/4 copos · Mirante")
                : L($"Broth run · {bandejaDoMorro.Copos}/4 cups · Lookout", $"Caldo da Maré · {bandejaDoMorro.Copos}/4 copos · Mirante");
            if (alertaDaBandeja) textoDaBandeja += L(" · Slow down"," · Vá devagar");
        }

        private string textoRetiradaDaBandeja;
        private int segundosRetiradaDaBandeja = -1;
        private bool portuguesDaRetiradaDaBandeja;

        private string StatusDaBandeja()
        {
            if (apoioDaBandeja.Ativo)
            {
                int segundos = apoioDaBandeja.SegundosRestantes(Time.time);
                if (segundos != segundosRetiradaDaBandeja || portuguesDaRetiradaDaBandeja != Portuguese)
                {
                    segundosRetiradaDaBandeja = segundos;
                    portuguesDaRetiradaDaBandeja = Portuguese;
                    textoRetiradaDaBandeja = L($"Pick up your tray · {segundos}s left", $"Pegue a bandeja · Restam {segundos}s");
                }
                return textoRetiradaDaBandeja;
            }
            bool alerta = alertaDaBandeja ? bandejaDoMorro.Risco > .50f : bandejaDoMorro.Risco >= .70f;
            if (alerta != alertaDaBandeja || portuguesDaBandeja != Portuguese)
            {
                alertaDaBandeja = alerta;
                AtualizarTextoDaBandeja();
            }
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
                    new(.087f, .054f, .087f), i % 2 == 0 ? new Color(.91f, .84f, .63f) : new Color(.80f,.87f,.80f));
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
            if (!pronta || apoioDaBandeja.Ativo) return;
            float risco = bandejaDoMorro.Risco;
            float tremor = risco == 0f ? 0f : Mathf.Sin(Time.time * 14.5f) * 12f * risco;
            if (ultimoTremorDaBandeja != tremor)
            {
                visualDaBandeja.localRotation = Quaternion.Euler(0f, 0f, tremor);
                ultimoTremorDaBandeja = tremor;
            }
            playerBody.PosaParaBandeja(visualDaBandeja.TransformPoint(new Vector3(-.2f, -.031f, -.055f)),
                visualDaBandeja.TransformPoint(new Vector3(.2f, -.031f, -.055f)));
        }

        private void PorBandejaNasMaos()
        {
            visualDaBandeja.SetParent(playerModel,false);
            visualDaBandeja.localPosition = AlturaBandejaNasMaos;
            visualDaBandeja.localRotation = Quaternion.identity;
            ultimoTremorDaBandeja = 0f;
        }

        private bool UsarApoioDaBandeja(Vector3 p)
        {
            int apoio = CostaApoioDaBandeja.Perto(p.x,p.y,p.z);
            if (apoio < 0 || arsenal.Armed || visualDaBandeja == null) return false;
            if (apoioDaBandeja.Ativo)
            {
                if (apoioDaBandeja.Indice != apoio) return false;
                apoioDaBandeja.Recolher();
                PorBandejaNasMaos();
                sprintToggled = false;
                bandejaDoMorro.PausarAmostra();
                ShowWorldNotice(L("Tray picked up. Continue to the lookout.","Bandeja recolhida. Siga até o mirante."));
                return true;
            }
            if (groundVelocity.sqrMagnitude > .72f) return false;
            apoioDaBandeja.Apoiar(apoio,Time.time);
            bandejaDoMorro.PausarAmostra();
            visualDaBandeja.SetParent(transform,false);
            visualDaBandeja.localPosition = ComoVetor(CostaApoioDaBandeja.Parapeito(apoio)) + Vector3.up*.016f;
            visualDaBandeja.localRotation = Quaternion.identity;
            ShowWorldNotice(L("Tray on the ledge. Come back for it in 55 seconds.",
                "Bandeja apoiada. Volte para buscar em até 55 segundos."));
            return true;
        }

        private void EncerrarBandeja()
        {
            apoioDaBandeja.Recolher();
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
