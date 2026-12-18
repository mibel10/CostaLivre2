#!/usr/bin/env python3
"""Guarda de integração deste remake aditivo; não executa o Player.

Uso: python Tools/QA/WorldOverhaul/verificar-integracao.py --repo . --base 23570ec7
O caso legado serve para demonstrar a regressão esperada (sem os cinco módulos).
Se um próximo remake migrar coordenadas/saves, esta guarda deve ser substituída
por uma fixture que teste a migração, não simplesmente liberada.
"""
import argparse
from pathlib import Path
import re
import subprocess
from uuid import UUID

P = "Assets/HarborPrototype/"
MODS = ("SantaLuz", "Calado", "Antutu", "Vice", "Ligacoes")
p = argparse.ArgumentParser(description=__doc__)
p.add_argument("--repo", type=Path, default=Path("."))
p.add_argument("--base", default="23570ec7fce38c40dc88da489eff1869919bff27")
p.add_argument("--legado", action="store_true")
args = p.parse_args()
root = args.repo.resolve()

def ler(nome):
    return (root / (P + nome)).read_text(encoding="utf-8-sig")

def base(nome):
    return subprocess.check_output(
        ["git", "-C", str(root), "show", f"{args.base}:{P}{nome}"], text=True,
        encoding="utf-8-sig")

def cifra(x):
    return re.sub(r"\s+", "", x)

ok = 0
def checar(cond, msg):
    global ok
    if not cond:
        raise AssertionError(msg)
    ok += 1

def busca(txt, rx):
    m = re.search(rx, txt, re.S)
    if not m:
        raise ValueError(f"Guarda não encontrou trecho: {rx}")
    return cifra(m.group(0))

# O patch é aditivo: tabela de metas, tráfego, pontos de jobs, save e limites
# dos polígonos do mundo continuam lendo as mesmas coordenadas.
for nome in (
    "CostaCampaign.cs", "CostaCampaignDefinition.cs", "CostaCampaignExecution.cs",
    "CostaTutorialDaBalsa.cs", "CostaSlots.cs",
    "CostaTrafficViagens.cs", "CostaTrafficResgate.cs", "CostaTraffic.cs",
    "CostaRacha.cs", "CostaSessionHeists.cs", "CostaSessionRoomWork.cs",
    "CostaCargas21.cs", "CostaServicos21.cs", "CostaDealership.cs",
    "CostaInteriorPlan.cs", "CostaArquipelago.cs", "CostaMotels.cs",
):
    checar(cifra(ler(nome)) == cifra(base(nome)), f"Regressão de coordenadas/regras em {nome}")

city = ler("CostaCity.cs")
city0 = base("CostaCity.cs")
for padrao in (
    r"internal const float HighwayX.*?internal static readonly Rect HighwayArea.*?;",
    r"internal District\(.*?Area = new Rect\(.*?;",
    r"internal static readonly District\[\] Districts\s*=\s*\{.*?\};",
    r"internal static bool OnRegionalLand\(.*?return false;\s*\}",
    r"internal static int RegionAt\(.*?return .*?;\s*\}",
    r"internal static readonly float\[\] Avenues.*?;",
    r"internal static readonly float\[\] CrossStreets.*?;",
):
    checar(busca(city, padrao) == busca(city0, padrao), "Geometria-base alterada: " + padrao)
bloc = ler("HarborBlockout.cs")
checar(busca(bloc, r"internal AsyncOperation BuildNavigation\(.*?\n        \}") ==
       busca(base("HarborBlockout.cs"), r"internal AsyncOperation BuildNavigation\(.*?\n        \}"),
       "Bounds/voxel de navegação alterados")
runner = ler("HarborRun.cs")
marcos = ["foreach (float part in city.Build())", "cityMap.Prepare();", "harbor.PrepararColisoes(slice)",
          "harbor.BuildNavigation(navMesh)", "harbor.AnteciparVizinhanca(origem)", "NavMesh.AddNavMeshData(navMesh)"]
slots = [runner.index(s) for s in marcos]
checar(slots == sorted(slots), "A geometria, os colisores ou a antecipação deixaram de preceder o início da partida.")
checar("salvo.vehicle >= 0 ? salvo.vehiclePosition : salvo.position;" in runner,
       "Origem da vizinhança não vem da posição real do save.")

