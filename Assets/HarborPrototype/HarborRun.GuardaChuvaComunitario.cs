using UnityEngine;
using static CostaLivre.CostaText;
using GuardaChuva = CostaLivre.CostaGuardaChuvaComunitario;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Pórtico do Sol, Varanda Costa Rosa, Terraço das Palmas. Reusar os
        // abrigos reais, com banco, cobertura e passagem na calçada.
        private static readonly int[] AbrigosDoGuardaChuva = { 6, 7, 8 };
        private static readonly Vector3[] PontosDoGuardaChuva = MontarPontosDoGuardaChuva();
        private GuardaChuva guardaChuvaComunitario;
        private CostaLedger.Account contaDoGuardaChuva;
        private int slotDoGuardaChuva;
        private Transform visualDoGuardaChuva, suportesDoGuardaChuva;
        private Transform coberturaDoGuardaChuva;

        private static Vector3[] MontarPontosDoGuardaChuva()
        {
            var pontos = new Vector3[AbrigosDoGuardaChuva.Length];
            for (int i = 0; i < pontos.Length; i++)
            {
                var local = CostaCity.MarcosRemakeLigacoes[AbrigosDoGuardaChuva[i]];
                // A boca do abrigo fica para a calçada; não sobre o banco.
                pontos[i] = local.Abrigo + new Vector3(-local.Lado * .48f, 0f, 1.38f);
            }
            return pontos;
        }

        private void AtualizarSuportesDosGuardaChuvas()
        {
            if (player == null || !worldReady) return;
            Vector3 pos = player.transform.position;
            bool perto = pos.z is >= 580f and <= 669f && pos.x is >= -62f and <= 3f;
            bool mostrar = perto && IsSinglePlayer && !inMenu && secondPlayer == null &&
                CampanhaPrincipalPausada && suspendedCampaign == null && !worldLoading && !trocandoSlot && !worldLoadFailed;
            if (suportesDoGuardaChuva == null)
            {
                if (mostrar) MontarSuportesDosGuardaChuvas();
            }
            else if (suportesDoGuardaChuva.gameObject.activeSelf != mostrar)
                suportesDoGuardaChuva.gameObject.SetActive(mostrar);
        }

        private void MontarSuportesDosGuardaChuvas()
        {
            suportesDoGuardaChuva = new GameObject("Cestos de guarda-chuvas do passeio").transform;
            suportesDoGuardaChuva.SetParent(transform, false);
            for (int i = 0; i < PontosDoGuardaChuva.Length; i++)
            {
                var local = CostaCity.MarcosRemakeLigacoes[AbrigosDoGuardaChuva[i]];
                Vector3 p = PontosDoGuardaChuva[i] + new Vector3(local.Lado * .78f, 0f, .34f);
                var tinta = new Color(.25f, .44f, .51f);
                harbor.Part(suportesDoGuardaChuva, PrimitiveType.Cylinder, "Cesto comunitário de guarda-chuvas", p + Vector3.up * .24f,
                    new(.36f, .24f, .36f), tinta);
                for (int j = 0; j < 2; j++)
                {
                    var prumo = harbor.Part(suportesDoGuardaChuva, PrimitiveType.Capsule, "Guarda-chuva dobrado no abrigo",
                        p + new Vector3((j - .5f) * .12f, .59f, 0f),
                        new(.074f, .35f, .074f), j == 0 ? new Color(.43f, .76f, .81f) : new Color(.95f, .71f, .32f));
                    prumo.transform.rotation = Quaternion.Euler(0f, 0f, j == 0 ? 8f : -8f);
                }
            }
        }

        private static int SuporteDoGuardaChuva(Vector3 pos)
        {
            if (pos.z < 600f || pos.z > 649f || pos.x < -43f || pos.x > -17f || Mathf.Abs(pos.y) > .80f) return -1;
            for (int i = 0; i < PontosDoGuardaChuva.Length; i++)
                if ((pos - PontosDoGuardaChuva[i]).sqrMagnitude <= 1.42f * 1.42f) return i;
            return -1;
        }

        private bool PodeUsarSuporteDoGuardaChuva => Lazer22Livre && car == null && grounded && !Sliding &&
            rollClock <= 0f && !AberturaAtiva && !photoActive && suspendedCampaign == null && !pursuit && wantedLevel == 0 &&
            !BecoAtivo && !EventoSantaLuzAtivo && !circuitoDoMorro31.Ativo && !mototaxiDaMare.Ativo &&
            !pipasDasVelas.Ativa && !bandejaDoMorro.Ativa && !carrilhaoDaBrisa.Ativo &&
            !despachoDeCalado.Ativo && !mostrandoRegata && copaDaMare == null &&
            !ceu22.Ativo && !boliche22.Ativo && !usandoJet && jobs?.Account != null;

        private string DicaGuardaChuva(Vector3 pos, string usar)
        {
            int abrigo = SuporteDoGuardaChuva(pos);
            if (abrigo < 0 || !PodeUsarSuporteDoGuardaChuva) return "";
            if (guardaChuvaComunitario.Emprestado)
                return textoConducao.Acao(usar, L("Return the community umbrella", "Devolver o guarda-chuva"));
            return GuardaChuva.PodeEmprestar(climaDosMoradores.RainAt(PontosDoGuardaChuva[abrigo]))
                ? textoConducao.Acao(usar, L("Borrow a community umbrella", "Pegar guarda-chuva emprestado"))
                : "";
        }

        private bool UsarGuardaChuva()
        {
            Vector3 p = player.transform.position;
            int abrigo = SuporteDoGuardaChuva(p);
            if (abrigo < 0 || !PodeUsarSuporteDoGuardaChuva) return false;
            if (guardaChuvaComunitario.Emprestado)
            {
                RecolherGuardaChuva();
                ShowWorldNotice(L("Umbrella returned. Thanks!", "Guarda-chuva devolvido. Valeu!"));
                return true;
            }
            if (!guardaChuvaComunitario.Emprestar(climaDosMoradores.RainAt(PontosDoGuardaChuva[abrigo]))) return false;
            contaDoGuardaChuva = jobs.Account;
            slotDoGuardaChuva = CostaSlots.Atual;
            MontarGuardaChuvaNaMao();
            ShowWorldNotice(L("Borrowed umbrella · Opens in the rain. Return it at any shelter with a basket.",
                "Guarda-chuva emprestado · Abre na chuva. Devolva em qualquer abrigo com cesto."));
            return true;
        }

        private void MontarGuardaChuvaNaMao()
        {
            if (visualDoGuardaChuva != null) return;
            visualDoGuardaChuva = new GameObject("Guarda-chuva comunitário").transform;
            visualDoGuardaChuva.SetParent(playerModel, false);
            visualDoGuardaChuva.localPosition = new(.24f, 1.12f, .29f);
            var tinta = new Color(.12f, .36f, .49f);
            var lona = new Color(.26f, .65f, .76f);
            Color ferro = new(.19f, .27f, .28f);
            harbor.Part(visualDoGuardaChuva, PrimitiveType.Cylinder, "Haste de chuva", Vector3.up * .39f,
                new(.036f, .48f, .036f), ferro);
            harbor.Part(visualDoGuardaChuva, PrimitiveType.Capsule, "Empunhadura", Vector3.down * .071f,
                new(.075f, .085f, .075f), ferro);
            coberturaDoGuardaChuva = harbor.Part(visualDoGuardaChuva, PrimitiveType.Sphere, "Cobertura do guarda-chuva",
                Vector3.up * .86f, new(1.38f, .34f, 1.38f), lona, finish: HarborBlockout.Finish.Tecido).transform;
            harbor.Part(visualDoGuardaChuva, PrimitiveType.Cylinder, "Coroa da lona", Vector3.up * 1.014f,
                new(.075f, .033f, .075f), tinta);
            visualDoGuardaChuva.gameObject.SetActive(false);
        }

        private void AtualizarGuardaChuva()
        {
            if (!guardaChuvaComunitario.Emprestado) return;
            if (!IsSinglePlayer || !CampanhaPrincipalPausada || !enteredRun || secondPlayer != null || suspendedCampaign != null ||
                trocandoSlot || worldLoading || worldLoadFailed || !ReferenceEquals(contaDoGuardaChuva, jobs?.Account) ||
                slotDoGuardaChuva != CostaSlots.Atual)
            { RecolherGuardaChuva(); return; }

            bool podeAbrir = !inMenu && overlay == FieldOverlay.None && !photoActive && !pausedForFocus &&
                !aplicativoSuspenso && Time.timeScale > 0f && !deathScreen.BlocksGameplay && cinematics?.Active != true &&
                !vehicleMotion.Active && car == null && CurrentSeat < 0 && CurrentLift < 0 && !EstouNaLancha &&
                !Mergulhando && !usandoJet && grounded && !Sliding && !ParkourActive && rollClock <= 0f &&
                knockbackTimer <= 0f && !arsenal.Armed && !bandejaDoMorro.Ativa && copaDaMare == null &&
                !mostrandoRegata && !boliche22.Ativo && !ceu22.Ativo && football == null && minigames?.BlocksWorld != true;
            float abrigo = atmosphere != null ? atmosphere.AbrigoDaChuva : 0f;
            float chuva = podeAbrir ? climaDosMoradores.RainAt(player.transform.position) : 0f;
            guardaChuvaComunitario.Atualizar(chuva, abrigo, podeAbrir, Time.deltaTime);
            bool mostrar = podeAbrir && guardaChuvaComunitario.Aberto;
            if (visualDoGuardaChuva.gameObject.activeSelf != mostrar) visualDoGuardaChuva.gameObject.SetActive(mostrar);
            if (!mostrar) return;
            coberturaDoGuardaChuva.localRotation = Quaternion.Euler(4f, 0f, 5f * Mathf.Sin(Time.time * 2.75f));
            playerBody.PosaParaGuardaChuva(visualDoGuardaChuva.position);
        }

        private float ProtecaoDaLenteP1 => guardaChuvaComunitario.Emprestado && IsSinglePlayer &&
            secondPlayer == null && suspendedCampaign == null && !photoActive && !inMenu &&
            !trocandoSlot && !aplicativoSuspenso && !pausedForFocus &&
            car == null && !EstouNaLancha && !usandoJet && !Mergulhando && !vehicleMotion.Active
            ? guardaChuvaComunitario.Protecao : 0f;

        private void DobrarGuardaChuva()
        {
            guardaChuvaComunitario.Dobrar();
            if (visualDoGuardaChuva != null) visualDoGuardaChuva.gameObject.SetActive(false);
        }

        private void RecolherGuardaChuva()
        {
            DobrarGuardaChuva();
            guardaChuvaComunitario.Devolver();
            contaDoGuardaChuva = null;
        }
    }

    internal sealed partial class HarborCharacter
    {
        internal void PosaParaGuardaChuva(Vector3 mao) =>
            AlignArm(rightShoulder, rightElbow, rightHand, mao, Root.right);
    }
}
