using System;
using System.IO;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarRachas20()
        {
            const int carro = 4;
            var vista = new CostaRacha.Vista();
            var drag = CostaRacha.Pistas[2];
            for (int delta = -10000; delta <= 10000; delta++)
            {
                int d = CostaRacha.DecimosDaParcial(delta);
                Verificar(d == Math.Sign(delta) * ((Math.Abs(delta) + 50) / 100), "parcial arredondada sem falsa diferença");
            }

            var teste = new CostaRacha.Tentativa();
            void Alinhar(int id, float agora)
            {
                var pista = CostaRacha.Pistas[id];
                Verificar(teste.Iniciar(id, carro, pista.Quiosque, agora, 21f, registrarParciais: true), "quiosque correto");
                teste.Avancar(carro, true, pista.Largada, pista.Rumo, 0, 0, agora + 1f);
                Verificar(teste.Estado == CostaRacha.Fase.Largada, "grid alinhado");
            }

            Verificar(!teste.Iniciar(0, carro, CostaRacha.Pistas[0].Quiosque, 0f, 16f) &&
                !teste.Iniciar(2, carro, drag.Quiosque + Vector3.right * 20, 0, 21) &&
                !teste.Iniciar(-1, carro, drag.Quiosque, 0, 21), "clandestina à noite e interação conferida");

            Verificar(!teste.Iniciar(2, carro, drag.Quiosque, float.NaN, 21) &&
                !teste.Iniciar(2, carro, drag.Quiosque, 0, float.PositiveInfinity), "rejeita relógio/hora inválidos");
            var relogio = new CostaRacha.Tentativa();
            Verificar(relogio.Iniciar(2, carro, drag.Quiosque, 10, 21), "início válido");
            relogio.Avancar(carro, true, drag.Largada, drag.Rumo, 0, 0, 11);
            relogio.Preencher(vista, float.NaN, 0);
            Verificar(vista.ms==3000, "HUD não apresenta tempo inválido");
            relogio.Avancar(carro, true, drag.Largada, drag.Rumo, 0, 0, 10);
            Verificar(relogio.Falha == CostaRacha.Motivo.Tempo && !relogio.PagamentoPendente, "relógio regressivo não cria recorde");
            Verificar(relogio.Iniciar(2, carro, drag.Quiosque, 20, 21), "pode tentar novamente");
            relogio.Avancar(carro,true,drag.Largada,drag.Rumo,float.NaN,0,21);
            Verificar(relogio.Falha==CostaRacha.Motivo.Carro && !relogio.PagamentoPendente,"pose inválida não progride");

            Alinhar(2, 0f);
            teste.Avancar(carro, true, drag.Largada + Vector3.forward * 1.3f, drag.Rumo, 2.7f, 0, 1.5f);
            Verificar(teste.Falha == CostaRacha.Motivo.Queimada && !teste.PagamentoPendente, "queimar não paga");

            Alinhar(2, 10f);
            teste.Avancar(carro, true, drag.Largada, drag.Rumo, 0, 0, 14f);
            teste.Avancar(carro, true, drag.Largada + Vector3.right * 3f, drag.Rumo, 5f, 0, 14.1f);
            Verificar(teste.Falha == CostaRacha.Motivo.Fora && !teste.PagamentoPendente, "pneu fora da própria faixa");

            Alinhar(2, 20f);
            teste.Avancar(carro, true, drag.Largada, drag.Rumo, 0, 0, 24);
            for (int i = 1; i <= 101; i++)
                teste.Avancar(carro, true, drag.Largada + Vector3.forward * (1.2f * i), 0, 24f, 0, 24 + .05f * i);
            Verificar(teste.PagamentoPendente && teste.Resultado is >= 4990 and <= 5010, "arrancada mede cruzamento dos 120 m");
            teste.Preencher(vista, 30f, 0);
            Verificar(vista.pay == 0 && vista.pendente == 1 && vista.ms == teste.Resultado &&
                !teste.Iniciar(2, carro, drag.Quiosque, 30f, 21f), "não duplica enquanto aguarda gravação");
            teste.ConfirmarPagamento();
            teste.Preencher(vista, 30f, teste.Resultado);
            Verificar(vista.pay == teste.Recompensa && vista.pendente == 0, "prêmio só depois de gravar");

            foreach (int id in new[] { 0, 3 })
            {
                Alinhar(id, 40f);
                var pista = CostaRacha.Pistas[id];
                float tempo = 44f;
                Vector3 atual = pista.Largada;
                teste.Avancar(carro, true, atual, pista.Rumo, 0, 0, tempo);
                foreach (Vector3 alvo in pista.Portoes)
                {
                    Vector3 sentido = (alvo - atual).normalized;
                    float metros = (alvo - atual).magnitude;
                    Vector3 de = atual;
                    for (int i = 1; i <= Mathf.CeilToInt(metros) + 1; i++)
                    {
                        atual = de + sentido * i;
                        teste.Avancar(carro, true, atual, 180, 20, 0, tempo += .05f);
                    }
                }
                Verificar(teste.PagamentoPendente && teste.Resultado > 0, "todos os portões em sequência no sprint: " + id);
                var parciais = teste.CopiarParciaisCompletas();
                Verificar(parciais != null && parciais.Length == pista.Portoes.Length &&
                    parciais[^1] == teste.Resultado && parciais[0] > 0, "cada setor registrado no mesmo relógio");
                for (int i = 1; i < parciais.Length; i++)
                    Verificar(parciais[i] >= parciais[i - 1] && CostaRacha.DiferencaParcial(parciais[i], parciais[i] + 100) == -100,
                        "setores acumulados e comparação de tempo");

                teste.ConfirmarPagamento();
                Alinhar(id, 60f);
                teste.Avancar(carro + 1, true, pista.Largada, pista.Rumo, 0, 0, 61.2f);
                Verificar(teste.Falha == CostaRacha.Motivo.Carro && teste.CopiarParciaisCompletas() == null, "não troca de veículo nem salva tentativa abortada");
            }

            Alinhar(1, 90f);
            var drift = CostaRacha.Pistas[1];
            teste.Avancar(carro, true, drift.Largada, 90, 0, 0, 94f);
            for (int passo = 1; passo <= 49; passo++)
                teste.Avancar(carro, true, drift.Largada + Vector3.right * passo, 60, 17f, 0f, 94f + passo * .06f, freioDeMao: true);
            teste.Preencher(vista, 98f, 0);
            Verificar(vista.pts > 300 && vista.cb > 1, "deriva real liga combo");
            var posFinal = drift.Largada + Vector3.right * 49f;
            teste.Avancar(carro, true, posFinal, 60f, 17f, .4f, 98.1f);
            teste.Preencher(vista, 98.1f, 0);
            Verificar(vista.cb == 0, "batida cancela combo");
            teste.Avancar(carro, true, posFinal, 60f, 0, .4f, 140f);
            Verificar(teste.PagamentoPendente && teste.Resultado == vista.pts, "drift fecha e paga pontuação real");
            teste.ConfirmarPagamento();
            Alinhar(1, 150f);
            teste.Avancar(carro, true, drift.Largada, 90, 0, 0, 154f);
            for (int i = 1; i < 10; i++)
                teste.Avancar(carro, true, drift.Largada, 36f * i, 25f, 0, 154f + .1f * i, freioDeMao: true);
            teste.Avancar(carro, true, drift.Largada, 0, 0, 0, 202);
            Verificar(teste.Falha == CostaRacha.Motivo.SemPontos, "girar parado não pontua");

            // Limiar da atividade compatível com as curvas do chassi real.
            TestarPontosDoChassi(global::CostaLivre.CostaVehicle.Style.Super, false);
            TestarPontosDoChassi(global::CostaLivre.CostaVehicle.Style.Super, true);
            TestarPontosDoChassi(global::CostaLivre.CostaVehicle.Style.Falcao, true);

            using var arquivo = new TemporarioRacha();
            var banco = new CostaArquivoTransacional(arquivo.Caminho);
            banco.Ler(b => b);
            bool recusa = true;
            var livro = new CostaLedger(arquivo.Caminho, bytes => !recusa && banco.Gravar(bytes));
            var conta = livro.Get("piloto");
            Verificar(conta != null, "conta da bancada");
            int inicial = conta.cash;
            Verificar(!livro.GravarRacha(conta, 2, 4500) && conta.cash == inicial && conta.recordesRacha == null,
                "falha do disco reverte prêmio e recorde");
            recusa = false;
            Verificar(livro.GravarRacha(conta, 2, 4500) && livro.GravarRacha(conta, 2, 6200) &&
                livro.GravarRacha(conta, 1, 720) && livro.GravarRacha(conta, 1, 940) &&
                livro.GravarRacha(conta, 0, 23100), "paga tentativas distintas");
            var reaberta = new CostaLedger(arquivo.Caminho).Get("piloto");
            Verificar(reaberta.cash == conta.cash && reaberta.cash > inicial && reaberta.history.Length == 5 &&
                reaberta.recordesRacha.Ler(2) == 4500 && reaberta.recordesRacha.Ler(1) == 940 &&
                reaberta.recordesRacha.Ler(3) == 0 && reaberta.fashionOwned != 0,
                "recorde por pista e moda de corrida preservados no save");
        }

        private static void TestarPontosDoChassi(global::CostaLivre.CostaVehicle.Style estilo, bool rede)
        {
            var tentativa = new CostaRacha.Tentativa();
            var pista = CostaRacha.Pistas[1];
            tentativa.Iniciar(1, 0, pista.Quiosque, 0f, 21f);
            tentativa.Avancar(0, true, pista.Largada, 90f, 0f, 0f, 1f);
            tentativa.Avancar(0, true, pista.Largada, 90f, 0f, 0f, 4f);
            var pos = pista.Largada;
            var handling = global::CostaLivre.CostaVehicle.CategoryHandling(estilo);
            var balanco = global::CostaLivre.CostaVehicle.Distribuicao(estilo);
            var motor = global::CostaLivre.CostaVehicle.MotorOriginal(estilo);
            var parametros = new global::CostaLivre.CostaVehicle.ParametrosDeMarcha(motor.Final, motor.Motor, 18f,
                motor.Direcao, 1f, 0f, false, false);
            var asfalto = new global::CostaLivre.CostaVehicle.PisoDosEixos(1f, 1f, 0f);
            float rumo = 90f, velocidade = 23f, volante = 0, deriva = 0;
            for (int i = 1; i <= 65; i++)
            {
                float dt = .02f;
                var deslocamento = global::CostaLivre.CostaVehicle.Integrar(handling, balanco, parametros,
                    asfalto, ref velocidade, ref volante, ref deriva, dt, 1f, 1f, true, false, 0f, predicaoDeRede: rede);
                float rad = (rumo + deslocamento.RumoMedio) * Mathf.Deg2Rad;
                pos += new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * deslocamento.Distancia;
                rumo += deslocamento.Giro;
                tentativa.Avancar(0, true, pos, rumo, velocidade, 0f, 4f + dt * i, true);
            }
            var vista = new CostaRacha.Vista();
            tentativa.Preencher(vista, 5.3f, 0);
            Verificar(vista.pts >= 65, "um drift do chassi deve pontuar: " + estilo + " rede " + rede + ": " + vista.pts);
        }

        private sealed class TemporarioRacha : IDisposable
        {
            private readonly DirectoryInfo pasta = Directory.CreateTempSubdirectory("cl2-racha-");
            internal string Caminho => Path.Combine(pasta.FullName, "racha.json");
            public void Dispose() => pasta.Delete(true);
        }

        private static void TestarRacha20NaSala(RedeKcp rede = null)
        {
            using var l = new Laboratorio(2, rede: rede);
            var cliente = l.salas[1];
            Peer piloto = l.Par(1);
            var pista = CostaRacha.Pistas[2];
            var carro = l.Host.hostCars[0];
            int antes = piloto.Account.cash;
            l.Posicionar(1, pista.Quiosque);
            cliente.Request("racha_entrar", 2);
            for (int i = 0; i < 12; i++) l.Passo();
            Verificar(piloto.Racha == null && cliente.RachaDisponivel, "pedestre não inscreve a corrida");

            carro.pos = pista.Quiosque;
            l.Posicionar(1, pista.Quiosque + Vector3.left * 2f);
            cliente.Request("enter", 0);
            l.Esperar(() => cliente.Local.vehicle == 0 && cliente.Local.doorTime == 0, "motorista real");
            cliente.Request("racha_entrar", 2);
            l.Esperar(() => cliente.RachaRecebido is { f: (int)CostaRacha.Fase.Alinhar, id: 2 }, "inscrição no host");
            Verificar(l.salas[0].RachaRecebido == null, "estado não vaza para outro perfil");

            // O modelo da rua é a condição de teste. Inscrição, relógio,
            // autorização, snapshots, prêmio e reconexão rodam pela sessão.
            void ManterHost(int i, Avatar p)
            {
                // Não reintroduza uma pose de cliente após injetar a
                // amostra já aceita pela física simulada do anfitrião.
                if (i == 1) p.revision = -1;
            }
            void AvancarNaPista(Vector3 pos, float velocidade)
            {
                carro.pos = pos;
                carro.yaw = 0;
                carro.speed = velocidade;
                piloto.Pose.pos = pos;
                piloto.Pose.yaw = 0;
                l.Passo(.05f, ManterHost);
            }
            for (int i = 0; i < 100 && piloto.Racha.Estado != CostaRacha.Fase.Correndo; i++)
                AvancarNaPista(pista.Largada, 0);
            Verificar(piloto.Racha.Estado == CostaRacha.Fase.Correndo, "contagem regressiva validada");
            l.gravacoesRestantes = 0;
            for (int i = 1; i <= 124; i++)
                AvancarNaPista(pista.Largada + Vector3.forward * i, 20);
            AvancarNaPista(carro.pos, 0);
            l.Esperar(() => cliente.RachaRecebido is { f: (int)CostaRacha.Fase.Concluida, pendente: 1 } &&
                l.errosDeDisco > 0, "a recusa de gravação não dá prêmio", prepararPose: ManterHost);
            Verificar(piloto.Account.cash == antes && piloto.Account.recordesRacha == null, "saldo e recorde intactos");
            l.gravacoesRestantes = int.MaxValue;
            l.Esperar(() => cliente.RachaRecebido is { pendente: 0, pay: > 0 } && piloto.Account.cash > antes,
                "uma gravação confirmada após desbloqueio", prepararPose: ManterHost);
            int saldo = piloto.Account.cash, resultado = piloto.Account.recordesRacha.Ler(2);
            cliente.Request("racha_entrar", 2);
            cliente.Request("racha_cancelar");
            l.Cair(1);
            l.Voltar(1);
            for (int i = 0; i < 12; i++) l.Passo();
            var gravada = new CostaLedger(l.caminho).Get(piloto.Account.key);
            Verificar(gravada.cash == saldo && gravada.recordesRacha.Ler(2) == resultado,
                "repetir comando e reconectar não paga de novo");
        }
    }
}
