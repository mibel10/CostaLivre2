"""Testes pequenos, sem exigir download de Player/ZIP."""
import hashlib
import importlib.util
import io
from pathlib import Path
import struct
import tempfile
import unittest
from unittest.mock import patch
import zipfile
import zlib

SCRIPT = Path(__file__).with_name("incluir-graficos-desktop.py")
spec = importlib.util.spec_from_file_location("incluir_graficos", SCRIPT)
pacotes = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pacotes)


def chunk(tipo, dados):
    return struct.pack(">I", len(dados)) + tipo + dados + struct.pack(">I", zlib.crc32(tipo + dados))


class Recompressao(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        try:
            cls.pil = pacotes.carregar_pillow()
        except ValueError as exc:
            raise unittest.SkipTest(str(exc)) from exc

    def png(self, mode, compress=0):
        largura = 64
        with self.pil.new(mode, (largura, largura)) as imagem:
            for i in range(largura):
                for j in range(largura):
                    # Inclui baixa entropia e valores significativos no alfa.
                    cor = (i * 3, j * 2, (i + j) * 2)
                    imagem.putpixel((i, j), cor + (j,) if mode == "RGBA" else cor)
            with io.BytesIO() as f:
                imagem.save(f, format="PNG", compress_level=compress)
                return f.getvalue()

    def test_preserva_rgb_e_rgba(self):
        for tipo, mode in (("normal", "RGB"), ("mask", "RGBA"), ("albedo", "RGB")):
            with self.subTest(tipo=tipo):
                original = self.png(mode)
                candidato, _ = pacotes.recomprimir_png(original, 64, tipo, "teste", self.pil)
                self.assertLess(len(candidato), len(original))
                with self.pil.open(io.BytesIO(original)) as a, self.pil.open(io.BytesIO(candidato)) as b:
                    self.assertEqual((a.size, a.mode, a.tobytes()), (b.size, b.mode, b.tobytes()))
                    self.assertFalse(a.info or b.info)
                self.assertTrue(pacotes.so_dados_png(candidato))

    def test_se_candidato_for_maior_preserva_original(self):
        original = self.png("RGB", compress=9)
        candidato, _ = pacotes.recomprimir_png(original, 64, "albedo", "teste", self.pil)
        self.assertLessEqual(len(candidato), len(original))
        if len(candidato) == len(original):
            self.assertIs(candidato, original)

    def test_recusa_gama_perfil_transparencia_e_outros_metadados(self):
        original = self.png("RGB")
        metadados = {b"sRGB": b"\x00", b"gAMA": struct.pack(">I", 45455),
                     b"iCCP": b"perfil\x00\x00" + zlib.compress(b"perfil"),
                     b"tRNS": b"\x00" * 6, b"tEXt": b"autor\x00teste",
                     b"acTL": struct.pack(">II", 1, 1)}
        for tipo, dados in metadados.items():
            with self.subTest(tipo=tipo):
                imagem = original[:33] + chunk(tipo, dados) + original[33:]
                self.assertFalse(pacotes.so_dados_png(imagem))
                with self.assertRaisesRegex(ValueError, "metadados"):
                    pacotes.recomprimir_png(imagem, 64, "albedo", "teste", self.pil)

    def test_recusa_truncamento_canais_tamanho_e_dados_extras(self):
        original = self.png("RGBA")
        for dados in (original[:-1], original + b"x", original[:45], original[:66] + b"x" * 10):
            self.assertFalse(pacotes.so_dados_png(dados))
        for largura, tipo in ((32, "mask"), (64, "albedo")):
            with self.assertRaisesRegex(ValueError, "incompatível"):
                pacotes.recomprimir_png(original, largura, tipo, "teste", self.pil)

    def test_empacotamento_desktop_usa_mesmos_caminhos_e_pixels(self):
        with tempfile.TemporaryDirectory() as raiz:
            raiz = Path(raiz)
            fixtures = {}
            arquivos = {}
            for grupo, manifesto in (("CL2-HD", b"cl2-hd-v1\n"), ("CL2-ULTRA", b"cl2-ultra-v1\n")):
                arq = raiz / f"{grupo}.zip"
                with zipfile.ZipFile(arq, "w") as z:
                    z.writestr(f"{grupo}/manifest.txt", manifesto)
                    for sufixo in pacotes.SUFIXOS:
                        z.writestr(f"{grupo}/textures/teste_{sufixo}.png",
                                   self.png("RGBA" if sufixo == "mask" else "RGB"))
                fixtures[grupo] = ("inutil", arq.stat().st_size, hashlib.sha256(arq.read_bytes()).hexdigest(),
                                   manifesto, 64, ("teste",), set())
                arquivos[grupo] = arq
            for plataforma, exe in (("Windows", "CostaLivre2.exe"), ("Linux", "CostaLivre2.x86_64")):
                origem = raiz / f"{plataforma}-origem"
                (origem / "CostaLivre2_Data").mkdir(parents=True)
                (origem / exe).write_bytes(b"executavel")
                (origem / "CostaLivre2_Data" / "globalgamemanagers").write_bytes(b"dados")
                destino = raiz / f"{plataforma}-instalavel"
                with patch.object(pacotes, "PACOTES", fixtures):
                    pacotes.preparar(origem, destino, plataforma, arquivos["CL2-HD"],
                                     arquivos["CL2-ULTRA"], recomprimir_pngs=True)
                self.assertEqual((destino / exe).read_bytes(), b"executavel")
                streaming = destino / "CostaLivre2_Data" / "StreamingAssets"
                for grupo, arquivo in arquivos.items():
                    with zipfile.ZipFile(arquivo) as z:
                        self.assertEqual((streaming / grupo / "manifest.txt").read_bytes(),
                                         z.read(f"{grupo}/manifest.txt"))
                        for tipo in pacotes.SUFIXOS:
                            caminho = f"{grupo}/textures/teste_{tipo}.png"
                            a = z.read(caminho)
                            b = (streaming / caminho).read_bytes()
                            self.assertLess(len(b), len(a))
                            with self.pil.open(io.BytesIO(a)) as i, self.pil.open(io.BytesIO(b)) as j:
                                self.assertEqual(i.tobytes(), j.tobytes())
                self.assertFalse((origem / "CostaLivre2_Data" / "StreamingAssets").exists())
