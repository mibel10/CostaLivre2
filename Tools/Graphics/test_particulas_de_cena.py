import unittest
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype"


def clamp(w):
    return min(1, max(0, w))


def smooth(lo, hi, x):
    w = clamp((x-lo)/(hi-lo))
    return w*w*(3-2*w)


def mascara(x, y, forma):
    if forma == 1:
        faceta = max(abs(x+.35*y), abs(y-.22*x))
        return (1-smooth(.57, .93, faceta)) * (1-smooth(.82, 1, max(abs(x), abs(y))))
    if forma == 2:
        return smooth(0, .91, 1-x*x-y*y) * clamp(.84+.18*x*y-.12*x*x)
    cauda = clamp(1-abs(y)) * (.41 + .59*(y+1)/2)
    centro = clamp(1-2.65*abs(x))
    return centro*centro*cauda


class ParticulasDeCena(unittest.TestCase):
    def test_perfis_do_shader(self):
        shader = (ASSETS / "Resources/Harbor/ImpactParticle.shader").read_text()
        self.assertIn('_CostaForma ("Forma do emissor", Float) = 0', shader)
        self.assertEqual(shader.count("            HLSLPROGRAM"), 1)
        self.assertEqual(shader.count("UNITY_BRANCH"), 3)
        self.assertIn("input.color.a * silhueta", shader)
        self.assertIn("input.color.a * nuvem", shader)
        self.assertIn("input.color.a * risco", shader)
        self.assertIn("input.color.a * form", shader)  # chão não recebe o bloco
        for palavra in ("SAMPLE_TEXTURE", "DeclareDepthTexture", "SceneColor"):
            self.assertNotIn(palavra, shader)

    def test_silhuetas_sem_corte_nas_bordas(self):
        for forma in (1, 2, 3):
            for h in range(-32, 33):
                for w in range(-32, 33):
                    a = mascara(w/32, h/32, forma)
                    assert 0 <= a <= 1
                    if abs(h) == 32 or abs(w) == 32:
                        self.assertAlmostEqual(a, 0.)
            self.assertGreater(mascara(0., 0., forma), .5)
        self.assertGreater(mascara(.5, 0, 1), .8)
        self.assertEqual(mascara(.5, 0, 3), 0)
        self.assertGreater(mascara(0, .2, 3), mascara(0, -.2, 3))

    def test_pilhas_existentes_e_saida(self):
        lente = (ASSETS / "HarborGraphics.cs").read_text()
        inicio = lente.index("private void AtualizarLenteDoPlano")
        fim = lente.index("internal void AdaptarExposicao", inicio)
        trecho = lente[inicio:fim]
        self.assertIn("!Application.isMobilePlatform", trecho)
        self.assertIn("!= CostaHudLayout.Plataforma.Xbox", trecho)
        self.assertIn("CostaTvSettings.ReduzirClaroes", trecho)
        self.assertIn("!cameraData.renderPostProcessing", trecho)
        self.assertIn("if (!forcar && proximo == pesoDaLente)", trecho)
        self.assertNotIn("new ", trecho)
        self.assertNotIn("postExposure", trecho)
        self.assertIn("AtualizarLenteDoPlano(contexto, telaDividida, dt)", lente)
        self.assertIn("pesoDaLente = 0f;", lente)
