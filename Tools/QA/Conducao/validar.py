"""Compila os métodos reais com sondas determinísticas (não executa o PhysX)."""
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

aqui = Path(__file__).resolve().parent
assets = aqui.parents[2] / "Assets" / "HarborPrototype"


def trecho(nome, inicio, fim=None):
    texto = (assets / (nome + ".cs")).read_text(encoding="utf-8")
    i = texto.index(inicio)
    return texto[i:texto.index(fim, i) if fim else None]


with tempfile.TemporaryDirectory(prefix="costa-conducao-") as temp:
    pasta = Path(temp)
    shutil.copyfile(aqui.parents[1] / "MarePercursoTests" / "MotorSimulado.cs", pasta / "MotorSimulado.cs")
    shutil.copyfile(aqui / "Bancada.cs", pasta / "Bancada.cs")
    shutil.copyfile(aqui / "Frota.cs", pasta / "Frota.cs")
    shutil.copyfile(aqui / "Painel.cs", pasta / "Painel.cs")
    (pasta / "PainelReal.cs").write_text("""
using UnityEngine;
using Transform = CostaLivre.Painel.Peca;
using Quaternion = CostaLivre.Painel.Giro;
namespace CostaLivre;
internal partial class Painel
{
""" + trecho("CostaVehicle", "private Transform limpador,", "private Renderer luzPainel;")
        + trecho("CostaVehicle", "private Vector3 inicioDoIndicador;", "private Vector3 EspelhoInterno")
        + trecho("CostaVehicle", "internal void AtualizarPainel(", "internal Pose OlhoDaCabine(")
        + "}\n", encoding="utf-8")
    shutil.copyfile(aqui / "Rodas.cs", pasta / "Rodas.cs")
    (pasta / "RodasReais.cs").write_text("""
using UnityEngine;
using Quaternion = CostaLivre.Rodas.Giro;
namespace CostaLivre
{
    internal partial class Rodas
    {
""" + trecho("CostaVehicle", "private struct GiroDasRodas", "private static GameObject Part(")
        + trecho("CostaVehicle.Suspensao", "private const float RaioFurado", "private CostaAssentamento assentamento;")
        + trecho("CostaVehicle.Suspensao", "private float RaioDaRoda(", "private void RestaurarSuspensao(")
        + trecho("CostaVehicle.Suspensao", "private static float CursoDoCubo("), encoding="utf-8")
    shutil.copyfile(aqui / "Corredor.cs", pasta / "Corredor.cs")
    shutil.copyfile(aqui / "Reposicao.cs", pasta / "Reposicao.cs")
    for dependencia in ("CostaVehicle.Dinamica.cs", "CostaConducao.cs", "CostaContatoDaRua.cs"):
        shutil.copyfile(assets / dependencia, pasta / dependencia)
    inicioPasso = "            bool bodyWasEnabled = body.enabled;\n            body.enabled = false;\n            try\n"
    fontePasso = trecho("CostaVehicle", "private bool PassoDeConducao(", "private static CostaContatoDaRua ResolverContato(")
    transp = fontePasso[fontePasso.index(inicioPasso):fontePasso.index("                float distance = requestedDistance;")]
    fimPasso = fontePasso[fontePasso.index("                Root.position += direction * distance + desvio;"):]
    depende = trecho("CostaVehicle", "internal bool CorrigirEncaixe(", "internal bool IsBike")
    depende += trecho("CostaVehicle", "internal bool PodeRestaurarEm(Vector3 posicao,",
        "internal float SimulatedTravel(").replace("internal bool PodeRestaurarEm(", "private bool CabeNaPoseReal(")
    depende += trecho("CostaVehicle", "internal static float RollingYaw(", "internal static float TravelYawLimit(")
    (pasta / "PassoReposicao.cs").write_text("""
using UnityEngine;
using Physics = CostaLivre.Sondas;
using Mathf = CostaLivre.Calculo;
using Vector2 = CostaLivre.Comando;
namespace CostaLivre;
internal partial class CostaVehicle
{
""" + depende + """
    private bool PercorrerComContatosInjetados(MovimentoDeChassi marcha, float before, float dt, float pitK = 0f)
    {
        float y = Root.eulerAngles.y;
""" + transp + """
                float distance = Sondas.PercursoComContato(Speed, requestedDistance);
                Vector3 desvio = Vector3.zero;
""" + fimPasso + """
}
""", encoding="utf-8")
    trechoDoEncaixe = trecho("CostaVehicle", "                // A corda do arco usa", "                float distance = requestedDistance;")
    (pasta / "Encaixe.cs").write_text("""
using UnityEngine;
using Mathf = CostaLivre.Calculo;
namespace CostaLivre;
internal partial class CostaVehicle
{
    private (Vector3, float) Desencaixar(Vector3 origin, Quaternion initial, MovimentoDeChassi marcha, bool encaixado)
    {
        float requestedDistance = marcha.Distancia, requestedYaw = marcha.Giro;
        Quaternion steering = initial * Quaternion.Euler(0f, requestedYaw, 0f);
""" + trechoDoEncaixe + """
        return (direction * requestedDistance, requestedYaw);
    }
}
""", encoding="utf-8")
    ociosos = trecho("HarborRun", "private bool CoastIdleVehicles(", "if (checkPedestrians &&") + "} return moved; }\n"
    combustao = trecho("CostaVehicleCombat", "internal bool TickCombat(", "internal void ApplyCombatState(")
    quadro = trecho("HarborRun", "bool pendingVehicleSync = false;", "\n            }\n")
    # A guarda offline também atualiza as lojas. Extraia apenas a simulação
    # da frota, sem acoplar a bancada de combustão ao saldo ou ao relógio civil.
    quadro = "".join(linha for linha in quadro.splitlines(keepends=True)
        if not linha.lstrip().startswith(("robberies.AplicarSaquePersistido(", "robberies.Refresh(")))
    (pasta / "Combustao.cs").write_text("""
using UnityEngine;
using Vector2 = CostaLivre.Comando;
namespace CostaLivre;
internal partial class CostaVehicle
{
""" + combustao + """
    private partial class Partida
    {
""" + ociosos + """
        internal void Quadro()
        {
            bool interaction = false;
""" + quadro + """
            }
        }
    }
}
""", encoding="utf-8")
    rampas = trecho("CostaRampas", "using System.Collections.Generic;", "private readonly GameObject[]")
    rampas += trecho("CostaRampas", "internal struct Voo")
    (pasta / "CostaRampas.cs").write_text(rampas, encoding="utf-8")

    metodos = trecho("CostaVehicle", "internal float Slip =>", "internal Vector2 Damage =>")
    metodos += trecho("CostaVehicle", "internal void StopForBoarding()", "internal float TopSpeed")
    metodos += trecho("CostaVehicle", "internal bool TryExit(Vector3 position,", "internal bool ValidNetworkTravel")
    metodos += trecho("CostaVehicle", "internal bool PousoPendente", "internal float GrauVisual")
    metodos += trecho("CostaVehicleCombat", "internal void AvaliarIncendioPorImpacto(", "internal static int DanoDaEjecao")
    metodos += trecho("CostaVehicle", "private bool SimularAcrobacias(", "internal void AtualizarGrau(")
    metodos += trecho("CostaVehicle", "internal void RestaurarNaVaga(", "ResetCombat();") + "}\n"
    metodos += ociosos
    metodos += trecho("HarborRun", "private float CameraClearance(", "private void MovePlayer(")
    metodos += trecho("HarborRunLocomocao", "private static float AlcanceAPe(", "\n    }")
    saida = trecho("HarborRunCameraViaria", "if (!embarcando && inicioDaCabine > 0f)", "retomarFoco = Vector3.zero;")
    (pasta / "Trechos.cs").write_text("""
using UnityEngine;
using Physics = CostaLivre.Sondas;
using Mathf = CostaLivre.Calculo;
using RaycastHit = CostaLivre.Contato;
using Vector2 = CostaLivre.Comando;
namespace CostaLivre;
internal partial class CostaVehicle
{
""" + metodos + """
    private void Sair(Vector3 centro)
    {
        var veiculo = this;
        bool embarcando = false;
        float inicioDaCabine = 1f;
""" + saida + """
    }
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
    <UseSharedCompilation>false</UseSharedCompilation>
  </PropertyGroup>
</Project>
""")
    subprocess.run([os.environ.get("DOTNET", "dotnet"), "run", "-p:NuGetAudit=false"], cwd=pasta, check=True)

subprocess.run([sys.executable, "-B", str(aqui / "validar_pedestre_ocioso.py")], check=True)
