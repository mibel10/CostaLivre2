"""Executa o caminho virtual de faca → campanha → baixa, com física simulada."""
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


regra_da_faca = trecho("HarborArsenal", 'new("Knife",', "\n").strip().removeprefix("new")
gancho = trecho("HarborArsenal", "internal Func<Vector3, Vector3,", ";") + ";"
porto = trecho("HarborRunPorto", "private bool Aplicar", "private bool TrocarFrentePorto(")
ligar = trecho("HarborRunPorto", "arsenal.AcertoInicialDaCampanha = ", ";") + ";"
golpe = trecho("HarborArsenal", "            if (KnifeEquipped)\n            {\n                nextShot",
              "            if (weapon.Loaded == 0)")
passo = trecho("CostaCampaignRunner", "if (!failed && kills >= guards.Count", "                    break;")
bancada = (aqui / "Bancada.cs").read_text(encoding="utf-8") + """
partial class HarborArsenal
{
    static readonly Weapon weapon = new Weapon""" + regra_da_faca + """;
""" + gancho + trecho("HarborArsenal", "internal const float KnifeSwingTime", "internal const float NormalSprintSpeed") + """
    internal bool Golpe()
    {
        var resposta = new Resposta();
        AcertoCentral = null;
""" + golpe + """
        return false;
    }
}

partial class HarborRun
{
    void Ligar()
    {
""" + ligar + """
    }
""" + porto + """
}

partial class CostaCampaignRunner
{
""" + trecho("CostaCampaignRunner", "internal bool AtingirGuardaNaOrigem(", "internal bool FalharAoMorrer(") + """
    internal void Passo()
    {
""" + passo + """
    }
}
"""

with tempfile.TemporaryDirectory(prefix="costa-capangas-") as tmp:
    pasta = Path(tmp)
    (pasta / "Bancada.cs").write_text(bancada, encoding="utf-8")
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
