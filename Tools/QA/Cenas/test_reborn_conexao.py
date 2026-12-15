"""Regressões estruturais do bootstrap. Não substitui jogar em um Player Unity."""
from itertools import product
from pathlib import Path
import re
import subprocess
import sys
import unittest


ROOT = Path(__file__).resolve().parents[3]
PATH = "Assets/HarborPrototype/HarborRun.cs"
REF = None
if len(sys.argv) >= 3 and sys.argv[1] == "--ref":
    REF = sys.argv[2]
    del sys.argv[1:3]
SOURCE = (
    subprocess.check_output(["git", "show", f"{REF}:{PATH}"], cwd=ROOT, text=True)
    if REF
    else (ROOT / PATH).read_text(encoding="utf-8")
)


class ConexaoReborn(unittest.TestCase):
    def test_cancelamento_nao_ignorado_pelo_retorno_antecipado(self):
        # Guarda vazia era suficiente para sair antes de limpar a primeira
        # tentativa cancelada/recusada, porque wasOnline nunca foi verdadeiro.
        tick = SOURCE.split("private void TickNetwork()", 1)[1]
        match = re.search(r"\{\s*if\s*\(([^()]*)\)\s*return;", tick)
        self.assertIsNotNone(match)
        termos = [t.strip() for t in match[1].split("&&")]
        sinais = (
            "session.Online", "session.Connecting", "session.Hosting",
            "session.EmRetomada", "wasOnline", "soloConnectionPending",
        )
        self.assertTrue(all(t[0] == "!" and t[1:] in sinais for t in termos))
        for valores in product((False, True), repeat=len(sinais)):
            estado = dict(zip(sinais, valores))
            retorna = all(not estado[t[1:]] for t in termos)
            self.assertEqual(retorna, not any(valores), estado)
        self.assertIn("soloConnectionPending = false;", tick)

    def test_policia_vinculada_apos_construcao(self):
        # A sessão é criada por CreateWorldActors durante BuildWorld. Não
        # vincular dentro do iterador de atores: a polícia ainda não existe.
        inicio = SOURCE.index("foreach (float progress in CreateWorldActors())")
        cria = SOURCE.index("policeSystem = new CostaPoliceSystem(")
        vincula = SOURCE.index("session.AttachPoliceSystem(policeSystem);")
        proximo = SOURCE.index("eventosMundo = new CostaEventosMundo(")
        self.assertEqual(SOURCE.count("session.AttachPoliceSystem(policeSystem);"), 1)
        self.assertLess(inicio, cria)
        self.assertLess(cria, vincula)
        self.assertLess(vincula, proximo)


if __name__ == "__main__":
    unittest.main()
