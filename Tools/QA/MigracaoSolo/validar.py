"""Testa migração em disco em processos .NET sem abrir saves do usuário."""
from pathlib import Path
import os
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET

here = Path(__file__).resolve().parent
root = here.parents[2]
assets = root / "Assets/HarborPrototype"
liberdade = root / "Tools/LiberdadeSmokeTests"
dotnet = os.getenv("DOTNET", "dotnet")


def ajustar(texto, alvo, reposicao):
    if texto.count(alvo) != 1:
        raise ValueError(f"Adaptador de teste mudou: {alvo!r}")
    return texto.replace(alvo, reposicao)


def preparar(pasta):
    # Mesma família de fontes reais do teste de campanha. Só os adaptadores
    # Unity/mundo são ajustados; não reescreva regras do jogo nesta bancada.
    projeto = ET.parse(liberdade / "LiberdadeSmokeTests.csproj")
    for include in projeto.findall(".//Compile"):
        origem = liberdade / include.attrib["Include"]
        if origem.name != "MotorSimulado.cs":
            shutil.copyfile(origem, pasta / origem.name)
    for nome in ("CostaPreferencias", "CostaJobs", "CostaContracts"):
        shutil.copyfile(assets / (nome + ".cs"), pasta / (nome + ".cs"))
    motor = (root / "Tools/MarePercursoTests/MotorSimulado.cs").read_text(encoding="utf8")
    motor = ajustar(motor, "public static float deltaTime,", "public static float realtimeSinceStartup, deltaTime,")
    if "public static Vector3 left =>" not in motor:
        motor = ajustar(motor, "public static Vector3 right =>", "public static Vector3 left => -right; public static Vector3 right =>")
    (pasta / "MotorSimulado.cs").write_text(motor, encoding="utf8")
    adaptadores = (liberdade / "Adaptadores.cs").read_text(encoding="utf8")
    for nome, proximo in (("CostaPreferencias", "static class CostaSede"), ("CostaJobs", "sealed class CostaCheckpoint")):
        inicio = adaptadores.index("internal static class " + nome)
        fim = adaptadores.index("internal " + proximo, inicio)
        adaptadores = adaptadores[:inicio] + adaptadores[fim:]
    adaptadores = ajustar(adaptadores, "const float HighwayX", "static readonly Vector3 HotelDrop, CitySpawn, Jeweler, Gallery; internal const float HighwayX")
    (pasta / "Adaptadores.cs").write_text(adaptadores, encoding="utf8")
    slots = (assets / "CostaSlots.cs").read_text(encoding="utf8")
    (pasta / "Slots.cs").write_text(slots[:slots.index("internal static bool TemCampanha")] + "}\n}\n", encoding="utf8")
    shutil.copyfile(here / "Bancada.cs", pasta / "Bancada.cs")
    (pasta / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>", encoding="utf8")
    (pasta / "Migracao.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup>
        <OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
        <ImplicitUsings>enable</ImplicitUsings><NoWarn>0649;0414</NoWarn>
      </PropertyGroup>
    </Project>""", encoding="utf8")


with tempfile.TemporaryDirectory(prefix="costa-migracao-") as tmp:
    pasta = Path(tmp)
    preparar(pasta)
    subprocess.run([dotnet, "build", "-c", "Release", "--nologo", "-v:q"], cwd=pasta, check=True)
    assembly = pasta / "bin/Release/net8.0/Migracao.dll"
    cenarios = [(caso,) for caso in ("principal", "old", "invalido")]
    cenarios += [("prefs", geracao, arquivo, estado)
                 for geracao in ("0", "1")
                 for arquivo in ("publicado", "reserva")
                 for estado in ("inicio", "migrado")]
    falhas = 0
    for i, caso in enumerate(cenarios):
        dados = pasta / str(i)
        dados.mkdir()
        for etapa in (caso, ("reabrir",)):
            r = subprocess.run([dotnet, str(assembly), *etapa], cwd=dados, capture_output=True, text=True)
            if r.returncode:
                print(" / ".join(caso), "reabrir" if etapa[0] == "reabrir" else "abrir", r.stderr.strip())
                falhas += 1
                break
    print(f"Migração .NET: {len(cenarios) - falhas}/{len(cenarios)} cenários, arquivos temporários, sem Player.")
    raise SystemExit(1 if falhas else 0)
