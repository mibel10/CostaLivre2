"""Exercita avisos e o clique de trocar slot, sem engine ou saves reais."""
import ast
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

aqui = Path(__file__).resolve().parent
root = aqui.parents[2]
assets = root / "Assets/HarborPrototype"
cli = os.getenv("DOTNET", "dotnet")
migracao = aqui.parent / "MigracaoSolo" / "validar.py"


def recorte(codigo, inicio, fim):
    i = codigo.index(inicio)
    return codigo[i:codigo.index(fim, i + len(inicio))]


def preparar(pasta):
    # Reuse a adaptação Unity da suíte existente, sem disparar outro teste.
    modulo = ast.parse(migracao.read_text(encoding="utf8"), filename=str(migracao))
    modulo.body = [x for x in modulo.body if not isinstance(x, ast.With)]
    ns = {"__file__": str(migracao)}
    exec(compile(modulo, str(migracao), "exec"), ns)
    ns["preparar"](pasta)
    for fonte in ("CostaLedgerPagamentos", "CostaText", "CostaCicloDeCena"):
        shutil.copyfile(assets / f"{fonte}.cs", pasta / f"{fonte}.cs")
    adaptadores = pasta / "Adaptadores.cs"
    adaptadores.write_text(ns["ajustar"](adaptadores.read_text(encoding="utf8"),
        "internal static class CostaText { internal static string L(string en, string pt) => pt; }", ""),
        encoding="utf8")

    servico = (assets / "CostaSideJobs.cs").read_text(encoding="utf8")
    aliases = "".join(linha + "\n" for linha in servico.splitlines()
                      if linha.startswith(("using EstadoPagamento", "using EscritaPagamento")))
    tela = (pasta / "Bancada.cs").read_text(encoding="utf8").split("internal static class Prova", 1)[0]
    tela = "using static CostaLivre.CostaText;\n" + aliases + tela
    tela += "namespace CostaLivre {\n"
    tela += "internal sealed partial class CostaSideJobs {\n"
    tela += recorte(servico, "internal enum JobType", "private static readonly Vector3[] CityStops")
    estado = recorte(servico, "private CostaLedger.PagamentoServico pagamento;", "internal CostaSideJobs()")
    tela += "\n".join(linha for linha in estado.split("\n") if "cachedPrompt" not in linha)
    tela += recorte(servico, "internal static bool IsPassengerJob(", "internal bool LevandoEncomenda")
    tela += recorte(servico, "internal void Cancel()", "internal void Present(View")
    tela += recorte(servico, "internal static string AvisoPagamentoPendente(", "private Vector3 PickStop")
    tela += "}\ninternal sealed partial class HarborRunProva {\n"
    slots = (assets / "HarborRunSlots.cs").read_text(encoding="utf8")
    tela += recorte(slots, "private bool TrocarSlot(", "private void AbrirCampanhaDoMenu()")
    tela += "}\n}\n"
    (pasta / "Interface.cs").write_text(tela, encoding="utf8")
    shutil.copyfile(aqui / "Bancada.cs", pasta / "Bancada.cs")


with tempfile.TemporaryDirectory(prefix="costa-aviso-") as tmp:
    pasta = Path(tmp)
    preparar(pasta)
    subprocess.run([cli, "build", "-c", "Release", "--nologo", "-v:q"], cwd=tmp, check=True)
    for slot in range(3):
        dados = pasta / str(slot)
        dados.mkdir()
        subprocess.run([cli, str(pasta / "bin/Release/net8.0/Migracao.dll"), str(slot)],
                       cwd=dados, timeout=20, check=True)
