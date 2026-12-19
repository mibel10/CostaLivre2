using CostaLivre;
using UnityEngine;
using Cam = CostaLivre.CostaCampaign;

HarborRun.Testar();
CostaSideJobs.TestarCenaDoServico();

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static int verificacoes, recargas, falhasDeGravacao, escolhasPagas;
        private int rota, hz, numero, tentativasDeEscrita;
        private static int percursos, etapas, reinicios, encontros, embarques, retomadas;
        private static readonly HashSet<string> finais=new();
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
            jobs.Ledger = falha ? new CostaLedger(arquivo, _ => { tentativasDeEscrita++; return false; }) : new CostaLedger(arquivo);
            if (!jobs.Ledger.Disponivel) throw new Exception("Ledger indisponível");
            jobs.Account = jobs.Ledger.Get("solo");
            jobs.Account.campaign = campanhaMare.PrepararProgresso(jobs.Account.campaign);
            jobs.Account.campanhaArquivada = campanhaMare.PrepararProgresso(jobs.Account.campanhaArquivada);
            recargas++;
        }

        private void Iniciar(int caminho,string pasta)
        {
            rota=caminho;
            hz=new[] {30,45,60,120,15}[caminho%5];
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
            Exigir(Capitulo.id=="cl2_01" && Cam.Load().Current(null).id==Capitulo.id,
                "A campanha correta está disponível para a partida nova");
        }

        private CostaCampaignRunner NovoRunner(Cam.Progress replay=null)
        {
            var r=new CostaCampaignRunner(harbor,transform,effects,campanhaMare,() => replay ?? jobs.Account.campaign,
                estrelas => wantedLevel=Math.Max(estrelas,wantedLevel),ShowWorldNotice,emReplay: replay!=null);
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

        private bool Passo(Vector3 p,bool usar=false,int carro=-1,float velocidade=0,float dt=-1f,bool agachado=false)
        {
            if (dt<0f) dt=Quadro;
            Tempo(dt);
            player.transform.position=p;
            car=carro<0 ? null : cars[carro];
            if (car!=null) { car.Root.position=p; car.Speed=velocidade; }
            AtualizarCenarioMare(session.Online);
            bool consumiu=campaignRunner.Step(p,car!=null,velocidade,usar,false,wantedLevel,dt,false,default,encounter.Health,agachado);
            AtualizarCenarioMare(session.Online);
            return consumiu;
        }

        private void Confirmar(int etapa)
        {
            Exigir(Etapa==etapa && !campaignRunner.Failed,"Esperava a etapa "+etapa);
            bool fim=etapa==Capitulo.stages.Length;
            Exigir(campaignRunner.ReadyForChoice==fim && (campaignRunner.Proof!=null)==fim,
                "Somente o fim gera prova de decisão");
            bool fuga=!fim && Capitulo.stages[etapa].type==Cam.StageType.EscapePolice;
            Exigir(campaignRunner.Objective.HasValue!=fuga,"Destino geográfico fora da fase de fuga");
        }

        private void Retomar(int etapa)
        {
            Confirmar(etapa);
            int dinheiro=jobs.Account.cash;
            Exigir(wantedLevel==0 && (car==null || car.Speed==0f),"Ponto seguro antes da gravação");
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
            Physics.Bloqueado=true;
            Exigir(!RestoreAutoCheckpoint(false),"Não restaura dentro de obstáculo nem em vizinhança bloqueada");
            Physics.Bloqueado=false;
            Exigir(RestoreAutoCheckpoint(false),"Retomada por Continuar");
            int veiculo=jobs.Account.checkpoint.vehicle;
            Exigir((car==null ? -1 : Array.IndexOf(cars,car))==veiculo,"Veículo do save");
            Exigir((car==null || car.Speed==0 && car.Root.position.Equals(cp.vehiclePosition)) &&
                player.transform.position.Equals(cp.position),"Retoma parado no local salvo");
            Passo(player.transform.position,carro:veiculo,dt:0);
            Confirmar(etapa);
            if (!campaignRunner.Complete)
                Exigir(campaignRunner.ExecucaoSolo==cp.execution.runId,"Retomar conserva a execução da história");
            retomadas++;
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
            int anteriores=tentativasDeEscrita;
            Exigir(!Gravar(campaignRunner.Proof) && tentativasDeEscrita==anteriores+1 && jobs.Account.cash==antes && Capitulo.id==node.id &&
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

        private void Reiniciar(int etapa)
        {
            Exigir(campaignRunner.Failed && campaignRunner.Proof==null,"Falha deve bloquear a conclusão");
            var salvo=jobs.Account.checkpoint;
            TrySaveStage(fronteira:true);
            Exigir(ReferenceEquals(salvo,jobs.Account.checkpoint),"Falha não sobrescreve um checkpoint");
            campaignRunner.Retry();
            Confirmar(etapa);
            reinicios++;
        }

        private void Escolta(Vector3 origem,Vector3 destino,int id)
        {
            int antes=Etapa;
            int saldo=jobs.Account.cash;
            Passo(destino,carro:id);
            Confirmar(antes);
            var vista=campaignRunner.PassageiroDoEnsaio;
            Exigir(vista.historia && !vista.boarded && vista.seconds<0 && campaignRunner.Objective==origem,
                "Não pode entregar sem buscar a pessoa");
            for (int i=0;i<hz;i++) Passo(origem,carro:id,velocidade:1);
            Exigir(!vista.boarded && !vista.andando && vista.seconds<0,"Não inicia em movimento");
            Physics.Bloqueado=true;
            for (int i=0;i<hz;i++) Passo(origem,carro:id);
            Exigir(!vista.boarded && vista.transicao==0,"Sem saída livre");
            Physics.Bloqueado=false;
            CostaVehicle.LadoBloqueado=(rota&1)==0 ? 1 : -1;
            for (int i=0;i<3*hz && vista.transicao<=0;i++) Passo(origem,carro:id);
            Exigir(vista.transicao>0 && vista.lado==-CostaVehicle.LadoBloqueado && vista.seconds<0,
                "Escolhe a porta livre, sem consumir tempo antes de entrar");
            if (numero==1) Exigir(campaignRunner.Status==(CostaText.Portuguese
                ? "Aguarde a passageira entrar" : "Hold still while she gets in"),"Dica durante o embarque");
            Passo(origem+Vector3.forward*2,carro:id);
            Exigir(!vista.boarded && vista.transicao==0,"Afastar o carro interrompe o embarque");
            CostaVehicle.LadoBloqueado=0;
            Passo(origem);
            Exigir(campaignRunner.PassageiroDoEnsaio.job==CostaSideJobs.JobType.None,"Trocar de carro cancela");
            void Embarcar()
            {
                Passo(origem,carro:id);
                vista=campaignRunner.PassageiroDoEnsaio;
                for (int i=0;i<5*hz && !vista.boarded;i++) Passo(origem,carro:id);
                Exigir(vista.boarded && vista.seconds>0 && campaignRunner.Objective==destino,"Mudança para o destino");
            }
            Embarcar();
            Passo(origem,carro:id,dt:vista.seconds+1);
            Reiniciar(antes);
            Embarcar();
            Passo(destino,carro:id,velocidade:2);
            Exigir(vista.transicao==0 && vista.boarded,"Não desembarca em movimento");
            Passo(destino,carro:id);
            Exigir(vista.transicao>0,"Desembarque iniciado");
            if (numero==1) Exigir(campaignRunner.Status==(CostaText.Portuguese
                ? "Aguarde a passageira sair" : "Hold still while she gets out"),"Dica durante o desembarque");
            Physics.Bloqueado=true;
            Passo(destino,carro:id);
            Exigir(vista.boarded && vista.transicao==0,"Obstrução da porta interrompe o desembarque");
            Physics.Bloqueado=false;
            for (int i=0;i<2*hz && Etapa==antes;i++) Passo(destino,carro:id);
            Exigir(Etapa==antes+1 && jobs.Account.cash==saldo,"Desembarca sem pagar serviço paralelo");
            embarques++;
        }

        private void Portao(int id,Vector3 alvo)
        {
            int antes=Etapa;
            cars[id].Wrecked=true;
            Passo(alvo);
            Exigir(campaignRunner.VeiculoDaRetomada==id,"A etapa identifica o carro destruído");
            cars[id].Reset();
            Reiniciar(antes);
            var entrada=alvo-Vector3.forward*8.5f;
            Passo(alvo,carro:id,velocidade:6);
            Passo(entrada,carro:id,velocidade:6);
            Passo(alvo,carro:id,velocidade:.5f);
            Passo(entrada,carro:id,velocidade:6);
            Passo(alvo,carro:0,velocidade:6);
            Passo(alvo,carro:id,velocidade:6);
            Confirmar(antes);
            Passo(entrada,carro:id,velocidade:15);
            if (numero==1)
            {
                var outro=P((rota&1)==0 ? "curva_oficina" : "curva_taxi");
                Exigir(wantedLevel==1 && campaignRunner.Objective==alvo && CostaWorldBeacon.OutroPortao==outro,
                    "A praça oferece duas saídas; estacionar na marca não agrava a perseguição");
            }
            Passo(alvo+Vector3.forward*8.5f,carro:id,velocidade:15);
            Confirmar(antes+1);
            if (numero==1) Exigir(wantedLevel==((rota&1)==0 ? 2 : 1) && CostaWorldBeacon.OutroPortao==null,
                "Somente a saída vigiada agrava o alerta; ao atravessar removem-se os dois marcos");
        }

        private void EtapaAtual(Cam.Stage etapa)
        {
            int antes=Etapa;
            Exigir(Cam.StagePoint(Capitulo,etapa,out var alvo),"Posição da etapa");
            if (!CostaCampaignExecution.Habilitada(Capitulo,etapa,CampaignProgress))
            {
                Passo(player.transform.position);
                return;
            }
            if (etapa.transfer!=null && (rota&1)!=0 && Cam.TryPoint(etapa.transfer,out var desvio))
                alvo=desvio;
            if (numero==10 && antes<2) alvo=CostaTraffic.Current.Incident.escolta;
            switch (etapa.type)
            {
                case Cam.StageType.VehicleDelivery:
                    if (Cam.EmbarqueDaHistoria(Capitulo.id,out var origem))
                    {
                        Escolta(origem,alvo,etapa.vehicleId);
                        break;
                    }
                    Passo(alvo,carro:0);
                    Passo(alvo,carro:etapa.vehicleId,velocidade:3);
                    if (numero==10)
                    {
                        Passo(alvo,carro:etapa.vehicleId);
                        Confirmar(antes);
                        CostaTraffic.Current.Incident.interceptado=true;
                    }
                    Confirmar(antes);
                    Passo(alvo,carro:etapa.vehicleId);
                    break;
                case Cam.StageType.DriveGate:
                    Portao(etapa.vehicleId,alvo);
                    break;
                case Cam.StageType.EscapePolice:
                    Passo(player.transform.position);
                    Exigir(wantedLevel>0,"Abre a perseguição");
                    Passo(player.transform.position);
                    Confirmar(antes);
                    wantedLevel=0;
                    Passo(player.transform.position);
                    break;
                case Cam.StageType.WorldContact:
                case Cam.StageType.LootCollect:
                    if (etapa.terminal)
                    {
                        Passo(alvo, usar: true);
                        Confirmar(antes);
                        Exigir(campaignRunner.Prompt(alvo + Vector3.forward * 2f, "E") == "" &&
                            !string.IsNullOrEmpty(campaignRunner.Prompt(alvo, "E")), "Prompt respeita o alcance do terminal");
                        Exigir(!campaignRunner.ResolverTerminal(alvo + Vector3.forward * 2f, true), "Terminal só aceita interação próxima");
                        Exigir(!campaignRunner.ResolverTerminal(alvo + Vector3.up * 3.3f, true) &&
                            !campaignRunner.ResolverTerminal(new Vector3(float.NaN, 0, 0), true), "Sem atalho por outro andar ou posição inválida");
                        if (CostaCampaignExecution.RadioDoGrandeGolpe(campaignRunner.Current.id, antes))
                        {
                            string execucao = campaignRunner.ExecucaoSolo;
                            int sinais = CostaCampaignExecution.SequenciaDoRadio(execucao);
                            Exigir(!campaignRunner.ResolverTerminal(alvo, true) && !campaignRunner.Failed &&
                                !campaignRunner.ResolverRadioDoGrandeGolpe(alvo, execucao, 0) &&
                                !campaignRunner.ResolverRadioDoGrandeGolpe(alvo, "outra-execucao", sinais) &&
                                !campaignRunner.ResolverRadioDoGrandeGolpe(alvo + Vector3.forward * 4f, execucao, sinais),
                                "o rádio só aceita os sinais da execução atual ao alcance");
                            Exigir(campaignRunner.ResolverRadioDoGrandeGolpe(alvo, execucao, sinais),
                                "os sinais corretos liberam o próximo passo");
                            break;
                        }
                        Exigir(campaignRunner.ResolverTerminal(alvo, false) && campaignRunner.Failed &&
                            !campaignRunner.ResolverTerminal(alvo, true), "Alarme bloqueia resultados após falha");
                        campaignRunner.Retry();
                        Passo(alvo);
                        Confirmar(antes);
                        Exigir(campaignRunner.ResolverTerminal(alvo, true), "Resultado do minigame libera o terminal");
                        break;
                    }
                    if (etapa.anchor=="cais_calado")
                    {
                        Passo(alvo,dt:etapa.timeLimit+1);
                        Reiniciar(antes);
                        alvo=CostaCampaignExecution.Mensageiro(Quadro);
                    }
                    if (etapa.anchor=="lista_hotel")
                    {
                        Passo(alvo,usar:true);
                        Confirmar(antes);
                        wantedLevel=1;
                        Passo(alvo,usar:true,agachado:true);
                        Confirmar(antes);
                        wantedLevel=0;
                    }
                    Passo(alvo,usar:true,carro:0);
                    Confirmar(antes);
                    Exigir(Passo(alvo,usar:true,agachado:etapa.anchor=="lista_hotel"),"Ação do contato consumida");
                    break;
                case Cam.StageType.ReachLocation:
                case Cam.StageType.KeyChoice:
                    if (etapa.escoltarTestemunha)
                    {
                        Passo(alvo);
                        Confirmar(antes);
                        for (int i = 0; i < hz * 18 && Etapa == antes; i++) Passo(alvo);
                        break;
                    }
                    Passo(alvo,carro:0);
                    Confirmar(antes);
                    var contato=campaignRunner.ContatoDoEnsaio;
                    Passo(alvo);
                    if (numero==1 && etapa.type==Cam.StageType.KeyChoice)
                    {
                        Exigir(contato?.name=="Rui" && contato.activeSelf &&
                            ReferenceEquals(contato,campaignRunner.ContatoDoEnsaio),"Rui recebe Rafa na saída do táxi");
                        Passo(alvo+Vector3.forward*40);
                        Exigir(!contato.activeSelf,"Fora do beco não simular o contato");
                        Passo(alvo);
                        Exigir(contato.activeSelf && ReferenceEquals(contato,campaignRunner.ContatoDoEnsaio),
                            "Na volta não duplicar Rui");
                        campaignRunner.RetirarRuiDaCorrida();
                        Exigir(!contato.activeSelf,"Não duplicar o mecânico na cena de Carga Errada");
                    }
                    break;
                case Cam.StageType.CombatEliminate:
                    Passo(alvo);
                    if (numero==3)
                    {
                        Passo(alvo,dt:etapa.timeLimit+1);
                        Reiniciar(antes);
                        Passo(alvo);
                    }
                    var caixas=campaignRunner.AlvosDoEnsaio();
                    Exigir(caixas.Length>0 && !campaignRunner.TryHit(player,1),"Alvos de missão separados do jogador");
                    foreach (var caixa in caixas)
                    {
                        Exigir(campaignRunner.TryHit(caixa,1,out bool fim) && !fim,"Primeiro impacto");
                        Exigir(campaignRunner.TryHit(caixa,250,out fim) && fim &&
                            !campaignRunner.TryHit(caixa,250),"Cada alvo conta uma vez");
                    }
                    Passo(alvo);
                    encontros++;
                    break;
                default: throw new Exception("Tipo sem exercício: "+etapa.type);
            }
        }

        private void Percurso()
        {
            int indice=0;
            CostaTraffic.Current=new() { Incident=new() { escolta=P("ponte")+Vector3.forward*14 } };
            for (numero=1;numero<=16;numero++)
            {
                Exigir(Capitulo.id==$"cl2_{numero:00}","Sequência principal");
                Passo(new Vector3(-300,0,30));
                Confirmar(0);
                for (int i=0;i<Capitulo.stages.Length;i++)
                {
                    EtapaAtual(Capitulo.stages[i]);
                    Confirmar(i+1);
                    if (numero == 1) VerificarAvisoDaCorrida();
                    etapas++;
                    if (i==0 && (numero is 1 or 5 or 8 or 9 or 11 or 14 or 15) &&
                        CostaCampaignExecution.Habilitada(Capitulo,Capitulo.stages[1],CampaignProgress))
                        Retomar(i+1);
                }
                var opcoes=Enumerable.Range(0,Capitulo.choices.Length)
                    .Where(k=>Cam.Available(Capitulo.choices[k],CampaignProgress)).ToArray();
                Exigir(opcoes.Length>0,"Sempre existe uma saída");
                int escolha=numero is 2 or 6 ? 0 : numero!=16 && opcoes.Length==2 ? opcoes[(rota>>indice++)&1] : opcoes[0];
                Escolher(escolha);
            }
            Exigir(indice==5 && Capitulo.ending!=0 && CampaignProgress.decisions.Length==16,
                "Decisões permanentes e final");
            finais.Add(Capitulo.id);
            percursos++;
        }

        internal static void Testar()
        {
            var temp=Directory.CreateTempSubdirectory("liberdade-");
            try
            {
                Application.persistentDataPath=temp.FullName;
                new HarborRun().TestarRetomadaReborn(temp.FullName);
                new HarborRun().TestarProtegidos(temp.FullName);
                new HarborRun().TestarAvisosDaReplica(temp.FullName, 720);
                new HarborRun().TestarAvisosDaReplica(temp.FullName, 722);
                for (int i=0;i<32;i++)
                {
                    var jogo=new HarborRun();
                    jogo.Iniciar(i,temp.FullName);
                    try { jogo.Percurso(); }
                    finally { jogo.campaignRunner.Dispose(); }
                }
                TestarTinta(temp.FullName);
                TestarOndaCurta(temp.FullName);
                TrocaDeCena.Testar();
                if (!finais.SetEquals(new[] { "cl2_liberdade", "cl2_imperio", "cl2_queda" }))
                    throw new Exception("Faltam finais");
                Console.WriteLine($"Solo sem Unity: {percursos} rotas, {etapas} etapas, {finais.Count} finais, {encontros} encontros, {embarques} escoltas.");
                Console.WriteLine($"{verificacoes} verificações, {retomadas} retomadas, {reinicios} reinícios, {recargas} aberturas, {falhasDeGravacao} rollbacks, {escolhasPagas} decisões pagas.");
            }
            finally { temp.Delete(recursive:true); }
        }
    }

    // Observação do estado privado no assembly de teste; não fabrica conclusão nem dano.
    internal sealed partial class CostaCampaignRunner
    {
        internal GameObject ContatoDoEnsaio => worldContact?.Root?.gameObject;
        internal CostaSideJobs.View PassageiroDoEnsaio => escoltaSolo?.Current;
        internal Collider[] AlvosDoEnsaio() => guards.Select(g=>(Collider)g.Hitbox).ToArray();
    }
}
