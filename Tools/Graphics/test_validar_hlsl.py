import unittest

from validar_hlsl import variantes


class Variantes(unittest.TestCase):
    def test_feature_local_com_estagios_e_comentario(self):
        fonte = """
#pragma shader_feature_local_fragment _ _REFRACAO _DISTORCAO // angulos
#pragma shader_feature_local_vertex _VENTO
#pragma multi_compile_local_fragment _ _CHUVA
"""
        self.assertEqual(list(variantes(fonte, "vertex", True)), [(), ("_VENTO",)])
        self.assertEqual(
            list(variantes(fonte, "fragment", True)),
            [(), ("_CHUVA",), ("_REFRACAO",), ("_REFRACAO", "_CHUVA"),
             ("_DISTORCAO",), ("_DISTORCAO", "_CHUVA")],
        )
        self.assertEqual(list(variantes(fonte, "fragment", False)), [()])

    def test_neblina_e_instancias(self):
        fonte = "#pragma multi_compile_fog\n#pragma multi_compile_instancing\n"
        opcoes = list(variantes(fonte, "fragment", True))
        self.assertEqual(len(opcoes), 8)
        self.assertIn(("FOG_EXP2", "INSTANCING_ON"), opcoes)
        self.assertEqual(list(variantes(fonte, "fragment", False)), [()])

    def test_feature_exige_opcao(self):
        with self.assertRaises(ValueError):
            list(variantes("#pragma shader_feature_local_fragment // faltou\n", "fragment", True))


if __name__ == "__main__":
    unittest.main()
