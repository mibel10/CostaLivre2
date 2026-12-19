"""Reproduz conflitos de teclado, foco em 2P e reabre preferências em processos isolados."""
import os
import shutil
import subprocess
import tempfile
from pathlib import Path

here = Path(__file__).resolve().parent
assets = here.parents[2] / "Assets" / "HarborPrototype"
dotnet = os.environ.get("DOTNET", "dotnet")


def trecho(arquivo, inicio, fim):
    texto = (assets / arquivo).read_text(encoding="utf-8")
    a = texto.index(inicio)
    return texto[a:texto.index(fim, a)]


def executar(*args):
    subprocess.run([dotnet, *args], cwd=pasta, check=True)


with tempfile.TemporaryDirectory(prefix="costa-teclas-") as temp:
    pasta = Path(temp)
    for nome in ("CostaBindings", "CostaPreferencias", "CostaArquivoTransacional", "CostaControlesHud"):
        shutil.copyfile(assets / (nome + ".cs"), pasta / (nome + ".cs"))
    shutil.copyfile(here / "Bancada.cs", pasta / "Bancada.cs")
    chat = trecho("HarborRunChat.cs", "private bool HandleChatInput()", "private void DesenharSinalDaEquipe")
    f6 = trecho("HarborRun.cs", "if (!chatOpen && Keyboard.current?.f6Key", "UpdatePlayFeedback();")
    banco = trecho("HarborRun.cs", "if (session.Online && Keyboard.current is { } tecladoDoBanco", "if (!isPassenger)")
    cap = trecho("HarborMenu.cs", "private static int FrameCapValido(", "private static void SetFullscreen(")
    prefs = trecho("HarborMenu.cs", "private int frameCap = FrameCapValido(", "private bool vsync =")
    vsync = trecho("HarborMenu.cs", "private bool vsync =", ";") + ";"
    foco = trecho("HarborRun.cs", "private void PausarPorFoco()", "private void OnApplicationPause(")
    dupla = trecho("HarborRunSplitScreen.cs", "private void RestaurarRelogioLocal()", "private void MostrarReconexaoControles()")
    pad = trecho("CostaUi.cs", "internal static Gamepad PreferredPad", "private static Vector2 pointer")
    pad_bindings = (assets / "CostaPadBindings.cs").read_text(encoding="utf-8")
    # Remapeamento real, sem depender do desenho de ícones do IMGUI.
    a = pad_bindings.index("        internal static void DesenharIcone")
    b = pad_bindings.index("        internal void Begin(", a)
    (pasta / "CostaPadBindings.cs").write_text(pad_bindings[:a] + pad_bindings[b:], encoding="utf-8")
    chamar = trecho("HarborRun.cs", "if (car == null && !travaDeAcaoAPe &&",
                    "\n            if (session.Online && session.Local.held")
    vincular_buzina = trecho("HarborRun.cs", 'buzina = AddButton(map, "Vehicle horn",', ";") + ";"
    buzinar = trecho("HarborRun.cs", "if (!session.Online && !car.IsBike && Time.unscaledTime >= buzinaEm &&",
                     "{").strip()
    guardar = trecho("HarborRun.cs", "else if (holsterKey.WasPressedThisFrame()", "{").replace("else if", "if", 1).strip()
    rotulo = trecho("HarborRunDealership.cs", 'L("Collect", "Retirar veículo")', ", 0x3D0203").strip()
    (pasta / "Trechos.cs").write_text("""
using UnityEngine;
using UnityEngine.InputSystem;
using PlayerPrefs = CostaLivre.CostaPreferencias;
namespace CostaLivre;
internal static class CostaUi
{
    internal static void Update(bool capturing, bool confirmTouchOnRelease, int scope, bool permitirTeclado = false) {}
""" + pad + """
}
internal partial class Bancada
{
""" + prefs + vsync + cap + chat + foco + dupla + """
    private void Quadro()
    {
""" + f6 + """
        if (HandleChatInput()) return;
""" + banco + """
    }

    private void VincularBuzina()
    {
        object map = null;
""" + vincular_buzina + """
    }

    private void AcionarAtalhosFixos()
    {
""" + chamar + """
        if (car != null)
        {
""" + buzinar + """ buzinas++;
        }
        else
        {
""" + guardar + """ retiradas++;
        }
    }

    private string RotuloDaGaragem() =>
""" + rotulo + """;
}
""", encoding="utf-8")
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
    executar("build", "Teste.csproj", "--nologo", "-p:NuGetAudit=false")
    for limite in (30, 60, 90, 120, -1):
        perfil = pasta / str(limite)
        perfil.mkdir()
        for fase in ("gravar", "reabrir"):
            executar("bin/Debug/net8.0/Teste.dll", str(perfil), str(limite), fase)
