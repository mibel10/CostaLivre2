using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaArquipelago.Barco barcoSolo = new();
        private Transform modeloDaLancha;
        private float proximoComandoBarco;
        private CostaArquipelago.Barco Lancha => usandoJet ? jetSolo : session?.Online == true ? session.BarcoDaSessao : barcoSolo;
        private int MeuAssento => session?.Online == true ? session.Local.id : 1;
        private bool EstouNaLancha => Lancha?.ABordo(MeuAssento) == true;
        // Em Maré Alta, P1 pilota e P2 opera o rádio em terra. Se a atividade
        // terminar antes da atracação, P1 ainda precisa poder desembarcar.
        private bool LanchaBloqueadaNaTelaDividida =>
            secondPlayer != null && !MareAltaLocalUsaLancha && !EstouNaLancha;

        private void MostrarLancha(bool direto = false)
        {
            // Atualize o barco normal mesmo quando o jet é o veículo ativo.
            MostrarJet();
            var lancha = session?.Online == true ? session.BarcoDaSessao : barcoSolo;
            if (lancha == null || modeloDaLancha == null)
                return;
            float blend = direto || session?.Online != true ||
                (modeloDaLancha.position - lancha.pos).sqrMagnitude > 50f ? 1f :
                1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            modeloDaLancha.position = Vector3.Lerp(modeloDaLancha.position, lancha.pos, blend);
            modeloDaLancha.rotation = Quaternion.Slerp(modeloDaLancha.rotation, Quaternion.Euler(0, lancha.rumo, 0), blend);
        }

        private Vector3? DestinoDaLancha
        {
            get
            {
                if (!EstouNaLancha) return null;
                if (!usandoJet)
                    return Lancha.destinoIlha ? CostaArquipelago.Atracadouro : CostaArquipelago.Porto;

                // Enquanto há boias, o percurso não segue a rota da lancha.
                if (!circuitoJet.Ativo || (uint)circuitoJet.Portao >= CostaJetCircuito.Total)
                    return CostaArquipelago.CaisMaisProximo(jetSolo.pos);
                var alvo = CostaJetCircuito.Ponto(circuitoJet.Portao);
                return new Vector3(alvo.x, 0f, alvo.z);
            }
        }

        private string AvisoDaLancha(string usar, Vector3 pos)
        {
            string avisoJet = AvisoDoJet(usar, pos);
            if (avisoJet.Length > 0) return avisoJet;
            var barco = Lancha;
            if (barco == null || LanchaBloqueadaNaTelaDividida || session?.UsesChaosRounds == true)
                return "";
            if (barco.ABordo(MeuAssento))
            {
                string ancora = DicaAncoraDaMarina(barco, usar);
                if (ancora.Length > 0) return ancora;
                if (travessiaGuiada.Ativa)
                    return L("Disembark once moored", "Desembarque quando atracar");
                var atracacao = CostaArquipelago.EstadoNoCais(barco, out _);
                if (atracacao == CostaArquipelago.EstadoDaAtracacao.Atracado)
                    return L($"{usar} Disembark", $"{usar} Desembarcar");
                if (barco.piloto != MeuAssento)
                    return L("Passenger · Wait for the boat to dock", "Passageiro · Aguarde a atracação");
                return atracacao == CostaArquipelago.EstadoDaAtracacao.Reduzir
                    ? L("Release the throttle to dock", "Solte a aceleração para atracar")
                    : L("Get closer to the dock to disembark", "Aproxime-se do cais para desembarcar");
            }
            Vector3 cais = CostaArquipelago.CaisMaisProximo(pos);
            if (car != null || !CostaArquipelago.Terra(pos) || Mathf.Abs(pos.y - cais.y) > .8f ||
                !CostaJobs.Near(pos, cais, 2.45f))
                return "";
            if (barco.piloto == 0)
                return L($"{usar} Board the launch", $"{usar} Embarcar na lancha");
            return barco.passageiro == 0 && CostaArquipelago.Atracado(barco, out Vector3 amarra) && amarra == cais
                ? L($"{usar} Board as passenger", $"{usar} Embarcar como passageiro")
                : L("Launch in use", "Lancha em uso");
        }

        private bool UsarLancha()
        {
            if (RecolherJetAoConectar()) return true;
            if (LanchaBloqueadaNaTelaDividida || car != null || vehicleMotion.Active || session.UsesChaosRounds)
                return false;
            var barco = Lancha;
            if (barco == null)
                return false;
            if (barco.ABordo(MeuAssento))
            {
                if (UsarAncoraDaMarina(barco)) return true;
                if (travessiaGuiada.Ativa || !CostaArquipelago.Atracado(barco, out Vector3 cais))
                    return true;
                if (session.Online)
                    session.Request("barco_usar");
                else
                {
                    CostaArquipelago.Liberar(barco, MeuAssento);
                    if (usandoJet) DesembarcarJetNoCais(cais);
                    MoverAoCais(cais);
                }
                return true;
            }
            Vector3 pe = player.transform.position;
            Vector3 entrada = CostaArquipelago.CaisMaisProximo(pe);
            if (!grounded || !CostaArquipelago.Terra(pe) || Mathf.Abs(pe.y - entrada.y) > .8f ||
                !CostaJobs.Near(pe, entrada, 2.45f))
                return false;
            if (session.Online)
                session.Request("barco_usar");
            else if (CostaArquipelago.Embarcar(barco, MeuAssento, pe))
            {
                player.enabled = false;
                player.transform.position = barco.Assento(MeuAssento);
                arsenal.SetVisible(false);
            }
            return true;
        }

        private void MoverAoCais(Vector3 cais)
        {
            player.enabled = false;
            player.transform.position = cais;
            grounded = true;
            verticalSpeed = -2.3f;
            ResetFootMotion();
            ApplyVehiclePresentation();
        }

        private void AtualizarNavegacao()
        {
            if (RecolherJetAoConectar()) return;
            var barco = Lancha;
            int id = MeuAssento;
            if (barco.piloto == id)
            {
                Vector2 comando = MovementInput();
                if (Gamepad.current != null && move.activeControl?.device is not Keyboard && !touch.Down(TouchControl.Move))
                {
                    float manete = accelerate.ReadValue<float>() - reverse.ReadValue<float>();
                    if (Mathf.Abs(manete) > .03f)
                        comando.y = manete;
                }
                if (Held(jump, TouchControl.Jump))
                    comando.y = 0f;
                if (!session.Online)
                {
                    float deltaDoBarco = Mathf.Min(Time.deltaTime, .1f);
                    if (!AplicarAncoraDaMarina(barco, comando, deltaDoBarco) && !AtualizarTravessiaGuiada(barco, comando))
                        CostaArquipelago.Navegar(barco, comando.y, comando.x, deltaDoBarco);
                }
                else if (Time.unscaledTime >= proximoComandoBarco)
                {
                    proximoComandoBarco = Time.unscaledTime + .07f;
                    session.PilotarBarco(comando);
                }
            }
            MostrarLancha();
            AtualizarProvaJet();
            player.enabled = false;
            player.transform.position = barco.Assento(id);
            playerModel.rotation = Quaternion.Euler(0, barco.rumo, 0);
            playerBody.Animate(HarborCharacter.Motion.Idle);
            arsenal.SetVisible(false);
            Transform modeloAtual = usandoJet ? modeloDoJet : modeloDaLancha;
            Vector3 foco = modeloAtual.position + Vector3.up * 1.1f;
            Vector3 alvo = foco - modeloAtual.forward * 6.8f + Vector3.up * 2.5f;
            float passo = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, alvo, passo);
            followCamera.transform.rotation = Quaternion.Slerp(followCamera.transform.rotation,
                Quaternion.LookRotation(foco - alvo), passo);
            yaw = barco.rumo;
        }
    }
}
