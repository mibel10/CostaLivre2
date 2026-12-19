"""Executa a saída real do replay e a guarda de Continuar, sem Unity ou saves."""
import os
from pathlib import Path
import subprocess
import tempfile

aqui = Path(__file__).resolve().parent
assets = aqui.parents[2] / "Assets" / "HarborPrototype"


def trecho(arquivo, inicio, fim):
    fonte = (assets / (arquivo + ".cs")).read_text(encoding="utf8")
    pos = fonte.index(inicio)
    return fonte[pos:fonte.index(fim, pos)]


codigo = (aqui / "Replay.cs").read_text(encoding="utf8") + """
partial class Replay
{
""" + trecho("HarborRun", "private void ReturnToMainMenu()", "private bool CanStartSoloFootball") + trecho(
    "HarborRunProfissoes21", "private void EncerrarProfissoes21()", "private void DesenharGuiaDeProfissoes()") + trecho(
    "HarborRunCampaign", "private void FinishCampaignReplay(", "private void DrawReplayList(") + trecho(
    "HarborRunUltimoFrete", "private void EncerrarFreteReplay(", "private bool FreteAtivo") + trecho(
    "HarborRunPhotoMode", "private bool IsSinglePlayer =>", "private bool UpdatePhotoMode()") + trecho(
    "CostaCheckpoint", "private bool RestoreCheckpoint(", "            CostaCheckpoint saved = livre") + """
        return true; // o save fictício e seu local sempre seriam válidos
    }
}
"""

with tempfile.TemporaryDirectory(prefix="costa-sair-replay-") as temp:
    pasta = Path(temp)
    (pasta / "Teste.cs").write_text(codigo, encoding="utf8")
    (pasta / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (pasta / "Teste.csproj").write_text("""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <NoWarn>0649;0414</NoWarn>
  </PropertyGroup>
</Project>
""")
    subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "--project", "Teste.csproj", "-p:NuGetAudit=false"],
                   cwd=pasta, check=True)
