#if UNITY_STANDALONE_LINUX
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Called exclusively under the Dia 21 Linux batch-mode / isolated-profile gate.
        // Exercises real scene entry and cleanup paths, not manual rendering or FPS.
        private IEnumerator ValidarDia22NoPlayer()
        {
            Verificar21(worldInteractive != null && minigames != null && Lazer22Livre, "Dia22: mundo não liberou lazer solo");
            Vector3 partida = player.transform.position;
            float escala = Time.timeScale;
            yield return null;
            var teclado = InputSystem.AddDevice<Keyboard>();
            try
            {
                PosicionarTeste22(CostaCity.EntradaBoliche22, "boliche");
                Verificar21(TentarBoliche22() && boliche22.Ativo && Time.timeScale == 0f, "Dia22: boliche não iniciou");
                EncerrarBoliche22(capturar: true);
                Verificar21(!boliche22.Ativo && Time.timeScale == escala, "Dia22: boliche não liberou o mundo");

                PosicionarTeste22(PontoDoParaquedismo22, "paraquedas");
                Verificar21(AbrirSaltoDoCeu22(true) && ceu22.Ativo &&
                    player.transform.position.y >= PontoDoParaquedismo22.y + 47f, "Dia22: salto não abriu");
                Verificar21(ceu22.Abrir(), "Dia22: paraquedas não abriu em queda");
                PrepararParaquedas22();
                Verificar21(paraquedas22 != null, "Dia22: modelo do paraquedas ausente");
                Verificar21(VoltarDaAtividadeCeu22(), "Dia22: sem piso para retorno do salto");
                FinalizarCeu22(false, true);
                Verificar21(!ceu22.Ativo && player.enabled && grounded, "Dia22: cancelamento deixou jogador em queda");

                PosicionarTeste22(EntradaJet, "jet ski");
                Verificar21(modeloDoJet != null && UsarJet() && usandoJet && circuitoJet.Ativo && !player.enabled,
                    "Dia22: embarque ou circuito de jet indisponível");
                for (int i = 0; i < 4; i++)
                {
                    var alvo = CostaJetCircuito.Ponto(i);
                    jetSolo.pos = new Vector3(alvo.x, jetSolo.pos.y, alvo.z);
                    AtualizarProvaJet();
                }
                Verificar21(!circuitoJet.Ativo && circuitoJet.Portao == 4, "Dia22: quatro boias não concluíram circuito");
                EncerrarJet();
                MoverAoCais(EntradaJet);
                Verificar21(!usandoJet && player.enabled, "Dia22: jet não liberou controle");

                PosicionarTeste22(EntradaFutebol22, "futebol");
                Vector3 origemDaPartida = player.transform.position;
                Verificar21(IniciarFutebolDaPraia22() && football != null && !football.Networked, "Dia22: futebol não entrou na arena solo");
                ExitFootball();
                Verificar21(football == null && !inMenu &&
                    (player.transform.position - origemDaPartida).sqrMagnitude < 1f, "Dia22: futebol não retornou à praia");

                PosicionarTeste22(CostaSede.Boteco, "sinuca");
                Verificar21(UsarBoteco(), "Dia22: boteco não abriu");
                IniciarSinucaSolo22();
                Verificar21(sinucaSolo22?.Para(0, sinucaTempo22, "Teste")?.estado == CostaJogosDeBairro.Estado.Jogando,
                    "Dia22: treino de sinuca não entrou na mesa");
                CloseOverlay();
                AtualizarSinucaSolo22();
                Verificar21(sinucaSolo22 == null, "Dia22: treino sobreviveu à saída");

                foreach (var (id, modo) in new[] { ("minigame_basket_mare", CostaMinigames.Mode.Basketball),
                    ("minigame_fish", CostaMinigames.Mode.Fishing), ("gym_mirante", CostaMinigames.Mode.Gym) })
                {
                    var alvo = EncontrarPonto22(id);
                    PosicionarTeste22(alvo.Position, id);
                    alvo.OnInteract();
                    Verificar21(minigames.Active == modo && Time.timeScale == 0f, "Dia22: não abriu " + id);
                    InputSystem.QueueStateEvent(teclado, new KeyboardState(Key.Escape));
                    InputSystem.Update();
                    AtualizarMinigameDoMundo();
                    InputSystem.QueueStateEvent(teclado, new KeyboardState());
                    InputSystem.Update();
                    Verificar21(!minigames.BlocksWorld, "Dia22: Esc não fechou " + id);
                    Verificar21(Time.timeScale > 0f, "Dia22: mundo ficou pausado após " + id);
                }

                Vector3 baseRampa = CostaRampas.PrimeiraRampa + Vector3.forward * 4f;
                Verificar21(CostaRampas.Altura(baseRampa, out float altura) &&
                    Physics.Raycast(baseRampa + Vector3.up * 4f, Vector3.down, out var rampa, 4f,
                        1 << 2, QueryTriggerInteraction.Ignore) && CostaRampas.EhRampa(rampa.collider) &&
                    Mathf.Abs(rampa.point.y - altura) < .15f, "Dia22: rampa não corresponde à superfície física");
                var acrobacia = new CostaAcrobacia22();
                acrobacia.Passo(true, false, false, baseRampa.x, baseRampa.z, 0f, .1f);
                acrobacia.Passo(false, true, false, baseRampa.x, baseRampa.z + 2f, 0f, .1f);
                Verificar21(acrobacia.Passo(false, false, false, baseRampa.x, baseRampa.z + 7f, 0f, .1f)
                    == CostaAcrobacia22.Resultado.Pouso, "Dia22: detector não reconheceu pouso");
                Debug.Log("COSTA_DIA22_RUNTIME_OK: entrada/saída das nove atividades; teste headless, sem FPS ou avaliação visual.");
            }
            finally
            {
                InputSystem.RemoveDevice(teclado);
                Time.timeScale = escala;
                player.enabled = false;
                player.transform.position = partida;
                player.enabled = true;
                Physics.SyncTransforms();
            }
        }

        private void PosicionarTeste22(Vector3 origem, string nome)
        {
            Verificar21(TemPisoDeRetomada(origem + Vector3.up * .25f, out var piso) &&
                Mathf.Abs(piso.point.y - origem.y) < .8f, "Dia22: entrada sem piso para " + nome);
            player.enabled = false;
            player.transform.position = piso.point + Vector3.up * .04f;
            player.enabled = true;
            grounded = true;
            Physics.SyncTransforms();
        }

        private CostaWorldInteractive.Node EncontrarPonto22(string id)
        {
            foreach (var ponto in worldInteractive.Nodes)
                if (ponto.Id == id && ponto.OnInteract != null) return ponto;
            throw new InvalidOperationException("Dia22: não encontrou " + id);
        }
    }
}
#endif
