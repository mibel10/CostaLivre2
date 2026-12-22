using UnityEngine;
using static CostaLivre.CostaText;
using Moto = CostaLivre.CostaMototaxiDaMare;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Moto mototaxiDaMare;
        private CostaVehicle motoDoTrabalho;
        private HarborCharacter passageiroDoMorro;
        private bool subiuPassageiroDoMorro;
        private object contaDoMototaxi;
        internal static Vector3 PontoInicialDoMototaxi => new(-75f, 0f, 1.4f);
        private Vector3 PosicaoDoMototaxi => car?.Root.position ?? player.transform.position;
        private bool ContextoDoMototaxi => Lazer22Livre && !pursuit && wantedLevel == 0 &&
            !BecoAtivo && !EventoSantaLuzAtivo && !circuitoDoMorro31.Ativo && !boliche22.Ativo && !ceu22.Ativo &&
            copaDaMare == null && !trocandoSlot && !worldLoadFailed;
        private bool MotoValida => CanUseDrivingControls && car.IsBike && !car.Wrecked && !car.FuelBurning;
        private Vector3? AlvoDoMototaxi => mototaxiDaMare.Ativo ? PontoDoMototaxi(mototaxiDaMare.Etapa) : null;
        private Vector3 PontoDoMototaxi(Moto.Passo p)
        {
            var ponto = Moto.Ponto(p, mototaxiDaMare.Abrigo, mototaxiDaMare.Noite);
            return new Vector3(ponto.x, ponto.y, ponto.z);
        }
        private bool PertoPontoInicialMototaxi(Vector3 p) => (p - PontoInicialDoMototaxi).sqrMagnitude < 6.25f;
        private bool PertoParadaMototaxi(Vector3 p) => Moto.Perto(mototaxiDaMare.Etapa,
            mototaxiDaMare.Abrigo, mototaxiDaMare.Noite, p.x, p.y, p.z);

        private void EncerrarMototaxi()
        {
            mototaxiDaMare.Cancelar();
            motoDoTrabalho = null;
            passageiroDoMorro?.Release();
            if (passageiroDoMorro?.Root != null)
                Destroy(passageiroDoMorro.Root.gameObject);
            passageiroDoMorro = null;
            subiuPassageiroDoMorro = false;
        }

        private void AtualizarMototaxi()
        {
            if (!ReferenceEquals(contaDoMototaxi, jobs?.Account))
            {
                EncerrarMototaxi();
                mototaxiDaMare = default;
                contaDoMototaxi = jobs?.Account;
            }
            if (!mototaxiDaMare.Ativo) return;
            // Consultar o mapa no meio da corrida só pausa a rota.
            if ((inMenu && pauseMenu) || photoActive || pausedForFocus || aplicativoSuspenso ||
                overlay == FieldOverlay.Map) return;
            if (!ContextoDoMototaxi || !MotoValida || car != motoDoTrabalho ||
                (PosicaoDoMototaxi - PontoInicialDoMototaxi).sqrMagnitude > 112f * 112f)
            {
                EncerrarMototaxi();
                if (enteredRun && !inMenu && !deathScreen.BlocksGameplay)
                    ShowWorldNotice(L("Bike taxi ride cancelled.", "Corrida de mototáxi cancelada."));
                return;
            }
            ExecutarMototaxi(false);
        }

        private void PosicionarPassageiroDoMototaxi()
        {
            if (!mototaxiDaMare.TemPassageiro || passageiroDoMorro?.Root == null || !MotoValida || car != motoDoTrabalho)
                return;
            if (!subiuPassageiroDoMorro)
            {
                passageiroDoMorro.Root.SetParent(car.Root, true);
                subiuPassageiroDoMorro = true;
            }
            passageiroDoMorro.Root.SetPositionAndRotation(car.RaizOcupante(1), car.RotacaoMoto);
            passageiroDoMorro.Ride();
        }

        private bool ExecutarMototaxi(bool usar)
        {
            Vector3 p = PosicaoDoMototaxi;
            Moto.Passo antes = mototaxiDaMare.Etapa;
            bool tutorial = mototaxiDaMare.Estreia;
            if (!mototaxiDaMare.Avancar(p.x, p.y, p.z, car.Speed, usar, GuardarMototaxi))
                return false;
            if (!mototaxiDaMare.Ativo)
            {
                EncerrarMototaxi();
                if (tutorial)
                    ShowWorldNotice(L("Route learned! Return to the taxi stand for passengers.",
                        "Atalho aprendido! Volte ao ponto para levar passageiros."));
            }
            else if (antes == Moto.Passo.Embarque)
                ShowWorldNotice(L("Passenger aboard. Take the east lane.", "Passageiro na garupa. Siga pela viela leste."));
            return true;
        }

        private bool GuardarMototaxi(int valor) => TryRewardWorldActivity(valor,
            L($"Passenger dropped off · +{Money(valor)}", $"Passageiro no destino · +{Money(valor)}"));

        private bool UsarMototaxi()
        {
            if (!ContextoDoMototaxi || !MotoValida || car.Speed > Moto.Parada) return false;
            if (mototaxiDaMare.Ativo) return ExecutarMototaxi(true);
            if (!PertoPontoInicialMototaxi(PosicaoDoMototaxi)) return false;
            bool chuva = climaDosMoradores.RainAt(PontoInicialDoMototaxi) > .46f;
            bool noite = NoiteDoBeco;
            mototaxiDaMare.Iniciar(chuva, noite);
            motoDoTrabalho = car;
            if (!mototaxiDaMare.Estreia)
            {
                Vector3 espera = PontoDoMototaxi(Moto.Passo.Embarque) + Vector3.right * 1.65f;
                passageiroDoMorro = harbor.Person("Passageiro do Morro", transform, espera,
                    new Color(.36f, .64f, .41f));
            }
            ShowWorldNotice(chuva
                ? L("Rain route · stop on the first terrace.", "Rota de chuva · pare no primeiro patamar.")
                : noite ? L("Night route · stay clear of the court and fair.", "Rota noturna · contorne a quadra e a feira.")
                : L("East lane · use the ramp, not the stairs.", "Viela leste · suba pela rampa, não pela escadaria."));
            return true;
        }

        private string DicaMototaxi(string usar)
        {
            if (!ContextoDoMototaxi) return "";
            if (!mototaxiDaMare.Ativo)
                return !PertoPontoInicialMototaxi(PosicaoDoMototaxi) ? "" :
                    !MotoValida ? L("Bike taxi · bring a motorcycle", "Mototáxi · venha de moto") : car.Speed > Moto.Parada
                        ? L("Bike taxi · come to a stop", "Mototáxi · pare a moto")
                        : textoConducao.Acao(usar, mototaxiDaMare.Completas == 0
                            ? L("Learn the hill shortcut", "Aprender o atalho do morro")
                            : L("Take a passenger", "Fazer corrida de mototáxi"));
            if (!MotoValida || !PertoParadaMototaxi(PosicaoDoMototaxi) ||
                mototaxiDaMare.Etapa is not (Moto.Passo.Embarque or Moto.Passo.Desembarque)) return "";
            if (car.Speed > Moto.Parada) return L("Come to a stop", "Pare a moto");
            return textoConducao.Acao(usar, mototaxiDaMare.Etapa == Moto.Passo.Embarque
                ? L("Pick up passenger", "Embarcar passageiro") : mototaxiDaMare.Estreia
                    ? L("Finish practice", "Concluir treino") : L("Drop off passenger", "Desembarcar passageiro"));
        }

        private string StatusMototaxi() => mototaxiDaMare.Etapa switch
        {
            Moto.Passo.Embarque => L("Bike taxi · Pick up passenger", "Mototáxi · Busque o passageiro"),
            Moto.Passo.RuaLeste => L("Bike taxi · Go around the court", "Mototáxi · Contorne a quadra"),
            Moto.Passo.Patamar => L("Bike taxi · Take the east ramp", "Mototáxi · Suba a rampa leste"),
            Moto.Passo.Alto => L("Bike taxi · Keep climbing the east lane", "Mototáxi · Continue pela viela leste"),
            _ => mototaxiDaMare.Abrigo ? L("Bike taxi · Stop on the first terrace", "Mototáxi · Pare no primeiro patamar")
                : L("Bike taxi · Stop beside the viewpoint", "Mototáxi · Pare perto do mirante")
        };
    }
}
