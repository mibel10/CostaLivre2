using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaVehicle RebocadoGuinchoRealSolo, GuinchoQueRebocaSolo;
        private CostaLedger.Account donoGuinchoRealSolo;
        private Vector3 amarraGuinchoRealSolo;
        private float desvioGuinchoRealSolo;
        private Transform barraDoGuinchoReal;
        private int ultimaFaseGuinchoReal, ultimoPedidoGuinchoReal;

        private bool PodeGuinchoReal => session?.Online == true ? session.GuinchoRealDisponivel &&
            !session.UsesChaosRounds && !deathScreen.BlocksGameplay :
            session != null && IsSinglePlayer && CampanhaPrincipalPausada && secondPlayer == null &&
            !CenaLocalIsolada && !deathScreen.BlocksGameplay && !harborJob && !tutorialDaBalsaAtivo &&
            !jobs.InProgress && !encounter.Active;

        private bool DirigeGuinchoReal(out int indice)
        {
            indice = -1;
            if (!PodeGuinchoReal || !CanUseDrivingControls || IsPolice || vehicleMotion.Active || car.Wrecked ||
                car.FuelBurning || car.AcrobaciaPendente || TemProfissaoAtiva || !LivreParaTransporte21 || chamado.Ativo)
                return false;
            indice = CostaGuinchoReal.SlotGuincho(session.Online);
            return (uint)indice < (uint)cars.Length && car == cars[indice];
        }

        private int AlvoGuinchoReal(int indice)
        {
            if (!DirigeGuinchoReal(out int real) || real != indice || Mathf.Abs(car.SignedSpeed) > .55f) return -1;
            int resultado = -1;
            float menor = float.PositiveInfinity;
            for (int i = 0; i < CostaVehicle.GarageSize && i < cars.Length; i++)
            {
                var carro = cars[i];
                if (!CostaGuinchoReal.Civil(i) || carro == null || carro.IsBike ||
                    carro.Wrecked || carro.FuelBurning || carro.AcrobaciaPendente ||
                    Mathf.Abs(carro.SignedSpeed) > .38f) continue;
                if (session.Online)
                {
                    if (!session.CarRelevant(i) || (uint)i >= (uint)session.Cars.Length ||
                        session.Cars[i] is not { driver: 0 }) continue;
                }
                else if ((jobs.Account.ownedVehicles & (1 << i)) == 0 || encounter.ReservesVehicle(i))
                    continue;
                float distancia = (carro.Root.position - car.Root.position).sqrMagnitude;
                if (distancia >= menor || !CostaGuinchoReal.Alinhar(car.Root.position, car.Root.eulerAngles.y, car.BodyLength,
                    carro.Root.position, carro.Root.eulerAngles.y, carro.BodyLength, out _)) continue;
                menor = distancia;
                resultado = i;
            }
            return resultado;
        }

        private bool UsarGuinchoReal()
        {
            if (!PodeGuinchoReal) return false;
            var vista = session.GuinchoRealRecebido;
            if (session.Online && vista != null)
            {
                if (vista.a == 1 && vista.f == 1 && ProximoDoReboqueParaAutorizar(vista))
                {
                    session.ResponderGuinchoReal(vista.id, true);
                    return true;
                }
                if (vista.a == 1 && vista.f == 2 && ProximoDoReboqueParaAutorizar(vista) ||
                    vista.a == 2 && CanUseDrivingControls && car.Speed <= .55f)
                {
                    session.SoltarGuinchoReal(vista.id);
                    return true;
                }
                return false;
            }
            if (!DirigeGuinchoReal(out int guincho) || car.Speed > .55f) return false;
            if (RebocadoGuinchoRealSolo != null)
            {
                SoltarGuinchoRealSolo();
                ShowWorldNotice(L("Vehicle released", "Veículo liberado"));
                return true;
            }
            int perto = AlvoGuinchoReal(guincho);
            if (perto < 0) return false;
            if (session.Online)
                session.PedirGuinchoReal(perto);
            else if (CostaGuinchoReal.Alinhar(car.Root.position, car.Root.eulerAngles.y, car.BodyLength,
                cars[perto].Root.position, cars[perto].Root.eulerAngles.y, cars[perto].BodyLength, out amarraGuinchoRealSolo))
            {
                GuinchoQueRebocaSolo = car;
                RebocadoGuinchoRealSolo = cars[perto];
                donoGuinchoRealSolo = jobs.Account;
                desvioGuinchoRealSolo = Mathf.DeltaAngle(car.Root.eulerAngles.y, cars[perto].Root.eulerAngles.y);
                ShowWorldNotice(L("Attached · Keep below 45 km/h", "Engatado · Mantenha abaixo de 45 km/h"));
            }
            else
                ShowWorldNotice(L("Line up the tow truck with the vehicle and try again.",
                    "Alinhe o guincho com o veículo e tente de novo."));
            return true;
        }

        private bool ProximoDoReboqueParaAutorizar(CostaGuinchoReal.Vista vista) => car == null && grounded &&
            (uint)vista.t < (uint)cars.Length && session.CarRelevant(vista.t) &&
            CostaCargas21.Perto(player.transform.position, cars[vista.t].Root.position,
                CostaGuinchoReal.AlcanceDeAutorizacao);

        private string PromptGuinchoReal(string use)
        {
            if (!PodeGuinchoReal) return "";
            var vista = session.GuinchoRealRecebido;
            if (session.Online && vista != null)
            {
                if (vista.a == 1 && ProximoDoReboqueParaAutorizar(vista))
                    return textoConducao.Acao(use, vista.f == 1
                        ? L($"Authorize moving your vehicle · {vista.s}s", $"Autorizar reboque do seu carro · {vista.s}s")
                        : L("Revoke towing and release your vehicle", "Revogar reboque e liberar seu carro"));
                if (vista.a == 2 && CanUseDrivingControls && car.Speed <= .55f)
                    return textoConducao.Acao(use, vista.f == 1
                        ? L($"Waiting for owner · {vista.s}s · Cancel", $"Aguardando o dono · {vista.s}s · Cancelar")
                        : L("Release the vehicle", "Soltar o veículo"));
                return "";
            }
            if (!DirigeGuinchoReal(out int id)) return "";
            if (RebocadoGuinchoRealSolo != null)
                return car.Speed <= .55f ? textoConducao.Acao(use, L("Release the vehicle", "Soltar o veículo")) : "";
            if (car.Speed > .55f) return "";
            return AlvoGuinchoReal(id) >= 0
                ? textoConducao.Acao(use, session.Online ? L("Request tow", "Solicitar reboque") : L("Attach tow", "Engatar reboque"))
                : "";
        }

        private void SoltarGuinchoRealSolo()
        {
            RebocadoGuinchoRealSolo?.StopForBoarding();
            RebocadoGuinchoRealSolo = GuinchoQueRebocaSolo = null;
            donoGuinchoRealSolo = null;
            barraDoGuinchoReal?.gameObject.SetActive(false);
        }

        private void AtualizarGuinchoReal()
        {
            var vista = session.GuinchoRealRecebido;
            if (session.Online)
            {
                if (RebocadoGuinchoRealSolo != null) SoltarGuinchoRealSolo();
                int fase = vista?.f ?? 0, id = vista?.id ?? 0;
                if (ultimaFaseGuinchoReal != fase || ultimoPedidoGuinchoReal != id)
                {
                    if (fase == 2)
                        ShowWorldNotice(L("Tow authorized · Keep below 45 km/h", "Reboque autorizado · Mantenha abaixo de 45 km/h"));
                    else if (ultimaFaseGuinchoReal == 2)
                        ShowWorldNotice(L("Tow released", "Reboque desengatado"));
                    else if (ultimaFaseGuinchoReal == 1 && fase == 0)
                        ShowWorldNotice(L("Tow request expired or was cancelled", "Pedido de reboque expirado ou cancelado"));
                    ultimaFaseGuinchoReal = fase; ultimoPedidoGuinchoReal = id;
                }
                bool validos = vista?.f == 2 && (uint)vista.g < (uint)cars.Length && (uint)vista.t < (uint)cars.Length &&
                    session.CarRelevant(vista.g) && session.CarRelevant(vista.t);
                DesenharBarraGuinchoReal(validos ? cars[vista.g] : null, validos ? cars[vista.t] : null);
                return;
            }

            if (RebocadoGuinchoRealSolo is not { } carro || GuinchoQueRebocaSolo is not { } guincho)
            {
                DesenharBarraGuinchoReal(null, null);
                return;
            }
            float alvoYaw = guincho.Root.eulerAngles.y + desvioGuinchoRealSolo;
            bool pode = DirigeGuinchoReal(out _) && car == guincho && donoGuinchoRealSolo == jobs.Account &&
                guincho.Speed <= CostaGuinchoReal.VelocidadeMaxima && !carro.Wrecked && !carro.FuelBurning;
            if (!pode || !CostaGuinchoReal.Posicao(guincho.Root.position, guincho.Root.eulerAngles.y, amarraGuinchoRealSolo,
                carro.Root.position, out Vector3 novo) ||
                !Physics.Raycast(novo + Vector3.up * .16f, Vector3.down, out var piso, .27f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y <= .65f ||
                !carro.TrajetoLivre(carro.Root.position, novo, carro.Root.rotation, Quaternion.Euler(0, alvoYaw, 0)))
            {
                SoltarGuinchoRealSolo();
                ShowWorldNotice(L("Tow released to prevent an unsafe move", "Reboque desengatado por segurança"));
                return;
            }
            if (carro.ApplyNetwork(novo, alvoYaw, guincho.SignedSpeed, false, interpolado: true))
                Physics.SyncTransforms();
            DesenharBarraGuinchoReal(guincho, carro);
        }

        private void DesenharBarraGuinchoReal(CostaVehicle guincho, CostaVehicle alvo)
        {
            if (guincho == null || alvo == null)
            {
                if (barraDoGuinchoReal?.gameObject.activeSelf == true) barraDoGuinchoReal.gameObject.SetActive(false);
                return;
            }
            barraDoGuinchoReal ??= harbor.Part(transform, PrimitiveType.Cube, "Engate de reboque conectado", Vector3.zero,
                new(.11f,.11f,1), HarborBlockout.Amber, finish: HarborBlockout.Finish.Metal).transform;
            Vector3 a = guincho.Root.position - guincho.Root.forward * (guincho.BodyLength * .5f - .05f) + Vector3.up * .37f;
            Vector3 b = alvo.Root.position + alvo.Root.forward * (alvo.BodyLength * .5f - .05f) + Vector3.up * .34f;
            var delta = b - a;
            if (delta.sqrMagnitude < .001f) return;
            barraDoGuinchoReal.SetPositionAndRotation((a+b)*.5f, Quaternion.LookRotation(delta));
            barraDoGuinchoReal.localScale = new(.11f,.11f,delta.magnitude);
            if (!barraDoGuinchoReal.gameObject.activeSelf) barraDoGuinchoReal.gameObject.SetActive(true);
        }
    }
}
