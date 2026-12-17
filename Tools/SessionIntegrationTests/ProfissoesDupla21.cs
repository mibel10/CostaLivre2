using System;
using System.IO;
using UnityEngine;
using Tipo = CostaLivre.CostaTurnoDupla21;
using Carga = CostaLivre.CostaCargas21;
using Servico = CostaLivre.CostaServicos21;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarProfissoesDaDupla21()
        {
            var pasta = Directory.CreateTempSubdirectory("cl2-profissoes-dupla21-");
            try
            {
                string caminho = Path.Combine(pasta.FullName, "carteira.json");
                var disco = new CostaArquivoTransacional(caminho);
                disco.Ler(bytes => bytes);
                bool bloqueado = false;
                var livro = new CostaLedger(caminho, bytes => !bloqueado && disco.Gravar(bytes));
                var conta = livro.Get("slot-compartilhado");
                var outroSlot = livro.Get("slot-isolado");
                var p1 = new CostaTurnoDupla21(new CostaSideJobs());
                var p2 = new CostaTurnoDupla21(new CostaSideJobs());
                int caixa = conta.cash, banco = conta.personal, caixaOutro = outroSlot.cash;
                float t = 1f;
                int utilitario = global::CostaLivre.CostaVehicle.DunaIndex;
                var carro = new CostaVehicle();
                int pagos = 0;
                Verificar(p1.Iniciar(Tipo.Entrega, livro, conta, -1, false, false, Tipo.Base(Tipo.Entrega), 0, 0, t),
                    "P1 em serviço");
                Verificar(p2.Iniciar(Tipo.Taxi, livro, conta, 0, true, true, Tipo.Base(Tipo.Taxi), 0, 0, t),
                    "P2 pode trabalhar simultaneamente com outra profissão");
                Verificar(p1.Destino(t) != p2.Destino(t) && !p2.Iniciar(Tipo.Entrega, livro, conta, -1,
                    false, false, Tipo.Base(Tipo.Entrega), 0, 0, t), "dois objetivos separados, um turno por jogador");
                p2.Cancelar();
                Verificar(p1.Ativo && !p2.Ativo, "cancelar P2 preserva P1");

                foreach (int tipo in new[] {Tipo.Taxi, Tipo.Particular})
                {
                    Verificar(!p2.Iniciar(tipo, livro, conta, -1, false, false, Tipo.Base(tipo), 0, 0, t) &&
                        p2.Iniciar(tipo, livro, conta, 0, true, true, Tipo.Base(tipo), 0f, 0f, t), "motorista válido no ponto");
                    Vector3 espera = p2.Destino(t).Value + Vector3.right * 2f;
                    for (int j = 0; j < 140 && !p2.Transporte.Current.boarded; j++)
                        p2.Simular(conta, .05f, t += .05f, 0, true, true, false, espera, 0f, 0f, 0f, carro);
                    Verificar(p2.Transporte.Current.boarded, "passageiro de P2 embarcou");
                    Vector3 destino = p2.Destino(t).Value;
                    int ganho = 0;
                    for (int j = 0; j < 60 && ganho == 0; j++)
                        ganho = p2.Simular(conta, .05f, t += .05f, 0, true, true, false, destino, 0f, 0f, 0f, carro).Valor;
                    Verificar(ganho > 0 && conta.cash == caixa + pagos + ganho, "corrida paga ao save da dupla");
                    pagos += ganho;
                    p2.Cancelar();
                }

                Verificar(p2.Iniciar(Tipo.Entrega, livro, conta, -1, false, false, Tipo.Base(Tipo.Entrega), 0, 0, t),
                    "P2 entrega a pé");
                Vector3 entrega = p2.Destino(t).Value;
                for (int i = 0; i < 25; ++i)
                    Verificar(p2.Simular(conta, .05f, t += .05f, -1, false, false, false, entrega, 0, 0, 0).Valor == 0,
                        "entrega não paga no ar");
                int valorEntrega = 0;
                for (int i = 0; i < 15 && valorEntrega == 0; ++i)
                    valorEntrega = p2.Simular(conta, .05f, t += .05f, -1, false, false, true, entrega, 0, 0, 0).Valor;
                Verificar(valorEntrega > 0 && conta.cash == caixa + pagos + valorEntrega, "entrega paga após parada no solo");
                pagos += valorEntrega;
                p2.Cancelar();

                foreach (int tipo in new[] {Tipo.Frete, Tipo.Guincho})
                {
                    var rota = Carga.Rotas[tipo == Tipo.Frete ? Carga.Frete : Carga.Guincho];
                    Verificar(p2.Iniciar(tipo, livro, conta, utilitario, true, true, rota.Base, 0, 0, t),
                        "motorista P2 assume rota");
                    Vector3 local = rota.Base;
                    Ir(rota.Coleta);
                    Verificar(!p2.Interagir(utilitario, local, rota.Rumo + 90f, 0, t) &&
                        p2.Interagir(utilitario, local, rota.Rumo, 0, t), "P2 carrega ou acopla só no sentido certo");
                    p2.Simular(conta, .1f, t += 4f, utilitario, true, true, false, local, rota.Rumo, 0, 0);
                    foreach (Vector3 marco in rota.Marcos) Ir(marco);
                    Ir(rota.Destino);
                    Verificar(p2.Interagir(utilitario, local, rota.Rumo, 0, t), "P2 confirma entrega após rota");
                    p2.Simular(conta, .1f, t += 3f, utilitario, true, true, false, local, rota.Rumo, 0, 0);
                    bloqueado = true;
                    Verificar(p2.Pendente && p2.Depositar(t) == 0, "erro no disco não paga");
                    p2.Cancelar();
                    p2.Simular(outroSlot, .05f, t += .05f, -1, false, false, true, default, 0, 0, 0);
                    bloqueado = false;
                    int pagoBanco = p2.Depositar(t += 3f);
                    Verificar(pagoBanco > 0 && outroSlot.cash == caixaOutro && p2.Depositar(t + 5f) == 0,
                        "recibo P2 não muda de conta nem paga duas vezes");
                    banco += pagoBanco;

                    void Ir(Vector3 alvo)
                    {
                        Vector3 de = local;
                        int amostras = Mathf.Max(1, Mathf.CeilToInt((de - alvo).magnitude));
                        for (int i = 1; i <= amostras; ++i)
                        {
                            local = Vector3.LerpUnclamped(de, alvo, i / (float)amostras);
                            p2.Simular(conta, .1f, t += .1f, utilitario, true, true, false, local, rota.Rumo, 10f, 0f);
                        }
                    }
                }

                conta.ownedVehicles |= 1;
                livro.RegistrarCondicaoVeicular(conta, 0, new CostaCondicaoVeicular.Estado { desgaste = .35f });
                foreach (int tipo in new[] {Tipo.Mecanica, Tipo.Emergencia})
                {
                    Verificar(p2.Iniciar(tipo, livro, conta, 0, true, true, Tipo.Base(tipo), 0, 0, t), "P2 aceita plantão");
                    int etapas = tipo == Tipo.Mecanica ? 4 : 3;
                    for (int etapa = 0; etapa < etapas; etapa++)
                    {
                        int plantao = p2.Plantao.Tipo;
                        Vector3 alvo = Servico.Alvo(plantao, p2.Plantao.Rota, etapa);
                        bool teste = tipo == Tipo.Mecanica && etapa is 1 or 2;
                        for (int i = 0; i < (teste ? 9 : 36); ++i)
                            p2.Simular(conta, .05f, t += .05f, 0, true, true, false, alvo, 0, teste ? 6f : 0f, 0);
                        if (teste) Verificar(p2.Plantao.Etapa == etapa + 1, "P2 completa teste de rodagem");
                        else Verificar(p2.Interagir(0, alvo, 0, 0, t), "P2 confirma etapa do plantão");
                    }
                    Verificar(p2.Pendente && p2.Depositar(t) == p2.Plantao.Premio, "P2 recebe pelo plantão");
                    pagos += p2.Plantao.Premio;
                }

                Verificar(p1.Ativo && p1.Transporte.Current.job == CostaSideJobs.JobType.Delivery, "P1 não perdeu turno independente");
                var reaberto = new CostaLedger(caminho).Get(conta.key);
                Verificar(reaberto.cash == caixa + pagos && reaberto.personal == banco &&
                    CostaLedger.EstadoDaFrota(reaberto, 0).desgaste == 0f, "pagamentos de P2 e revisão persistem no slot certo");
                Verificar(Tipo.Proximo(Tipo.Taxi, -1) == Tipo.Emergencia &&
                    Tipo.Proximo(Tipo.Emergencia, 1) == Tipo.Taxi, "guia percorre os sete destinos de forma circular");
                Console.WriteLine("  Dupla: 7 turnos de P2, rota independente de P1, falha de disco, proteção de slot e reabertura.");
            }
            finally { pasta.Delete(true); }
        }
    }
}
