using UnityEngine;
using Cue = CostaLivre.CostaEffects.Cue;
using static CostaLivre.CostaDupla;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaDupla duplaLocal;
        private int proximaAtividadeLocal;
        private readonly Vista[] vistasLocaisDaDupla = { new Vista(), new Vista() };
        private readonly CostaLedger.Account[] contaDaDuplaLocal = new CostaLedger.Account[1];
        private float premioDaDuplaLocalEm, balsaPartiuEm = -1f;
        private Transform postosDaDupla, cenarioDaBalsa, balsa, plataformaDaBalsa, marcaDaRota;
        private Renderer luzDoCais;
        private TextMesh desvioA, desvioB;
        private int ultimoTrechoDasPlacas = -1;
        private Material luzCaisApagada, luzCaisAcesa;
        private HarborCharacter[] passageirosDaBalsa;
        private int ultimoEmbarqueApresentado = -1;
        private Fase ultimaFaseDaDupla;
        private int ultimaDuplaApresentada;
        private float ultimoProgressoDoPassageiro;
        private GUIStyle placaDaDuplaHud;

        private Vista VistaDupla(int jogador = 0) => session?.Online == true
            ? session.DuplaNaSala : duplaLocal != null ? vistasLocaisDaDupla[jogador] : null;
        private bool TemporalDaBalsa => VistaDupla() is { tipo: Tipo.Balsa, fase: Fase.Estrada or Fase.Cais or Fase.Despedida };
        private bool DuplaLocalLivre => secondPlayer != null && CampanhaPrincipalPausada &&
            session?.Online == false && !session.Hosting && !session.Connecting && !session.EmRetomada && mareAltaLocal == null &&
            !tutorialDaBalsaAtivo && !FreteAtivo && deposito == null && !UsandoPlanoSolo && !jobs.InProgress &&
            !Carga21Ativa && !Servico21Ativo && turnoP2?.Ativo != true && sideJobs?.Active != true &&
            !MissaoCriada23Ativa && !CorridaCriada23Ativa && !boliche22.Ativo && !ceu22.Ativo &&
            !chamado.Ativo && !RachaEmCurso && !EstouNaLancha && !Mergulhando && wantedLevel == 0;

        private bool DuplaDoJogadorAPe(int jogador) => jogador == 0
            ? !entradaP1Suspensa && car == null && grounded && CurrentSeat < 0 && CurrentLift < 0 &&
                !vehicleMotion.Active && !EstouNaLancha && !Mergulhando && !ParkourActive && !deathScreen.BlocksGameplay
            : !entradaP2Suspensa && carroP2 == null && secondPlayer != null && secondPlayer.isGrounded && secondHealth > 0;

        private static bool TentarPostoDaDupla(Vector3 pos, out Tipo tipo)
        {
            for (int i = (int)Tipo.Balsa; i <= (int)Tipo.Entregas; i++)
            {
                tipo = (Tipo)i;
                if (CostaDuplaMapa.Perto(pos, CostaDuplaMapa.Inicio(tipo))) return true;
            }
            tipo = default;
            return false;
        }

        private bool UsarDupla(int jogador)
        {
            if (!DuplaDoJogadorAPe(jogador)) return false;
            Vector3 pos = (jogador == 0 ? player : secondPlayer).transform.position;
            if (session.Online && (!session.DuplaDisponivelNaSala || jogador != 0)) return false;

            Vista vista = VistaDupla(jogador);
            if (vista is { fase: not Fase.Convite })
            {
                int slot = vista.jogador;
                if (slot < 0 || !CostaDuplaMapa.AcaoLocal(vista, slot, pos, out Acao acao)) return false;
                if (session.Online) session.AgirNaDupla(vista, acao);
                else
                {
                    int outro = 1 - jogador;
                    bool juntos = DuplaDoJogadorAPe(outro) && CostaDuplaMapa.Perto(
                        (outro == 0 ? player : secondPlayer).transform.position, CostaDuplaMapa.Troca, 4.5f);
                    duplaLocal.Agir(jogador, vista.revisao, acao, apto: true, perto: true, outroNaTroca: juntos);
                    RecolherVistasDaDuplaLocal();
                }
                return true;
            }

            if (!TentarPostoDaDupla(pos, out Tipo tipo)) return false;
            if (session.Online)
            {
                if (vista == null || vista.tipo == tipo && vista.jogador < 0)
                    session.EntrarNaDupla(tipo);
                else ShowWorldNotice(L("This team is already registered or the station is busy.",
                    "A dupla já está inscrita ou o posto está ocupado."));
                return true;
            }
            if (!DuplaLocalLivre) return false;
            duplaLocal ??= new CostaDupla(tipo, ++proximaAtividadeLocal);
            if (duplaLocal.Atividade != tipo)
                ShowWorldNotice(L("Finish the activity already chosen by your team.", "Conclua a atividade já escolhida pela dupla."));
            else
            {
                duplaLocal.Inscrever(jogador);
                RecolherVistasDaDuplaLocal();
                if (duplaLocal.Etapa == Fase.Estrada)
                    effects?.Play(Cue.Discovery, .63f);
            }
            return true;
        }

        private void AtualizarDuplaLocal()
        {
            if (duplaLocal == null) return;
            if (secondPlayer == null || session.Online || !CampanhaPrincipalPausada)
            {
                EncerrarDuplaLocal();
                return;
            }

            var um = CostaDuplaMapa.Observar(vistasLocaisDaDupla[0], car?.Root.position ?? player.transform.position,
                !entradaP1Suspensa, DuplaDoJogadorAPe(0), CanUseDrivingControls && car != null && !car.IsBike && !car.Wrecked,
                car?.Speed ?? 0f);
            Vector3 localP2 = carroP2?.Root.position ?? secondPlayer.transform.position;
            var dois = CostaDuplaMapa.Observar(vistasLocaisDaDupla[1], localP2,
                !entradaP2Suspensa, DuplaDoJogadorAPe(1), carroP2 != null && !carroP2.IsBike && !carroP2.Wrecked,
                carroP2?.Speed ?? 0f);
            duplaLocal.Avancar(Time.deltaTime, um, dois, CostaDuplaMapa.Metros(duplaLocal.Embarcados));
            if (duplaLocal.Etapa == Fase.Pagamento && Time.unscaledTime >= premioDaDuplaLocalEm)
            {
                contaDaDuplaLocal[0] = jobs.Account;
                bool pago = duplaLocal.Atividade == Tipo.Balsa ? jobs.Ledger.ConcluirBalsa(contaDaDuplaLocal) :
                    jobs.Ledger.RewardGroup(contaDaDuplaLocal, duplaLocal.Atividade == Tipo.Revezamento ? 600 : 900);
                if (pago)
                {
                    duplaLocal.MarcarPaga();
                    effects?.Play(Cue.Reward, .72f);
                }
                else premioDaDuplaLocalEm = Time.unscaledTime + 2f;
            }
            RecolherVistasDaDuplaLocal();
        }

        private void RecolherVistasDaDuplaLocal()
        {
            if (duplaLocal.Encerrada) EncerrarDuplaLocal();
            else
                for (int i = 0; i < 2; i++) duplaLocal.Ler(vistasLocaisDaDupla[i], i);
        }

        private void EncerrarDuplaLocal()
        {
            duplaLocal = null;
            premioDaDuplaLocalEm = 0f;
            contaDaDuplaLocal[0] = null;
        }

        private static string TituloDaDupla(Tipo tipo) => tipo switch
        {
            Tipo.Revezamento => L("Waterfront relay", "Revezamento na orla"),
            Tipo.Entregas => L("Duo deliveries", "Entregas em dupla"),
            _ => L("Last Ferry", "Última Balsa")
        };

        private string DicaDaDupla(int jogador)
        {
            Vista v = VistaDupla(jogador);
            Vector3 pos = (jogador == 0 ? player : secondPlayer).transform.position;
            string acao = jogador == 0 ? NomeDoAtalho(3, "Use", "Usar") : "X";
            if (v == null || v.fase == Fase.Convite)
            {
                if (!TentarPostoDaDupla(pos, out Tipo tipo) ||
                    (session.Online ? !session.DuplaDisponivelNaSala : !DuplaLocalLivre)) return "";
                if (v != null && v.tipo != tipo)
                    return L("Active station: ", "Posto ativo: ") + TituloDaDupla(v.tipo);
                if (v is { jogador: >= 0 } && (v.inscritos & (1 << v.jogador)) != 0)
                    return L("Partner must join here", "Seu parceiro precisa entrar neste posto");
                return acao + " · " + TituloDaDupla(tipo);
            }
            if (v.jogador < 0) return "";
            if (v.tipo == Tipo.Balsa && v.fase == Fase.Estrada && v.segundos > LimiteBalsa - 6)
                return L("Storm knocked out the quay power. The ferry needs your help.",
                    "A tempestade cortou a energia do cais. A balsa precisa de vocês.");
            if (v.parceiroAusente && v.EmAndamento)
                return L("Checkpoint kept · Waiting for your partner", "Checkpoint preservado · Aguardando seu parceiro");
            bool principal = v.papel == 0;
            if (CostaDuplaMapa.AcaoLocal(v, v.jogador, pos, out Acao acaoNoMundo))
            {
                if (acaoNoMundo == Acao.Trocar) return acao + L(" · Both players agree to swap roles", " · Os dois confirmam a troca de funções");
                if (acaoNoMundo == Acao.Sair) return acao + L(" · End activity", " · Encerrar atividade");
                if (acaoNoMundo == Acao.Retomar) return acao + L(" · Retry from checkpoint", " · Retomar do checkpoint");
                if (acaoNoMundo is Acao.RotaA or Acao.RotaB)
                    return acao + (acaoNoMundo == Acao.RotaA ? L(" · Mark route A", " · Marcar desvio A") :
                        L(" · Mark route B", " · Marcar desvio B"));
                if (v.fase == Fase.Caixas)
                    return acao + ((v.caixas & (1 << v.jogador)) == 0 ? L(" · Pick up your box", " · Recolher sua caixa")
                        : L(" · Deliver your box", " · Entregar sua caixa"));
                if (v.fase == Fase.Cais && !principal)
                    return acao + L(" · Guide the passenger", " · Conduzir o passageiro");
                if (v.fase == Fase.Cais && principal && !v.operadorAcionou)
                {
                    if (v.plataforma >= 1f) return acao + L(" · Lower the platform", " · Baixar a plataforma");
                    if (v.embarque >= 1f) return acao + L(" · Raise the platform", " · Elevar a plataforma");
                }
            }
            return v.fase switch
            {
                Fase.Estrada when v.trecho == Trechos => principal
                    ? L("Driver · Park the support car at the quay", "Motorista · Estacione o carro de apoio no cais")
                    : L("Navigator · Head to the quay", "Navegador · Vá para o cais"),
                Fase.Estrada when principal => v.rota < 0
                    ? L("Driver · Take a car and wait for the route marker", "Motorista · Pegue um carro de apoio e aguarde o desvio")
                    : v.alternativa ? L("Driver · Take the alternate route", "Motorista · Siga o desvio alternativo")
                    : L($"Driver · Follow marker {v.trecho + 1}/{Trechos}", $"Motorista · Passe pelo marco {v.trecho + 1}/{Trechos}"),
                Fase.Estrada => v.rota < 0
                    ? L("Navigator · Read the diversion boards and mark a route", "Navegador · Leia as placas de desvio e marque uma rota")
                    : L("Navigator · Route marked. Monitor your partner", "Navegador · Desvio marcado. Acompanhe seu parceiro"),
                Fase.Cais when principal => v.operadorAcionou
                    ? L($"Operator · Stay at the controls ({v.plataforma:P0})", $"Operador · Fique no comando ({v.plataforma:P0})")
                    : L($"Operator · Platform ready, {v.passageiros}/{Passageiros} aboard", $"Operador · Plataforma pronta, {v.passageiros}/{Passageiros} a bordo"),
                Fase.Cais => v.seguindo
                    ? L($"Escort · Stay with the passenger ({v.passageiros + 1}/{Passageiros})",
                        $"Escolta · Acompanhe o passageiro ({v.passageiros + 1}/{Passageiros})")
                    : L("Escort · Meet the next passenger at the shelter", "Escolta · Busque o próximo passageiro no abrigo"),
                Fase.Despedida => L("All aboard · Meet your partner on the pier", "Todos a bordo · Encontre seu parceiro no píer"),
                Fase.Volta when v.trecho == MarcosDaVolta => L("Meet at the exchange to pass the baton", "Encontrem-se no posto para passar o bastão"),
                Fase.Volta when principal => L($"Run the waterfront route · Marker {v.trecho + 1}/{MarcosDaVolta}",
                    $"Corra pela orla · Marco {v.trecho + 1}/{MarcosDaVolta}"),
                Fase.Volta => L("Wait for the baton at the exchange", "Aguarde o bastão no posto"),
                Fase.Caixas when (v.entregas & (1 << v.jogador)) != 0 =>
                    L("Box delivered · Wait for your partner", "Caixa entregue · Aguarde seu parceiro"),
                Fase.Caixas => (v.caixas & (1 << v.jogador)) == 0 ? L("Pick up your box", "Recolha sua caixa")
                    : L("Deliver your box to the marked address", "Entregue sua caixa no endereço marcado"),
                Fase.Pagamento => L("Saving the result…", "Gravando o resultado…"),
                Fase.Concluida when v.tipo == Tipo.Balsa => L("All passengers safe · Completion saved", "Passageiros a salvo · Conclusão gravada"),
                Fase.Concluida => L("Activity completed · Reward saved", "Atividade concluída · Recompensa gravada"),
                Fase.Falhou => v.retomavel ? L("Ferry delayed · Return to a checkpoint", "Balsa atrasada · Volte a um checkpoint") :
                    L("Time ran out", "O tempo acabou"),
                _ => ""
            };
        }

        private void VistaDuplaNoHud(out string dica, out bool objetivo)
        {
            dica = DicaDaDupla(0);
            objetivo = dica.Length > 0 && VistaDupla() is { fase: not Fase.Convite };
        }

        private Vector3? DestinoDaDupla(int jogador)
        {
            Vista v = VistaDupla(jogador);
            if (v == null || v.jogador < 0) return null;
            bool principal = v.papel == 0;
            return v.fase switch
            {
                Fase.Convite => CostaDuplaMapa.Inicio(v.tipo),
                Fase.Estrada when v.trecho == Trechos => principal ? CostaDuplaMapa.Estacionar : CostaDuplaMapa.Comando,
                Fase.Estrada when principal => v.rota >= 0 ? CostaDuplaMapa.Desvio(v.trecho, v.rota) : null,
                Fase.Estrada => v.rota < 0 ? CostaDuplaMapa.RadioA : CostaDuplaMapa.RadioB,
                Fase.Cais when principal => CostaDuplaMapa.Comando,
                Fase.Cais when v.seguindo && v.embarque < .87f => CostaDuplaMapa.Plataforma,
                Fase.Cais => CostaDuplaMapa.Passageiro(v.passageiros, v.embarque),
                Fase.Despedida => CostaDuplaMapa.Despedida,
                Fase.Volta => principal ? CostaDuplaMapa.ObjetivoDaVolta(v.trecho) : CostaDuplaMapa.InicioVolta,
                Fase.Caixas when (v.entregas & (1 << v.jogador)) == 0 =>
                    CostaDuplaMapa.ObjetivoDaCaixa(v.jogador, v.caixas),
                Fase.Falhou when v.retomavel => CostaDuplaMapa.Troca,
                _ => null
            };
        }

        private void DesenharDuplaLocal(bool segundo, Rect vista, int alturaTela)
        {
            string dica = DicaDaDupla(segundo ? 1 : 0);
            if (dica.Length == 0) return;
            Vista v = VistaDupla(segundo ? 1 : 0);
            Rect segura = SafeAreaFitter.AreaDaTela;
            float l = Mathf.Max(vista.xMin, segura.xMin), r = Mathf.Min(vista.xMax, segura.xMax);
            float y = alturaTela - Mathf.Max(vista.yMin, segura.yMin);
            float w = Mathf.Min(r - l - 18f, 440f);
            if (w <= 0f) return;
            placaDaDuplaHud ??= new GUIStyle(GUI.skin.box)
                { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 15 };
            string texto = v?.EmAndamento == true && v.segundos > 0
                ? $"{TituloDaDupla(v.tipo)}  {v.segundos / 60}:{v.segundos % 60:00}\n{dica}" : dica;
            GUI.Box(new Rect((l + r - w) * .5f, y - 115f, w, 64f), texto, placaDaDuplaHud);
        }

        private void ApresentarDuplaNoMundo()
        {
            if (!worldReady || player == null) return;
            Vista vista = VistaDupla();
            bool perto = CostaDuplaMapa.Perto(player.transform.position, CostaDuplaMapa.Central, 110f) ||
                secondPlayer != null && CostaDuplaMapa.Perto(secondPlayer.transform.position, CostaDuplaMapa.Central, 110f);
            if (postosDaDupla == null && perto) MontarPostosDaDupla();
            if (postosDaDupla != null)
            {
                bool habilitado = (session.Online ? session.DuplaDisponivelNaSala : secondPlayer != null && CampanhaPrincipalPausada);
                if (postosDaDupla.gameObject.activeSelf != habilitado) postosDaDupla.gameObject.SetActive(habilitado);
            }

            bool mostrar = vista is { tipo: Tipo.Balsa, fase: not (Fase.Convite or Fase.Encerrada) };
            if (mostrar && cenarioDaBalsa == null) MontarBalsaDeResgate();
            if (cenarioDaBalsa == null) return;
            if (cenarioDaBalsa.gameObject.activeSelf != mostrar) cenarioDaBalsa.gameObject.SetActive(mostrar);
            if (!mostrar)
            {
                ultimaDuplaApresentada = 0;
                return;
            }

            bool nova = ultimaDuplaApresentada != vista.id;
            bool mudou = nova || ultimaFaseDaDupla != vista.fase;
            if (mudou)
            {
                ultimaDuplaApresentada = vista.id;
                ultimaFaseDaDupla = vista.fase;
                balsaPartiuEm = vista.fase == Fase.Concluida ? Time.time : -1f;
                luzDoCais.sharedMaterial = vista.fase is Fase.Estrada or Fase.Cais
                    ? luzCaisApagada : luzCaisAcesa;
                if (vista.jogador >= 0 && session.Online && vista.fase == Fase.Concluida)
                    effects?.Play(Cue.Reward, .72f);
            }
            if (desvioA != null && (nova || ultimoTrechoDasPlacas != vista.trecho))
            {
                ultimoTrechoDasPlacas = vista.trecho;
                desvioA.text = CostaDuplaMapa.PlacaDoDesvio(vista.trecho, 0);
                desvioB.text = CostaDuplaMapa.PlacaDoDesvio(vista.trecho, 1);
            }
            bool marcarRota = vista is { fase: Fase.Estrada, rota: >= 0 };
            if (marcaDaRota.gameObject.activeSelf != marcarRota) marcaDaRota.gameObject.SetActive(marcarRota);
            if (marcarRota)
                marcaDaRota.position = CostaDuplaMapa.Desvio(vista.trecho, vista.rota) + Vector3.up * .42f;
            plataformaDaBalsa.localPosition = CostaDuplaMapa.Plataforma + Vector3.up * (vista.plataforma * .68f);
            float viagem = balsaPartiuEm < 0f ? 0f : Mathf.Clamp01((Time.time - balsaPartiuEm) / 17f);
            balsa.localPosition = new Vector3(89.8f, -.31f, 58.7f) + Vector3.right * (30f * viagem);
            for (int i = 0; i < passageirosDaBalsa.Length; i++)
            {
                HarborCharacter pessoa = passageirosDaBalsa[i];
                bool aBordo = i < vista.passageiros;
                float progresso = i == vista.passageiros ? vista.embarque : 0f;
                Vector3 pos = aBordo ? balsa.localPosition + new Vector3((i % 2 - .5f) * 1.18f, .87f, (i / 2 - 1.5f) * 1.05f)
                    : CostaDuplaMapa.Passageiro(i, progresso);
                if (!aBordo && progresso >= .999f) pos.y += vista.plataforma * .68f;
                bool andando = !aBordo && i == vista.passageiros && ultimoEmbarqueApresentado == i &&
                    progresso > ultimoProgressoDoPassageiro;
                Vector3 rumo = pos - pessoa.Root.position;
                rumo.y = 0f;
                if (rumo.sqrMagnitude > .002f && andando) pessoa.Root.rotation = Quaternion.LookRotation(rumo);
                pessoa.Root.position = pos;
                pessoa.Animate(andando ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle, snap: nova);
            }
            ultimoEmbarqueApresentado = vista.passageiros;
            ultimoProgressoDoPassageiro = vista.embarque;
        }

        private void MontarPostosDaDupla()
        {
            postosDaDupla = new GameObject("Postos Costa em Dupla").transform;
            postosDaDupla.SetParent(transform, false);
            Placa("ÚLTIMA BALSA", CostaDuplaMapa.Central);
            Placa("REVEZAMENTO", CostaDuplaMapa.InicioVolta);
            Placa("ENTREGAS EM DUPLA", CostaDuplaMapa.InicioEntregas);
            desvioA = Placa(CostaDuplaMapa.PlacaDoDesvio(0, 0), CostaDuplaMapa.RadioA);
            desvioB = Placa(CostaDuplaMapa.PlacaDoDesvio(0, 1), CostaDuplaMapa.RadioB);
            Placa("TROCA DE FUNÇÕES", CostaDuplaMapa.Troca);
            Placa("ENCERRAR", CostaDuplaMapa.Saida);
            TextMesh Placa(string texto, Vector3 ponto)
            {
                var quadro = harbor.Part(postosDaDupla, PrimitiveType.Cube, texto, ponto + Vector3.up * .93f,
                    new Vector3(1.55f, .62f, .12f), new Color(.10f, .19f, .20f));
                harbor.Part(quadro.transform.parent, PrimitiveType.Cube, "Suporte do posto", ponto + Vector3.up * .36f,
                    new Vector3(.11f, .73f, .13f), HarborBlockout.Mint);
                TextMesh rotulo = harbor.Sign(texto, ponto + new Vector3(0, 1.02f, -.069f), .078f, Color.white);
                rotulo.transform.SetParent(quadro.transform, true);
                return rotulo;
            }
        }

        private void MontarBalsaDeResgate()
        {
            cenarioDaBalsa = new GameObject("Operação Última Balsa").transform;
            cenarioDaBalsa.SetParent(transform, false);
            balsa = new GameObject("Balsa de evacuação").transform;
            balsa.SetParent(cenarioDaBalsa, false);
            Color petroleo = new(.08f, .19f, .23f), amarelo = new(.96f, .69f, .20f), gelo = new(.72f, .83f, .83f);
            harbor.Part(balsa, PrimitiveType.Cube, "Casco de aço", new(0, .15f, 0), new(4.5f, .75f, 7.4f), petroleo);
            harbor.Part(balsa, PrimitiveType.Cube, "Convés de embarque", new(0, .64f, 0), new(4.25f, .27f, 7.12f), gelo);
            harbor.Part(balsa, PrimitiveType.Cube, "Cabine da balsa", new(0, 1.41f, 2.68f), new(2.95f, 1.42f, 1.53f), petroleo);
            harbor.Part(balsa, PrimitiveType.Cube, "Vidro da cabine", new(0, 1.65f, 1.90f), new(2.6f, .53f, .072f), HarborBlockout.Mint);
            harbor.Part(balsa, PrimitiveType.Cube, "Cobertura", new(0, 2.07f, 2.69f), new(3.32f, .17f, 1.87f), amarelo);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                harbor.Part(balsa, PrimitiveType.Cube, "Faixa de segurança", new(lado * 2.27f, .31f, 0), new(.060f, .19f, 6.95f), amarelo);
                for (int i = 0; i < 4; i++)
                    harbor.Part(balsa, PrimitiveType.Cube, "Pontalete do convés", new(lado * 2.07f, .99f, -3.2f + i * 1.83f),
                        new(.096f, .65f, .096f), petroleo);
                harbor.Part(balsa, PrimitiveType.Cube, "Guarda-corpo do convés", new(lado * 2.07f, 1.29f, -.47f),
                    new(.08f, .10f, 5.65f), gelo);
            }
            plataformaDaBalsa = new GameObject("Plataforma de carga").transform;
            plataformaDaBalsa.SetParent(cenarioDaBalsa, false);
            harbor.Part(plataformaDaBalsa, PrimitiveType.Cube, "Rampa de embarque", new(1.2f, 0, 0), new(3.75f, .12f, 1.75f), amarelo);
            harbor.Part(cenarioDaBalsa, PrimitiveType.Cube, "Comando da plataforma", CostaDuplaMapa.Comando + Vector3.up * .51f,
                new(.58f, .98f, .52f), petroleo);
            var lampada = harbor.Part(cenarioDaBalsa, PrimitiveType.Sphere, "Luz de operação", CostaDuplaMapa.Comando + Vector3.up * 1.07f,
                new(.26f, .22f, .26f), amarelo);
            luzDoCais = lampada.GetComponent<Renderer>();
            luzCaisAcesa = luzDoCais.sharedMaterial;
            luzCaisApagada = harbor.MaterialDeCena(new Color(.29f, .10f, .055f));
            marcaDaRota = harbor.Part(cenarioDaBalsa, PrimitiveType.Cylinder, "Luz de desvio",
                Vector3.zero, new(1.25f, .41f, 1.25f), amarelo).transform;
            passageirosDaBalsa = new HarborCharacter[Passageiros];
            for (int i = 0; i < Passageiros; i++)
                passageirosDaBalsa[i] = harbor.Person("Passageiro " + (i + 1), cenarioDaBalsa,
                    CostaDuplaMapa.Passageiro(i, 0f), Color.Lerp(petroleo, amarelo, .12f + i * .12f));
        }
    }
}
