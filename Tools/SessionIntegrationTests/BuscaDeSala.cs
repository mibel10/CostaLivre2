using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using Salas = CostaLivre.CostaRoomBrowser;
using Anuncio = CostaLivre.CostaRoomBrowser.RoomEntry;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarEncerramentoLanLocal()
        {
            using var busca=new Salas();
            busca.EnsureListening(0f);
            Verificar(busca.ProcurandoLan,"escuta UDP local ativa");
            using var sender=new UdpClient(AddressFamily.InterNetwork);
            var destino=new IPEndPoint(IPAddress.Loopback,Salas.DiscoveryPort);
            string a=Guid.Parse("11111111-1111-1111-1111-111111111111").ToString("N");
            string b=Guid.Parse("22222222-2222-2222-2222-222222222222").ToString("N");
            int porta=17771;
            void Enviar(string json)
            {
                byte[] dados=Encoding.UTF8.GetBytes(json);
                sender.Send(dados,dados.Length,destino);
            }
            string Anunciar(int p,string id,string nome)=>
                "{\"magic\":\"CL2ROOM\",\"protocol\":"+Protocol+",\"mode\":1,\"port\":"+p+
                ",\"players\":1,\"maxPlayers\":16,\"name\":\""+nome+"\",\"instancia\":\""+id+"\"}";
            var lista=new List<Anuncio>();int versao=-1;
            Anuncio Ler(int p)
            {
                busca.GetRooms(lista,ref versao);
                return lista.Find(x=>x.IsLan&&x.Address=="127.0.0.1"&&x.Port==p);
            }
            void Esperar(Func<bool> pronto,string motivo)
            {
                var sw=System.Diagnostics.Stopwatch.StartNew();
                while(!pronto()&&sw.ElapsedMilliseconds<1800)Thread.Sleep(10);
                Verificar(pronto(),motivo);
            }
            Enviar(Anunciar(porta,a,"Primeira sala"));
            Esperar(()=>Ler(porta)?.InstanciaLan==a,"anúncio UDP inicial");
            Anuncio antiga=Ler(porta);
            // A chegada do anúncio da segunda porta é a barreira para os
            // datagramas anteriores nesta fila UDP real.
            Enviar(Salas.MensagemDeEncerramentoLan(porta,Protocol,b));
            Enviar(Anunciar(porta+1,b,"Barreira 1"));
            Esperar(()=>Ler(porta+1)?.Name=="Barreira 1","barreira de recepção");
            Verificar(Ler(porta)?.InstanciaLan==a,"outra instância não pode fechar esta sala");
            Enviar(Salas.MensagemDeEncerramentoLan(porta,Protocol,a));
            Esperar(()=>Ler(porta)==null,"saída remove anúncio sem esperar 5,5s");
            Enviar(Anunciar(porta,a,"Anúncio antigo atrasado"));
            Enviar(Anunciar(porta+1,b,"Barreira 2"));
            Esperar(()=>Ler(porta+1)?.Name=="Barreira 2","barreira após saída");
            Verificar(Ler(porta)==null,"beacon atrasado não ressuscita sala encerrada");
            Enviar(Anunciar(porta,b,"Nova sala"));
            Esperar(()=>Ler(porta)?.InstanciaLan==b,"nova instância usa a mesma porta");
            Enviar(Salas.MensagemDeEncerramentoLan(porta,Protocol,a));
            Enviar(Anunciar(porta+1,b,"Barreira 3"));
            Esperar(()=>Ler(porta+1)?.Name=="Barreira 3","barreira de saída atrasada");
            Verificar(Ler(porta)?.InstanciaLan==b,"saída antiga não remove nova sala");
            Verificar(Salas.Revalidar(lista,antiga,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),out var falha)==null&&
                falha==Salas.FalhaDaRevalidacao.Rota,"seleção antiga exige nova escolha");
            Verificar(Salas.MensagemDeEncerramentoLan(porta,Protocol,"") == null,"anúncio legado não inventa encerramento");
            // A saída pode chegar antes do primeiro pulso e uma sala pode
            // reiniciar na mesma porta antes que a saída anterior chegue.
            string c=Guid.Parse("33333333-3333-3333-3333-333333333333").ToString("N");
            string d=Guid.Parse("44444444-4444-4444-4444-444444444444").ToString("N");
            Enviar(Salas.MensagemDeEncerramentoLan(porta+2,Protocol,c));
            Enviar(Anunciar(porta+2,c,"Sala encerrada antes do primeiro pulso"));
            Enviar(Anunciar(porta+1,b,"Barreira 4"));
            Esperar(()=>Ler(porta+1)?.Name=="Barreira 4","barreira após saída adiantada");
            Verificar(Ler(porta+2)==null,"saída antes do primeiro pulso bloqueia anúncio atrasado");
            Enviar(Anunciar(porta,c,"Instância C"));
            Esperar(()=>Ler(porta)?.InstanciaLan==c,"instância C substitui B");
            Enviar(Anunciar(porta,d,"Instância D"));
            Esperar(()=>Ler(porta)?.InstanciaLan==d,"reinício sem saída observada");
            Enviar(Anunciar(porta,c,"Instância C atrasada"));
            Enviar(Anunciar(porta+1,b,"Barreira 5"));
            Esperar(()=>Ler(porta+1)?.Name=="Barreira 5","barreira após reinício");
            Verificar(Ler(porta)?.InstanciaLan==d,"pulso antigo não substitui a nova instância");
            // Desligamento abrupto não tem aviso. O lease original continua
            // retirando a sala após 5,5s de silêncio, inclusive anúncio legado.
            Enviar("{invalido");
            Enviar(Anunciar(porta+3,"","Legado sem ID"));
            Esperar(()=>Ler(porta+3)?.Name=="Legado sem ID","pacote inválido não interrompe escuta");
            var expira=System.Diagnostics.Stopwatch.StartNew();
            while(Ler(porta+3)!=null&&expira.ElapsedMilliseconds<7000)Thread.Sleep(25);
            Verificar(Ler(porta+3)==null,"saída abrupta ainda expira pelo lease");
        }

        private static void TestarDisposeLan()
        {
            var avisos=new List<(int Porta,int Protocolo,string Instancia)>();
            CostaRoomBrowser.CapturarEncerramentoLan=(porta,protocolo,instancia)=>
                avisos.Add((porta,protocolo,instancia));
            try
            {
                using(var l=new Laboratorio(2))
                {
                    var h=l.Host;
                    h.hostedPublicRoom=true;
                    int porta=h.hostedTcpPort;string id=h.idInstancia;
                    h.Dispose();
                    Verificar(avisos.Count==1&&avisos[0]==(porta,Protocol,id),
                        "descarte direto da sala pública LAN envia a saída antes de perder identidade");
                    h.Dispose();
                    Verificar(avisos.Count==1,"descarte repetido não repete aviso");
                }
                using(var l=new Laboratorio(2))
                {
                    l.Host.Dispose();
                    Verificar(avisos.Count==1,"sala privada nunca envia saída pública");
                }
                using(var l=new Laboratorio(2))
                {
                    var h=l.Host;
                    h.hostedPublicRoom=true;
                    string id=h.idInstancia;
                    h.PrepararSaidaDaSala();h.DisposeForShutdown();
                    Verificar(avisos.Count==2&&avisos[1].Instancia==id,
                        "preparo e encerramento de app enviam um único aviso para a mesma instância");
                }
                using(var l=new Laboratorio(2))
                {
                    var h=l.Host;
                    h.hostedPublicRoom=true;
                    int tentativas=0;
                    CostaRoomBrowser.CapturarEncerramentoLan=(porta,protocolo,instancia)=>
                    {tentativas++;throw new InvalidOperationException("falha injetada na notificação LAN");};
                    bool relatou=false;
                    try{h.DisposeForShutdown();}
                    catch(InvalidOperationException ex) when(ex.Message=="falha injetada na notificação LAN")
                    {relatou=true;}
                    Verificar(relatou&&!h.Hosting&&h.listener==null,
                        "falha na notificação não conserva servidor ou socket aberto");
                    h.DisposeForShutdown();
                    Verificar(tentativas==1,"destruição posterior não tenta anunciar de novo após falha");
                }
            }
            finally{CostaRoomBrowser.CapturarEncerramentoLan=null;}
        }

        private static void TestarEncerramentoMpsOrdenado()
        {
            var passos=new List<string>();
            var pulso=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var sair=CostaPosseDaSala.EncerrarAnuncio(pulso.Task,()=>
            {
                passos.Add("delete");return Task.FromException<bool>(new InvalidOperationException("simulated"));
            },()=>{passos.Add("tombstone");return Task.CompletedTask;},
            ()=>{passos.Add("leave");return Task.CompletedTask;});
            Verificar(passos.Count==0,"saída aguarda renovação ainda em curso");
            passos.Add("heartbeat");pulso.SetResult();
            sair.WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
            Verificar(string.Join(",",passos)=="heartbeat,delete,tombstone,leave","falha de exclusão invalida pulso antes de promover outro host");
            passos.Clear();
            CostaPosseDaSala.EncerrarAnuncio(Task.FromException(new InvalidOperationException("heartbeat")),()=>
            {passos.Add("delete");return Task.FromResult(true);},()=>{passos.Add("tombstone");return Task.CompletedTask;},
                ()=>{passos.Add("leave");return Task.CompletedTask;}).WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
            Verificar(string.Join(",",passos)=="delete","exclusão confirmada não deixa nem publica outro pulso");
            passos.Clear();
            CostaPosseDaSala.EncerrarAnuncio(null,()=>Task.FromResult(false),
                ()=>Task.FromException(new InvalidOperationException("tombstone")),
                ()=>{passos.Add("leave");return Task.CompletedTask;}).WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
            Verificar(string.Join(",",passos)=="leave","saída ainda tentada quando serviço recusa pulso");
        }

        private static void TestarCicloEscutaLan()
        {
            using var browser = new Salas();
            using var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            using var cancelar = new CancellationTokenSource();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var campo = typeof(Salas).GetField("listener", flags);
            campo.SetValue(browser, socket);
            typeof(Salas).GetField("listening", flags).SetValue(browser, true);
            var loop = (Task)typeof(Salas).GetMethod("ReceiveLanLoop", flags).Invoke(browser,
                new object[]{cancelar.Token});
            using var emissor = new UdpClient();
            var destino = (IPEndPoint)socket.Client.LocalEndPoint;
            byte[] malformado = Encoding.UTF8.GetBytes("{");
            emissor.Send(malformado, malformado.Length, destino);
            byte[] valido = Encoding.UTF8.GetBytes("{\"magic\":\"CL2ROOM\",\"protocol\":" + Protocol +
                ",\"mode\":1,\"name\":\"Bancada LAN\",\"host\":\"Ana\",\"port\":7777,\"players\":1,\"maxPlayers\":16,\"locked\":false}");
            emissor.Send(valido, valido.Length, destino);
            var lista=new List<Anuncio>();
            int versao=-1;
            var inicio=System.Diagnostics.Stopwatch.StartNew();
            while(inicio.ElapsedMilliseconds<1000)
            {
                browser.GetRooms(lista,ref versao);
                if(lista.Count==1)break;
                Thread.Sleep(10);
            }
            Verificar(lista.Count==1&&lista[0].Name=="Bancada LAN"&&lista[0].IsLan,
                "pacote inválido não impede descoberta LAN válida");
            // Mesmo IP/porta, mesma sala, anfitrião reinicia com outro
            // protocolo: o anúncio deve atualizar e explicar a incompatibilidade.
            var original = lista[0];
            int incompativel = Protocol + 1;
            byte[] diferente = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(valido)
                .Replace("\"protocol\":" + Protocol + ",", "\"protocol\":" + incompativel + ","));
            emissor.Send(diferente,diferente.Length,destino);
            inicio.Restart();
            while(inicio.ElapsedMilliseconds<1000)
            {
                browser.GetRooms(lista,ref versao);
                if(lista.Count==1 && lista[0].Protocol==incompativel)break;
                Thread.Sleep(10);
            }
            Verificar(lista.Count==1 && lista[0].Incompativel && !lista[0].Elegivel &&
                original.Protocol==Protocol && lista[0].Protocol==incompativel, "LAN atualiza versão sem esconder a sala");
            long agora = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            Verificar(Salas.EscolherPartida(lista,0,"https://rede.invalid",agora)==null &&
                Salas.Revalidar(lista,original,agora,out var falha)==null && falha==Salas.FalhaDaRevalidacao.Versao,
                "descoberta de outra versão não admite jogador");
            emissor.Send(valido,valido.Length,destino);
            inicio.Restart();
            while(inicio.ElapsedMilliseconds<1000)
            {
                browser.GetRooms(lista,ref versao);
                if(lista.Count==1 && lista[0].Protocol==Protocol)break;
                Thread.Sleep(10);
            }
            Verificar(lista.Count==1 && lista[0].Elegivel, "mesma versão restaura entrada disponível");
            var filtro=lista[0];
            Verificar(Salas.ExibirSala(filtro,true,0,false)&&Salas.ExibirSala(filtro,true,1,true)&&
                !Salas.ExibirSala(filtro,false,0,false)&&!Salas.ExibirSala(filtro,true,2,false),
                "filtros de rede e modo servem à lista também");
            Verificar(Salas.ExibirSala(filtro,true,1,true,true),"sala aberta com vagas aparece");
            filtro.Locked=true;
            Verificar(Salas.ExibirSala(filtro,true,1,true)&&!filtro.Elegivel,"vaga protegida não é partida rápida");
            Verificar(!Salas.ExibirSala(filtro,true,1,true,true),"filtro sem senha não mostra sala protegida");
            filtro.Locked=false;
            Verificar(Salas.ExibirSala(filtro,true,1,true,true),"vaga liberada volta ao filtro aberto");
            filtro.Locked=true;
            filtro.Players=filtro.MaxPlayers;
            Verificar(!Salas.ExibirSala(filtro,true,0,true)&&Salas.ExibirSala(filtro,true,0,false),"sala cheia visível ao desativar vagas");
            filtro.Players=1;filtro.Protocol=Protocol+1;
            Verificar(!Salas.ExibirSala(filtro,true,0,true)&&Salas.ExibirSala(filtro,true,0,false),"filtro não oculta diagnóstico geral de versão");
            filtro.Protocol=Protocol;filtro.Locked=false;
            Verificar(Salas.DiagnosticoDeVersao(incompativel,true).Contains($"sala {incompativel} / você {Protocol}") &&
                Salas.DiagnosticoDeVersao(incompativel,false).Contains($"room {incompativel} / you {Protocol}"),
                "diagnóstico apresenta as duas versões");
            Verificar(!Salas.DiagnosticoDeVersao(-1,true).Contains("-1") &&
                !Salas.DiagnosticoDeVersao(-1,false).Contains("-1"),
                "conflito de anúncios não é versão de jogo negativa");

            socket.Dispose();
            try
            {
                loop.WaitAsync(TimeSpan.FromSeconds(1)).GetAwaiter().GetResult();
                Verificar(!browser.ProcurandoLan && campo.GetValue(browser)==null,
                    "socket LAN fechado libera indicador e permite religar");
                browser.GetRooms(lista,ref versao);
                Verificar(lista.Count==0,"não mantém anúncio LAN após perder o listener");
            }
            finally
            {
                cancelar.Cancel();
                loop.WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
            }
            // Simule a religação com outra porta local, sem broadcast real.
            using var novo = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            using var encerrar = new CancellationTokenSource();
            campo.SetValue(browser, novo);
            typeof(Salas).GetField("listening", flags).SetValue(browser, true);
            var recuperado = (Task)typeof(Salas).GetMethod("ReceiveLanLoop", flags).Invoke(browser,
                new object[]{encerrar.Token});
            try
            {
                emissor.Send(valido,valido.Length,(IPEndPoint)novo.Client.LocalEndPoint);
                inicio.Restart();
                while(inicio.ElapsedMilliseconds<1000)
                {
                    browser.GetRooms(lista,ref versao);
                    if(lista.Count==1)break;
                    Thread.Sleep(10);
                }
                Verificar(browser.ProcurandoLan&&lista.Count==1&&lista[0].Name=="Bancada LAN",
                    "nova escuta descobre sala viva normalmente");
            }
            finally { encerrar.Cancel(); novo.Dispose(); recuperado.WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult(); }
        }

        private static void TestarFantasmaAposFalhaDoRelay()
        {
            using var browser=new Salas();
            const BindingFlags f=BindingFlags.Instance|BindingFlags.NonPublic;
            var tipo=typeof(Salas);
            int port;
            using(var reserva=new TcpListener(IPAddress.Loopback,0))
            {reserva.Start();port=((IPEndPoint)reserva.LocalEndpoint).Port;}
            using var http=new HttpListener();
            http.Prefixes.Add($"http://127.0.0.1:{port}/");
            http.Start();
            var resposta=Task.Run(async ()=>
            {
                var ctx=await http.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(4));
                ctx.Response.StatusCode=503;ctx.Response.ContentLength64=0;ctx.Response.Close();
            });
            Verificar(CostaInternetRoom.TryEndpoint($"ws://127.0.0.1:{port}",out Uri destino),"relay local");
            long agora=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var antiga=new Anuncio
            {
                Key="mps:fantasma",Name="MPS antigo",Address="fantasma",LegacyCode="ABCDEF0123",
                LegacyRelay=destino.ToString(),RelayEndpoint=CostaMpsRooms.Service,
                Players=1,MaxPlayers=16,Protocol=Protocol,ModeId=1,LastSeenMs=agora,PulsoDoHostMps=agora
            };
            ((List<Anuncio>)tipo.GetField("mpsRooms",f).GetValue(browser)).Add(antiga);
            tipo.GetField("selectedRelay",f).SetValue(browser,destino);
            // Resultado completo anterior: /rooms retornou uma lista vazia;
            // o novo GET falha de verdade no transporte HTTP local.
            tipo.GetField("consultaCompletaDoRelayEm",f).SetValue(browser,agora);
            var lista=new List<Anuncio>();int versao=-1;
            browser.GetRooms(lista,ref versao);
            Verificar(lista.Count==0,"prova negativa esconde anúncio MPS antigo");
            var req=new CancellationTokenSource();
            tipo.GetField("internetCancel",f).SetValue(browser,req);
            ((Task)tipo.GetMethod("FetchInternetRoomsAsync",f).Invoke(browser,new object[]{destino,req}))
                .WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            resposta.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            browser.GetRooms(lista,ref versao);
            Verificar(browser.InternetStatus=="offline"&&lista.Count==0,
                "erro HTTP transitório ressuscitou anúncio MPS que o relay já negara");
            // Mesmo vencida a lista do relay, o mesmo pulso não prova que o
            // anfitrião antigo voltou. Um pulso realmente novo ainda o permite.
            tipo.GetField("consultaCompletaDoRelayEm",f).SetValue(browser,agora-15001);
            tipo.GetField("nextExpiryCheck",f).SetValue(browser,0L);
            browser.GetRooms(lista,ref versao);
            Verificar(lista.Count==0,"expirar lista negativa não ressuscita o mesmo pulso");
            antiga.PulsoDoHostMps=agora+1;
            tipo.GetField("roomsDirty",f).SetValue(browser,true);
            browser.GetRooms(lista,ref versao);
            Verificar(lista.Count==1&&lista[0]==antiga&&lista[0].ValidaEm(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
                "pulso novo restaura possibilidade de sala viva sem prova negativa");
        }

        private static void TestarBuscaDeSala()
        {
            TestarCicloEscutaLan();
            TestarFantasmaAposFalhaDoRelay();
            const long agora = 100000;
            const string servidor = "https://rede.invalid";
            const string codigo = "ABCDEF0123";
            Anuncio Rede(string chave, int pessoas, int modo = 1) => new()
            {
                Key = chave, Protocol = Protocol, ModeId = modo, Players = pessoas,
                MaxPlayers = MaxPlayers, LastSeenMs = agora, Address = codigo,
                RelayEndpoint = servidor
            };
            Anuncio Localhost(string chave, int pessoas, int modo = 1)
            {
                var sala = Rede(chave, pessoas, modo);
                sala.IsLan = true;
                sala.Address = "127.0.0.1";
                sala.RelayEndpoint = null;
                return sala;
            }
            var lista = new List<Anuncio>();
            Anuncio Escolher(int modo = 0) => Salas.EscolherPartida(lista, modo, servidor, agora);
            var cheia = Localhost("lotada", MaxPlayers);
            var reserva = Localhost("privada", 7);
            reserva.Locked = true;
            var antiga = Rede("antiga", 10);
            antiga.Protocol = 0;
            var outraVersao = Rede("incompatível", 9);
            outraVersao.Protocol++;
            var obsoleta = Localhost("obsoleta", 13);
            obsoleta.LastSeenMs -= 5501;
            var externa = Rede("outra rede", 8);
            externa.RelayEndpoint = "https://outra.invalid";
            var futura = Rede("relógio recuou", 13);
            futura.LastSeenMs++;
            lista.AddRange(new[] { cheia, reserva, antiga, outraVersao, obsoleta, externa, futura, Rede("sem dados", -1) });
            Verificar(Escolher() == null, "não envia convite, senha ou tentativa inválida");
            Verificar(Salas.Revalidar(lista, antiga, agora) == antiga, "anúncio antigo continua manual");
            var incompleta = Rede("dados incompletos", -1);
            lista.Add(incompleta);
            Verificar(!incompleta.DadosValidos && Salas.Revalidar(lista,incompleta,agora)==null,
                "dados incompletos nunca são oferecidos como entrada manual");
            incompleta.Players=1; incompleta.ModeId=99;
            Verificar(!incompleta.DadosValidos && Salas.Revalidar(lista,incompleta,agora)==null,
                "modo inválido não vira entrada disponível");
            lista.Remove(incompleta);
            var rede = Rede("relay", 12, 2);
            var b = Localhost("b", 3);
            var a = Localhost("a", 3);
            lista.AddRange(new[] { rede, b, a });
            Verificar(Escolher() == a && Escolher(2) == rede && Escolher(3) == null, "modo, LAN e desempate");
            b.Players++;
            Verificar(Escolher() == b, "prioriza companhia");
            lista.Reverse();
            Verificar(Escolher() == b, "ordem de chegada não influencia a decisão");
            lista.Remove(b);
            Verificar(Salas.Revalidar(lista, b, agora) == null, "sala removida durante digitação");

            var escolhida = Rede("escolhida", 2);
            var atual = Rede("escolhida", 3);
            var opcoes = new List<Anuncio>{atual};
            void Motivo(Salas.FalhaDaRevalidacao esperado)
            {
                var resposta = Salas.Revalidar(opcoes, escolhida, agora, out var falha);
                Verificar(falha == esperado && (resposta != null) == (esperado == Salas.FalhaDaRevalidacao.Nenhuma),
                    "motivo de revalidação: " + esperado);
            }
            Motivo(Salas.FalhaDaRevalidacao.Nenhuma);
            atual.LastSeenMs = agora - 15001; Motivo(Salas.FalhaDaRevalidacao.Expirada);
            atual.LastSeenMs = agora; atual.Players = -1; Motivo(Salas.FalhaDaRevalidacao.Dados);
            atual.Players = 3; atual.Protocol++; Motivo(Salas.FalhaDaRevalidacao.Versao);
            atual.Protocol=-1;Motivo(Salas.FalhaDaRevalidacao.Dados);
            atual.Protocol = Protocol; atual.Players = MaxPlayers; Motivo(Salas.FalhaDaRevalidacao.Lotada);
            atual.Players = 3; atual.ModeId = 3; Motivo(Salas.FalhaDaRevalidacao.Modo);
            atual.ModeId = 1; atual.Locked = true; Motivo(Salas.FalhaDaRevalidacao.Senha);
            atual.Locked = false; atual.Address = "0000000000"; Motivo(Salas.FalhaDaRevalidacao.Rota);
            opcoes.Clear(); Motivo(Salas.FalhaDaRevalidacao.Ausente);

            var mps = Rede("mps:1", 1, 2);
            mps.Address = "1";
            mps.LegacyCode = codigo;
            mps.LegacyRelay = "wss://REDE.invalid/";
            mps.RelayEndpoint = CostaMpsRooms.Service;
            mps.PulsoDoHostMps = agora;
            var indices = new Dictionary<(string, Uri), int>();
            lista.Clear();
            Salas.Mesclar(lista, new() { mps, mps }, new() { rede }, indices);
            Verificar(lista.Count == 1 && Escolher(2)?.Address == "1" && lista[0].Players == 12,
                "MPS + convidados pelo código sem duplicar");
            lista.Clear();
            rede.Locked = true;
            Salas.Mesclar(lista, new() { mps }, new() { rede }, indices);
            Verificar(Escolher() == null && !mps.Locked && mps.Players == 1, "senha não se perde nem altera cache MPS");
            lista.Clear();
            rede.Locked = false;
            rede.Protocol++;
            Salas.Mesclar(lista, new() { mps }, new() { rede }, indices);
            Verificar(Escolher() == null && lista[0].Incompativel, "anúncios contraditórios");

            mps.PulsoDoHostMps = agora - 45001;
            Verificar(!mps.ValidaEm(agora) && Salas.Revalidar(lista, mps, agora) == null,
                "nova consulta MPS não revalida pulso antigo do host");
            foreach (var (texto, valido) in new[] { ("55000", true), ("54999", false),
                ("115000", true), ("115001", false), ("", false), ("0", false), ("-1", false), ("6.5", false) })
                Verificar(CostaMpsRooms.TentarLerPulso(texto, agora, out _) == valido, "limites do pulso público MPS");
            mps.PulsoDoHostMps = agora;
            var antigaMps = Rede("mps:0", MaxPlayers, 2);
            antigaMps.Address = "0";
            antigaMps.LegacyCode = codigo.ToLowerInvariant();
            antigaMps.LegacyRelay = "https://rede.invalid";
            antigaMps.RelayEndpoint = CostaMpsRooms.Service;
            antigaMps.Locked = true;
            antigaMps.PulsoDoHostMps = agora - 4000;
            lista.Clear();
            Salas.Mesclar(lista, new() { antigaMps, mps }, new(), indices);
            Verificar(lista.Count == 1 && lista[0] == mps && Escolher(2) == mps,
                "transportes equivalentes escolhem o host mais recente, sem incorporar ocupação antiga");
            lista.Clear();
            rede.Protocol = Protocol;
            var duplicada = Rede("relay-duplicada", 13, 2);
            duplicada.LastSeenMs -= 2000;
            duplicada.RelayEndpoint = "wss://REDE.invalid/";
            Salas.Mesclar(lista, new(), new() { duplicada, rede, duplicada }, indices);
            Verificar(lista.Count == 1 && lista[0] == rede, "consulta repetida não duplica o mesmo relay");

            Verificar(CostaInternetRoom.TryEndpoint(servidor, out Uri consultado), "relay canônico");
            var codigosConfirmados = new HashSet<string>(StringComparer.Ordinal);
            lista.Clear();
            Salas.Mesclar(lista,new(){mps},new(),indices,consultado,codigosConfirmados);
            Verificar(lista.Count==0,"relay completo não contém a sala MPS: oculta fantasma");
            lista.Clear();
            Salas.Mesclar(lista,new(){mps},new(){rede},indices,consultado,codigosConfirmados);
            Verificar(lista.Count==1&&lista[0].Players==12&&lista[0].Address==mps.Address,
                "relay completo confirma a sala e preserva ocupação combinada");
            lista.Clear();
            Verificar(CostaInternetRoom.TryEndpoint("https://outro.invalid",out Uri outroRelay),"outro relay");
            Salas.Mesclar(lista,new(){mps},new(),indices,outroRelay,codigosConfirmados);
            Verificar(lista.Count==1&&lista[0]==mps,"consulta de outro servidor não apaga anúncio");
            lista.Clear();
            Salas.Mesclar(lista,new(){mps},new(),indices,null,codigosConfirmados);
            Verificar(lista.Count==1&&lista[0]==mps,"sem consulta completa, pulso ainda permite MPS");
            lista.Clear();

            // A sala selecionada deve atravessar autenticação e produzir snapshots.
            using var l = new Laboratorio(2, rodada: true);
            l.Host.SuspenderConexao(true);
            Verificar(l.Host.AnuncioSuspenso && l.Host.Hosting && !l.Host.hostedPublicRoom,
                "pausa de sala privada mantém escolha privada");
            l.Host.SuspenderConexao(false);
            Verificar(!l.Host.AnuncioSuspenso && !l.Host.hostedPublicRoom, "retorno ainda privado");
            // O laboratório usa sala privada para não emitir UDP broadcast.
            // Ative modo público somente durante a suspensão, depois restaure.
            l.Host.hostedPublicRoom = true;
            l.Host.SuspenderConexao(true);
            Verificar(l.Host.AnuncioSuspenso && l.Host.Hosting && l.Host.hostedPublicRoom,
                "pausar host oculta anúncio, mantém sessão e escolha de privacidade");
            l.Passo();
            l.Host.SuspenderConexao(false);
            Verificar(!l.Host.AnuncioSuspenso && l.Host.Hosting && l.Host.hostedPublicRoom,
                "retomar host reativa publicação sem recriar sessão");
            l.Host.hostedPublicRoom = false;
            var alvo = Localhost("rodada", 2, l.Host.ModoAnunciado);
            alvo.Port = l.Host.hostedTcpPort;
            lista.Add(alvo);
            var indicada = Escolher(3);
            Verificar(indicada == alvo, "modo de rodadas do anfitrião");
            PlayerPrefs.jogador = 2;
            using var terceiro = new CostaSession(new[] { new CostaVehicle(), new CostaVehicle() });
            terceiro.Start("Visitante", indicada.Address, indicada.Port, false);
            for (int i = 0; i < 180 && !(terceiro.Online && terceiro.HumanCount == 3); i++)
            {
                l.Passo();
                PlayerPrefs.jogador = 2;
                terceiro.Tick(null);
            }
            Verificar(terceiro.Online && terceiro.HumanCount == 3 && terceiro.UsesChaosRounds, "entrada no modo escolhido");
            Laboratorio.conexoes++;
        }
    }
}
