"""Marca do Diário → falha → retomada. As decisões são reais, o desenho é simulado."""
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

aqui = Path(__file__).resolve().parent
assets = aqui.parents[1] / "Assets" / "HarborPrototype"


def trecho(arquivo, inicio, fim):
    fonte = (assets / (arquivo + ".cs")).read_text(encoding="utf8")
    pos = fonte.index(inicio)
    return fonte[pos:fonte.index(fim, pos)]


codigo = (aqui / "Retomada.cs.txt").read_text(encoding="utf8") + """
partial class CostaMap
{
""" + trecho("CostaMap", "internal Vector3? Waypoint", "internal void MarcarBoteco") + trecho(
    "CostaMap", "internal void ClearWaypoint()", "private void EnsureStyles()") + """
}
partial class Bancada
{
""" + trecho("HarborRunCampaign", "private void MarcarPeloDiario(", "private void DesenharContatosDaCampanha(") + """
    void Rastrear(Vector3 ponto)
    {
""" + trecho("HarborRunCampaign", "                        MarcarPeloDiario(234,", "\n") + """
    }
    void Resumo(Vector3 ponto)
    {
        campaignRunner.Objective = ponto;
        var node = new { Title = "Escolta no cais" };
""" + trecho("HarborRunCampaign", "                if (campaignRunner?.Objective is Vector3 destino &&",
             "                if (PodePlanejarGolpe") + """
    }
""" + trecho("HarborRunCampaign", "private void AbrirFalhaDaCampanha()", "            quadroDaFalha =") + """
    }
}
"""

with tempfile.TemporaryDirectory(prefix="costa-gps-retomada-") as temp:
    pasta = Path(temp)
    shutil.copyfile(assets / "CostaRadar.cs", pasta / "CostaRadar.cs")
    (pasta / "Bancada.cs").write_text(codigo, encoding="utf8")
    (pasta / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (pasta / "Teste.csproj").write_text("""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
""")
    subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "--project", "Teste.csproj", "-p:NuGetAudit=false"],
                   cwd=pasta, check=True)
