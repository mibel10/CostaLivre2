using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using kcp2k;
using UnityEngine;
using Transporte = CostaLivre.CostaNorayRoom;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarProtocolo()
        {
            var pose = new Avatar
            {
                id = 7, revision = 12, playing = true, moving = true, crouched = true,
                yaw = 75.5f, pos = new Vector3(-71.25f, 1f, 28.5f), name = "Perfil local"
            };
            string antigo = JsonUtility.ToJson(new Frame { protocol = Protocol, type = "pose", pose = pose });
            string novo = JsonUtility.ToJson(new QuadroDePose { pose = pose });
            foreach (var json in new[] { antigo, novo })
            {
                var mensagem = Parse(json);
                Verificar(mensagem is { protocol: Protocol, type: "pose" } &&
                    JsonUtility.ToJson(mensagem.pose) == JsonUtility.ToJson(pose), "leitura de pose pelo mesmo protocolo");
            }
            var utf8 = System.Text.Encoding.UTF8;
            Verificar(utf8.GetByteCount(novo) < utf8.GetByteCount(antigo), "pose compacta");
            Console.WriteLine($"  Exemplo em System.Text.Json: {utf8.GetByteCount(antigo)} → {utf8.GetByteCount(novo)} B por pose.");
            var canal = Transporte.CriarCanal((_, _) => { });
            foreach (var (janela, limite) in new[] { (0u, 8), (1u, 8), (8u, 16), (32u, 64), (64u, 64) })
            {
                canal.cwnd = janela;
                Verificar(Transporte.LimiteDaFila(canal) == limite, "pressão da fila KCP");
            }

            // Uma pose no envelope anterior passa pela conexão e pelo mesmo
            // receptor do host. A pose compacta seguinte também chega aos demais.
            using var l = new Laboratorio(3);
            var convidado = l.salas[1];
            convidado.nextPose = l.Agora + 5f;
            for (int i = 0; i < 4; i++) l.Passo();
            convidado.Send(new Frame
            {
                type = "pose",
                pose = new Avatar { revision = convidado.Local.revision, pos = convidado.Local.pos,
                    yaw = convidado.Local.yaw, playing = true, crouched = true, standing = false }
            });
            bool TodosReceberam(bool agachado) => l.salas.All(s =>
                s.Players.Any(p => p.id == l.Id(1) && p.crouched == agachado));
            l.Esperar(() => TodosReceberam(true), "pose no envelope antigo");
            convidado.nextPose = 0;
            l.Esperar(() => TodosReceberam(false), "pose no envelope compacto");

            // A cena plana não reproduz o controlador ou uma aterrissagem.
            // Exercita o voo no envelope real; host, emissor e observador
            // precisam concordar com a altura e a fase, não só com o JSON.
            convidado.nextPose = l.Agora + 12f;
            for (int i = 0; i < 5; i++) l.Passo();
            var origem = convidado.Local.pos;
            float fase = CostaTravessia.Voo(4.4f);
            var salto = new Avatar
            {
                revision = convidado.Local.revision, pos = origem + Vector3.up * .35f,
                yaw = convidado.Local.yaw, playing = true, standing = false, jumpPose = fase
            };
            convidado.connection.EnviarPose(JsonUtility.ToJson(new QuadroDePose { pose = salto }));
            l.Esperar(() => l.salas.All(s => s.Players.Any(p => p.id == l.Id(1) &&
                Math.Abs(p.jumpPose - fase) < .0001f && Math.Abs(p.pos.y - salto.pos.y) < .0001f &&
                !p.standing && p.rollPose < 0f)), "fase compacta do salto recebida nas três pontas");
            Verificar(l.Par(1).AirborneSince >= 0f, "voo reconhecido pelo anfitrião");
        }

        // No caminho KCP, a rede é simulada. Nem DNS, nem controle Noray:
        // a conexão do anfitrião usa loopback, e cada convidado ganha dois
        // CostaWire reais ligados por duas pontas KCP do repositório.
        private sealed class CostaNorayRoom : IDisposable
        {
            internal const string Service = "kcp-em-memoria";
            internal static RedeKcp Rede;
            internal bool Ended { get; private set; }
            internal string Code => "LOCAL";
            internal static bool TryCode(string convite, out string id) => (id = convite) == "LOCAL";
            internal bool TryAccept(out CostaWire wire) => Rede.fila.TryDequeue(out wire);
            internal Task<CostaWire> Connect(bool host, string sala, int porta, CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                if (host) return CostaWire.ConnectTcp(IPAddress.Loopback, porta, token);
                Verificar(sala == Code && Rede != null, "sala KCP de teste");
                return Task.FromResult(Rede.Conectar());
            }
            public void Dispose() => Ended = true;
        }

        private sealed class RedeKcp : IDisposable
        {
            private sealed class Ponta
            {
                internal Kcp canal;
                internal Func<byte[], int, int, int> enviar;
                internal readonly CostaWire wire = new();
                internal int ultimo;
                internal long prazoRecusa;
            }

            internal readonly Queue<CostaWire> fila = new();
            private readonly List<Ponta> pontas = new();
            private readonly PriorityQueue<(Ponta destino, byte[] pacote), (int chegada, int ordem)> pendentes = new();
            private readonly byte[] payload = new byte[CostaWire.Limit + 4];
            private readonly System.Random sorteio;
            private readonly int rtt, perda, semente;
            private int agora, fim, enviados, descartados, filaMaxima, entregues;
            internal int maiorEspera;
            internal Func<bool> ReterDatagramas;
            internal int ConexoesCriadas => pontas.Count / 2;
            private long bytesEnviados;

            internal RedeKcp(int rtt, int perda, int semente)
            {
                (this.rtt, this.perda, this.semente) = (rtt, perda, semente);
                sorteio = new System.Random(semente);
            }

            internal CostaWire Conectar()
            {
                var local = new Ponta();
                var remoto = new Ponta();
                Ligar(local, remoto);
                Ligar(remoto, local);
                fila.Enqueue(local.wire);
                return remoto.wire;
            }

            private void Ligar(Ponta a, Ponta b)
            {
                a.ultimo = agora;
                a.canal = Transporte.CriarCanal((bytes, tam) =>
                {
                    Verificar(tam is >= 24 and <= 1200, "MTU KCP");
                    enviados++;
                    bytesEnviados += tam;
                    if (sorteio.Next(100) < perda) { descartados++; return; }
                    int chegada = agora + rtt / 2 + sorteio.Next(-rtt / 10, rtt / 10 + 1);
                    pendentes.Enqueue((b, bytes.AsSpan(0, tam).ToArray()), (chegada, enviados));
                });
                a.enviar = a.canal.Send;
                pontas.Add(a);
            }

            internal void Avancar(float delta)
            {
                bool reteve = ReterDatagramas?.Invoke() == true;
                fim += (int)Math.Round(delta * 1000);
                for (; agora < fim; agora += 12)
                {
                    while (!reteve && pendentes.TryPeek(out var item, out var quando) && quando.chegada <= agora)
                    {
                        pendentes.Dequeue();
                        var destino = item.destino;
                        if (destino.wire.Closed) continue;
                        Verificar(destino.canal.Input(item.pacote, 0, item.pacote.Length) == 0, "entrada KCP");
                        destino.ultimo = agora;
                    }
                    foreach (var p in pontas)
                    {
                        if (p.wire.Closed) continue;
                        var canal = p.canal;
                        if (canal.state < 0 || agora - p.ultimo > 12000 || canal.WaitSnd > 256 ||
                            Transporte.EncerrarRecusa(p.wire,canal,agora,ref p.prazoRecusa))
                        {
                            p.wire.Dispose();
                            continue;
                        }
                        int limite = Transporte.LimiteDaFila(canal);
                        for (int i = 0; i < 8 && canal.WaitSnd < limite; i++)
                            if (!p.wire.EnviarDatagrama(p.enviar)) break;
                        Verificar(!p.wire.Closed, "envio KCP");
                        filaMaxima = Math.Max(filaMaxima, canal.WaitSnd);
                        canal.Update((uint)agora);
                        while (canal.PeekSize() > 0)
                        {
                            int n = canal.Receive(payload, payload.Length);
                            Verificar(n > 0 && p.wire.ReceiveDatagram(payload, n), "remontagem KCP");
                            entregues++;
                        }
                    }
                }
            }

            internal void Conferir() => Verificar((perda == 0 ? descartados == 0 : descartados > 0) && entregues > 0,
                "datagramas descartados e quadros entregues pelo KCP");

            public void Dispose()
            {
                Console.WriteLine($"  RTT nominal {rtt} ms, perda {perda}%, semente {semente}: {descartados}/{enviados} datagramas descartados, " +
                    $"{bytesEnviados} B emitidos, {entregues} quadros entregues, até {filaMaxima} segmentos pendentes." +
                    (maiorEspera == 0 ? "" : $" Maior espera de chat: {maiorEspera} ms."));
                foreach (var p in pontas) p.wire.Dispose();
                pontas.Clear();
                fila.Clear();
                pendentes.Clear();
            }
        }

        private static void TestarEstadoCompactoKcp()
        {
            using var host=new CostaWire();using var cliente=new CostaWire();using var antigo=new CostaWire();
            string comum="{\"type\":\"state\",\"protocol\":"+Protocol+",\"dados\":\""+new string('a',16000)+"\"}";
            string pessoal="{\"id\":7}";
            string esperado=comum[..^1]+","+pessoal[1..];
            var bytes=System.Text.Encoding.UTF8.GetBytes(comum);
            byte[] pacote=null;
            int Enviar(byte[] b,int inicio,int n){pacote=b.AsSpan(inicio,n).ToArray();return n;}
            host.SendState(bytes,pessoal);
            Verificar(host.EnviarDatagrama(Enviar)&&pacote.Length>16000&&antigo.ReceiveDatagram(pacote,pacote.Length),
                "cliente antigo recebe estado original sem negociação");
            Verificar(antigo.Receive(out var txt)&&txt==esperado,"bytes originais");
            Verificar(cliente.PermitirRecepcaoCompacta(),"convidado KCP negocia leitura");
            host.PermitirEnvioCompacto(true);
            host.SendState(bytes,pessoal);
            Verificar(host.EnviarDatagrama(Enviar)&&pacote.Length<2000&&(pacote[0]&128)!=0,
                "quadro repetitivo toma menos segmentos KCP");
            Verificar(!antigo.ReceiveDatagram(pacote,pacote.Length),"cliente não negociado recusa framing novo");
            Verificar(cliente.ReceiveDatagram(pacote,pacote.Length)&&cliente.Receive(out txt,out int tamanho)&&
                txt==esperado&&tamanho==pacote.Length,"descompactação idêntica e métrica de bytes real");
            byte[] menor=pacote.ToArray();
            menor[0]=menor[1]=menor[2]=255;menor[3]=255; // pede expansão de apenas 1 byte
            Verificar(!cliente.ReceiveDatagram(menor,menor.Length),"expansão maior que o cabeçalho rejeitada");
            byte[] grande=pacote.ToArray();grande[0]=128;grande[1]=grande[2]=grande[3]=0;
            Verificar(!cliente.ReceiveDatagram(grande,grande.Length),"comprimento mínimo int rejeitado sem overflow");
            Verificar(!cliente.ReceiveDatagram(pacote,5),"quadro truncado rejeitado");
            Console.WriteLine($"  Estado repetitivo: {System.Text.Encoding.UTF8.GetByteCount(esperado)+4} -> {pacote.Length} bytes.");
            byte[] pequeno=System.Text.Encoding.UTF8.GetBytes("""{"type":"state"}""");
            host.SendState(pequeno,pessoal);
            Verificar(host.EnviarDatagrama(Enviar)&&(pacote[0]&128)==0&&cliente.ReceiveDatagram(pacote,pacote.Length)&&
                cliente.Receive(out txt)&&txt=="""{"type":"state","id":7}""",
                "quadros pequenos continuam originais no par negociado");

            // Medida local de custo e volume de uma estrutura de estado sintética
            // com chaves repetidas e valores variáveis; não é FPS do aparelho.
            var sb=new System.Text.StringBuilder("""{"type":"state","players":[""");
            for(int i=0;i<120;i++)
            {
                if(i>0)sb.Append(',');
                sb.Append("""{"id":""").Append(i).Append(""","pos":{"x":""").Append((i*1.23f).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(""","y":0,"z":""")
                    .Append((i*3.71f).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("""},"health":100,"playing":true,"vehicle":-1,"seatIndex":-1}""");
            }
            sb.Append("]}");
            var amostra=System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            using var semCodec=new CostaWire();
            (long bytes,double ms,long alloc) Medir(CostaWire wire)
            {
                long enviados=0;int Contar(byte[] _,int __,int n){enviados+=n;return n;}
                for(int k=0;k<30;k++){wire.SendState(amostra,pessoal);wire.EnviarDatagrama(Contar);}
                enviados=0;
                long antes=GC.GetAllocatedBytesForCurrentThread();
                var sw=System.Diagnostics.Stopwatch.StartNew();
                for(int k=0;k<500;k++){wire.SendState(amostra,pessoal);wire.EnviarDatagrama(Contar);}
                sw.Stop();
                return(enviados,sw.Elapsed.TotalMilliseconds,GC.GetAllocatedBytesForCurrentThread()-antes);
            }
            var sem=Medir(semCodec);var compacto=Medir(host);
            Verificar(compacto.bytes<sem.bytes,"estado sintético variável comprime");
            Console.WriteLine($"  500 estados sintéticos: {sem.bytes} -> {compacto.bytes} B; {sem.ms:F1} -> {compacto.ms:F1} ms e {sem.alloc} -> {compacto.alloc} B gerenciados, bancada.");
        }

        private static void TestarEstadoCompactoLimites()
        {
            var aleatorio=new System.Random(6022);
            var helloLegado=Parse("""{"type":"hello","protocol":59}""");
            Verificar(helloLegado!=null&&!helloLegado.estadoCompactoKcp,
                "hello de cliente anterior sem campo não negocia compressão");
            using var remetente=new CostaWire();using var destino=new CostaWire();
            Verificar(destino.PermitirRecepcaoCompacta(),"negociação na bancada");
            remetente.PermitirEnvioCompacto(true);
            byte[] pacote=null;
            int Enviar(byte[] b,int inicio,int n){pacote=b.AsSpan(inicio,n).ToArray();return n;}
            const string pessoal="{\"id\":7}";
            string prefixo="{\"type\":\"state\",\"dados\":\"";
            const string fim="\"}";
            // UTF-8 variável e bordas do tamanho, sempre comparando o JSON
            // inteiro reconstruído. A aplicação não recebe uma string truncada.
            foreach(int tamanho in new[]{100,2047,2048,4095,4096,16384,CostaWire.Limit})
            {
                string baseTexto=prefixo+fim;
                string esperadoBase=baseTexto[..^1]+","+pessoal[1..];
                int preencher=tamanho-System.Text.Encoding.UTF8.GetByteCount(esperadoBase);
                string dados=new string('a',preencher);
                string comum=prefixo+dados+fim;
                string esperado=comum[..^1]+","+pessoal[1..];
                Verificar(System.Text.Encoding.UTF8.GetByteCount(esperado)==tamanho,"fronteira exata de tamanho");
                remetente.SendState(System.Text.Encoding.UTF8.GetBytes(comum),pessoal);
                Verificar(remetente.EnviarDatagrama(Enviar)&&destino.ReceiveDatagram(pacote,pacote.Length)&&
                    destino.Receive(out var recebido)&&recebido==esperado,"quadro máximo reconstituído byte a byte");
            }
            var palavras=new[]{"São","ç","♪","rua","🌴"};
            for(int i=0;i<100;i++)
            {
                string dados=string.Concat(Enumerable.Range(0,2000).Select(_=>palavras[aleatorio.Next(palavras.Length)]));
                string comum=prefixo+dados+fim;
                string esperado=comum[..^1]+","+pessoal[1..];
                remetente.SendState(System.Text.Encoding.UTF8.GetBytes(comum),pessoal);
                Verificar(remetente.EnviarDatagrama(Enviar)&&destino.ReceiveDatagram(pacote,pacote.Length)&&
                    destino.Receive(out var recebido)&&recebido==esperado,"UTF-8 multibyte preservado");
            }
            for(int i=0;i<3000;i++)
            {
                byte[] ruído=new byte[aleatorio.Next(5,400)];
                aleatorio.NextBytes(ruído);
                int n=-aleatorio.Next(1,CostaWire.Limit+1);
                ruído[0]=(byte)(n>>24);ruído[1]=(byte)(n>>16);ruído[2]=(byte)(n>>8);ruído[3]=(byte)n;
                // Algumas sequências aleatórias podem ser deflate legítimo;
                // o que importa é que nenhuma ultrapasse o tamanho prometido.
                if(destino.ReceiveDatagram(ruído,ruído.Length))
                    Verificar(destino.Receive(out var _,out int bytes)&&bytes==ruído.Length,
                        "entrada válida mantém o tamanho recebido");
            }
            Verificar(!destino.Receive(out _),"nenhum resíduo após rejeições");
            string ultimo=prefixo+new string('b',5000)+fim;
            remetente.SendState(System.Text.Encoding.UTF8.GetBytes(ultimo),pessoal);
            Verificar(remetente.EnviarDatagrama(Enviar)&&destino.ReceiveDatagram(pacote,pacote.Length)&&
                destino.Receive(out var valido)&&valido==ultimo[..^1]+","+pessoal[1..],"reservas são devolvidas após erros");
            Console.WriteLine("  Codec: 7 fronteiras, 100 estados UTF-8 e 3000 datagramas variáveis sem fila residual.");
        }

        private static void TestarRecusaExplicitaKcp(RedeKcp rede)
        {
            for(int total=-1;total<=MaxPlayers+4;total++)
            for(int ativos=-1;ativos<=total+1;ativos++)
            {
                var acao=Transporte.ClassificarAnuncio(ativos,total);
                var esperada=ativos<0||total<ativos||total>=MaxPlayers+1?
                    Transporte.AcaoDoAnuncio.Ignorar:ativos<MaxPlayers-1?
                    Transporte.AcaoDoAnuncio.Aceitar:Transporte.AcaoDoAnuncio.RecusarLotada;
                Verificar(acao==esperada,"limite de conexões reais e recusas não se confunde");
            }
            using var l=new Laboratorio(1,rede:rede,senha:"Senha-certa-ensaio");
            using var rejeitado=new CostaSession(new[]{new CostaVehicle{
                Home=new Vector3(-35,0,39),VisualStyle=CostaVehicle.EstiloServico21(0,true)}});
            PlayerPrefs.jogador=1;
            rejeitado.Start("Convidado recusado","LOCAL",l.Host.hostedTcpPort,false,
                relayAddress:CostaNorayRoom.Service,publicRoom:false,password:"Senha-errada-ensaio");
            for(int k=0;k<320&&!rejeitado.PasswordRejected;k++)
            {
                l.Passo();
                PlayerPrefs.jogador=1;
                rejeitado.Tick(null);
            }
            Verificar(rejeitado.PasswordRejected&&!rejeitado.Online&&
                rejeitado.Status.Contains("Senha")&&rejeitado.Status.Contains("[CL2-29]")&&l.Host.CountPlayers()==1,
                "KCP entrega o motivo exato: senha incorreta, sem conceder vaga");
            // Também cobre uma recusa de lotação antes da autenticação.
            using var remoto=rede.Conectar();
            using var local=rede.fila.Dequeue();
            _=local.Reject(JsonUtility.ToJson(new Frame{type="full",protocol=Protocol}));
            string motivo=null;
            for(int k=0;k<160&&motivo==null;k++)
            {
                rede.Avancar(.05f);
                if(remoto.Receive(out var texto))motivo=Parse(texto)?.type;
            }
            Verificar(motivo=="full","KCP entrega o código de sala cheia antes de fechar");
            for(int k=0;k<140&&!local.Closed;k++)rede.Avancar(.05f);
            Verificar(local.Closed,"recusa confirmada não deixa transporte fantasma");
            using var silencioso=rede.Conectar();
            using var recusante=rede.fila.Dequeue();
            rede.ReterDatagramas=()=>true;
            _=recusante.Reject(JsonUtility.ToJson(new Frame{type="full",protocol=Protocol}));
            for(int k=0;k<140&&!recusante.Closed;k++)rede.Avancar(.05f);
            Verificar(recusante.Closed,"recusa sem ACK tem encerramento limitado");
            rede.ReterDatagramas=null;
        }

        private static void TestarPrimeiroEstadoAtrasado(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede);
            l.Cair(1);
            // Após a validação do perfil, uma interrupção temporária atrasa o
            // primeiro estado. O canal ainda está ativo e o servidor já tem a vaga.
            float liberar = 0f;
            rede.ReterDatagramas = () =>
            {
                if (liberar == 0f && l.Host.peers.Any(p => p.Ready && p.Pose.id == l.Id(1)))
                    liberar = l.Agora + 5.25f;
                return l.Agora < liberar;
            };
            l.Voltar(1);
            Verificar(liberar > 0f && l.Agora >= liberar && rede.ConexoesCriadas == 2 && l.retornos[1] == 1,
                "a espera pelo primeiro estado descartou um canal ativo e iniciou outra tentativa");
        }

        private static void TestarGrupo(RedeKcp rede)
        {
            using var l = new Laboratorio(3, rede: rede);
            l.Formar(1, 0, 2);
            var inicio = l.Agora;
            int passos = 0;
            for (int i = 0; i < 12; i++)
            {
                int origem = 1 + (i % 2);
                string mensagem = "Passo " + i;
                float saida = l.Agora;
                l.salas[origem].SendChat(mensagem);
                l.Esperar(() => l.salas.All(s => s.ChatMessages.Any(c => c.Text == mensagem && c.IdDaSala == l.Id(origem))),
                    "mensagem de grupo " + i);
                rede.maiorEspera = Math.Max(rede.maiorEspera, (int)Math.Round((l.Agora - saida) * 1000));
                l.Esperar(() => l.Agora >= inicio + (i + 1) * 6f, "intervalo entre mensagens");
                Verificar(l.salas.All(s => s.Online && s.HumanCount == 3 && s.Local.squad == l.Id(1)), "grupo estável");
                Verificar(l.retornos.Sum() == 0, "queda espontânea");
                passos++;
            }
            foreach (var s in l.salas)
            {
                var textos = s.ChatMessages.Where(c => c.Text.StartsWith("Passo ", StringComparison.Ordinal)).Select(c => c.Text);
                Verificar(textos.SequenceEqual(Enumerable.Range(0, passos).Select(i => "Passo " + i)), "ordem/deduplicação do chat");
            }
        }

        private static void TestarRede(int rtt, int perda, int semente, Action<RedeKcp> roteiro)
        {
            using var rede = new RedeKcp(rtt, perda, semente);
            roteiro(rede);
            rede.Conferir();
        }
    }
}
