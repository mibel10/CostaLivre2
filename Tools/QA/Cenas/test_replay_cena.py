"""Contratos estruturais de abertura e replay; não executa Unity nem renderiza."""
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[3] / "Assets/HarborPrototype"


def componente(nome, primeiro_metodo, proximo_metodo):
    codigo = (ROOT / (nome + ".cs")).read_text(encoding="utf8")
    return codigo.split(primeiro_metodo, 1)[1].split(proximo_metodo, 1)[0]


class CenaDuranteReplay(unittest.TestCase):
    def test_cena_do_capitulo_principal_aguarda_o_replay(self):
        # Ex.: entrar no capítulo 5, começar um replay antes de ir a Calado e
        # atravessar a área do desfile. A cena deve ficar na fila principal.
        metodo = componente("HarborRun", "private bool ApresentarHistoria()", "private void MontarCrachaDaCorrida(")
        sem_comentarios = re.sub(r"//[^\n]*", "", metodo)
        inicio = re.match(
            r"^\s*\{\s*if\s*\(([^()]+)\)\s*return false;",
            sem_comentarios,
        )
        self.assertIsNotNone(inicio, "o primeiro guarda deve manter a cena na fila")
        condicoes = {termo.strip() for termo in inicio[1].split("||")}
        self.assertEqual(condicoes, {"CampanhaPrincipalPausada", "suspendedCampaign != null"})
        self.assertLess(inicio.end(), sem_comentarios.index("cenaPendente = null;"))
        self.assertIn("CostaCampaign.TryPoint(\"calado\"", metodo)
        self.assertIn("bool iniciou = EncenaContato(cena, no.speaker, titulo, fala, objetivo);", metodo)
        self.assertIn("return iniciou;", metodo)

    def test_replay_tem_as_proprias_cenas_e_retorna_ao_capitulo(self):
        passo = componente("HarborRun", "private bool StepCampaign(bool use)", "private void UpdateCityJobs(")
        self.assertIn("var capitulo = campaignRunner.Current;", passo)
        self.assertIn("EncenaContato(entrega, capitulo.speaker", passo)
        self.assertNotIn("if (suspendedCampaign != null) return false;", passo)
        retorno = componente("HarborRunCampaign", "private void FinishCampaignReplay(", "private void DrawReplayList(")
        self.assertLess(retorno.index("campaignRunner = suspendedCampaign;"), retorno.index("suspendedCampaign = null;"))
        self.assertNotIn("cenaPendente = null;", retorno)


if __name__ == "__main__":
    unittest.main()