checkpoint = ler("CostaCheckpoint.cs")
checkpoint0 = base("CostaCheckpoint.cs")
# A lógica original e o schema do arquivo preservam o comportamento dos
# checkpoints de campanha e a preferência do ponto de volta original.
for padrao in (
    r"internal sealed class CostaCheckpoint.*?private static bool Point\(.*?;",
    r"private CostaCheckpoint CaptureCheckpoint\(.*?\n        \}",
    r"private bool EncontrarVagaSalva\(.*?\n        \}",
):
    checar(busca(checkpoint, padrao) == busca(checkpoint0, padrao),
           "Ajuste de mapa alterou schema, gravação ou busca normal de vaga: " + padrao)

if not args.legado:
    metodo = busca(checkpoint, r"private bool EncontrarVagaLivreNoRemake\(.*?\n        \}")
    gate = "if(!EncontrarVagaSalva(saved,outVector3restaurada)){if(!livre||!EncontrarVagaLivreNoRemake(saved,outrestaurada))returnfalse;"
    checar(gate in cifra(checkpoint), "Regressão: recuperação excepcional deveria acontecer depois da busca e só no modo livre.")
    checar(checkpoint.count("EncontrarVagaLivreNoRemake(") == 2,
           "A recuperação do remake está disponível em outro fluxo.")
    checar("if(!naObra)returnfalse;" in metodo and "CostaCity.RegionAt(candidato)!=distrito" in metodo,
           "A recuperação não está isolada no bairro reformado.")
    checar(all(s in metodo for s in ("!TemPisoDeRetomada(candidato", "!CabeDepoisDoReset(local",
        "!TemEspacoDeRetomada(local)", "!veiculo.PodeRestaurarEm(local", "piso.collider.attachedRigidbody!=null")),
           "Falta validar chão, volume a pé/veículo, carros estacionados ou piso dinâmico na recuperação.")
    checar(not re.search(r"salvo\.\w+\s*=(?!=)", metodo) and "SaveCheckpoint(" not in metodo,
           "Recuperar não deve regravar dados salvos.")
    checar("intmaximoAneis=emSantaLuz?12:5;" in metodo and
           "floatraio=3f*anel;" in metodo and "lado<16" in metodo,
           "Geometria de busca divergiu da bancada: verifique 36m no morro e 15m em outros bairros.")
    for mutado in (
        checkpoint.replace("!livre || !EncontrarVagaLivreNoRemake", "!EncontrarVagaLivreNoRemake"),
        checkpoint.replace("if (!EncontrarVagaSalva(saved,", "if (EncontrarVagaSalva(saved,"),
    ):
        checar(gate not in cifra(mutado), "Controle negativo do gate não detectou regressão.")
    fases = []
    guids = set()
    for nome in MODS:
        arq = f"CostaCity.Remake{nome}.cs"
        src = ler(arq)
        ins = f"MontarRemake{nome}(fatia)"
        assinatura = f"IEnumerable<float> MontarRemake{nome}("
        checar(city.count(ins) == 1 and assinatura in src, f"{nome} não é invocado uma vez na geração.")
        fases.append(city.index(ins))
        checar("yield return" in src and "BeginFrame()" in src, f"{nome} não divide o trabalho pesado em quadros.")
        ponto = re.search(r"^guid: ([a-fA-F0-9]{32})$", ler(arq + ".meta"), re.M)
        checar(bool(ponto), f"Meta sem guid em {arq}")
        guid = str(UUID(hex=ponto.group(1)))
        checar(guid not in guids and UUID(guid).int != 0, f"GUID repetido/zero: {arq}")
        guids.add(guid)
    checar(max(fases) < city.index("art.FinishDecoration()"), "Detalhes são montados após o batching.")
    mapa = ler("CostaMap.cs")
    checar("cityMap = new CostaMap(city.Footprints)" in runner, "Mapa não usa as plantas da cena.")
    checar("DrawMapGeometry(buildings" in mapa, "O atlas não desenha a geometria das quadras.")
    # Uma revisão que adiciona colisores não deve misturar clientes legados,
    # a menos que faça negociação explícita de versão do mapa.
    anterior = int(re.search(r"\bProtocol\s*=\s*(\d+)", base("CostaSession.cs")).group(1))
    atual = int(re.search(r"\bProtocol\s*=\s*(\d+)", ler("CostaSession.cs")).group(1))
    checar(atual > anterior, "Novos colisores; o protocolo não separa builds pré-remake.")
print(f"{ok}/{ok} guardas de integração {'do legado' if args.legado else 'do remake'} passaram.")
