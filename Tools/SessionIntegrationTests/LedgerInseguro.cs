using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarLeituraInseguraDaSala()
        {
            var pasta = Directory.CreateTempSubdirectory("costa-sala-leitura-");
            try
            {
                Application.persistentDataPath = pasta.FullName;
                PlayerPrefs.jogador = 77;
                string caminho = Path.Combine(pasta.FullName, "CostaLanBank-v1.json");
                var inicial = new CostaLedger(caminho);
                var conta = inicial.Get("saldo", 101);
                inicial.MigrateSolo(conta, 0, 0, 0, new int[CostaBag.Catalog.Length]);
                Verificar(inicial.SaveSolo(conta, 1), "persistir saldo inicial do host");
                byte[] anterior = new CostaArquivoTransacional(caminho).Ler(x => x);
                Verificar(inicial.SaveSolo(conta, 1), "persistir saldo mais recente do host");
                byte[] ultima = new CostaArquivoTransacional(caminho).Ler(x => x);
                using var host = new CostaSession(new[] { new CostaVehicle { Home = new Vector3(-35f, 0f, 39f) } });
                void Abrir() => host.Start("Host local", "127.0.0.1", 7777, true, publicRoom: false);
                void TestarBloqueio(string alvo)
                {
                    byte[] intacto = File.ReadAllBytes(alvo);
                    using (new FileStream(alvo, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        Abrir();
                        Verificar(!host.Hosting && !host.Online && host.listener == null &&
                            host.connecting == null && host.connection == null &&
                            (host.Status.Contains("could not be read") || host.Status.Contains("Não foi possível ler")),
                            "sem socket, sessão ou pagamento numa abertura com leitura incompleta");
                    }
                    Verificar(File.ReadAllBytes(alvo).SequenceEqual(intacto), "abertura incompleta não altera o saldo");
                    Abrir();
                    Verificar(host.Hosting && host.listener.LocalEndpoint is IPEndPoint ep &&
                        ep.Address.Equals(IPAddress.Loopback), "nova tentativa abre apenas a sala local");
                    for (int i = 0; i < 260 && !host.Online; i++)
                    {
                        Time.realtimeSinceStartup += .05f;
                        host.Tick(null);
                        Thread.Sleep(1);
                    }
                    Verificar(host.Online && host.ledger.Get("saldo").cash == 103 && host.ledger.Disponivel,
                        "host autentica após reler o livro completo");
                    host.Dispose();
                }
                TestarBloqueio(caminho + ".1");

                // Exercitar a mesma proteção antes da primeira gravação
                // transacional, com principal ocupado e .old válido.
                File.Delete(caminho + ".0");
                File.Delete(caminho + ".1");
                File.WriteAllBytes(caminho, ultima);
                File.WriteAllBytes(caminho + ".old", anterior);
                TestarBloqueio(caminho);
                Verificar(File.ReadAllBytes(caminho).SequenceEqual(ultima) &&
                    File.ReadAllBytes(caminho + ".old").SequenceEqual(anterior),
                    "a sessão não remove nem altera os JSONs legados");
            }
            finally { pasta.Delete(true); }
        }
    }
}
