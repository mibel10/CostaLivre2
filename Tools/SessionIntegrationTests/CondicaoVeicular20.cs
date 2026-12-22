using System;
using System.IO;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarCondicaoVeicular20()
        {
            TestarEstadoELivroVeicular20();
            TestarCondicaoVeicularNaSala20(null);
            using var rede = new RedeKcp(60, 2, 2020);
            TestarCondicaoVeicularNaSala20(rede);
        }

        private static void TestarEstadoELivroVeicular20()
        {
            CostaCondicaoVeicular.Estado original = default, normal = default, intensa = default, moto = default;
            Verificar(original.Combustivel == 1f && original.Velocidade == 1f && original.Motor == 1f &&
                original.TemNitro, "saves antigos são neutros: tanque cheio e sem perdas de desempenho");
            Verificar(!normal.Rodar(0f, 20f, false, false, false) && !normal.Rodar(41f, 20f, false, false, false) &&
                !normal.Rodar(float.NaN, 20f, false, false, false), "imóvel, teleporte e entrada inválida não gastam");
            for (int i = 0; i < 2100; i++)
            {
                normal.Rodar(1f, 12f, false, false, false);
                intensa.Rodar(1f, 32f, true, false, true);
                moto.Rodar(1f, 12f, false, true, false);
            }
            Verificar(intensa.desgaste > normal.desgaste && intensa.Combustivel < normal.Combustivel &&
                moto.Combustivel > normal.Combustivel, "nitro, carga, drift e perfil da moto têm consequências");
            for (int i = 0; i < 50000; i++) intensa.Rodar(1f, 38f, true, false, true);
            Verificar(intensa.Combustivel == 0f && intensa.desgaste == 1f && !intensa.TemNitro &&
                intensa.Velocidade is > .20f and < .40f && intensa.Motor > 0f, "sem pane irreversível ou valor negativo");
            for (int i = 0; i < CostaEnderecos.Postos.Length; ++i)
            {
                Vector3 posto = CostaPostosVeiculares.Ponto(i, false);
                Vector3 oficina = CostaPostosVeiculares.Ponto(i, true);
                Vector3 lavar=CostaPostosVeiculares.PontoLavagem(i);
                Verificar(CostaPostosVeiculares.NoPontoLavagem(lavar,.5f)&&
                    !CostaPostosVeiculares.NoPontoLavagem(lavar,.56f)&&
                    !CostaPostosVeiculares.NoPontoLavagem(lavar+Vector3.up,0f)&&
                    !CostaPostosVeiculares.NoPontoLavagem(lavar+Vector3.forward*1.46f,0f)&&
                    !CostaPostosVeiculares.NoPontoLavagem(posto,0f)&&
                    !CostaPostosVeiculares.NoPontoLavagem(oficina,0f)&&
                    !CostaPostosVeiculares.NoPontoLavagem(lavar,float.NaN)&&
                    !CostaPostosVeiculares.Cotar(lavar,0f,false,intensa,out _),
                    "lavagem em R2 preserva bomba, revisão e limites de piso e movimento");
                Verificar(CostaPostosVeiculares.Cotar(posto, .5f, false, intensa, out int preco) && preco == 95 &&
                    !CostaPostosVeiculares.Cotar(posto, .56f, false, intensa, out _) &&
                    !CostaPostosVeiculares.Cotar(posto + Vector3.up, 0f, false, intensa, out _) &&
                    !CostaPostosVeiculares.Cotar(oficina, 0f, false, intensa, out _) &&
                    CostaPostosVeiculares.Cotar(oficina, 0f, true, intensa, out int revisao) && revisao == 220,
                    "cada posto tem preço, setores distintos, piso e velocidade");
            }
            var codificado = CostaCondicaoVeicular.Decodificar(normal.Nivel());
            Verificar(Math.Abs(codificado.desgaste - normal.desgaste) < .00013f &&
                Math.Abs(codificado.Combustivel - normal.Combustivel) < .00013f &&
                codificado.Preco(false) == normal.Preco(false), "rede preserva estado e preço cotado");

            const int carro = global::CostaLivre.CostaVehicle.FlechaIndex;
            var pasta = Directory.CreateTempSubdirectory("cl2-condicao20-");
            try
            {
                string arquivo = Path.Combine(pasta.FullName, "economia.json");
                var banco = new CostaArquivoTransacional(arquivo);
                bool falha = false;
                var livro = new CostaLedger(arquivo, bytes => !falha && banco.Gravar(bytes));
                var conta = livro.Get("condicao20", 4500);
                Verificar(new CostaLedger(arquivo).Get(conta.key).condicaoVeicular == null,
                    "carrega livro anterior sem alocar frota até rodar");
                int nivelOriginal = intensa.Nivel();
                Verificar(intensa.RegistrarOdometro(24.5f, 10f) && intensa.Nivel() == nivelOriginal &&
                    CostaCondicaoVeicular.Decodificar(intensa.Nivel()).odometroMetros == 0, "odômetro local não afeta protocolo");
                livro.RegistrarCondicaoVeicular(conta, carro, intensa);
                Verificar(livro.GravarCondicaoVeicular(), "grava rodagem da frota");
                Verificar(CostaLedger.EstadoDaFrota(new CostaLedger(arquivo).Get(conta.key), carro).odometroMetros == 24.5,
                    "odômetro sobrevive à reabertura");
                falha = true;
                Verificar(!livro.ComprarServicoVeicular(conta, carro, intensa, false, 1, out var recusado)
                    && recusado.Nivel() == intensa.Nivel() && conta.cash == 4500 && conta.serial == 0 &&
                    CostaLedger.EstadoDaFrota(conta, carro).Nivel() == intensa.Nivel(), "falha de disco não cobra nem conserta");
                falha = false;
                Verificar(livro.ComprarServicoVeicular(conta, carro, intensa, false, 1, out var cheio) &&
                    cheio.Combustivel == 1f && cheio.desgaste == 1f && cheio.odometroMetros == 24.5 && conta.cash == 4405 &&
                    !livro.ComprarServicoVeicular(conta, carro, cheio, true, 1, out _),
                    "abastecer não apaga desgaste e um serial não serve duas vezes");
                Verificar(livro.ComprarServicoVeicular(conta, carro, cheio, true, 2, out var revisado) &&
                    revisado.Nivel() == 0 && revisado.odometroMetros == 24.5 && conta.cash == 4185 && conta.serial == 2 &&
                    CostaLedger.EstadoDaFrota(new CostaLedger(arquivo).Get(conta.key), carro).Nivel() == 0 &&
                    CostaLedger.EstadoDaFrota(new CostaLedger(arquivo).Get(conta.key), carro).odometroMetros == 24.5,
                    "revisão e abastecimento sobrevivem à reabertura do livro");
                var pobre = livro.Get("sem-dinheiro", 2);
                livro.RegistrarCondicaoVeicular(pobre, carro, intensa);
                Verificar(!livro.ComprarServicoVeicular(pobre, carro, intensa, false, 1, out _) &&
                    pobre.cash == 2 && CostaLedger.EstadoDaFrota(pobre, carro).Combustivel == 0f,
                    "sem saldo preserva estado e mantém a marcha de emergência");
            }
            finally { pasta.Delete(recursive: true); }
        }

        private static void TestarCondicaoVeicularNaSala20(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede, transito: true);
            var cliente = l.salas[1];
            var conta = l.Par(1).Account;
            const int carro = global::CostaLivre.CostaVehicle.FlechaIndex;
            l.Host.sceneVehicles[carro].Customizable = true;
            l.Host.sceneVehicles[carro].IsBike = true;
            conta.ownedVehicles |= 1 << carro;
            var estado = new CostaCondicaoVeicular.Estado { combustivelConsumido = .84f, desgaste = .73f };
            l.Host.ledger.RegistrarCondicaoVeicular(conta, carro, estado);
            l.Posicionar(1, CostaEnderecos.Guiche(0));
            int pedido = cliente.GarageSummonRequest(carro, oficina: true);
            l.Esperar(() => cliente.ResultadoDaOficina(carro, pedido) == 1 && cliente.Local.vehicle == carro &&
                cliente.TemCondicaoVeicular && cliente.CondicaoDoPiloto.Nivel() == estado.Nivel(), "piloto recebe estado do seu modelo");
            Verificar(!l.salas[0].TemCondicaoVeicular, "não expõe estado privado de outro piloto");
            // A fixture desloca o próprio carro, não simula física nem inventa um cliente confiável.
            var veiculo = l.Host.hostCars[carro];
            var piloto = l.Par(1).Pose;
            int anterior = conta.cash, serial = conta.serial;
            cliente.PedirServicoVeicular(false);
            for (int i = 0; i < 18; ++i) l.Passo();
            Verificar(conta.cash == anterior && conta.serial == serial && veiculo.CondicaoVeicular.Nivel() == estado.Nivel(),
                "pedido de abastecimento na vaga errada não altera estado");
            cliente.PedirServicoVeicular(true);
            l.Esperar(() => cliente.CondicaoDoPiloto.desgaste == 0f && conta.cash == anterior - estado.Preco(true),
                "oficina debitada e replicada pelo host");
            Verificar(Math.Abs(cliente.CondicaoDoPiloto.Combustivel - estado.Combustivel) < .0002f,
                "revisão não cria combustível grátis");
            Vector3 posto = CostaPostosVeiculares.Ponto(0, false);
            veiculo.pos = piloto.pos = posto;
            l.Host.sceneVehicles[carro].SetAuthoritativePose(posto, veiculo.yaw);
            piloto.revision++;
            l.Esperar(() => cliente.Local.revision == piloto.revision, "carro na vaga de combustível");
            anterior = conta.cash;
            cliente.PedirServicoVeicular(false);
            l.Esperar(() => cliente.CondicaoDoPiloto.Nivel() == 0 && conta.cash == anterior - estado.Preco(false),
                "abastecimento comprado e replicado");
            // Exercita a mesma função que recebe deslocamento depois dos limites
            // de velocidade e das verificações de colisão do anfitrião.
            l.Host.RegistrarRodagemDaSala(l.Par(1), carro, veiculo, Vector3.forward * 3f, 22f, true, 0f);
            l.Esperar(() => cliente.CondicaoDoPiloto.Nivel() > 0 &&
                CostaLedger.EstadoDaFrota(conta, carro).Nivel() == cliente.CondicaoDoPiloto.Nivel(),
                "deslocamento aceito gasta tanque e volta ao piloto");
            l.Cair(1);
            l.Voltar(1);
            Verificar(CostaLedger.EstadoDaFrota(conta, carro).Nivel() == veiculo.CondicaoVeicular.Nivel(),
                "retomada não reseta desgaste nem tanque");
            Verificar(l.Host.ledger.GravarCondicaoVeicular() &&
                CostaLedger.EstadoDaFrota(new CostaLedger(l.caminho).Get(conta.key), carro).Nivel() == veiculo.CondicaoVeicular.Nivel(),
                "rodagem continua gravada depois da retomada");
        }
    }
}
