using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // Um Tick por instância, cada qual com seus sockets, identidade e estado.
        // As coordenadas e os obstáculos são condições da cena, não dados do cliente.
        private sealed class Laboratorio : IDisposable
        {
            private readonly DirectoryInfo pasta = Directory.CreateTempSubdirectory("costa-sala-");
            private readonly bool[] ausente;
            private readonly int[] ids;
            internal readonly CostaSession[] salas;
            internal CostaSession Host => salas[0];
            internal readonly int[] retornos;
            internal int gravacoesRestantes = int.MaxValue, errosDeDisco;
            internal readonly string caminho;
            internal float Agora => Time.realtimeSinceStartup;
            private readonly bool[] agachado;
            internal readonly int Inicio;
            internal static int quadros;
            internal static int retomadas;
            internal static int conexoes;

            private readonly RedeKcp rede;

            internal Laboratorio(int quantidade, bool rodada = false, RedeKcp rede = null, bool transito = false,
                bool entradaEmLotes = false, string senha = "", bool profissoes = false,bool trafegoFrio=true,int limiteEntrada=180)
            {
                Inicio = quadros;
                this.rede = CostaNorayRoom.Rede = rede;
                Application.persistentDataPath = pasta.FullName;
                caminho = Path.Combine(pasta.FullName, "CostaLanBank-v1.json");
                var banco = new CostaArquivoTransacional(caminho);
                banco.Ler(b => b);
                Time.realtimeSinceStartup = 1;
                ausente = new bool[quantidade];
                if (entradaEmLotes) Array.Fill(ausente, true);
                agachado = new bool[quantidade];
                retornos = new int[quantidade];
                ids = new int[quantidade];
                salas = new CostaSession[quantidade];
                try
                {
                    for (int i = 0; i < quantidade; i++)
                    {
                        if (entradaEmLotes)
                        {
                            // A sala aceita no máximo oito conexões pendentes.
                            // Só a bancada optativa aguarda a confirmação de cada grupo.
                            if (i != 0 && i % 4 == 0)
                            {
                                int total = i;
                                Esperar(() => salas.Take(total).All(s => s.Online && s.Local.playing && s.HumanCount == total),
                                    $"entrada confirmada de {total} perfis antes do próximo lote",limiteEntrada);
                                if(limiteEntrada>180) Console.WriteLine($"  Rede adversa: lote {total} convergiu em {Time.realtimeSinceStartup-1:F2}s simulados cumulativos.");
                            }
                            ausente[i] = false;
                        }
                        if (profissoes && !transito) throw new InvalidOperationException("Frota de serviço inclui os slots reais de tráfego.");
                        int totalDeCarros = profissoes ? CostaVehicle.FrotaOnlineSize :
                            transito ? CostaVehicle.NetworkGarageSize + 1 : rodada ? quantidade : 1;
                        var carros = new CostaVehicle[totalDeCarros];
                        for (int k = 0; k < carros.Length; k++)
                            carros[k] = new CostaVehicle { Home = profissoes && k == CostaVehicle.IndiceServico21(global::CostaLivre.CostaVehicle.Style.Ambulancia, true)
                                    ? CostaServicos21.VagaDaAmbulancia21 : new Vector3(-35f + k * 6, 0, 39f),
                                VisualStyle = CostaVehicle.EstiloServico21(k, true) };
                        CostaTraffic trafego = null;
                        if (transito)
                        {
                            int fim = profissoes ? CostaVehicle.PrimeiroServicoOnline : totalDeCarros;
                            trafego = new CostaTraffic(carros[CostaVehicle.NetworkGarageSize..fim]){MenuFrio=trafegoFrio&&i>0};
                        }
                        salas[i] = new CostaSession(carros, traffic: trafego);
                        PlayerPrefs.jogador = i;
                        salas[i].Start("Local " + i, rede == null ? "127.0.0.1" : "LOCAL", i == 0 ? 7777 : Host.hostedTcpPort,
                            i == 0, relayAddress: rede == null ? null : CostaNorayRoom.Service,
                            publicRoom: false, password: senha, chaosMode: rodada ? CostaChaosMode.Rounds : CostaChaosMode.Normal);
                        if (i != 0) continue;
                        Verificar(Host.listener.LocalEndpoint is IPEndPoint ip && ip.Address.Equals(IPAddress.Loopback), "host privado");
                        // Injeta somente a gravação, não a decisão de crédito nem o journal.
                        Host.ledger = new CostaLedger(caminho, bytes =>
                        {
                            if (gravacoesRestantes <= 0) { errosDeDisco++; return false; }
                            gravacoesRestantes--;
                            return banco.Gravar(bytes);
                        });
                    }
                    Esperar(() => salas.All(s => s.Online && s.Local.playing && s.HumanCount == quantidade),
                        "todos os perfis autenticados e jogando",limiteEntrada);
                    if(limiteEntrada>180) Console.WriteLine($"  Rede adversa: {quantidade} perfis convergiram em {Time.realtimeSinceStartup-1:F2}s simulados cumulativos.");
                    for (int i = 0; i < quantidade; i++) ids[i] = salas[i].Local.id;
                    Verificar(ids.Distinct().Count() == quantidade && Host.peers.Select(p => p.ResumeKey).Distinct().Count() == quantidade,
                        "perfis isolados");
                    conexoes += quantidade;
                }
                catch { Dispose(); throw; }
            }

            internal int Id(int i) => ids[i];
            internal void AceitarNovaVaga(int i) => ids[i] = 0;
            internal Peer Par(int i) => Host.peers.Single(p => p.Ready && p.Pose.id == ids[i]);
            internal int Indice(string chave) => Array.FindIndex(ids, id => Host.peers.Any(p =>
                p.Ready && p.Pose.id == id && p.ResumeKey == chave));

            internal void Passo(float delta = .05f, Action<int, Avatar> prepararPose = null)
            {
                Time.realtimeSinceStartup += delta;
                rede?.Avancar(delta);
                for (int i = 0; i < salas.Length; i++)
                {
                    if (ausente[i]) continue;
                    var s = salas[i];
                    PlayerPrefs.jogador = i;
                    Avatar pose = s.Local is { } a ? new Avatar
                    {
                        revision = a.revision, playing = true, pos = a.pos, yaw = a.yaw,
                        crouched = agachado[i], standing = !agachado[i]
                    } : null;
                    if (pose != null) prepararPose?.Invoke(i, pose);
                    s.Tick(pose);
                    if (s.ConfirmouRetomada)
                    {
                        retornos[i]++;
                        retomadas++;
                    }
                    if (s.Online && ids[i] != 0)
                        Verificar(s.Local.id == ids[i], "mudou a identidade na retomada");
                }
                quadros++;
                // O tempo de jogo é controlado. A E/S do TCP é assíncrona e usa o relógio real.
                Thread.Sleep(1);
            }

            internal void Esperar(Func<bool> pronto, string motivo, int limite = 180, float delta = .05f,
                Action<int, Avatar> prepararPose = null)
            {
                for (int i = 0; i < limite; i++)
                {
                    if (pronto()) return;
                    Passo(delta, prepararPose);
                }
                throw new InvalidOperationException("Prazo: " + motivo + ". " +
                    string.Join(" | ", salas.Select((s,i) => s == null ? $"{i}: aguardando próximo lote" :
                        $"{i}: {s.Status}, {s.HumanCount} perfis, grupo {s.Local?.squad}, " +
                        $"fase {s.GolpeAtual?.plano?.fase}, rev {s.GolpeAtual?.plano?.revisao}, veículo {s.Local?.vehicle}, banco {s.Local?.seatIndex}")));
            }

            internal void Posicionar(int i, Vector3 ponto, bool agachar = false)
            {
                // Precondição espacial explícita. A interação viaja pelo transporte e
                // só é aceita após um novo snapshot e uma pose normal do cliente.
                Peer p = Par(i);
                Verificar(p.Pose.vehicle < 0, "posicionamento de personagem a pé");
                p.Pose.pos = ponto;
                p.Travessia = new TravessiaAPe { AirborneSince = -1f };
                p.Pose.revision++;
                agachado[i] = agachar;
                Esperar(() => salas[i].Local is { } local && local.revision == p.Pose.revision &&
                    (local.pos - ponto).sqrMagnitude < .01f && local.crouched == agachar, "posição confirmada");
            }

            internal void Cair(int i)
            {
                Verificar(i > 0 && salas[i].Online, "somente desconecta convidado ativo");
                ausente[i] = true;
                salas[i].connection.Dispose();
                Esperar(() => Host.disconnected.Values.Any(d => d.State.Pose.id == ids[i]), "remoção no anfitrião", 260);
            }

            internal void Voltar(int i, bool jogar = true)
            {
                int antes = retornos[i];
                ausente[i] = false;
                void AguardarNoLobby(int indice, Avatar pose)
                {
                    if (indice == i) pose.playing = false;
                }
                Esperar(() => retornos[i] == antes + 1 && salas[i].Online && salas[i].Local.playing == jogar &&
                    Host.peers.Count(p => p.Ready && p.Pose.id == ids[i]) == 1, "reconexão única", 380,
                    prepararPose: jogar ? null : AguardarNoLobby);
                Verificar(!Host.disconnected.Values.Any(d => d.State.Pose.id == ids[i]), "retomada ainda pendente");
            }

            internal void Formar(int lider, params int[] equipe)
            {
                salas[lider].RequestSquad(ids[lider]);
                Esperar(() => salas[lider].Local.squad == ids[lider], "criação do esquadrão");
                foreach (int i in equipe)
                {
                    salas[i].RequestSquad(ids[lider]);
                    Esperar(() => salas[i].Local.squad == ids[lider], "entrada no esquadrão");
                }
            }

            public void Dispose()
            {
                for (int i = salas.Length - 1; i >= 0; i--) salas[i]?.Dispose();
                CostaNorayRoom.Rede = null;
                pasta.Delete(true);
            }
        }

        private static void Verificar(bool ok, string motivo)
        {
            if (!ok) throw new InvalidOperationException(motivo);
        }
    }
}
