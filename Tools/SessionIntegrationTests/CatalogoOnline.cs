using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarIdentidadeLocalInvalida()
        {
            const string chave="CostaResumeIdentity";
            int anterior=PlayerPrefs.jogador;
            PlayerPrefs.jogador=73131;
            try
            {
                using var antiga=new System.Security.Cryptography.RSACryptoServiceProvider(1024);
                using var publica=new System.Security.Cryptography.RSACryptoServiceProvider(2048);
                int caso=0;
                foreach(string entrada in new[]{
                    "<RSAKeyValue><Modulus>%%</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>",
                    "<RSAKeyValue>",antiga.ToXmlString(true),publica.ToXmlString(false)})
                {
                    caso++;
                    PlayerPrefs.SetString(chave,entrada);
                    using var sessao=new CostaSession(new[]{new CostaVehicle()});
                    sessao.Start("Perfil QA","127.0.0.1",7777,false,publicRoom:false);
                    Verificar(!sessao.Online&&!sessao.Connecting&&sessao.Status.Contains("CL2-06")&&
                        PlayerPrefs.GetString(chave,"")==entrada,$"identidade inválida (caso {caso}, status {sessao.Status}, online {sessao.Online}, connecting {sessao.Connecting}) não derruba menu nem é substituída");
                }
                string correta=publica.ToXmlString(true);
                PlayerPrefs.SetString(chave,correta);
                using var valido=new CostaSession(new[]{new CostaVehicle()});
                valido.LoadIdentity();
                Verificar(valido.clientIdentity.KeySize==2048&&PlayerPrefs.GetString(chave,"")==correta,
                    "identidade antiga válida permanece byte a byte");
            }
            finally{PlayerPrefs.DeleteKey(chave);PlayerPrefs.jogador=anterior;}
        }

        private static void TestarCatalogoOnlineKcp()
        {
            using var rede = new RedeKcp(60, 2, 5201);
            TestarCatalogoOnline(rede);
        }

        private static void TestarCatalogoOnline(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede, transito: true);
            var cliente = l.salas[1];
            var conta = l.Par(1).Account;
            Verificar(l.Host.hostCars.Length == CostaVehicle.NetworkGarageSize + 1, "frota inclui o trânsito");
            Verificar(l.Host.ledger.Apply(conta, CostaLedger.Operation.Reward, 500000), "carteira");
            Verificar(l.Host.ledger.Apply(conta, CostaLedger.Operation.Payroll, 500000), "banco");
            l.Posicionar(1, CostaDealership.SantaLuzShowroom);
            int posse = 0, total = 0;
            foreach (var item in CostaDealership.Catalog)
            {
                int id = item.VehicleIndex;
                bool banco = (id & 1) != 0;
                int caixa = conta.cash, saldo = conta.personal;
                posse |= 1 << id;
                cliente.DealerRequest(id, banco);
                l.Esperar(() => conta.ownedVehicles == posse && cliente.OwnedVehicles == posse,
                    "compra sincronizada: " + item.En);
                Verificar(conta.cash == caixa - (banco ? 0 : item.Price) &&
                    conta.personal == saldo - (banco ? item.Price : 0), "host cobrou preço do catálogo uma vez");
                total++;
            }
            Verificar(total == 27, "27 compras civis");
            int serial = conta.serial, final = conta.cash;
            cliente.DealerRequest(global::CostaLivre.CostaVehicle.FlechaIndex, false);
            cliente.DealerRequest(3, false); // viatura não está à venda
            cliente.DealerRequest(CostaVehicle.NetworkGarageSize, false); // primeiro carro de trânsito
            for (int k = 0; k < 25; ++k) l.Passo();
            Verificar(conta.serial == serial && conta.cash == final && conta.ownedVehicles == posse,
                "sem venda repetida, de serviço ou de trânsito");

            const int carro = global::CostaLivre.CostaVehicle.FlechaIndex;
            l.Host.sceneVehicles[carro].Customizable = true;
            Vector3 guiche = CostaEnderecos.Guiche(0);
            l.Posicionar(1, guiche);
            int pedido = cliente.GarageSummonRequest(carro, oficina: true);
            l.Esperar(() => cliente.ResultadoDaOficina(carro, pedido) == 1 &&
                cliente.Local.vehicle == carro && cliente.Local.seatIndex == 0 &&
                cliente.CarRelevant(carro) && cliente.Cars[carro].driver == cliente.Local.id, "último slot civil chega à oficina");
            var peca = CostaBuildTuning.Part.Color;
            const int cor = 0x245ac9;
            long tune = CostaBuildTuning.Change(0, peca, cor);
            cliente.WorkshopRequest(carro, peca, cor, false);
            l.Esperar(() => cliente.CarRelevant(carro) && cliente.Cars[carro].tune == tune &&
                l.Host.hostCars[carro].tune == tune && conta.mods[carro] == tune, "tuning do último slot replicado");
            Verificar(!l.Host.traffic.Cars[0].retirado && l.Host.hostCars[CostaVehicle.NetworkGarageSize].driver == 0,
                "garagem e trânsito não se sobrepõem");

            l.Cair(1);
            l.Voltar(1);
            l.Esperar(() => cliente.OwnedVehicles == posse, "posse do catálogo após reconexão");
            var disco = new CostaLedger(l.caminho).Get(conta.key);
            Verificar(disco.ownedVehicles == posse && disco.mods[carro] == tune &&
                disco.activeGarageVehicle == carro, "posse, carro ativo e preparação persistem");
        }

        private static void TestarFrotaIncompativel()
        {
            // Regressão do DTO compacto: mantém até o bit mais alto do tuning
            // e os estados que o cliente usa em direção, dano e serviços.
            var estado = new Vehicle
            {
                pos = new(2.5f, 7.25f, -10.5f), yaw = 127.25f, speed = -4.5f, driver = 16,
                tune = long.MinValue | 0x245ac9, lean = -.375f, arfagem = 4.25f, capotamento = 91.5f, grau = 5.75f,
                frontDamage = .625f, rearDamage = .875f, tireMask = 9, glassMask = 5, fuelBurning = true,
                wrecked = true, nitroCharge = .4375f, nitroActive = true, extrasMask = 7,
                corrida = new CostaSideJobs.View { boarded = true, target = new(2, 3, 4), seconds = 12.5f }
            };
            string json = JsonUtility.ToJson(estado);
            var copia = JsonUtility.FromJson<Vehicle>(json);
            Verificar(copia.pos == estado.pos && copia.yaw == estado.yaw && copia.speed == estado.speed &&
                copia.driver == estado.driver && copia.tune == estado.tune && copia.lean == estado.lean &&
                copia.arfagem == estado.arfagem && copia.capotamento == estado.capotamento && copia.grau == estado.grau &&
                copia.frontDamage == estado.frontDamage && copia.rearDamage == estado.rearDamage &&
                copia.tireMask == estado.tireMask && copia.glassMask == estado.glassMask &&
                copia.fuelBurning && copia.wrecked && copia.nitroActive && copia.nitroCharge == estado.nitroCharge &&
                copia.extrasMask == estado.extrasMask && copia.corrida.boarded &&
                copia.corrida.target == estado.corrida.target && copia.corrida.seconds == estado.corrida.seconds,
                "quadro compacto não perde dados");
            Verificar(!json.Contains("frontDamage", StringComparison.Ordinal) && !json.Contains("nitroCharge", StringComparison.Ordinal),
                "serializa chaves compactas, não propriedades");

            // Mesmo protocolo e tamanho, mas uma troca de posição dos modelos
            // precisa produzir outra assinatura. Altura, câmera e idioma não entram.
            var a = new CostaVehicle { VisualStyle = global::CostaLivre.CostaVehicle.Style.Vento };
            var b = new CostaVehicle { VisualStyle = global::CostaLivre.CostaVehicle.Style.Flecha, IsBike = true };
            string assinatura = AssinarFrota(new[] { a, b }, false);
            Verificar(RotuloDaFrota(assinatura).Length == 8 && RotuloDaFrota(assinatura) != "?" &&
                RotuloDaFrota(new string('X',44))=="?" && RotuloDaFrota("texto não confiável")=="?" &&
                RotuloDaFrota(null)=="?", "rótulo curto canônico, nunca conteúdo arbitrário");
            a.Home = Vector3.forward * 9f;
            Verificar(AssinarFrota(new[] { a, b }, false) == assinatura &&
                AssinarFrota(new[] { b, a }, false) != assinatura &&
                AssinarFrota(new[] { a, b }, true) != assinatura, "assinatura identifica a ordem e o trânsito");

            using var l = new Laboratorio(1, transito: true);
            int port = l.Host.hostedTcpPort;
            // Cliente atual encontra anfitrião com outro catálogo; recusa antes
            // de enviar identidade ou senha, sem entrar ou abrir conta.
            PlayerPrefs.jogador = 1;
            using var cliente = new CostaSession(new[] { new CostaVehicle() });
            cliente.Start("Frota diferente", "127.0.0.1", port, false, publicRoom: false);
            for (int i = 0; i < 180 && cliente.Connecting; ++i)
            {
                l.Passo();
                cliente.Tick(null);
            }
            Verificar(!cliente.Online && cliente.Status == L($"Vehicle catalog differs [CL2-01] · Yours {RotuloDaFrota(cliente.assinaturaDaFrota)} · Host {RotuloDaFrota(l.Host.assinaturaDaFrota)}",
                $"Frota diferente [CL2-01] · Sua {RotuloDaFrota(cliente.assinaturaDaFrota)} · Host {RotuloDaFrota(l.Host.assinaturaDaFrota)}") && l.Host.nextIdentity == 1,
                "diferença de frota avisa e não admite jogador");

            // O cliente legado recebe o desafio com versão nova; mesmo se
            // enviar hello em 53, é recusado antes de reservar identidade.
            using var tcp = new TcpClient("127.0.0.1", port);
            using var legado = new CostaWire(tcp);
            Frame frame = null;
            l.Esperar(() => legado.Receive(out string texto) && (frame = Parse(texto)) != null,
                "desafio para cliente antigo");
            Verificar(frame.type == "challenge" && frame.protocol == Protocol && frame.frota?.Length == 44,
                "host anuncia a versão e a assinatura da frota");
            legado.Send(JsonUtility.ToJson(new Frame { type = "hello", protocol = Protocol - 1, frota = frame.frota }));
            l.Esperar(() => legado.Receive(out string texto) && Parse(texto) is {type:"incompatible",index:2},
                "versão antiga é recusada pelo anfitrião com CL2-02");
            Verificar(l.Host.CountPlayers() == 1 && l.Host.nextIdentity == 1, "nenhuma conta ou vaga indevida");

            using (var outroTcp=new TcpClient("127.0.0.1",port))
            using (var outro=new CostaWire(outroTcp))
            {
                l.Esperar(()=>outro.Receive(out string texto) && Parse(texto)?.type=="challenge",
                    "desafio para catálogo incorreto");
                outro.Send(JsonUtility.ToJson(new Frame { type="hello",protocol=Protocol,frota="catalogo-diferente" }));
                l.Esperar(()=>outro.Receive(out string texto) && Parse(texto) is {type:"incompatible",index:1} recusa &&
                    recusa.frota == l.Host.assinaturaDaFrota, "catálogo divergente no hello recebe CL2-01 e hash público");
            }
            using (var outroTcp=new TcpClient("127.0.0.1",port))
            using (var outro=new CostaWire(outroTcp))
            {
                l.Esperar(()=>outro.Receive(out string texto) && Parse(texto)?.type=="challenge",
                    "desafio para identidade inválida");
                outro.Send(JsonUtility.ToJson(new Frame { type="hello",protocol=Protocol,frota=frame.frota }));
                l.Esperar(()=>outro.Receive(out string texto) && Parse(texto) is {type:"auth_failed"},
                    "identidade inválida não recebe vaga nem detalhes da chave");
            }
            Verificar(l.Host.CountPlayers()==1 && l.Host.nextIdentity==1,"falhas não abrem conta");
            Verificar(l.Host.IncompatibilidadeDeEntrada(new Frame {type="incompatible",protocol=Protocol,index=1})==1 &&
                l.Host.IncompatibilidadeDeEntrada(new Frame {type="incompatible",protocol=Protocol,index=2})==2 &&
                l.Host.IncompatibilidadeDeEntrada(new Frame {type="incompatible",protocol=Protocol})==3,
                "diagnóstico distingue frota, versão e host legado de mesmo protocolo");
            PlayerPrefs.jogador=0;
            using (var duplicado=new CostaSession(l.Host.sceneVehicles,traffic:l.Host.traffic))
            {
                duplicado.Start("Perfil repetido","127.0.0.1",port,false,publicRoom:false);
                for(int i=0;i<180 && duplicado.Connecting;i++)
                { l.Passo(); duplicado.Tick(null); }
                Verificar(!duplicado.Online && duplicado.Status==L(
                    "This profile is already connected [CL2-05]. Close the previous session.",
                    "Este perfil já está conectado [CL2-05]. Feche a sessão anterior.") &&
                    l.Host.CountPlayers()==1 && l.Host.nextIdentity==1,
                    "o mesmo perfil autenticado recebe CL2-05 e não ganha outra vaga");
            }

            // No caminho inverso, o cliente novo não manda dados de entrada
            // a um anfitrião 53 (desafio legítimo no formato anterior).
            using var ouvinte = new TcpListener(IPAddress.Loopback, 0);
            ouvinte.Start();
            using var novo = new CostaSession(l.Host.sceneVehicles, traffic: l.Host.traffic);
            PlayerPrefs.jogador = 2;
            novo.Start("Versão nova", "127.0.0.1", ((IPEndPoint)ouvinte.LocalEndpoint).Port, false, publicRoom: false);
            l.Esperar(ouvinte.Pending, "nova versão abriu conexão");
            using var antigo = new CostaWire(ouvinte.AcceptTcpClient());
            antigo.Send(JsonUtility.ToJson(new Frame { type = "challenge", protocol = Protocol - 1, frota = frame.frota,
                challenge = Convert.ToBase64String(new byte[32]) }));
            for (int i = 0; i < 180 && novo.Connecting; ++i)
            {
                l.Passo();
                novo.Tick(null);
            }
            Verificar(!novo.Online && novo.Status == L($"Game version differs [CL2-02] · Yours {Protocol} · Host {Protocol-1}",
                $"Versão diferente [CL2-02] · Seu jogo {Protocol} · Host {Protocol-1}") && !antigo.Receive(out _),
                "cliente novo pede versão igual sem transmitir hello");
        }
    }
}
