"""Checagens de integração da Linha 02. Não substituem Play Mode ou leitor de mapas."""
from pathlib import Path
import re


root = Path(__file__).resolve().parents[2] / "Assets" / "HarborPrototype"
def ler(nome):
    return (root / f"{nome}.cs").read_text(encoding="utf-8-sig")


jogo, local = ler("HarborRun"), ler("HarborRunLinha02")
trafego, orla = ler("CostaTraffic"), ler("CostaLivingWorld")
sede, campanha = ler("HarborRunSede"), ler("CostaCampaignRunner")
testes = 0


def exige(ok, nome):
    global testes
    if not ok:
        raise AssertionError(nome)
    testes += 1


def ordem(fonte, *itens):
    pos = -1
    for item in itens:
        seguinte = fonte.find(item, pos + 1)
        exige(seguinte > pos, f"ordem: {item}")
        pos = seguinte


hud = jogo[jogo.index("Vector3? missionLocation = CheckpointDaTemporada"):]
ordem(hud, "DestinoDaAbertura ??", "pontoDaMissao = missionLocation ??",
      "CostaRadar.Destinos(obrigatorio, cityMap.Waypoint, pontoDaMissao)", "destination = navegacao.Principal;",
      "if (AberturaAtiva)",
      "else if (chamado.Ativo)", "else if (FreteAtivo)", "objective = sideJobs.HudStatus;",
      "objective = cityMap.WaypointTitle;", "else if (DestinoLinha02.HasValue)", "objective = ObjetivoLinha02();")
ordem(jogo, "private Vector3? MissionLocation()", "if (DestinoFrete is Vector3", "if (AlvoInvestigacao is Vector3",
      "if (DestinoLinha02 is Vector3", "if (harborJob)")
ordem(jogo, "campaignRunner?.ContatoAtivoPerto(player.transform.position) == true", "StepCampaign(true)",
      "if (interaction && UsarSede())")
ordem(sede, "if (IsSinglePlayer && secondPlayer == null)", "DesenharLinha02();")
exige("IsSinglePlayer && CostaOrlaPorto.Clube.Dentro" in sede, "acesso interno solo")
exige("if (linha02.Ativa) AtualizarLinha02();" in sede, "tick só durante a tentativa")
for trava in ("!IsSinglePlayer", "secondPlayer != null", "deathScreen.BlocksGameplay", "suspendedCampaign != null",
              "campaignRunner.BloqueiaAtividadeLocal", "campaignRunner.ContatoAtivoPerto",
              "inicio.transfer == CostaMareDeVirada.Frete", "campaignRunner.EtapaEmExecucao == 0",
              "Contexto.PriorizarCampanha(perto,bloqueio,OferecerFrete", "cityMap.Waypoint.HasValue", "CostaSlots.Atual", "campaignRunner?.NoEmExecucao",
              "campaignRunner?.ExecucaoSolo", "campaignRunner?.EtapaEmExecucao", "linha02.Compativel(ContextoLinha02())"):
    exige(trava in local, f"proteção: {trava}")
ordem(campanha, "internal bool BloqueiaAtividadeLocal", "etapa.timeLimit > 0f",
      "etapa.type == CostaCampaign.StageType.EscapePolice", "return true;",
      "if (etapa.type == CostaCampaign.StageType.ReachLocation)", "return false;")
exige("new(38, 0, 40)" in ler("CostaSede"), "ponto externo da sede no ensaio de distância")
exige("Pontos = { new(-15, 0, 46)" in ler("CostaComercio"), "lanchonete inicial no ensaio")
exige("sqrMagnitude < 68f * 68f" in campanha, "limiar exato de proximidade da campanha")
exige("etapaFrete == FreteEtapa.Disponivel && ProgressoFrete == 0" in ler("HarborRunUltimoFrete"),
      "só o convite não aceito pode ter exceção")
for ausente in ("session.Request(", "PlayerPrefs", "cityMap.Marcar", "cityMap.Clear", "Ledger.", ".Save("):
    exige(ausente not in local, f"sem escrita lateral: {ausente}")
exige("mode == CostaCitizenSimulationMode.Solo && CostaVidaDaOrla.Morador" in orla, "rotina só no solo")
exige("if (localPopulation && signal == CostaVidaDaOrla.IndiceSinal)" in trafego, "retenção só no solo")
exige("semaforoOrla.SetActive(localPopulation)" in trafego, "estado visual do sinal")
ordem(trafego, "private static Vector3[][] BuildLocalRoutes()", "foreach (CostaCity.District district",
      "var laco = CostaVidaDaOrla.Volta", "return routes;")
for nome in ("CostaOrlaPorto", "CostaCity.Passagem", "CostaVidaDaOrla", "CostaLinha02", "HarborRunLinha02", "CostaMarcaLinha02",
             "CostaPercursoOrlaQA", "HarborRunOrlaQA"):
    meta = (root / f"{nome}.cs.meta").read_text(encoding="utf-8-sig")
    exige(re.search(r"^guid: [a-f0-9]{32}$", meta, re.M), nome + ".meta")
for nome in ("CostaPercursoOrlaQA", "HarborRunOrlaQA"):
    texto = ler(nome).strip()
    exige(texto.startswith("#if UNITY_EDITOR") and texto.endswith("#endif"), nome + " fora do player")
print(f"Linha 02: {testes} checagens de integração no código-fonte. Sem Unity.")
