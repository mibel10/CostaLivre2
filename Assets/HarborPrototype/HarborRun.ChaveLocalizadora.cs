using UnityEngine;
using static CostaLivre.CostaText;
using Chave = CostaLivre.CostaChaveLocalizadora;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaVehicle carroSinalizado;
        private CostaLedger.Account contaDoCarroSinalizado;
        private int slotDoCarroSinalizado;
        private float inicioDoCarroSinalizado;

        private bool ContextoDaChaveLocalizadora() =>
            worldReady && enteredRun && IsSinglePlayer && CampanhaPrincipalPausada &&
            secondPlayer == null && !pursuit && wantedLevel == 0 && !worldLoadFailed && !trocandoSlot &&
            !inMenu && !photoActive && !pausedForFocus && !aplicativoSuspenso && !deathScreen.BlocksGameplay &&
            car == null && !vehicleMotion.Active && !EstouNaLancha && !Mergulhando &&
            player != null && jobs?.Account != null;

        private bool BuscarCarroParaChave(int indice,out CostaVehicle alvo)
        {
            alvo = null;
            if (overlay != FieldOverlay.Garage || !ContextoDaChaveLocalizadora() || !CanOpenGarage() ||
                cars == null || (uint)indice >= (uint)cars.Length || !PossuiNaColecao(jobs.Account.ownedVehicles,indice))
                return false;
            CostaVehicle v = cars[indice];
            if (!VeiculoDaChaveDisponivel(v)) return false;
            alvo = v;
            return true;
        }

        private bool VeiculoDaChaveDisponivel(CostaVehicle v)
        {
            if (v?.Root == null || !v.Root.gameObject.activeInHierarchy || v.IsBike || v.Wrecked ||
                v.FuelBurning || v.AcrobaciaPendente) return false;
            Vector3 d = v.Root.position - player.transform.position;
            return Chave.Proximo(d.x,d.y,d.z,v.SignedSpeed);
        }

        private bool SinalizarCarroDaChave(int indice)
        {
            if (!BuscarCarroParaChave(indice,out CostaVehicle alvo)) return false;
            EncerrarChaveLocalizadora();
            CloseOverlay();
            carroSinalizado = alvo;
            contaDoCarroSinalizado = jobs.Account;
            slotDoCarroSinalizado = CostaSlots.Atual;
            inicioDoCarroSinalizado = Time.unscaledTime;
            effects?.PlayAt(CostaEffects.Cue.Lock,alvo.Root.position+Vector3.up*.8f,.43f);
            Vector3 deslocamento = alvo.Root.position - player.transform.position;
            int metros = Mathf.RoundToInt(new Vector2(deslocamento.x, deslocamento.z).magnitude);
            ShowWorldNotice(L($"Car located · About {metros} m away", $"Carro localizado · Cerca de {metros} m"));
            return true;
        }

        private void AtualizarChaveLocalizadora()
        {
            if (carroSinalizado == null) return;
            float t = Time.unscaledTime - inicioDoCarroSinalizado;
            if (!ContextoDaChaveLocalizadora() || overlay != FieldOverlay.None || t >= Chave.Duracao ||
                !ReferenceEquals(contaDoCarroSinalizado,jobs.Account) || CostaSlots.Atual != slotDoCarroSinalizado ||
                !VeiculoDaChaveDisponivel(carroSinalizado))
            {
                EncerrarChaveLocalizadora();
                return;
            }
            carroSinalizado.DefinirLuzDaChave(Chave.Nivel(t,CostaTvSettings.ReduzirClaroes));
        }

        private void EncerrarChaveLocalizadora()
        {
            if (carroSinalizado?.Root != null) carroSinalizado.DefinirLuzDaChave(0);
            carroSinalizado = null;
            contaDoCarroSinalizado = null;
        }
    }
}
