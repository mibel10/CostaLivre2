using System;
using UnityEngine;
using static CostaLivre.CostaText;
using Bolso = CostaLivre.CostaLanternaDeBolso;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Light feixeDaLanternaDeBolso;
        private bool lanternaDeBolsoLigada;
        private float ligouLanternaDeBolsoEm, reverParedeDaLanternaEm, paredeDaLanterna;
        private int slotDaLanternaDeBolso;
        private CostaLedger.Account contaDaLanternaDeBolso;
        private Action acaoLanternaDeBolso;

        private bool ContextoDaLanternaDeBolso => worldReady && enteredRun && IsSinglePlayer &&
            CampanhaPrincipalPausada && secondPlayer == null && !worldLoading && !worldLoadFailed &&
            !blockingWorldLoad && !trocandoSlot && !inMenu && !photoActive && !pausedForFocus && !aplicativoSuspenso &&
            !deathScreen.BlocksGameplay && !CenaLocalIsolada && !AberturaAtiva && !UsandoPlanoSolo &&
            cinematics?.Active != true && !pursuit && wantedLevel == 0 && car == null && !EstouNaLancha &&
            !Mergulhando && !vehicleMotion.Active && player != null && playerModel != null &&
            arsenal?.Armed == false && jobs?.Account != null;

        private bool OrcamentoDaLanternaDeBolso => menu != null &&
            Bolso.Orcamento(menu.StreetLightBudget,menu.PressaoGrafica,menu.MemoriaPressionada);

        private (Action acao,bool ligada) LanternaNoPainelDaMochila()
        {
            if (overlay != FieldOverlay.Bag || !ContextoDaLanternaDeBolso ||
                (!OrcamentoDaLanternaDeBolso && !lanternaDeBolsoLigada)) return default;
            return (acaoLanternaDeBolso ??= AlternarLanternaDeBolso,lanternaDeBolsoLigada);
        }

        private void AlternarLanternaDeBolso()
        {
            if (overlay != FieldOverlay.Bag || !ContextoDaLanternaDeBolso) return;
            if (lanternaDeBolsoLigada)
            {
                ApagarLanternaDeBolso();
                CloseOverlay();
                ShowWorldNotice(L("Pocket flashlight off.", "Lanterna de bolso desligada."));
                return;
            }
            if (!OrcamentoDaLanternaDeBolso) return;
            CloseOverlay();
            lanternaDeBolsoLigada = true;
            ligouLanternaDeBolsoEm = Time.unscaledTime;
            reverParedeDaLanternaEm = ligouLanternaDeBolsoEm;
            paredeDaLanterna = float.PositiveInfinity;
            contaDaLanternaDeBolso = jobs.Account;
            slotDaLanternaDeBolso = CostaSlots.Atual;
            ShowWorldNotice(L("Pocket flashlight on.","Lanterna de bolso ligada."));
        }

        private void ApagarLanternaDeBolso()
        {
            lanternaDeBolsoLigada = false;
            contaDaLanternaDeBolso = null;
            if (feixeDaLanternaDeBolso != null && feixeDaLanternaDeBolso.enabled)
                feixeDaLanternaDeBolso.enabled = false;
        }

        private void AtualizarLanternaDeBolso()
        {
            if (!lanternaDeBolsoLigada) return;
            float agora = Time.unscaledTime;
            float t = agora-ligouLanternaDeBolsoEm;
            if (!ContextoDaLanternaDeBolso ||
                !ReferenceEquals(contaDaLanternaDeBolso,jobs.Account) || CostaSlots.Atual != slotDaLanternaDeBolso)
            {
                ApagarLanternaDeBolso();
                return;
            }
            if (t >= Bolso.Duracao)
            {
                ApagarLanternaDeBolso();
                if (overlay == FieldOverlay.None)
                    ShowWorldNotice(L("Flashlight timed out. Turn it on in your backpack.", "Lanterna apagou pelo tempo. Religue pela mochila."));
                return;
            }
            if (overlay != FieldOverlay.None || Sliding || rollClock > 0f || ParkourActive || !OrcamentoDaLanternaDeBolso)
            {
                if (feixeDaLanternaDeBolso != null && feixeDaLanternaDeBolso.enabled)
                    feixeDaLanternaDeBolso.enabled = false;
                return;
            }
            bool leve = Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ||
                HarborGraphics.PerfilLeveDoLauncher;
            float alcance = Bolso.Alcance(leve);
            Vector3 frente = playerModel.forward;
            Vector3 p = player.transform.position + Vector3.up * (crouching ? .67f : .99f) +
                playerModel.right*.21f + frente*.23f;
            Vector3 d = (frente+Vector3.down*.24f).normalized;
            // Sem sombras novas. O raio central limita o facho junto à parede.
            if (agora >= reverParedeDaLanternaEm)
            {
                reverParedeDaLanternaEm = agora+.10f;
                paredeDaLanterna = Physics.Raycast(p,d,out var hit,alcance,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) ? hit.distance : float.PositiveInfinity;
            }
            if (feixeDaLanternaDeBolso == null)
            {
                var fonte = new GameObject("Lanterna de bolso · facho local");
                fonte.transform.SetParent(transform,false);
                feixeDaLanternaDeBolso = fonte.AddComponent<Light>();
                feixeDaLanternaDeBolso.enabled = false;
                feixeDaLanternaDeBolso.type = LightType.Spot;
                feixeDaLanternaDeBolso.shadows = LightShadows.None;
                feixeDaLanternaDeBolso.color = new Color(.99f,.92f,.77f);
                feixeDaLanternaDeBolso.spotAngle = 47f;
                feixeDaLanternaDeBolso.innerSpotAngle = 17f;
            }
            feixeDaLanternaDeBolso.transform.SetPositionAndRotation(p,Quaternion.LookRotation(d));
            feixeDaLanternaDeBolso.range = Bolso.LimitarPelaParede(alcance,paredeDaLanterna);
            feixeDaLanternaDeBolso.intensity = Bolso.Intensidade(t,leve,CostaTvSettings.ReduzirClaroes);
            feixeDaLanternaDeBolso.enabled = feixeDaLanternaDeBolso.intensity > .001f;
        }
    }
}
