from pathlib import Path
import unittest

ASSETS = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype"


class PresetsECinema(unittest.TestCase):
    def test_recomendacao_preserva_escolha_ate_clique(self):
        menu = (ASSETS / "HarborMenu.cs").read_text()
        self.assertIn('"Usar recomendado"', menu)
        self.assertEqual(menu.count("graphics.UsarPerfilRecomendado();"), 1)
        preset = (ASSETS / "HarborGraphics.cs").read_text()
        self.assertIn("PlayerPrefs.GetInt(PresetKey, defaultPreset)", preset)
        usar = preset.split("internal void UsarPerfilRecomendado()")[1].split("internal void AplicarPerfilCelular()")[0]
        self.assertIn("if (RecomendadoEmUso(recomendado)) return;", usar)
        self.assertIn("ScaleLocked = WorldLocked = false;", usar)
        self.assertIn("AdaptiveResolution = AdaptiveSupported;", usar)
        self.assertIn("ApplyPreset(recomendado, reaplicar: true)", usar)

    def test_cinema_nao_salva_pref_e_libera_foco(self):
        gfx = (ASSETS / "HarborGraphics.cs").read_text()
        captura = gfx.split("internal System.Action PerfilDeCaptura(int preset)")[1].split("#if")[0]
        self.assertIn("PrepararPerfilTemporario(preset, captura: true)", captura)
        self.assertIn("if (!aplicado) return;", captura)
        self.assertNotIn("QueueSave", captura)
        self.assertNotIn("PlayerPrefs", captura)
        self.assertIn("PerfilCinematico == perfil ? PerfilDeCaptura(perfil)", gfx)
        foto = (ASSETS / "HarborRunPhotoQuality.cs").read_text()
        self.assertIn("Application.focusChanged += RestaurarCinemaSemFoco;", foto)
        self.assertIn("Application.focusChanged -= RestaurarCinemaSemFoco;", foto)
        modo = (ASSETS / "HarborRunPhotoMode.cs").read_text()
        self.assertIn("menu?.PerfilCinematico ?? -1) < perfilAtivoDaFoto", modo)
        self.assertIn("RestaurarQualidadeDaFoto();", modo.split("private void EndPhotoMode()")[1])
