import io
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import ultra_xbox as ultra


class UltraXbox(unittest.TestCase):
    def test_contrato(self):
        self.assertEqual(ultra.TAMANHO_MAPA, 22_369_648)
        self.assertEqual(len(ultra.MAPAS), 12)
        fonte = ultra.contrato_origem()
        _, _, _, _, resolucao, materiais, _ = fonte.PACOTES["CL2-ULTRA"]
        self.assertEqual(resolucao, ultra.DIMENSAO)
        self.assertEqual(set(materiais), set(ultra.MATERIAIS))
        self.assertEqual(set(fonte.SUFIXOS), set(ultra.SUFIXOS))

    def test_bc3_codifica_normal_e_inverte_para_espaco_unity(self):
        try:
            from PIL import Image
        except ImportError:
            self.skipTest("Encoder Pillow é exigido apenas na etapa Xbox.")
        with Image.new("RGB", (8, 8), (147, 111, 244)) as original:
            original.paste((91, 190, 214), (0, 4, 8, 8))
            fluxo = io.BytesIO()
            ultra.gravar_mips(original, fluxo, "normal", Image)
            dados = fluxo.getvalue()
        self.assertEqual(len(dados), 112)
        # Recoloque só o header para validar o buffer da Unity com o decoder DDS.
        dds = io.BytesIO()
        with Image.new("RGBA", (8, 8)) as modelo:
            modelo.save(dds, "DDS", pixel_format="DXT5")
        with Image.open(io.BytesIO(dds.getvalue()[:128] + dados[:64])) as decoded:
            baixo, topo = decoded.getpixel((0, 0)), decoded.getpixel((0, 7))
            self.assertLessEqual(abs(baixo[1] - 190), 5)
            self.assertEqual(baixo[3], 91)
            self.assertLessEqual(abs(topo[1] - 111), 5)
            self.assertEqual(topo[3], 147)
            self.assertEqual((baixo[0], topo[0]), (255, 255))

    def test_mip_da_mascara_mantem_canais_mesmo_com_alpha_zero(self):
        try:
            from PIL import Image
        except ImportError:
            self.skipTest("Encoder Pillow é exigido apenas na etapa Xbox.")
        with Image.new("RGBA", (8, 8), (100, 160, 208, 0)) as mascara:
            fluxo = io.BytesIO()
            ultra.gravar_mips(mascara, fluxo, "mask", Image)
            dados = fluxo.getvalue()
        dds = io.BytesIO()
        with Image.new("RGBA", (4, 4)) as modelo:
            modelo.save(dds, "DDS", pixel_format="DXT5")
        with Image.open(io.BytesIO(dds.getvalue()[:128] + dados[64:80])) as decoded:
            pixel = decoded.getpixel((0, 0))
            self.assertEqual(pixel[3], 0)
            self.assertTrue(all(abs(esperado - real) <= 8 for esperado, real in
                                zip((100, 160, 208), pixel)))

    def test_appx_validado_contra_payload_preparado(self):
        with tempfile.TemporaryDirectory() as t, patch.object(ultra, "TAMANHO_MAPA", 16):
            pasta = Path(t) / ultra.GRUPO
            (pasta / "textures").mkdir(parents=True)
            mapas = {n: i.to_bytes(16, "little") for i, n in enumerate(ultra.MAPAS)}
            for nome, dados in mapas.items():
                (pasta / nome).write_bytes(dados)

            def validar(composto):
                arquivo = io.BytesIO()
                with ZipFile(arquivo, "w") as z:
                    for nome, dados in composto.items():
                        z.writestr(f"{ultra.RAIZ_APPX}/{nome}", dados)
                with ZipFile(arquivo) as z:
                    ultra.conferir_appx(z, {i.filename: i for i in z.infolist()}, pasta.parent)

            todos = {"manifest.txt": ultra.MANIFESTO, **mapas}
            validar(todos)
            primeiro = next(iter(mapas))
            for variante in (
                {k: v for k, v in todos.items() if k != primeiro},
                {**todos, "arquivo-extra": b"1"},
                {**todos, "manifest.txt": b"cl2-ultra-v1\n"},
                {**todos, primeiro: b"abc"},
                {**todos, primeiro: b"x" * 16},
            ):
                with self.subTest(entradas=len(variante)), self.assertRaises(ValueError):
                    validar(variante)


if __name__ == "__main__":
    unittest.main()
