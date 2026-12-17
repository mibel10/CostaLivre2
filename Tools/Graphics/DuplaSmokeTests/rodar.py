"""Executa o código gráfico real em uma bancada sem Unity, com guardas do fluxo atual."""
from pathlib import Path
import re
import subprocess
import tempfile

AQUI = Path(__file__).resolve().parent
JOGO = AQUI.parents[2] / "Assets/HarborPrototype"


def buscar(arquivo, regex):
    resultado = re.search(regex, (JOGO / arquivo).read_text(encoding="utf-8-sig"))
    if resultado is None:
        raise SystemExit(f"{arquivo}: o contrato da bancada mudou. Revise a extração antes de comparar.")
    return resultado.group(0)


def gerar():
    optica = buscar("HarborRun.cs", r"bool jogoOptico =[^;]+;")
    perfis = buscar("HarborGraphics.cs", r"HarborAtmosphereFeature\.Enabled = featureMode[^;]+;")
    for original, entrada in (
        ("featureMode == VolumeFeatureMode.Desktop", "desktop"),
        ("cameraData.renderPostProcessing", "p1.dados.renderPostProcessing"),
        ("Distance >= Distances[2]", "distanciaValida"),
    ):
        if original not in perfis:
            raise SystemExit(f"Condição de preset mudou: {original}")
        perfis = perfis.replace(original, entrada)
    reduzida = buscar("HarborGraphics.cs", r"HarborAtmosphereFeature\.Reduced = Preset[^;]+;")
    refinada = buscar("HarborGraphics.cs", r"HarborAtmosphereFeature\.Refined = HarborAtmosphereFeature\.Enabled[^;]+;")
    fog = buscar("HarborDaylight.cs", r"if \(RenderSettings\.fog == volumetric\)\s*RenderSettings\.fog = !volumetric;")
    sinal_de_mundo = buscar("HarborDaylight.cs", r"Shader\.SetGlobalVector\(Mist, new Vector4\(volumetric \? 1 : 0,[^;]+;")
    origem = "HarborRunSplitScreen.cs"
    split = buscar(
        origem,
        r"secondCamera\.GetUniversalAdditionalCameraData\(\)\.renderPostProcessing = false;\s*"
        r"HarborAtmosphereFeature\.SplitScreenCamera = secondCamera;\s*"
        r"singleViewport = followCamera\.rect;\s*AplicarVistaDaDupla\(\);",
    )
    vista = buscar(origem, r"void AplicarVistaDaDupla\(\)\s*\{[^{}]*\{[^{}]*\}\s*\}")
    restaurar = buscar(origem, r"if \(followCamera != null\)\s*followCamera\.rect = singleViewport;")
    sair = buscar(
        origem,
        r"if \(ReferenceEquals\(HarborAtmosphereFeature\.SplitScreenCamera, secondCamera\)\)\s*"
        r"HarborAtmosphereFeature\.SplitScreenCamera = null;",
    )
    return f"""
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{{
    static class HarborMenu {{ internal static bool DuplaLadoALado; }}
    static class Ligacoes
    {{
        static readonly int Mist = Shader.PropertyToID("_CostaMist");
        internal static Rect Dividir(Camera followCamera, Camera secondCamera, bool ladoALado)
        {{
            HarborMenu.DuplaLadoALado = ladoALado;
            Rect singleViewport;
            {split}
            return singleViewport;

            {vista}
        }}
        internal static void Sair(Camera followCamera, Camera secondCamera, Rect singleViewport)
        {{
            {restaurar}
            {sair}
        }}
        internal static bool JogoOptico(Camera secondCamera)
        {{
            float? hour = 12f;
            bool inMenu = false, pausedForFocus = false, aplicativoSuspenso = false, worldLoading = false;
            {optica}
            return jogoOptico;
        }}
        internal static void AjustarAtmosfera(Camera p1, bool desktop, bool Extreme, bool distanciaValida,
            int ResolutionPercent, int PressaoGrafica, int Preset = 4)
        {{
            float humidity = .46f, brumaRegional = 1f;
            bool janelaModerna = true, MemoriaPressionada = false;
            int ramMiB = SystemInfo.systemMemorySize, vramMiB = SystemInfo.graphicsMemorySize;
            {perfis}
            {reduzida}
            {refinada}
            bool volumetric = HarborAtmosphereFeature.Enabled;
            {fog}
            {sinal_de_mundo}
        }}
    }}
}}
"""


def main():
    with tempfile.TemporaryDirectory(prefix="costa-dupla-") as tmp:
        ligacoes = Path(tmp) / "Ligacoes.cs"
        ligacoes.write_text(gerar(), encoding="utf-8")
        subprocess.run(
            ["dotnet", "run", "--project", str(AQUI / "DuplaSmokeTests.csproj"), "-c", "Release",
             "-p:NuGetAudit=false", f"-p:LigacoesDupla={ligacoes}"],
            cwd=AQUI,
            check=True,
        )


if __name__ == "__main__":
    main()
