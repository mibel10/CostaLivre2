import io
from pathlib import Path
import tarfile
import tempfile
import unittest
import zipfile

from medir_tamanho import inventario


class Inventario(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.raiz = Path(tmp.name)

    def test_pasta_diferencia_mesmo_tamanho_de_mesmos_bytes(self):
        for nome, dado in [('a.ogg', b'123'), ('b.dat', b'123'), ('c.dat', b'321'), ('d.dat', b'0')]:
            (self.raiz / nome).write_bytes(dado)
        r = inventario(self.raiz, 2, True)
        self.assertEqual(r['bytes_instalados_logicos'], 10)
        self.assertEqual(r['categorias']['Áudio avulso'], 3)
        self.assertIsNone(r['bytes_do_arquivo_de_distribuicao'])
        self.assertEqual(r['maiores'], [{'arquivo': 'a.ogg', 'bytes': 3}, {'arquivo': 'b.dat', 'bytes': 3}])
        self.assertEqual(r['duplicados_exatos'], [{'arquivos': ['a.ogg', 'b.dat'], 'bytes_repetidos': 3}])

    def test_zip_distingue_bytes_do_download(self):
        origem = self.raiz / 'Costa.zip'
        with zipfile.ZipFile(origem, 'w', compression=zipfile.ZIP_DEFLATED) as z:
            z.writestr('CostaLivre2_Data/StreamingAssets/CL2-HD/a.png', b'x'*5000)
            z.writestr('CostaLivre2_Data/StreamingAssets/CL2-ULTRA/b.png', b'x'*5000)
            z.writestr('CostaLivre2_Data/StreamingAssets/CL2-ULTRA/c.png', b'y'*1000)
        r = inventario(origem, 20, True)
        self.assertEqual(r['categorias'], {'CL2-HD': 5000, 'CL2-ULTRA': 6000})
        self.assertEqual(r['bytes_instalados_logicos'], 11000)
        self.assertLess(r['bytes_do_arquivo_de_distribuicao'], r['bytes_instalados_logicos'])
        self.assertEqual(r['duplicados_exatos'][0]['bytes_repetidos'], 5000)

    def test_linux_zip_externo_e_tar_entregam_o_mesmo_tamanho_instalado(self):
        tar = self.raiz / 'Costa.tar.gz'
        pacote = self.raiz / 'Costa-Linux.zip'
        with tarfile.open(tar, 'w:gz') as t:
            info = tarfile.TarInfo('./CostaLivre2.x86_64')
            info.size = 3
            t.addfile(info, io.BytesIO(b'abc'))
        with zipfile.ZipFile(pacote, 'w') as z:
            z.write(tar, tar.name)
        for origem in (tar, pacote):
            r = inventario(origem)
            self.assertEqual(r['maiores'], [{'arquivo': 'CostaLivre2.x86_64', 'bytes': 3}])
            self.assertEqual(r['bytes_instalados_logicos'], 3)
            self.assertIsNone(r['duplicados_exatos'])

    def test_rejeita_entrada_fora_do_pacote_e_link(self):
        zip_path = self.raiz / 'fora.zip'
        with zipfile.ZipFile(zip_path, 'w') as z:
            z.writestr('../fora', b'x')
        with self.assertRaises(ValueError):
            inventario(zip_path)
        tar = self.raiz / 'link.tar.gz'
        with tarfile.open(tar, 'w:gz') as t:
            info = tarfile.TarInfo('link')
            info.type = tarfile.SYMTYPE
            info.linkname = '../fora'
            t.addfile(info)
        with self.assertRaises(ValueError):
            inventario(tar)


if __name__ == '__main__':
    unittest.main()
