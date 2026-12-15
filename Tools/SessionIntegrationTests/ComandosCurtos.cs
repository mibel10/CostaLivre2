using System;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarComandosCurtos()
        {
            using var origem = new CostaWire();
            using var destino = new CostaWire();
            using var cliente = new CostaSession(Array.Empty<CostaVehicle>())
                { connection = origem, Local = new Avatar { id = 3 } };
            int antigo = 0, atual = 0;
            void Conferir(Frame esperado)
            {
                Verificar(origem.TakeOutgoing(out var pacote) && destino.ReceiveDatagram(pacote, pacote.Length),
                    "envelope dos comandos");
                Verificar(destino.Receive(out string texto), "leitura do comando");
                esperado.protocol = Protocol;
                string cheio = JsonUtility.ToJson(esperado);
                Verificar(JsonUtility.ToJson(Parse(texto)) == cheio, "campos do comando " + esperado.type);
                Verificar(pacote.Length - 4 < Encoding.UTF8.GetByteCount(cheio), "comando mais curto");
                antigo += Encoding.UTF8.GetByteCount(cheio);
                atual += pacote.Length - 4;
            }

            cliente.Request("ping", 3048);
            cliente.Request("exit");
            Conferir(new Frame { type = "ping", index = 3048 });
            Conferir(new Frame { type = "exit" });
            cliente.SendChat("  Árvore ☕\nna orla  ");
            Conferir(new Frame { type = "chat", chatText = "Árvore ☕ na orla" });
            foreach (var quadro in new[] {
                new Frame { type = "chaos_drive", index = 48, direction = new Vector3(-.7f, .1f, 0), option = 3 },
                new Frame { type = "football_input", index = 3, direction = Vector3.right, amount = 1, option = 1 },
                new Frame { type = "ilha_nadar", direction = new Vector3(0, .6f, -.7f) },
                new Frame { type = "barco_pilotar", index = -50, amount = 79 },
                new Frame { type = "banda_nota", index = 30, amount = 4 },
                new Frame { type = "citizen_threat", direction = Vector3.forward, amount = 1 }
            })
            {
                cliente.Send(quadro);
                Conferir(quadro);
            }
            Console.WriteLine($"  Nove comandos, JSON UTF-8 sem framing, System.Text.Json: {antigo} → {atual} B.");
            // Os comandos compactos também passam por autenticação, roteamento
            // e aplicação do estado: duas pontas distintas da mesma sala TCP.
            using var l = new Laboratorio(2);
            l.Formar(0, 1);
            l.salas[1].SendChat("Olá, píer!");
            l.Esperar(() => l.salas.All(s => s.ChatMessages.Any(c => c.IdDaSala == l.Id(1) && c.Text == "Olá, píer!")),
                "chat com remetente derivado pelo anfitrião");
        }
    }
}
