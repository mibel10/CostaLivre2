#if MARE_ALTA_GEOMETRIA_GERENCIADA
using System;
using UnityEngine;
using static CostaLivre.CostaMareAltaAcao;
using static CostaLivre.CostaMareAltaFase;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // As posições/veículos são condições controladas da bancada. Entrada,
        // rádio, embarque, desembarque, capítulos e retomada passam pela sala real.
        private static void TestarMareAltaDaSala(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            CostaSession h = l.Host, piloto = l.salas[0], navegador = l.salas[1], visitante = l.salas[2];
            Vector3 entrada = CostaMareAltaCenario.Entrada;
            l.Posicionar(0, entrada);
            l.Posicionar(1, entrada + Vector3.right * .7f);
            l.Esperar(() => piloto.MareAltaPodeEntrar && navegador.MareAltaPodeEntrar, "campanha anuncia vagas");

            piloto.EntrarNaMareAlta();
            l.Esperar(() => piloto.MareAltaNaSala is { Fase: Convite, jogador: 0 } && navegador.MareAltaPodeEntrar,
                "convite e papel do piloto pelo transporte");
            Verificar(navegador.MareAltaNaSala == null && visitante.MareAltaNaSala == null, "só inscrito recebe a vista");
            navegador.EntrarNaMareAlta();
            l.Esperar(() => piloto.MareAltaNaSala is { Fase: EmCurso, jogador: 0, inscritos: 3 } &&
                navegador.MareAltaNaSala is { Fase: EmCurso, jogador: 1, inscritos: 3 }, "papéis separados");
            l.Esperar(() => !visitante.MareAltaPodeEntrar && visitante.MareAltaNaSala == null,
                "sala esconde vista pessoal de espectadores");

            int id = piloto.MareAltaNaSala.id;
            int comandosNauticos = 0, encerradas = 0;
            for (int m = 0; m < CostaMareAltaMissoes.Count; m++)
            {
                var missao = CostaMareAltaMissoes.Get(m);
                for (int e = 0; e < missao.Count; e++)
                {
                    l.Esperar(() => piloto.MareAltaNaSala is { Fase: EmCurso } p && p.missao == m && p.etapa == e &&
                        navegador.MareAltaNaSala is { Fase: EmCurso } n && n.missao == m && n.etapa == e,
                        $"visão compartilhada capítulo {m + 1}, etapa {e + 1}");
                    var etapa = missao.Get(e);
                    var sinal = (CostaMareAltaAcao)((int)LerSinal0 + etapa.Padrao);
                    l.Posicionar(1, CostaMareAltaMundo.Alvo(etapa, 1));
                    LevarPiloto(etapa);

                    if (m == 0 && e == 0)
                    {
                        // Verifica o percurso de reconexão com confirmação parcial pendente.
                        navegador.AgirNaMareAlta(navegador.MareAltaNaSala, sinal);
                        l.Esperar(() => piloto.MareAltaNaSala?.navegador == true, "sinal parcial recebido");
                        var antes = piloto.MareAltaNaSala;
                        l.Cair(1);
                        l.Esperar(() => piloto.MareAltaNaSala?.ausente == true, "pausa por perda do navegador");
                        int congelado = piloto.MareAltaNaSala.segundos;
                        l.Passo(1f);
                        Verificar(piloto.MareAltaNaSala is { ausente: true, navegador: false, piloto: false } esperando &&
                            esperando.id == id && esperando.etapa == 0 && esperando.segundos == congelado,
                            "congelou tempo e descartou apenas ações do checkpoint aberto");
                        l.Voltar(1);
                        l.Esperar(() => piloto.MareAltaNaSala is { ausente: false, etapa: 0 } p &&
                            navegador.MareAltaNaSala is { ausente: false, navegador: false, jogador: 1 } n &&
                            p.id == id && n.id == id && n.revisao != antes.revisao && !visitante.MareAltaPodeEntrar,
                            "reconexão retorna na mesma etapa, papel e campanha, com confirmação limpa");
                        l.Posicionar(1, CostaMareAltaMundo.Alvo(etapa, 1));
                    }

                    if (etapa.DescobrirRota)
                        Verificar(piloto.MareAltaNaSala is { navegador: false, piloto: false } previa && previa.etapa == e,
                            "presença no ponto não destrava percurso ainda fechado pelo rádio");

                    l.Passo(.25f); // intervalo normal do comando sem corrida contra cadência do host
                    navegador.AgirNaMareAlta(navegador.MareAltaNaSala, sinal);
                    if (etapa.Modo == CostaMareAltaModo.Tool)
                    {
                        l.Esperar(() => piloto.MareAltaNaSala is { navegador: true, piloto: false },
                            "ferramenta só avança após ação voluntária do piloto");
                        piloto.AgirNaMareAlta(piloto.MareAltaNaSala, Operar);
                    }
                    l.Esperar(() => piloto.MareAltaNaSala is { } v && v.missao == m &&
                        (v.etapa == e + 1 || e + 1 == missao.Count && v.Fase is Intervalo or Concluida),
                        $"ação cooperativa validada no capítulo {m + 1}, etapa {e + 1}");
                    encerradas++;
                }

                SairDoBarco();
                SairDoCarro();
                if (m + 1 == CostaMareAltaMissoes.Count) continue;
                l.Passo(.25f);
                piloto.AgirNaMareAlta(piloto.MareAltaNaSala, Continuar);
                l.Esperar(() => piloto.MareAltaNaSala is { Fase: EmCurso, etapa: 0 } v && v.missao == m + 1,
                    "capítulo seguinte sem reiniciar a sala");
            }

            l.Esperar(() => navegador.MareAltaNaSala is { Fase: Concluida } && piloto.MareAltaNaSala is { Fase: Concluida },
                "final simultâneo para os dois jogadores");
            Verificar(encerradas == 29 && comandosNauticos == 8 && visitante.MareAltaNaSala == null,
                "travessias reais de embarque/desembarque e todo o catálogo cooperativo");
            Verificar(!CostaMareAltaMundo.Perto(l.Par(0).Pose.pos, entrada, 2f, .85f),
                "última chamada termina longe do quadro de inscrição");
            l.Passo(.25f);
            piloto.AgirNaMareAlta(piloto.MareAltaNaSala, Sair);
            l.Esperar(() => visitante.MareAltaPodeEntrar && navegador.MareAltaNaSala == null &&
                piloto.MareAltaNaSala == null, "encerra projeção e desocupa estação");

            void LevarPiloto(CostaMareAltaEtapa etapa)
            {
                Vector3 alvo = CostaMareAltaMundo.Alvo(etapa, 0);
                if (etapa.Modo == CostaMareAltaModo.Boat)
                {
                    SairDoCarro();
                    if (!h.barcoHost.ABordo(l.Id(0)))
                    {
                        l.Posicionar(0, CostaArquipelago.CaisMaisProximo(l.Par(0).Pose.pos));
                        piloto.Request("barco_usar");
                        l.Esperar(() => h.barcoHost.piloto == l.Id(0) && piloto.BarcoDaSessao?.piloto == l.Id(0),
                            "embarca no posto autorizado pelo anfitrião");
                        comandosNauticos++;
                    }
                    // A posição simulada equivale a navegar com o comando da lancha.
                    h.barcoHost.pos = alvo;
                    h.barcoHost.velocidade = 0f;
                    return;
                }

                SairDoBarco();
                if (etapa.Modo == CostaMareAltaModo.Road)
                {
                    var pose = l.Par(0).Pose;
                    h.hostCars[0].driver = pose.id;
                    h.hostCars[0].pos = alvo;
                    h.hostCars[0].speed = 0f;
                    pose.pos = alvo;
                    pose.vehicle = pose.seatIndex = 0;
                    pose.revision++;
                    return;
                }
                SairDoCarro();
                l.Posicionar(0, alvo);
            }

            void SairDoBarco()
            {
                if (!h.barcoHost.ABordo(l.Id(0))) return;
                Verificar(CostaArquipelago.Atracado(h.barcoHost, out _), "roteiro não exige desembarque em água");
                piloto.Request("barco_usar");
                l.Esperar(() => !h.barcoHost.ABordo(l.Id(0)) && piloto.BarcoDaSessao?.ABordo(l.Id(0)) == false,
                    "desembarca na amarra prevista pelo roteiro");
                comandosNauticos++;
            }

            void SairDoCarro()
            {
                var p = l.Par(0).Pose;
                if (p.vehicle < 0) return;
                h.hostCars[0].driver = 0;
                p.vehicle = p.seatIndex = -1;
                l.Posicionar(0, p.pos + Vector3.right * 2f);
            }
        }
    }
}
#endif
