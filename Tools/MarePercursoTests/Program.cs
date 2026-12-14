using CostaLivre;
using UnityEngine;
using Cam = CostaLivre.CostaCampaign;

HarborRun.Testar();

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static int verificacoes, recargas, falhasDeGravacao, escolhasPagas;
        private int rota, hz, numero;
        private string arquivo;
        private Cam.Node Capitulo => CampanhaAtual.Current(CampaignProgress);
        private int Etapa => campaignRunner.CompletedStages;
        private float Quadro => 1f/hz;
        private static Vector3 P(string chave) => Cam.TryPoint(chave,out var p) ? p : throw new Exception(chave);
        private void Exigir(bool ok,string texto)
        {
            if (!ok)
                throw new Exception($"Rota {rota} · capítulo {numero} · etapa {Etapa} · {campaignRunner.Status}: {texto}");
            verificacoes++;
        }

        private void AbrirLivro(bool falha=false)
        {
            jobs.Ledger = falha ? new CostaLedger(arquivo, _ => false) : new CostaLedger(arquivo);
            if (!jobs.Ledger.Disponivel) throw new Exception("Ledger indisponível");
            jobs.Account = jobs.Ledger.Get("solo");
            jobs.Account.campaign = campanhaMare.PrepararProgresso(jobs.Account.campaign);
            jobs.Account.campanhaArquivada = campanhaMare.PrepararProgresso(jobs.Account.campanhaArquivada);
            recargas++;
        }

        private void Iniciar(int caminho,string pasta)
        {
            rota=caminho;
            hz=new[] {15,30,45,60,120}[caminho%5];
            Application.isMobilePlatform=(caminho&1)==0;
            CostaText.Portuguese=(caminho&2)==0;
            arquivo=Path.Combine(pasta,"conta"+caminho+".json");
            campanhaMare=Cam.Load(mareDeVirada:true);
            AbrirLivro();
            MontarUltimoFrete();
            for (int i=0;i<cars.Length;i++)
                cars[i]=new CostaVehicle(harbor,transform,
                    i==CostaVehicle.VentoIndex ? new Vector3(-52,0,718.28f) : new Vector3(-200-i*5,0,20),0,default);
            campaignRunner=NovoRunner();
            Exigir(Capitulo.id=="mare_01" && Cam.Load().Current(null).id==CostaCampaignDefinition.MareBaixa,
                "O solo novo e o catálogo de rede têm entradas separadas");
        }

        private CostaCampaignRunner NovoRunner(Cam.Progress replay=null)
        {
            var r=new CostaCampaignRunner(harbor,transform,effects,campanhaMare,() => replay ?? jobs.Account.campaign,
                estrelas => throw new Exception("Alerta não solicitado: "+estrelas),ShowWorldNotice,emReplay: replay!=null);
            LigarAtividadesMare(r);
            r.Vehicles=()=>cars;
            r.CurrentVehicle=()=>car==null ? -1 : Array.IndexOf(cars,car);
            r.ReplicaOnline=()=>session.Online || session.Connecting || session.Hosting;
            return r;
        }

        private static void Tempo(float dt)
        {
            Time.deltaTime=Time.unscaledDeltaTime=dt;
            Time.time+=dt;
            Time.unscaledTime+=dt;
        }

        private bool Passo(Vector3 p,bool usar=false,int carro=-1,float velocidade=0,float dt=.02f,bool coberto=false)
        {
            Tempo(dt);
            player.transform.position=p;
            car=carro<0 ? null : cars[carro];
            if (car!=null) { car.Root.position=p; car.Speed=velocidade; }
            AtualizarCenarioMare(session.Online);
            bool consumiu=campaignRunner.Step(p,car!=null,velocidade,usar,false,wantedLevel,dt,coberto,default,encounter.Health);
            AtualizarCenarioMare(session.Online);
            return consumiu;
        }

        private void Confirmar(int etapa)
        {
            Exigir(Etapa==etapa && !campaignRunner.Failed,"Esperava a etapa "+etapa);
            bool fim=etapa==Capitulo.stages.Length;
            Exigir(campaignRunner.ReadyForChoice==fim && (campaignRunner.Proof!=null)==fim,
                "Somente o fim gera prova de decisão");
            Exigir(campaignRunner.Objective.HasValue,"Objetivo atual no mapa");
        }

        private void Interagir(string chave,int esperado)
        {
            Vector3 p=P(chave);
            Passo(p+new Vector3(11,0,0),true);
            Confirmar(esperado-1);
            Passo(p);
            Exigir(campaignRunner.ContatoAtivoPerto(p) && campaignRunner.Prompt(p,"E").Length>0,"Ação com legenda");
            Exigir(Passo(p,true),"Usar consumido");
            Confirmar(esperado);
        }

        private void Retomar(int etapa)
        {
            Confirmar(etapa);
            int dinheiro=jobs.Account.cash;
            if (car!=null) car.Speed=0;
            Time.unscaledTime+=1.5f;
            TrySaveStage();
            var cp=jobs.Account.checkpoint;
            Exigir(cp?.execution?.stage==etapa && cp.node==Capitulo.id && cp.atObjective==campaignRunner.Complete,
                "Checkpoint do runner real");
            var copia=cp.CopiarParaGravacao();
            copia.execution.stage=-1;
            Exigir(cp.execution.stage==etapa,"A cópia não altera o checkpoint");
            AbrirLivro();
            Exigir(jobs.Account.cash==dinheiro && CostaSlots.Continuacao(jobs.Account).Modo==CostaSlots.Retomada.Campanha,
                "Retomar não altera saldo nem cai em modo livre");
            Physics.SemPiso=true;
            Exigir(!RestoreAutoCheckpoint(false),"Não teleporta sem piso");
            Physics.SemPiso=false;
            Exigir(RestoreAutoCheckpoint(false),"Retomada por Continuar");
            int veiculo=jobs.Account.checkpoint.vehicle;
            Exigir((car==null ? -1 : Array.IndexOf(cars,car))==veiculo,"Veículo do save");
            Passo(player.transform.position,carro:veiculo,dt:0);
            Confirmar(etapa);
            if (!campaignRunner.Complete)
                Exigir(campaignRunner.ExecucaoSolo!=cp.execution.runId,"Ticket de uma execução antiga não volta");
        }

        private void Escolher(int indice=0)
        {
            var node=Capitulo;
            Retomar(node.stages.Length);
            Exigir(CanOpenCampaign(),"Escolha disponível após recarregar");
            int antes=jobs.Account.cash;
            int hist=CampaignProgress?.decisions?.Length??0;
            Vector3 p=player.transform.position;
            var cp=CaptureCheckpoint(node.id);
            bool Gravar(Cam.CompletionProof proof) =>
                CampanhaAtual.TryAdvance(jobs.Ledger,jobs.Account,indice,node.id,0,p,false,null,0,cp,proof);
            Exigir(!Gravar(null),"Sem prova não há crédito");
            AbrirLivro(falha:true);
            Exigir(!Gravar(campaignRunner.Proof) && jobs.Account.cash==antes && Capitulo.id==node.id &&
                (CampaignProgress?.decisions?.Length??0)==hist,"Rollback de I/O não credita");
            falhasDeGravacao++;
            AbrirLivro();
            var prova=campaignRunner.Proof;
            Exigir(Gravar(prova),"Grava depois da falha");
            int premio=node.choices[indice].pay;
            Exigir(!Gravar(prova) && jobs.Account.cash==antes+premio,"Duplo clique não duplica pagamento");
            AbrirLivro();
            Exigir(Capitulo.id==node.choices[indice].next && CampaignProgress.decisions.Length==hist+1 &&
                CampaignProgress.consequences.Length==hist+1 && jobs.Account.cash==antes+premio,
                "Escolha, recibo e saldo persistidos juntos");
            Exigir(jobs.Account.checkpoint.node==Capitulo.id && !jobs.Account.checkpoint.atObjective &&
                jobs.Account.checkpoint.execution==null,"Novo capítulo não herda etapa cumprida");
            if (premio>0) escolhasPagas++;
        }

        private void Frete()
        {
            numero=1;
            Vector3 lanchonete=P("mare_lanchonete");
            Passo(lanchonete);
            Confirmar(0);
            Exigir(!campaignRunner.ContatoAtivoPerto(lanchonete) && PromptUltimoFrete("E").Length>0,
                "O observador da entrega não apaga a dica de ação");
            Exigir(!Passo(lanchonete,true) && UsarUltimoFrete() && overlay==FieldOverlay.Frete,
                "O comando chega à escolha da rota");
            IniciarUltimoFrete(rota&1);
            player.transform.position=kombiDoFrete.Root.position;
            Exigir(UsarUltimoFrete() && car==kombiDoFrete,"Embarque");
            AtualizarUltimoFrete();
            car.Root.position=EstacionarFrete;
            AtualizarUltimoFrete();
            Exigir(ProgressoFrete==0,"Ignorar o trajeto não entrega a carga");
            foreach (var p in RotasDoFrete[rota&1])
            {
                car.Root.position=p;
                AtualizarUltimoFrete();
            }
            car.Root.position=EstacionarFrete;
            car.Speed=2;
            AtualizarUltimoFrete();
            Exigir(ProgressoFrete==0,"Precisa estacionar a Kombi");
            car.Speed=0;
            AbrirLivro(falha:true);
            AtualizarUltimoFrete();
            Exigir(ProgressoFrete==0 && etapaFrete==FreteEtapa.Dirigir,"Falha de disco não libera o guindaste");
            AbrirLivro();
            Tempo(3.1f);
            AtualizarUltimoFrete();
            Exigir(ProgressoFrete==1 && CostaSlots.Continuacao(jobs.Account).Modo==CostaSlots.Retomada.Frete,
                "Continuar seleciona o guindaste");
            AbrirLivro();
            Exigir(RestaurarUltimoFrete(true) && etapaFrete==FreteEtapa.Icar && car==null,
                "Reabre a entrega após estacionamento");
            Exigir(!jobs.Ledger.SalvarUltimoFrete(jobs.Account,1),"Sem segunda entrega");
            player.transform.position=ComandoGuindaste;
            for (int i=0;i<3;i++)
            {
                Exigir(UsarUltimoFrete() && !UsarUltimoFrete(),"Um comando por movimento do guindaste");
                for (int j=0;j<hz*4 && animacaoFrete>0;j++) { Tempo(Quadro); AtualizarUltimoFrete(); }
            }
            AtualizarCenarioFrete();
            Exigir(!harbor.PortaoDoPier.activeSelf && etapaFrete==FreteEtapa.Show,"Passarela aberta");
            player.transform.position=MesaDoShow;
            AbrirLivro(falha:true);
            Exigir(UsarUltimoFrete() && ProgressoFrete==1 && etapaFrete==FreteEtapa.Show,
                "Sem gravação, não inicia a cena");
            AbrirLivro();
            Exigir(UsarUltimoFrete() && ProgressoFrete==2 && EmCenaDoCais && !cursorCapturado,
                "Cena abre apenas depois de gravar");
            pausedForFocus=true;
            Tempo(2);
            Exigir(AtualizarUltimoFrete() && revelacaoFrete==0,"Perda de foco pausa a câmera");
            pausedForFocus=false;
            interact.ativo=true;
            Tempo(.4f);
            Exigir(AtualizarUltimoFrete() && EmCenaDoCais,"Entrada protegida do comando do palco");
            interact.ativo=(rota&1)==0;
            for (int i=0;i<10*hz && EmCenaDoCais;i++) { Tempo(Quadro); Exigir(AtualizarUltimoFrete(),"Cena consome o quadro"); }
            Exigir(!EmCenaDoCais && !FreteAtivo && cursorCapturado &&
                (interact.ativo ? revelacaoFrete<1f : revelacaoFrete>=CostaPlanoDoCais.Duracao),
                "Pulo ou fim natural devolve controle");
            interact.ativo=false;
            AbrirLivro();
            Exigir(!jobs.Ledger.SalvarUltimoFrete(jobs.Account,2),"Conclusão do frete não se repete");
            Passo(P("mare_orla"));
            Confirmar(1);
            Retomar(1);
            Interagir("mare_orla",2);
            Escolher();
        }

        private void Palco()
        {
            numero=2;
            Interagir("mare_quadro",1);
            Exigir(quadroMare!=null && !quadroMare.activeSelf,"Quadro recolhido");
            Retomar(1);
            var palco=P("mare_show");
            faixaEmCarga=true;
            Exigir(Passo(palco,true) && !desafioDeRitmo.Ativo && Etapa==1,"Carregamento não dá vitória");
            faixaEmCarga=false;
            bloquearPalco=true;
            Exigir(Passo(palco,true) && !desafioDeRitmo.Ativo && Etapa==1,"Atividade incompatível bloqueia a entrada");
            bloquearPalco=false;
            Exigir(Passo(palco,true) && desafioDeRitmo.Ativo,"Inicia o desafio");
            RegistrarSaidaDoDesafioMare();
            desafioDeRitmo.Cancelar();
            Passo(palco);
            Confirmar(1);
            semConvidado=rota==15;
            Exigir(Passo(palco,true),"Interação não abre palco paralelo");
            if (!semConvidado)
            {
                Exigir(desafioDeRitmo.Ativo,"Relógio musical ativo");
                desafioDeRitmo.Atualizar(100,100);
                Exigir(!desafioDeRitmo.Venceu,"Sem execução musical não inventa vitória");
                RegistrarSaidaDoDesafioMare();
                desafioDeRitmo.Cancelar();
                Passo(palco);
            }
            Confirmar(2);
            Exigir(jobs.Account.cash==4500,"Sem prêmio pela mera saída");
            Retomar(2);
            Interagir("mare_show",3);
            Escolher();
        }

        private void Evidencia()
        {
            numero=3;
            Passo(P("marina"));
            Retomar(1);
            var p=P("mare_foto_pier");
            followCamera.transform.position=p+new Vector3(-3,2,0);
            followCamera.tela=new(.52f,.49f,-1);
            Exigir(Passo(p,true) && Etapa==1,"Não fotografa atrás da câmera");
            followCamera.tela=new(.5f,.5f,16);
            Physics.Foto=new RaycastHit[]{new(default,default,player),new(default,default,new GameObject("muro").AddComponent<Collider>())};
            Exigir(Passo(p,true) && Etapa==1,"O próprio jogador não esconde uma obstrução");
            Physics.Foto=new RaycastHit[]{new(default,default,player)};
            Exigir(Passo(p,true),"Aceita visão livre");
            Physics.Foto=Array.Empty<RaycastHit>();
            Retomar(2);
            Interagir("estaleiro",3);
            Escolher();
        }

        private void Oficina()
        {
            numero=4;
            Interagir("oficina",1);
            Retomar(1);
            var a=P("mare_circuito_a"); var b=P("mare_circuito_b"); var c=P("mare_circuito_c");
            Passo(a);
            Confirmar(1);
            Passo(a,carro:0);
            Exigir(campaignRunner.Status.StartsWith("40s"),"Prazo visível");
            Retomar(2);
            Passo(a,carro:0,dt:41);
            Exigir(campaignRunner.Failed && campaignRunner.Proof==null && campaignRunner.MarcoDaRetomada.Value.Equals(a),
                "Expirou sem adiantar o marco");
            campaignRunner.Retry(false);
            Passo(b,carro:0,dt:55);
            Exigir(!campaignRunner.Failed && Etapa==2 && campaignRunner.Objective.Value.Equals(a),
                "Repetir não permite nascer na chegada");
            Passo(a,carro:0);
            Passo(b-new Vector3(8.4f,0,0),carro:0,dt:4f);
            Exigir(campaignRunner.Status.StartsWith("36s"),"Prazo descontado");
            Passo(b+new Vector3(8.4f,0,0),carro:0);
            Retomar(3);
            Exigir(campaignRunner.FalharAoMorrer(b,false),"Falha no segundo trecho");
            campaignRunner.Retry(false);
            Passo(b,carro:0);
            Passo(c,carro:0);
            Retomar(4);
            Interagir("oficina",5);
            Escolher(rota&1);
        }

        private void Drenagem()
        {
            numero=5;
            Interagir("favela",1);
            Retomar(1);
            Interagir("mare_drenagem",2);
            Retomar(2);
            var regua=P("mare_regua");
            Exigir(reguaMare.activeSelf && !CostaJobs.Near(regua,P("mare_drenagem"),4.5f),"Régua física longe do técnico");
            Passo(regua+Vector3.up*4,true);
            Exigir(!campaignRunner.ContatoAtivoPerto(regua+Vector3.up*4),"Outro andar não lê o medidor");
            Passo(regua,dt:3);
            Confirmar(2);
            Exigir(Passo(regua,true),"Inicia leitura");
            Passo(regua,dt:5);
            Confirmar(2);
            Passo(regua+new Vector3(9,0,0));
            for (int i=0;i<2*hz;i++) Passo(regua,dt:Quadro);
            Confirmar(2);
            Passo(regua,true);
            for (int i=0;i<2*hz && !campaignRunner.Complete;i++) Passo(regua,dt:Quadro);
            Exigir(!reguaMare.activeSelf,"Régua encerrada após leitura contínua");
            Escolher();
        }

        private void Turno()
        {
            numero=6;
            Interagir("beco",1);
            Retomar(1);
            var saida=P("mare_saida");
            Exigir(Passo(saida,true) && Etapa==1,"Botão não abre a passagem sob observação");
            for (int i=0;i<hz*2 && !campaignRunner.Failed;i++) Passo(saida,dt:Quadro);
            Exigir(campaignRunner.Failed && campaignRunner.Proof==null && Etapa==1,"Exposição falha sem avançar");
            campaignRunner.Retry(false);
            Passo(saida);
            if ((rota&1)==0)
            {
                Physics.Bloqueado=true;
                wantedLevel=1;
                Exigir(Passo(saida,true,coberto:true) && Etapa==1,"Não pode abrir com alerta");
                wantedLevel=0;
                Exigir(Passo(saida,true,coberto:true),"Passa oculto por geometria");
                Physics.Bloqueado=false;
            }
            else
            {
                for (int i=0;i<hz*4;i++) Passo(saida+new Vector3(12,0,0),dt:Quadro);
                Exigir(Passo(saida,true),"Passa quando o fiscal vira de costas");
            }
            Retomar(2);
            Interagir("galpao",3);
            Escolher((rota>>1)&1);
        }

        private void Praca()
        {
            numero=7;
            var pos=P("mare_dio");
            semConvidado=false;
            Passo(pos);
            Exigir(Passo(pos,true) && desafioDeRitmo.Ativo,"Começa na praça");
            desafioDeRitmo.Atualizar(100,100);
            RegistrarSaidaDoDesafioMare();
            desafioDeRitmo.Cancelar();
            Passo(pos);
            Confirmar(0);
            Exigir(avisos.Last().Contains(CostaText.Portuguese ? "Tente" : "Try"),"Derrota permite retomar");
            semConvidado=rota==15;
            Exigir(Passo(pos,true),"Reinicia o desafio");
            if (!semConvidado)
            {
                for (int i=1;i<=hz*35 && desafioDeRitmo.Etapa!=CostaDesafioDeRitmo.Fase.Resultado;i++)
                {
                    double t=(double)i/hz;
                    desafioDeRitmo.Atualizar(rota%3==1 && i>hz*2 ? 0 : t,t);
                    double fase=(t-desafioDeRitmo.EntradaDaFaixa)/CostaDueloDio.Intervalo;
                    desafioDeRitmo.ObservarPose(new Vector3(fase<1 ? 1 : fase<2 ? -1 : 0,0,0));
                    if (desafioDeRitmo.Duelo.Janela) desafioDeRitmo.Duelo.Revidar();
                }
                Exigir(desafioDeRitmo.Venceu && desafioDeRitmo.Duelo.Respostas==3,"Três fases na lógica do jogo");
                RegistrarSaidaDoDesafioMare();
                desafioDeRitmo.Cancelar();
                Passo(pos);
            }
            else Exigir(!desafioDeRitmo.Ativo,"Sem recursos, o desafio não finge uma vitória");
            Confirmar(1);
            Escolher();
        }

        private void Enchente()
        {
            numero=8;
            Interagir("estaleiro",1);
            Retomar(1);
            var embarque=P("mare_embarque");
            var abrigo=P("mare_abrigo");
            cars[1].IsBike=true;
            for (int i=0;i<2*hz;i++) Passo(embarque,carro:1,dt:Quadro);
            for (int i=0;i<2*hz;i++) Passo(embarque,carro:2,velocidade:2,dt:Quadro);
            for (int i=0;i<hz*.6f;i++) Passo(embarque,carro:2,dt:Quadro);
            for (int i=0;i<hz*.6f;i++) Passo(embarque,carro:3,dt:Quadro);
            Confirmar(1);
            for (int i=0;i<hz && Etapa==1;i++) Passo(embarque,carro:3,dt:Quadro);
            Retomar(2);
            Exigir(car==cars[3] && campaignRunner.Objective.Value.Equals(abrigo),"O embarque sobrevive ao save");
            for (int i=0;i<2*hz;i++) Passo(abrigo,carro:4,dt:Quadro);
            Confirmar(2);
            Exigir(campaignRunner.Objective.Value.Equals(cars[3].Root.position) && campaignRunner.CaptureState()==null,
                "Outro carro não entrega nem assina o checkpoint");
            int veiculo=3;
            if ((rota&1)==1)
            {
                cars[3].Wrecked=true;
                Exigir(campaignRunner.Objective.Value.Equals(embarque),"Reposição do transporte na marina");
                for (int i=0;i<hz*2;i++) Passo(embarque,carro:4,dt:Quadro);
                Confirmar(2);
                veiculo=4;
            }
            for (int i=0;i<hz*2;i++) Passo(abrigo,carro:veiculo,velocidade:1.3f,dt:Quadro);
            Confirmar(2);
            for (int i=0;i<hz*2 && Etapa==2;i++) Passo(abrigo,carro:veiculo,dt:Quadro);
            Retomar(3);
            Interagir("mare_abrigo",4);
            Escolher((rota>>2)&1);
        }

        private void Vistoria()
        {
            numero=9;
            var p=P("mare_documento");
            followCamera.transform.position=p+new Vector3(0,1.8f,-2.7f);
            followCamera.tela=new(.87f,.5f,6);
            Exigir(Passo(p,true) && Etapa==0 && laudoMare.activeSelf && !cargaMare.activeSelf,
                "O laudo toma o lugar da carga e precisa estar centralizado");
            followCamera.tela=new(.5f,.5f,6);
            Physics.Foto=new RaycastHit[]{new(default,default,new GameObject("muro").AddComponent<Collider>())};
            Exigir(Passo(p,true) && Etapa==0,"A parede também bloqueia o laudo");
            Physics.Foto=Array.Empty<RaycastHit>();
            Exigir(!Passo(p,true,carro:0) && Etapa==0,"Não fotografa de dentro do carro");
            Exigir(Passo(p,true) && !laudoMare.activeSelf,"Laudo fotografado a pé");
            Retomar(1);
            Interagir("oficina",2);
            Escolher((rota>>3)&1);
        }

        private void Vento()
        {
            numero=10;
            Interagir("mare_vento",1);
            Retomar(1);
            const int v=CostaVehicle.VentoIndex;
            Exigir(campaignRunner.Objective.Value.Equals(cars[v].Root.position) &&
                campaignRunner.CaptureState().targetVehicle==v,"Só o Vento marcado");
            var vice=P((rota&1)==0 ? "vice" : "mare_desvio_vice");
            var outro=P((rota&1)==0 ? "mare_desvio_vice" : "vice");
            Passo(vice,carro:0,velocidade:8);
            Confirmar(1);
            Passo(vice,carro:v,velocidade:8);
            Confirmar(1);
            Passo(vice+new Vector3(0,0,-12),carro:v,velocidade:6);
            Exigir(campaignRunner.Objective.Value.Equals(vice) && CostaWorldBeacon.OutroPortao.Value.Equals(outro),
                "GPS prioriza o portão próximo sem esconder a segunda opção");
            Passo(vice,carro:v,velocidade:1.5f);
            Passo(vice,carro:v,velocidade:4);
            Confirmar(1);
            Passo(vice+new Vector3(0,0,-12),carro:v,velocidade:6);
            Passo(vice,carro:v,velocidade:6);
            Exigir(CostaWorldBeacon.OutroPortao==null,"Portão anterior desligado");
            Retomar(2);
            var destino=P((rota&2)==0 ? "antutu" : "mare_desvio_antutu");
            cars[v].Wrecked=true;
            Passo(destino);
            Exigir(campaignRunner.Failed && campaignRunner.Proof==null && campaignRunner.VeiculoDaRetomada==v,
                "Perda do Vento dá nova tentativa do trecho");
            // A seleção é do runner; a reposição física é simulada, como a frota.
            cars[v].Reset();
            campaignRunner.Retry(false);
            Passo(vice,carro:v,velocidade:5);
            Passo(destino+new Vector3(0,0,8.2f),carro:v,velocidade:12);
            Passo(destino-new Vector3(0,0,8.2f),carro:v,velocidade:12);
            Retomar(3);
            Interagir("press",4);
            Escolher();
        }

        private void Corredor()
        {
            numero=11;
            Interagir("mare_bloqueio",1);
            Retomar(1);
            Exigir(!CostaJobs.Near(P("mare_saida"),P("mare_outro_acesso"),9),"Comandos sem sobreposição");
            for (int i=1;i<=2;i++)
            {
                var p=P(i==1 ? "mare_saida" : "mare_outro_acesso");
                var cancela=i==1 ? bloqueioMareA : bloqueioMareB;
                Exigir(cancela.activeSelf && Passo(p,true),"Comando manual");
                for (int j=0;j<hz/2;j++) Passo(p,dt:Quadro);
                Exigir(cancela.transform.position.y>.6f && Etapa==i,"A barra se move antes de liberar o acesso");
                Passo(p+new Vector3(7,0,0));
                Exigir(cancela.transform.position.y<.5f,"Sair interrompe o comando");
                Passo(p,true);
                for (int j=0;j<hz*2 && Etapa==i;j++) Passo(p,dt:Quadro);
                Exigir(!cancela.activeSelf,"Barreira terminada");
                Retomar(i+1);
                Exigir(!bloqueioMareA.activeSelf && bloqueioMareB.activeSelf==(i==1),"Acessos persistem");
            }
            Interagir("station",4);
            Escolher();
        }

        private void Transmissao()
        {
            numero=12;
            Interagir("mare_quadro",1);
            Retomar(1);
            Interagir("mare_show",2);
            Exigir(avisos.Last().StartsWith((rota&8)==0 ? "Rui:" : "Lia:"),"O responsável pelo depoimento muda");
            Retomar(2);
            var p=P("mare_show");
            Exigir(mesaMare.activeSelf && !luzMesaMare.activeSelf && Passo(p,true) && Etapa==2,
                "Sinal fraco não leva ao ar");
            for (int i=0;i<hz*4;i++) Passo(p,dt:Quadro);
            Exigir(!luzMesaMare.activeSelf && Etapa==2,"Não entra no ar sozinho ao perder uma janela");
            for (int i=0;i<hz*3 && !luzMesaMare.activeSelf;i++) Passo(p,dt:Quadro);
            Exigir(luzMesaMare.activeSelf && campaignRunner.Status.Contains(CostaText.Portuguese ? "estável" : "stable"),
                "Sinal com indicação também em texto");
            Exigir(Passo(p,true) && !mesaMare.activeSelf,"Transmissão no verde");
            Escolher();
        }

        internal static void Testar()
        {
            var temp=Directory.CreateTempSubdirectory("mare-");
            try
            {
                Application.persistentDataPath=temp.FullName;
                for (int i=0;i<16;i++)
                {
                    var jogo=new HarborRun();
                    jogo.Iniciar(i,temp.FullName);
                    jogo.Frete();
                    jogo.Palco();
                    jogo.Evidencia();
                    jogo.Oficina();
                    jogo.Drenagem();
                    jogo.Turno();
                    jogo.Praca();
                    jogo.Enchente();
                    jogo.Vistoria();
                    jogo.Vento();
                    jogo.Corredor();
                    jogo.Transmissao();
                    jogo.campaignRunner.Dispose();
                }
                Console.WriteLine("Maré · fixture sem Unity · 16 trajetos pelos capítulos 1–12.");
                Console.WriteLine($"{verificacoes} verificações, {recargas} aberturas do ledger, {falhasDeGravacao} rollbacks de decisão, {escolhasPagas} decisões pagas.");
            }
            finally { temp.Delete(recursive:true); }
        }
    }
}
