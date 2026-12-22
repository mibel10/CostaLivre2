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
        private readonly CostaEsteiraDaLancha esteiraLancha=new(),esteiraJet=new();
        private CostaArquipelago.Barco origemEsteiraLancha,origemEsteiraJet;

        private void LimparEsteirasDaMarina()
        {
            esteiraLancha.Limpar();esteiraJet.Limpar();
            origemEsteiraLancha=origemEsteiraJet=null;
        }

        private void AtualizarEsteirasDaMarina()
        {
            if(!worldReady||inMenu||worldLoading||worldLoadFailed||blockingWorldLoad||trocandoSlot||TransicaoDaSala||
                aplicativoSuspenso||pausedForFocus||!Application.isFocused||followCamera==null)
            {LimparEsteirasDaMarina();return;}
            if(photoActive)return; // congela a espuma junto com o retrato.
            var lancha=session?.Online==true?session.BarcoDaSessao:barcoSolo;
            var jetAtivo=usandoJet&&!JetEmRede?jetSolo:null;
            if(!ReferenceEquals(origemEsteiraLancha,lancha)){esteiraLancha.Limpar();origemEsteiraLancha=lancha;}
            if(!ReferenceEquals(origemEsteiraJet,jetAtivo)){esteiraJet.Limpar();origemEsteiraJet=jetAtivo;}
            Atualizar(esteiraLancha,lancha,modeloDaLancha,false);
            Atualizar(esteiraJet,jetAtivo,modeloDoJet,true);

            void Atualizar(CostaEsteiraDaLancha efeito,CostaArquipelago.Barco barco,Transform modelo,bool jet)
            {
                if(barco==null||modelo==null||efeito.Indisponivel){efeito.Limpar();return;}
                if(Mathf.Abs(barco.velocidade)<.9f&&!efeito.TemRastro)return;
                float agora=Time.time;
                if(!efeito.PrecisaAtualizar(agora))return;
                Vector3 p=modelo.position;
                float distancia=(followCamera.transform.position-p).sqrMagnitude;
                if(secondCamera!=null&&secondCamera.isActiveAndEnabled)
                    distancia=Mathf.Min(distancia,(secondCamera.transform.position-p).sqrMagnitude);
                if(distancia>60f*60f){efeito.Limpar();return;}
                efeito.Atualizar(transform,modelo,barco.velocidade,jet,cityNight,agora,harbor.DeslocamentoDaMareVisual);
            }
        }

        private float proximoComandoBarco;
        private CostaTreinoDoCanal treinoDoCanal;
        private CostaLedger.Account contaDoCanal;
        private int slotDoCanal;
        private CostaRecordeDoCanal recordeDoCanal;
        private CostaLedger.Account contaDoRecordeCanal;
        private int slotDoRecordeCanal=-1;
        private bool DonoDoRecordeCanal=>ReferenceEquals(contaDoRecordeCanal,jobs?.Account)&&
            contaDoRecordeCanal!=null&&slotDoRecordeCanal==CostaSlots.Atual;
        private void PrepararRecordeCanal()
        {
            if(DonoDoRecordeCanal)return;
            recordeDoCanal=default;
            contaDoRecordeCanal=jobs?.Account;slotDoRecordeCanal=CostaSlots.Atual;
        }

        private string textoCanal,usarCanal;
        private int segundosCanal,portaoCanal;
        private bool idiomaCanal;


        private bool PodeIniciarCanal=>Lazer22Livre&&LazerExclusivoDisponivel()&&!BecoAtivo&&!EventoSantaLuzAtivo&&
            !photoActive&&!pursuit&&wantedLevel==0&&jobs?.Account!=null&&!UsandoPlanoSolo&&!AberturaAtiva;
        private bool ContextoDoCanal=>worldReady&&enteredRun&&IsSinglePlayer&&CampanhaPrincipalPausada&&secondPlayer==null&&
            !usandoJet&&!travessiaGuiada.Ativa&&!MareAltaLocalEmAndamento&&!ancoraDaMarina.Baixada&&
            !photoActive&&!trocandoSlot&&!worldLoading&&!worldLoadFailed&&!blockingWorldLoad&&
            !inMenu&&!aplicativoSuspenso&&!pausedForFocus&&!CenaLocalIsolada&&!AberturaAtiva&&!UsandoPlanoSolo&&
            session!=null&&!session.Hosting&&!session.Connecting&&cinematics?.Active!=true&&
            !deathScreen.BlocksGameplay&&!pursuit&&wantedLevel==0&&
            barcoSolo?.piloto==1&&barcoSolo.passageiro==0&&
            contaDoCanal!=null&&ReferenceEquals(contaDoCanal,jobs?.Account)&&slotDoCanal==CostaSlots.Atual;

        private void EncerrarCanal()
        {treinoDoCanal=default;contaDoCanal=null;textoCanal=null;usarCanal=null;}

        private void ObservarCanal(CostaArquipelago.Barco barco,Vector3 antes,float delta)
        {
            if(!treinoDoCanal.Ativo)return;
            if(barco!=barcoSolo||!ContextoDoCanal){EncerrarCanal();return;}
            var r=treinoDoCanal.Avancar(antes.x,antes.z,barco.pos.x,barco.pos.z,barco.velocidade,delta);
            switch(r)
            {
                case CostaTreinoDoCanal.Resultado.Boia:
                    ShowWorldNotice(L($"Buoys {treinoDoCanal.Portao}/3",$"Boias {treinoDoCanal.Portao}/3"));break;
                case CostaTreinoDoCanal.Resultado.Completo:
                    string medalha=treinoDoCanal.Medalha==3?L("Gold","Ouro"):
                        treinoDoCanal.Medalha==2?L("Silver","Prata"):L("Bronze","Bronze");
                    string novoRecorde=DonoDoRecordeCanal&&recordeDoCanal.Confirmar(treinoDoCanal.Sentido,treinoDoCanal.Tempo)?
                        L(" · Best!"," · Recorde!"):"";
                    ShowWorldNotice(L($"Channel · {medalha} · {treinoDoCanal.Tempo:0.0}s",$"Canal · {medalha} · {treinoDoCanal.Tempo:0.0}s")+novoRecorde);
                    EncerrarCanal();break;
                case CostaTreinoDoCanal.Resultado.Fora:
                    ShowWorldNotice(L("Channel missed · Cross between the buoys.","Canal perdido · Passe entre as boias."));
                    EncerrarCanal();break;
                case CostaTreinoDoCanal.Resultado.Expirou:
                    ShowWorldNotice(L("Channel time over.","Tempo do canal encerrado."));EncerrarCanal();break;
            }
        }

        private CostaArquipelago.Barco Lancha => usandoJet ? jetSolo : session?.Online == true ? session.BarcoDaSessao : barcoSolo;
        private int MeuAssento => session?.Online == true ? session.Local.id : 1;
        private bool EstouNaLancha => Lancha?.ABordo(MeuAssento) == true;
        // Em Maré Alta, P1 pilota e P2 opera o rádio em terra. Se a atividade
        // terminar antes da atracação, P1 ainda precisa poder desembarcar.
        private bool LanchaBloqueadaNaTelaDividida =>
            secondPlayer != null && !MareAltaLocalUsaLancha && !EstouNaLancha;

        private CostaPoseDeEmbarcacao poseLancha,poseJet;
        private static void AplicarPoseDaEmbarcacao(Transform modelo,Vector3 pos,float rumo,
            ref CostaPoseDeEmbarcacao cache,bool forcar=false)
        {
            var mudanca=cache.Receber(pos.x,pos.y,pos.z,rumo,forcar);
            if(mudanca.Pos&&mudanca.Rot)modelo.SetPositionAndRotation(pos,Quaternion.Euler(0,rumo,0));
            else if(mudanca.Pos)modelo.position=pos;
            else if(mudanca.Rot)modelo.rotation=Quaternion.Euler(0,rumo,0);
        }

        private void MostrarLancha(bool direto = false)
        {
            // Atualize o barco normal mesmo quando o jet é o veículo ativo.
            MostrarJet();
            var lancha = session?.Online == true ? session.BarcoDaSessao : barcoSolo;
            if(lancha==null||modeloDaLancha==null){poseLancha.Invalidar();return;}
            // A suavização remota pode escrever uma pose intermediária e
            // deve sempre invalidar o cache exato antes de retornar ao solo.
            if(direto||session?.Online!=true)
            {
                AplicarPoseDaEmbarcacao(modeloDaLancha,lancha.pos,lancha.rumo,ref poseLancha,direto);
                return;
            }
            poseLancha.Invalidar();
            Vector3 anterior=modeloDaLancha.position;
            float blend=(anterior-lancha.pos).sqrMagnitude>50f?1f:
                1f-Mathf.Exp(-18f*Time.unscaledDeltaTime);
            modeloDaLancha.position=Vector3.Lerp(anterior,lancha.pos,blend);
            modeloDaLancha.rotation=Quaternion.Slerp(modeloDaLancha.rotation,Quaternion.Euler(0,lancha.rumo,0),blend);
        }

        private Vector3? DestinoDaLancha
        {
            get
            {
                if (!EstouNaLancha) return null;
                if (!usandoJet)
                {
                    if(treinoDoCanal.Ativo&&ContextoDoCanal&&treinoDoCanal.Portao<CostaTreinoDoCanal.Total)
                    {
                        var portao=CostaTreinoDoCanal.Ponto(treinoDoCanal.Portao,treinoDoCanal.Sentido);
                        return new Vector3(portao.X,0f,portao.Z);
                    }
                    return Lancha.destinoIlha?CostaArquipelago.Atracadouro:CostaArquipelago.Porto;
                }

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
                if(treinoDoCanal.Ativo&&ContextoDoCanal)
                {
                    int tempo=Mathf.CeilToInt(Mathf.Max(0f,(float)(30d-treinoDoCanal.Tempo)));
                    if(textoCanal==null||segundosCanal!=tempo||portaoCanal!=treinoDoCanal.Portao||
                        idiomaCanal!=Portuguese||usarCanal!=usar)
                    {
                        segundosCanal=tempo;portaoCanal=treinoDoCanal.Portao;idiomaCanal=Portuguese;usarCanal=usar;
                        textoCanal=portaoCanal<CostaTreinoDoCanal.Total?
                            L($"Channel {portaoCanal}/3 · {tempo}s · {usar} Cancel",$"Canal {portaoCanal}/3 · {tempo}s · {usar} Cancelar"):
                            L($"Dock · {tempo}s · {usar} Cancel",$"Atraque · {tempo}s · {usar} Cancelar");
                    }
                    return textoCanal;
                }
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
                return PodeIniciarCanal&&barco==barcoSolo&&!usandoJet?
                    L($"{usar} Board · Crouch for channel trial",$"{usar} Embarcar · Agache p/ desafio do canal"):
                    L($"{usar} Board the launch", $"{usar} Embarcar na lancha");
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
                if(treinoDoCanal.Ativo)
                {
                    EncerrarCanal();
                    ShowWorldNotice(L("Channel trial cancelled.","Desafio do canal cancelado."));
                    // Em mar aberto, a ação apenas cancela. No cais, mantenha o desembarque normal.
                    if(!CostaArquipelago.Atracado(barco,out _))return true;
                }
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
            else
            {
                bool desafio=crouching&&barco==barcoSolo&&barco.piloto==0&&barco.passageiro==0&&PodeIniciarCanal;
                if(CostaArquipelago.Embarcar(barco,MeuAssento,pe))
                {
                    player.enabled=false;player.transform.position=barco.Assento(MeuAssento);arsenal.SetVisible(false);
                    if(desafio)
                    {
                        PrepararRecordeCanal();
                        contaDoCanal=jobs.Account;slotDoCanal=CostaSlots.Atual;
                        treinoDoCanal.Iniciar(entrada==CostaArquipelago.Atracadouro);
                        double melhor=recordeDoCanal.Melhor(treinoDoCanal.Sentido);
                        string objetivo=melhor>0d?
                            L($"Channel · 3 buoy pairs · Best {melhor:0.0}s",$"Canal · 3 pares de boias · Recorde {melhor:0.0}s"):
                            L("Channel trial · Pass 3 buoy pairs and dock in 30s.","Desafio do canal · Passe 3 pares de boias e atraque em 30 s.");
                        ShowWorldNotice(objetivo);
                    }
                }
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

        private CostaVistaDaMarina vistaDaMarina;
        private void AtualizarNavegacao(bool sinalMareAlta=false)
        {
            if(RecolherJetAoConectar()){vistaDaMarina.Limpar();return;}
            var barco=Lancha;
            int id=MeuAssento;
            vistaDaMarina.Vincular(barco,id);
            if(!sinalMareAlta&&(cameraModeKey.WasPressedThisFrame()||Pressed(shoulderSwap,TouchControl.Shoulder)))
            {
                vistaDaMarina.Alternar();
                string olhar=CostaUi.DicasDeToque?L("Swipe to look","Arraste para olhar"):
                    CostaUi.DicasDeControle?L("Right stick to look","Analógico dir. para olhar"):
                    L("Mouse to look","Mouse para olhar");
                ShowWorldNotice((vistaDaMarina.Alta?L("High view","Vista alta"):L("Chase view","Vista de trás"))+
                    " · "+olhar);
            }
            if(barco==null||!barco.ABordo(id)){vistaDaMarina.Limpar();return;}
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
                    Vector3 antes=barco.pos;
                    if (!AplicarAncoraDaMarina(barco, comando, deltaDoBarco) && !AtualizarTravessiaGuiada(barco, comando))
                        CostaArquipelago.Navegar(barco, comando.y, comando.x, deltaDoBarco);
                    if(treinoDoCanal.Ativo)ObservarCanal(barco,antes,deltaDoBarco);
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
            Transform modeloAtual=usandoJet?modeloDoJet:modeloDaLancha;
            if(modeloAtual==null||followCamera==null)return;
            Vector2 moverCamera=LerEntradaDaCamera(false,false);
            if(vistaDaMarina.Olhar(moverCamera.x,moverCamera.y,Time.unscaledTimeAsDouble,
                Time.unscaledDeltaTime,CostaTvSettings.RetornoCameraSegundos))lastInputTime=Time.unscaledTime;
            Vector3 foco=modeloAtual.position+Vector3.up*1.1f;
            Vector3 frente=modeloAtual.forward;
            if(vistaDaMarina.Giro!=0f)frente=Quaternion.Euler(0f,vistaDaMarina.Giro,0f)*frente;
            Vector3 alvo=foco-frente*vistaDaMarina.Distancia+
                Vector3.up*(vistaDaMarina.Elevacao+vistaDaMarina.AlturaExtra);
            float passo=1f-Mathf.Exp(-8f*Time.unscaledDeltaTime);
            // Ao se aproximar de um píer, o braço da câmera não atravessa
            // os sólidos. Em mar aberto não há consulta de física extra.
            bool encurtou=false;
            float x=foco.x;
            if(x<100f||x>122f)
            {
                Vector3 offset=alvo-foco;
                float distancia=offset.magnitude;
                if(distancia>.01f)
                {
                    Vector3 dir=offset/distancia;
                    float livre=CameraClearance(foco,dir,distancia+CameraWallCushion,null,RaioDaCamera);
                    float maximo=Mathf.Max(.04f,livre-CameraWallCushion);
                    if(maximo<distancia)
                    {alvo=foco+dir*maximo;encurtou=true;}
                }
            }
            followCamera.transform.position=encurtou?alvo:Vector3.Lerp(followCamera.transform.position,alvo,passo);
            followCamera.transform.rotation=Quaternion.Slerp(followCamera.transform.rotation,
                Quaternion.LookRotation(foco-alvo),passo);
            yaw = barco.rumo;
        }
    }
}
