using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private const string ChaveDeMareAltaSolo = "CostaMareAlta.Solo.Capitulo.v1";
        private const string ChaveDeMareAltaDupla = "CostaMareAlta.Dupla.Capitulo.v1";
        private readonly CostaMareAltaVista[] maresLocais = new CostaMareAltaVista[2];
        private readonly int[] selecaoMareAlta = new int[2];
        private readonly int[] revisaoVistaMareAlta = new int[2];
        private readonly int[] idVistaMareAlta = new int[2];
        private CostaMareAlta mareAltaLocal;
        private CostaMareAltaCenario cenarioMareAlta;
        private int proximaMareAltaLocal, fasePersistidaMareAlta, missaoPersistidaMareAlta;
        private float inscritoMareAltaLocal;
        private int mareAltaSomId, mareAltaSomRevisao, mareAltaSomMissao, mareAltaSomEtapa, mareAltaSomEspera;
        private bool mareAltaSomSinal, mareAltaSomRede, mareAltaSomEmCurso;
        private GUIStyle mareAltaCaixa, mareAltaTexto;

        private CostaMareAltaVista VistaMareAltaLocal(int jogador = 0) => session?.Online == true
            ? jogador == 0 ? session.MareAltaNaSala : null : maresLocais[jogador];
        private bool MareAltaLocalUsaLancha => mareAltaLocal is { Fase: not CostaMareAltaFase.Convite and not CostaMareAltaFase.Encerrada };
        private bool MareAltaLocalEmAndamento => mareAltaLocal is { Fase: CostaMareAltaFase.Convite or
            CostaMareAltaFase.EmCurso or CostaMareAltaFase.Intervalo or CostaMareAltaFase.Falhou };
        private bool TemporalDaMareAlta => VistaMareAltaLocal()?.Temporal == true;
        private bool MareAltaLocalLivre => CampanhaPrincipalPausada && session?.Online == false &&
            !session.Hosting && !session.Connecting && !session.EmRetomada && duplaLocal == null &&
            !tutorialDaBalsaAtivo && deposito == null && !UsandoPlanoSolo && !jobs.InProgress &&
            !FreteAtivo && !Carga21Ativa && !Servico21Ativo && turnoP2?.Ativo != true &&
            sideJobs?.Active != true && !MissaoCriada23Ativa && !CorridaCriada23Ativa &&
            !boliche22.Ativo && !ceu22.Ativo && !chamado.Ativo && !RachaEmCurso && !EventoSantaLuzAtivo &&
            !EstouNaLancha && !Mergulhando && wantedLevel == 0;
        private static string NomeMareAlta => L("High Tide · Heron Frequency", "Maré Alta · Frequência das Garças");
        private static string ChaveMareAlta(bool solo) =>
            CostaSlots.ChaveProgresso(solo ? ChaveDeMareAltaSolo : ChaveDeMareAltaDupla);
        private static int CapituloMareAlta(bool solo)
        {
            int desejado = Mathf.Clamp(PlayerPrefs.GetInt(ChaveMareAlta(solo), 0), 0, CostaMareAltaMissoes.Count - 1);
            return solo && CostaMareAltaMissoes.Get(desejado)?.PermiteSolo != true ? 0 : desejado;
        }

        private void AtualizarCenarioMareAltaCoop()
        {
            if (harbor == null) return;
            cenarioMareAlta ??= new CostaMareAltaCenario(harbor, transform);
            var vista = VistaMareAltaLocal() ?? VistaMareAltaLocal(1);
            cenarioMareAlta.Atualizar(vista?.Etapa, vista?.navegador == true, Time.time);
            AtualizarSomMareAlta(vista);
        }

        private void AtualizarSomMareAlta(CostaMareAltaVista v)
        {
            if (v == null)
            {
                mareAltaSomId = 0;
                mareAltaSomEmCurso = false;
                return;
            }
            bool rede = session?.Online == true;
            if (v.id == mareAltaSomId && rede == mareAltaSomRede && !v.ausente && !inMenu && !pausedForFocus)
            {
                bool mesmaEtapa = v.revisao == mareAltaSomRevisao && v.missao == mareAltaSomMissao && v.etapa == mareAltaSomEtapa;
                bool mudouEtapa = mareAltaSomEmCurso && v.missao == mareAltaSomMissao &&
                    (v.etapa == mareAltaSomEtapa + 1 || v.etapa == mareAltaSomEtapa &&
                        (v.Fase == CostaMareAltaFase.Intervalo || v.Fase == CostaMareAltaFase.Concluida));
                if (!mareAltaSomSinal && (mesmaEtapa && v.navegador || mudouEtapa))
                    effects?.Play(Cue.RadioMareRecebido, .30f);
                else if (mesmaEtapa && mareAltaSomEspera == 0 && v.sinalAguarde > 0 && v.jogador == 1)
                    effects?.Play(Cue.RadioMareErro, .26f);
            }
            mareAltaSomId = v.id;
            mareAltaSomRevisao = v.revisao;
            mareAltaSomEtapa = v.etapa;
            mareAltaSomMissao = v.missao;
            mareAltaSomSinal = v.navegador;
            mareAltaSomEmCurso = v.Fase == CostaMareAltaFase.EmCurso;
            mareAltaSomEspera = v.sinalAguarde;
            mareAltaSomRede = rede;
        }

        private CostaMareAltaAmostra AmostraMareAltaLocal(int jogador, CostaMareAltaEtapa etapa)
        {
            if (jogador == 1 && secondPlayer == null) return default;
            bool p1 = jogador == 0;
            bool presente = p1 ? !entradaP1Suspensa && encounter.Health > 0 && !deathScreen.BlocksGameplay :
                !entradaP2Suspensa && secondHealth > 0;
            var ator = p1 ? player : secondPlayer;
            if (ator == null) return default;
            var veiculo = p1 ? car : carroP2;
            bool dirige = veiculo != null && !veiculo.IsBike && !veiculo.Wrecked &&
                (!p1 || CanUseDrivingControls);
            bool lancha = p1 && EstouNaLancha && !usandoJet && Lancha.piloto == MeuAssento;
            return CostaMareAltaMundo.Amostrar(etapa, ator.transform.position, presente, DuplaDoJogadorAPe(jogador),
                dirige, dirige ? veiculo.Root.position : default, dirige ? veiculo.Speed : 0f,
                lancha, lancha ? Lancha.pos : default, lancha ? Lancha.velocidade : 0f);
        }

        private void AtualizarMareAltaLocal()
        {
            if (mareAltaLocal == null) return;
            if (session.Online || session.Hosting || !CampanhaPrincipalPausada)
            {
                EncerrarMareAltaLocal();
                return;
            }
            if (mareAltaLocal.Fase == CostaMareAltaFase.Convite &&
                Time.unscaledTime >= inscritoMareAltaLocal)
            {
                EncerrarMareAltaLocal();
                return;
            }
            mareAltaLocal.Avancar(Time.deltaTime, AmostraMareAltaLocal(0, mareAltaLocal.Etapa),
                AmostraMareAltaLocal(1, mareAltaLocal.Etapa));
            RecolherMareAltaLocal();
        }

        private void RecolherMareAltaLocal()
        {
            if (mareAltaLocal.Fase == CostaMareAltaFase.Encerrada)
            {
                EncerrarMareAltaLocal();
                return;
            }
            if ((int)mareAltaLocal.Fase != fasePersistidaMareAlta || mareAltaLocal.MissaoIndice != missaoPersistidaMareAlta)
            {
                fasePersistidaMareAlta = (int)mareAltaLocal.Fase;
                missaoPersistidaMareAlta = mareAltaLocal.MissaoIndice;
                if (mareAltaLocal.Fase is CostaMareAltaFase.Intervalo or CostaMareAltaFase.Concluida)
                {
                    string chave = ChaveMareAlta(mareAltaLocal.Solo);
                    if (mareAltaLocal.Fase == CostaMareAltaFase.Concluida) PlayerPrefs.DeleteKey(chave);
                    else PlayerPrefs.SetInt(chave, missaoPersistidaMareAlta + 1);
                    PlayerPrefs.Save();
                    effects?.Play(Cue.Discovery, .63f);
                }
            }
            for (int i = 0; i < 2; i++)
                maresLocais[i] = CostaMareAltaVista.Ler(mareAltaLocal, i, maresLocais[i]);
        }

        private void EncerrarMareAltaLocal()
        {
            mareAltaLocal = null;
            maresLocais[0] = maresLocais[1] = null;
            fasePersistidaMareAlta = missaoPersistidaMareAlta = -1;
            inscritoMareAltaLocal = 0;
        }

        private bool PertoDaMareAlta(int jogador)
        {
            if (jogador == 1 && secondPlayer == null || !DuplaDoJogadorAPe(jogador)) return false;
            Vector3 pos = (jogador == 0 ? player : secondPlayer).transform.position;
            return CostaMareAltaMundo.Perto(pos, CostaMareAltaCenario.Entrada, CostaMareAltaMissoes.Entrada.Raio, .85f);
        }

        private bool PodeEscolherSinalMareAlta(int jogador, CostaMareAltaVista vista)
        {
            if (vista?.Etapa == null || vista.jogador != 1 || vista.navegador || vista.ausente ||
                !DuplaDoJogadorAPe(jogador)) return false;
            Vector3 pos = (jogador == 0 ? player : secondPlayer).transform.position;
            return CostaMareAltaMundo.Perto(pos, CostaMareAltaMundo.Alvo(vista.Etapa, 1),
                vista.Etapa.NavegadorRaio, 1.25f);
        }

        private int SinalMareAlta(int jogador, CostaMareAltaVista vista)
        {
            if (revisaoVistaMareAlta[jogador] != vista.revisao || idVistaMareAlta[jogador] != vista.id)
            {
                revisaoVistaMareAlta[jogador] = vista.revisao;
                idVistaMareAlta[jogador] = vista.id;
                selecaoMareAlta[jogador] = 0;
            }
            return selecaoMareAlta[jogador];
        }

        // Retorna se as setas foram pressionadas nesta janela; evita abrir o mapa
        // ao trocar a frequência no controle. Jogador 2 usa somente o próprio pad.
        private bool AtualizarSeletorMareAlta(int jogador)
        {
            var vista = VistaMareAltaLocal(jogador);
            if (jogador == 0 ? entradaP1Suspensa : entradaP2Suspensa ||
                !CostaUi.PadValido(secondPad)) return false;
            if (!PodeEscolherSinalMareAlta(jogador, vista)) return false;
            Gamepad pad = jogador == 1 ? secondPad : P1VinculadoLocal
                ? VinculoLocalUsaTeclado ? null : ControleVinculadoLocal
                : ControleAtualDoP1();
            var teclado = jogador == 0 ? TecladoDeJogoP1 : null;
            bool esquerda = pad?.dpad.left.wasPressedThisFrame == true || teclado?.leftArrowKey.wasPressedThisFrame == true;
            bool direita = pad?.dpad.right.wasPressedThisFrame == true || teclado?.rightArrowKey.wasPressedThisFrame == true;
            if (!esquerda && !direita) return false;
            if (esquerda != direita)
                selecaoMareAlta[jogador] = (SinalMareAlta(jogador, vista) + (esquerda ? 3 : 1)) & 3;
            return true;
        }

        private bool UsarMareAlta(int jogador)
        {
            var vista = VistaMareAltaLocal(jogador);
            bool naEntrada = PertoDaMareAlta(jogador);
            if (vista == null)
            {
                if (!naEntrada || (!session.Online && !MareAltaLocalLivre)) return false;
                if (session.Online)
                {
                    if (jogador != 0 || !session.MareAltaPodeEntrar) return false;
                    session.EntrarNaMareAlta();
                    return true;
                }

                bool solo = secondPlayer == null;
                if (mareAltaLocal == null && jogador != 0)
                {
                    ShowWorldNotice(L("Player 1 must register as pilot first.", "O P1 precisa se inscrever como piloto primeiro."));
                    return true;
                }
                mareAltaLocal ??= new CostaMareAlta(++proximaMareAltaLocal, solo, CapituloMareAlta(solo));
                if (mareAltaLocal.Entrar(jogador))
                {
                    inscritoMareAltaLocal = Time.unscaledTime + 120f;
                    RecolherMareAltaLocal();
                }
                return true;
            }

            if (vista.sinalAguarde > 0 && PodeEscolherSinalMareAlta(jogador, vista)) return true;
            if (!TentarAcaoMareAlta(jogador, vista, naEntrada, out var acao)) return false;
            if (session.Online) session.AgirNaMareAlta(vista, acao);
            else if (mareAltaLocal.Agir(jogador, vista.revisao, acao, AmostraMareAltaLocal(jogador, mareAltaLocal.Etapa)))
                RecolherMareAltaLocal();
            return true;
        }

        private bool TentarAcaoMareAlta(int jogador, CostaMareAltaVista v, bool naEntrada, out CostaMareAltaAcao acao)
        {
            acao = CostaMareAltaAcao.Sair;
            if (v.Fase == CostaMareAltaFase.Concluida && DuplaDoJogadorAPe(jogador)) return true;
            if (v.ausente || v.Fase == CostaMareAltaFase.Convite) return naEntrada;
            if (v.jogador == 0 && v.Fase == CostaMareAltaFase.Falhou &&
                (DuplaDoJogadorAPe(jogador) || jogador == 0 && EstouNaLancha && !usandoJet))
            {
                acao = CostaMareAltaAcao.Retomar;
                return true;
            }
            if (v.jogador == 0 && v.Fase == CostaMareAltaFase.Intervalo && DuplaDoJogadorAPe(jogador))
            {
                acao = CostaMareAltaAcao.Continuar;
                return true;
            }

            if (v.Etapa != null)
            {
                if (v.jogador == 1 && PodeEscolherSinalMareAlta(jogador, v))
                {
                    acao = (CostaMareAltaAcao)((int)CostaMareAltaAcao.LerSinal0 + SinalMareAlta(jogador, v));
                    // Consumir a tentativa durante a espera evita abrir a interação de outro objeto no mesmo cais.
                    return v.sinalAguarde == 0;
                }
                if (v.jogador == 0 && v.Etapa.Modo == CostaMareAltaModo.Tool && !v.piloto &&
                    AmostraMareAltaLocal(jogador, v.Etapa).PilotoNoAlvo)
                {
                    acao = CostaMareAltaAcao.Operar;
                    return true;
                }
            }
            return naEntrada;
        }

        private Vector3? DestinoMareAlta(int jogador)
        {
            var vista = VistaMareAltaLocal(jogador);
            if (vista == null) return null;
            if (vista.ausente) return CostaMareAltaCenario.Entrada;
            if (vista.jogador == 0 && EstouNaLancha &&
                (vista.Fase == CostaMareAltaFase.Intervalo || vista.Etapa?.Modo == CostaMareAltaModo.Tool ||
                    vista.Etapa?.Modo == CostaMareAltaModo.OnFoot))
                return CostaArquipelago.CaisMaisProximo(Lancha.pos);
            if (vista.Etapa == null) return null;
            if (vista.jogador == 1)
                return vista.navegador ? null : CostaMareAltaMundo.Alvo(vista.Etapa, 1);
            if (vista.piloto) return null;
            if (vista.Etapa.Modo == CostaMareAltaModo.Boat && !EstouNaLancha)
                return CostaArquipelago.CaisMaisProximo(player.transform.position);
            if (vista.Etapa.DescobrirRota && !vista.navegador) return null;
            return CostaMareAltaMundo.Alvo(vista.Etapa, 0);
        }

        private string OrientacaoMareAlta(int jogador, CostaMareAltaVista v)
        {
            string usar = jogador == 1 ? "X" : NomeDoAtalho(3, "Use", "Usar");
            bool entrada = PertoDaMareAlta(jogador);
            if (v == null)
            {
                if (!entrada || !(session.Online ? session.MareAltaPodeEntrar : MareAltaLocalLivre)) return "";
                bool solo = !session.Online && secondPlayer == null;
                int cap = session.Online ? 0 : CapituloMareAlta(solo);
                return usar + " · " + (cap > 0
                    ? L($"Resume chapter {cap + 1}", $"Retomar capítulo {cap + 1}")
                    : solo ? L("Start solo with radio assistance", "Começar solo com apoio pelo rádio")
                    : L("Join with your partner", "Participar com seu parceiro"));
            }
            if (v.Fase == CostaMareAltaFase.Convite)
                return L("Waiting for a second player at this board", "Aguardando outro jogador neste posto") +
                    (entrada ? "\n" + usar + " · " + L("Leave", "Sair") : "");
            if (v.ausente)
                return L("Waiting for your partner to return · Time paused", "Aguardando o parceiro voltar · Tempo pausado") +
                    (entrada ? "\n" + usar + " · " + L("Leave", "Sair") :
                        "\n" + L("Return to the marina board to leave.", "Volte ao posto da marina para sair."));
            if (v.Fase == CostaMareAltaFase.Falhou)
                return L("Time ran out. Progress up to this checkpoint is safe.", "O tempo acabou. O progresso até este ponto está salvo.") +
                    "\n" + (v.jogador == 0 ? usar + " · " + L("Retry checkpoint", "Tentar o checkpoint")
                    : L("Wait for the pilot to retry", "Aguarde o piloto tentar de novo"));
            if (v.Fase == CostaMareAltaFase.Intervalo)
                return v.Missao.Conclusao + "\n" + (v.jogador == 0 ? usar + " · " + L("Next chapter on foot", "Próximo capítulo a pé") :
                    L("Wait for the pilot to continue", "Aguarde o piloto continuar"));
            if (v.Fase == CostaMareAltaFase.Concluida)
                return v.Missao.Conclusao + "\n" + usar + " · " + L("Finish", "Finalizar");
            var etapa = v.Etapa;
            if (etapa == null) return "";
            if (entrada && !PodeEscolherSinalMareAlta(jogador, v) &&
                !(v.jogador == 0 && etapa.Modo == CostaMareAltaModo.Tool &&
                    AmostraMareAltaLocal(jogador, etapa).PilotoNoAlvo && !v.piloto))
                return usar + " · " + L("Leave this campaign", "Sair desta campanha");
            if (v.jogador == 1)
            {
                if (v.navegador) return L("Signal relayed. Wait for the pilot.", "Sinal enviado. Aguarde o piloto.");
                if (!PodeEscolherSinalMareAlta(jogador, v))
                    return L("Go to the radio marker.", "Vá à marca do rádio.") + "\n" + etapa.FalaNavegador;
                if (v.sinalAguarde > 0) return L($"Interference · retry in {v.sinalAguarde}s",
                    $"Interferência · tente em {v.sinalAguarde}s");
                string instrucoes = CostaUi.DicasDeToque && jogador == 0 ? "‹   ›" : "←   →";
                return etapa.DicaNavegador + "\n" + instrucoes + "   " +
                    CostaMareAltaMissoes.GetSinal(SinalMareAlta(jogador, v)) + "   " + usar + " · " + L("Send", "Enviar");
            }
            if (v.piloto) return L("In position · Wait for your radio lead.", "Em posição · Aguarde o sinal do rádio.");
            if (etapa.Modo == CostaMareAltaModo.Boat && !EstouNaLancha)
                return L("Board the launch at the dock.", "Embarque na lancha no cais.") + "\n" + etapa.FalaPiloto;
            if (etapa.DescobrirRota && !v.navegador)
                return L("Wait for your partner to relay the route.", "Aguarde o parceiro liberar a rota.") + "\n" + etapa.FalaPiloto;
            if (etapa.Modo == CostaMareAltaModo.Tool &&
                AmostraMareAltaLocal(jogador, etapa).PilotoNoAlvo)
                return etapa.Objetivo + "\n" + usar + " · " + L("Operate", "Operar");
            return etapa.Objetivo + "\n" + etapa.FalaPiloto;
        }

        private void DesenharMareAlta(int jogador, Camera camera)
        {
            if (camera == null || !camera.isActiveAndEnabled || inMenu || overlay != FieldOverlay.None || chatOpen ||
                deathScreen.BlocksGameplay || photoActive || CostaTouch.Available && jogador != 0) return;
            var v = VistaMareAltaLocal(jogador);
            string corpo = OrientacaoMareAlta(jogador, v);
            if (string.IsNullOrEmpty(corpo)) return;
            bool toque = jogador == 0 && CostaTouch.Available && v != null && PodeEscolherSinalMareAlta(jogador, v);
            if (Event.current.type != EventType.Repaint && !toque) return;
            var segura = SafeAreaFitter.AreaDaTela;
            Rect janela = camera.pixelRect;
            float esq = Mathf.Max(segura.xMin, janela.xMin), dir = Mathf.Min(segura.xMax, janela.xMax);
            float topo = Screen.height - Mathf.Min(segura.yMax, janela.yMax);
            float escala = SafeAreaFitter.Current.Scale;
            float largura = Mathf.Min(dir - esq - 16f, 490f * escala);
            if (largura < 140f) return;
            float altura = Mathf.Min(janela.height * .46f, (toque ? 138f : 99f) * escala);
            if (altura < 56f) return;
            Rect r = new((esq + dir - largura) * .5f, topo + 12f, largura, altura);
            mareAltaCaixa ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            mareAltaTexto ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true };
            mareAltaCaixa.fontSize = Mathf.Clamp(Mathf.RoundToInt(14f * escala), 12, 22);
            mareAltaTexto.fontSize = Mathf.Clamp(Mathf.RoundToInt(14f * escala), 12, 22);
            string titulo = v == null ? NomeMareAlta :
                $"{v.missao + 1}/{CostaMareAltaMissoes.Count} · " +
                (v.jogador == 0 ? L("Pilot", "Piloto") : L("Navigator", "Navegador")) +
                (v.segundos > 0 ? $" · {v.segundos / 60}:{v.segundos % 60:00}" : "") +
                $" · {v.Missao.Titulo}";
            GUI.Box(r, titulo, mareAltaCaixa);
            GUI.Label(new Rect(r.x + 8f, r.y + 23f * escala, r.width - 16f, r.height - 25f * escala), corpo, mareAltaTexto);
            if (toque)
            {
                float w = Mathf.Min(85f * escala, r.width * .24f), h = Mathf.Min(40f * escala, r.height * .35f);
                float y = r.yMax - h - 5f;
                if (GUI.Button(new Rect(r.x + 7f, y, w, h), "‹"))
                    selecaoMareAlta[0] = (SinalMareAlta(0, v) + 3) & 3;
                if (GUI.Button(new Rect(r.xMax - w - 7f, y, w, h), "›"))
                    selecaoMareAlta[0] = (SinalMareAlta(0, v) + 1) & 3;
            }
        }
    }
}
