using UnityEngine;
using static CostaLivre.CostaText;
using Chave = CostaLivre.CostaChaveLocalizadora;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaVehicle carroSinalizado, carroComSinalDeParada;
        private CostaLedger.Account contaDoSinalDeParada;
        private int slotDoSinalDeParada;
        private float inicioDoSinalDeParada;

        private bool ContextoSinalDeParada =>
            Lazer22Livre && car == null && player != null && jobs?.Account != null && grounded &&
            !photoActive && !usandoJet && !trocandoSlot && !worldLoadFailed && !pursuit && wantedLevel == 0 &&
            !Sliding && rollClock <= 0f && cars != null;

        private bool PodeSinalizarNaRua(CostaVehicle v)
        {
            if (v?.Root == null || !v.Root.gameObject.activeInHierarchy || v.IsBike ||
                v.Wrecked || v.FuelBurning || v.AcrobaciaPendente || v == RebocadoGuinchoRealSolo ||
                !CostaSinalDeParada.Parado(v.SignedSpeed)) return false;
            int i = System.Array.IndexOf(cars, v);
            return CostaPostosVeiculares.Civil(i) && PossuiNaColecao(jobs.Account.OwnedVehiclesMask, i);
        }

        private bool DoLadoParaSinalizar(CostaVehicle v, Vector3 pos)
        {
            if (!ContextoSinalDeParada || !PodeSinalizarNaRua(v)) return false;
            Vector3 d = v.Root.InverseTransformPoint(pos);
            return CostaSinalDeParada.AoLado(d.x, d.y, d.z, v.MeiasDimensoes.x + .015f, v.BodyLength);
        }

        private bool UsarSinalDeParada(CostaVehicle v)
        {
            if (!crouching || !DoLadoParaSinalizar(v, player.transform.position)) return false;
            bool ligando = v != carroComSinalDeParada;
            EncerrarSinalDeParada();
            if (ligando)
            {
                carroComSinalDeParada = v;
                contaDoSinalDeParada = jobs.Account;
                slotDoSinalDeParada = CostaSlots.Atual;
                inicioDoSinalDeParada = Time.unscaledTime;
                AtualizarSinalDeParada();
            }
            ShowWorldNotice(ligando ? L("Parking warning on", "Sinal de parada ligado") :
                L("Parking warning off", "Sinal de parada apagado"));
            return true;
        }

        private void AtualizarSinalDeParada()
        {
            if (carroComSinalDeParada == null) return;
            float t = Time.unscaledTime - inicioDoSinalDeParada;
            if (!ContextoSinalDeParada || !PodeSinalizarNaRua(carroComSinalDeParada) ||
                !ReferenceEquals(contaDoSinalDeParada, jobs.Account) || CostaSlots.Atual != slotDoSinalDeParada ||
                !float.IsFinite(t) || t >= CostaSinalDeParada.Duracao ||
                (carroComSinalDeParada.Root.position - player.transform.position).sqrMagnitude > 30f * 30f)
            {
                EncerrarSinalDeParada();
                return;
            }
            carroComSinalDeParada.DefinirLuzDeParada(CostaSinalDeParada.Nivel(t, CostaTvSettings.ReduzirClaroes));
        }

        private void EncerrarSinalDeParada()
        {
            if (carroComSinalDeParada?.Root != null) carroComSinalDeParada.DefinirLuzDeParada(0);
            carroComSinalDeParada = null;
            contaDoSinalDeParada = null;
        }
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
                cars == null || (uint)indice >= (uint)cars.Length || !PossuiNaColecao(jobs.Account.OwnedVehiclesMask,indice))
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
