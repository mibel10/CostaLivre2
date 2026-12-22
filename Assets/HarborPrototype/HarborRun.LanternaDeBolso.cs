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
        private float tempoDaLanterna, reverParedeDaLanternaEm, paredeDaLanterna;
        private bool economiaDaLanterna, poseDaLanternaValida;
        private Vector3 ultimoPDaLanterna, ultimoDDaLanterna;
        private Vector3 origemDaSondaDaLanterna, direcaoDaSondaDaLanterna;
        private float alcanceDaSondaDaLanterna;
        private float ultimoAlcanceDaLanterna = float.NaN, ultimaIntensidadeDaLanterna = float.NaN;
        private bool? ultimaEconomiaDaLanterna;
        private int slotDaLanternaDeBolso;
        private CostaLedger.Account contaDaLanternaDeBolso;
        private Action acaoLanternaDeBolso, acaoEconomicaDaLanterna;

        private bool ContextoDaLanternaDeBolso => worldReady && enteredRun && IsSinglePlayer &&
            CampanhaPrincipalPausada && secondPlayer == null && !worldLoading && !worldLoadFailed &&
            !blockingWorldLoad && !trocandoSlot && !inMenu && !photoActive && !pausedForFocus && !aplicativoSuspenso &&
            !deathScreen.BlocksGameplay && !CenaLocalIsolada && !AberturaAtiva && !UsandoPlanoSolo &&
            cinematics?.Active != true && !pursuit && wantedLevel == 0 && car == null && !EstouNaLancha &&
            !Mergulhando && !vehicleMotion.Active && player != null && playerModel != null &&
            arsenal?.Armed == false && jobs?.Account != null;

        private bool OrcamentoDaLanternaDeBolso => menu != null &&
            Bolso.Orcamento(menu.StreetLightBudget,menu.PressaoGrafica,menu.MemoriaPressionada);

        private (Action acao,bool ligada,Action economica) LanternaNoPainelDaMochila()
        {
            if (overlay != FieldOverlay.Bag || !ContextoDaLanternaDeBolso ||
                (!OrcamentoDaLanternaDeBolso && !lanternaDeBolsoLigada)) return default;
            return (acaoLanternaDeBolso ??= AlternarLanternaDeBolso,lanternaDeBolsoLigada,
                lanternaDeBolsoLigada ? null : acaoEconomicaDaLanterna ??= LigarLanternaEconomica);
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
            LigarLanternaDeBolso(false);
        }

        private void LigarLanternaEconomica() => LigarLanternaDeBolso(true);
        private void LigarLanternaDeBolso(bool economia)
        {
            if (overlay != FieldOverlay.Bag || !ContextoDaLanternaDeBolso || lanternaDeBolsoLigada || !OrcamentoDaLanternaDeBolso) return;
            CloseOverlay();
            lanternaDeBolsoLigada = true;
            economiaDaLanterna = economia;
            tempoDaLanterna = 0f;
            reverParedeDaLanternaEm = Time.unscaledTime;
            paredeDaLanterna = float.PositiveInfinity;
            contaDaLanternaDeBolso = jobs.Account;
            slotDaLanternaDeBolso = CostaSlots.Atual;
            ShowWorldNotice(economia ? L("Economy light · 150 seconds of use", "Lanterna econômica · 150 segundos de uso") :
                L("Pocket flashlight on · 95 seconds of use","Lanterna ligada · 95 segundos de uso"));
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
            if (!ContextoDaLanternaDeBolso ||
                !ReferenceEquals(contaDaLanternaDeBolso,jobs.Account) || CostaSlots.Atual != slotDaLanternaDeBolso)
            {
                ApagarLanternaDeBolso();
                return;
            }
            if (overlay != FieldOverlay.None || Sliding || rollClock > 0f || ParkourActive || !OrcamentoDaLanternaDeBolso)
            {
                if (feixeDaLanternaDeBolso != null && feixeDaLanternaDeBolso.enabled)
                    feixeDaLanternaDeBolso.enabled = false;
                return;
            }
            tempoDaLanterna = Bolso.Consumir(tempoDaLanterna, Time.unscaledDeltaTime, true, economiaDaLanterna);
            float t = tempoDaLanterna;
            if (t >= Bolso.DuracaoAtual(economiaDaLanterna))
            {
                ApagarLanternaDeBolso();
                ShowWorldNotice(L("Flashlight timed out. Turn it on in your backpack.", "Lanterna apagou pelo tempo. Religue pela mochila."));
                return;
            }
            bool leve = Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ||
                HarborGraphics.PerfilLeveDoLauncher;
            float alcance = Bolso.Alcance(leve,economiaDaLanterna);
            Vector3 frente = playerModel.forward;
            Vector3 p = player.transform.position + Vector3.up * (crouching ? .67f : .99f) +
                playerModel.right*.21f + frente*.23f;
            Vector3 d = (frente+Vector3.down*.24f).normalized;
            // Sem sombras novas. O raio central limita o facho junto à parede.
            if (agora >= reverParedeDaLanternaEm ||
                (p - origemDaSondaDaLanterna).sqrMagnitude > .64f ||
                Vector3.Dot(d, direcaoDaSondaDaLanterna) < .94f || alcance != alcanceDaSondaDaLanterna)
            {
                reverParedeDaLanternaEm = agora+.10f;
                origemDaSondaDaLanterna = p;
                direcaoDaSondaDaLanterna = d;
                alcanceDaSondaDaLanterna = alcance;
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
                poseDaLanternaValida = false;
                ultimoAlcanceDaLanterna = ultimaIntensidadeDaLanterna = float.NaN;
                ultimaEconomiaDaLanterna = null;
            }
            if (!poseDaLanternaValida || !p.Equals(ultimoPDaLanterna) || !d.Equals(ultimoDDaLanterna))
            {
                feixeDaLanternaDeBolso.transform.SetPositionAndRotation(p,Quaternion.LookRotation(d));
                ultimoPDaLanterna = p;
                ultimoDDaLanterna = d;
                poseDaLanternaValida = true;
            }
            if (ultimaEconomiaDaLanterna != economiaDaLanterna)
            {
                feixeDaLanternaDeBolso.color = economiaDaLanterna ? new Color(.89f,.92f,.96f) : new Color(.99f,.92f,.77f);
                ultimaEconomiaDaLanterna = economiaDaLanterna;
            }
            float faixa = Bolso.LimitarPelaParede(alcance,paredeDaLanterna);
            float intensidade = Bolso.Intensidade(t,leve,CostaTvSettings.ReduzirClaroes,economiaDaLanterna);
            if (faixa != ultimoAlcanceDaLanterna) feixeDaLanternaDeBolso.range = ultimoAlcanceDaLanterna = faixa;
            if (intensidade != ultimaIntensidadeDaLanterna) feixeDaLanternaDeBolso.intensity = ultimaIntensidadeDaLanterna = intensidade;
            bool acesa = intensidade > .001f;
            if (feixeDaLanternaDeBolso.enabled != acesa) feixeDaLanternaDeBolso.enabled = acesa;
        }
    }
}
