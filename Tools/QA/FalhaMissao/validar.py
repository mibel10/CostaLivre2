"""Bancada .NET 8: decisões reais de Update/SetCursor e relógio de morte, sem Unity Player."""
import os
from pathlib import Path
import subprocess
import tempfile

aqui = Path(__file__).resolve().parent
assets = aqui.parents[2] / "Assets" / "HarborPrototype"


def trecho(nome, inicio, fim):
    fonte = (assets / (nome + ".cs")).read_text(encoding="utf8")
    pos = fonte.index(inicio)
    return fonte[pos:fonte.index(fim, pos)]


def jogo(inicio, fim):
    return trecho("HarborRun", inicio, fim)


def campanha(inicio, fim):
    return trecho("HarborRunCampaign", inicio, fim)


def morte(inicio, fim):
    return trecho("CostaDeathScreen", inicio, fim)


# Injetar dano nos pontos de entrada. O percurso sem veículo não passa pelo
# ramo vehicleMotion.Active; o percurso da prisão já está após o menu/F5.
veiculos = jogo("bool pendingVehicleSync = false;", "bool mochila = (car == null")
apos_frota = veiculos.split("\n            }\n", 1)[1]
depoisDoDisparo = jogo("                else if (!contractCombat)\n                    StartPursuit(0.25f, combat: true);",
                       "            hostages?.Update(").split("\n            }\n", 1)[1]
codigo = """
partial class Bancada
{
    class CostaDeathScreen
    {
""" + morte("private const float SlowMotionScale", "private Texture2D vignette") + morte(
    "internal bool Active =>", "internal bool PulsarBatimento()") + """
    }
""" + jogo("private void SetCursor(bool locked)", "private bool IsNear(") + campanha(
    "private bool FalhaDaCampanhaAtiva =>", "private float tempoDaCenaDeFalha") + campanha(
    "private bool AceitarRespostaDaFalha =>", "private void AtualizarFalhaDaCampanha()") + """
    void AposFrota(bool pendingVehicleSync)
    {
""" + apos_frota + """
        movimentou = true;
    }
    void AposDisparo()
    {
""" + depoisDoDisparo + """
        fezSeguranca = true;
        movimentou = true;
    }
    void AposSeguranca()
    {
""" + jogo("danoSeguranca = dmg =>", "alertaFurtivo =") + """
        danoSeguranca(9);
""" + jogo("                danoSeguranca);", "if (!session.Online && soloLootSite >= 0)").split(");", 1)[1] + """
        movimentou = true;
    }
    class Encontro
    {
        internal int Health { get; set; }
        internal bool Active;
""" + trecho("CostaEncounter", "internal void TakeDamage(int amount)", "internal bool Active") + """
    }
""" + jogo("private void TriggerSoloDeath(", "private void RespawnAtHospital(") + """
    void Territorio()
    {
""" + jogo("UpdateTerritories();", "if (vehicleMotion.Active)") + jogo(
    "if (Pressed(openMenu, TouchControl.Menu) || (!session.Online", "if (state == RunState.Delivered") + """
        movimentou = true;
    }
    void Prisao()
    {
        bool interaction = true;
""" + jogo("if (!session.Online && AtualizarFugaDaPrisao(interaction))", "if (interaction && TentarHackDaCampanha()") + """
        movimentou = true;
    }
}
"""

with tempfile.TemporaryDirectory(prefix="costa-falha-") as tmp:
    pasta = Path(tmp)
    (pasta / "Dano.cs").write_text((aqui / "Dano.cs").read_text(encoding="utf8"), encoding="utf8")
    (pasta / "Bancada.cs").write_text((aqui / "Bancada.cs").read_text(encoding="utf8") + codigo, encoding="utf8")
    (pasta / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (pasta / "Teste.csproj").write_text("""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <NoWarn>0649;0414;0169</NoWarn>
  </PropertyGroup>
</Project>
""")
    subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "--project", "Teste.csproj", "-p:NuGetAudit=false"],
                   cwd=pasta, check=True)
