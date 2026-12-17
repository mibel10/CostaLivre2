using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private Mesh placaDaEquipe;
        private Material materialPlacaDaEquipe;
        private Texture2D grafismoPlacaDaEquipe;

        internal void MontarPlacaDaEquipe(Transform chassi, bool baseDoCatalogo)
        {
            if (placaDaEquipe == null)
                placaDaEquipe = CostaPlacaDaEquipe.Malha();
            if (materialPlacaDaEquipe == null)
            {
                grafismoPlacaDaEquipe = CostaPlacaDaEquipe.Grafismo();
                materialPlacaDaEquipe = new Material(shader)
                {
                    name = "Orla · identificação da equipe",
                    color = Color.white,
                    mainTexture = grafismoPlacaDaEquipe
                };
                materialPlacaDaEquipe.SetFloat("_Smoothness", .28f);
            }

            var parte = FinishedModel(chassi, placaDaEquipe, Color.white, Finish.Standard, true);
            parte.localPosition = new Vector3(0f, .634f, -2.247f);
            // A placa CLV1 de metal está em z = -2,242 m, fora do friso
            // deformável. No corpo de reserva a moldura alcança a tampa.
            parte.localScale = new Vector3(.344f, .092f, baseDoCatalogo ? .006f : .021f);
            var r = parte.GetComponent<Renderer>();
            r.sharedMaterial = materialPlacaDaEquipe;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void LiberarPlacaDaEquipe()
        {
            Object.Destroy(placaDaEquipe);
            Object.Destroy(materialPlacaDaEquipe);
            Object.Destroy(grafismoPlacaDaEquipe);
            placaDaEquipe = null;
            materialPlacaDaEquipe = null;
            grafismoPlacaDaEquipe = null;
        }
    }

    internal static class CostaPlacaDaEquipe
    {
        internal static Mesh Malha()
        {
            Vector3[] p = {
                new(-.484f,-.466f,0), new(-.484f,.466f,0), new(.484f,.466f,0), new(.484f,-.466f,0),
                new(-.5f,-.5f,1), new(-.5f,.5f,1), new(.5f,.5f,1), new(.5f,-.5f,1)
            };
            var vertices = new Vector3[24];
            var uv = new Vector2[24];
            var indices = new int[36];
            int v = 0, t = 0;
            Face(0, 1, 2, 3, frente: true);
            Face(4, 7, 6, 5);
            Face(0, 4, 5, 1);
            Face(1, 5, 6, 2);
            Face(2, 6, 7, 3);
            Face(3, 7, 4, 0);

            var malha = new Mesh { name = "Placa de identificação da orla", vertices = vertices, uv = uv, triangles = indices };
            malha.RecalculateNormals();
            malha.UploadMeshData(true);
            return malha;

            void Face(int a, int b, int c, int d, bool frente = false)
            {
                vertices[v] = p[a]; vertices[v + 1] = p[b];
                vertices[v + 2] = p[c]; vertices[v + 3] = p[d];
                uv[v] = new Vector2(0, 0);
                uv[v + 1] = frente ? new Vector2(0, 1) : new Vector2(.015f, 0);
                uv[v + 2] = frente ? Vector2.one : new Vector2(.015f, .03f);
                uv[v + 3] = frente ? new Vector2(1, 0) : new Vector2(0, .03f);
                indices[t++] = v; indices[t++] = v + 1; indices[t++] = v + 2;
                indices[t++] = v; indices[t++] = v + 2; indices[t++] = v + 3;
                v += 4;
            }
        }

        internal static Texture2D Grafismo()
        {
            const int largura = 128, altura = 32;
            var textura = new Texture2D(largura, altura, TextureFormat.RGBA32, true, false)
            {
                name = "Orla · placa de equipe",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = textura.GetPixelData<Color32>(0).AsSpan();
            var aro = new Color32(28, 48, 53, 255);
            var faixa = new Color32(31, 102, 106, 255);
            var filete = new Color32(74, 154, 145, 255);
            var fundo = new Color32(222, 220, 196, 255);
            var letras = new Color32(23, 43, 48, 255);
            var rebite = new Color32(113, 121, 111, 255);
            for (int y = 0; y < altura; y++)
            for (int x = 0; x < largura; x++)
            {
                bool chanfro = (x < 5 || x >= 123) && (y < 4 || y >= 28);
                bool borda = x < 2 || x >= 126 || y < 2 || y >= 30 || chanfro;
                int esquerda = x - 11, direita = x - 116, dy = y - 14;
                bool fixador = dy * dy + esquerda * esquerda <= 5 || dy * dy + direita * direita <= 5;
                pixels[y * largura + x] = borda ? aro : y >= 28 ? faixa : y == 27 ? filete : fixador ? rebite : fundo;
            }

            // Letras da equipe, não uma matrícula nem um botão. O tamanho
            // e os mipmaps permitem o desaparecimento natural à distância.
            System.ReadOnlySpan<byte> desenho = stackalloc byte[] {
                14,17,17,17,17,17,14,  // O
                30,17,17,30,20,18,17,  // R
                16,16,16,16,16,16,31,  // L
                14,17,17,31,17,17,17   // A
            };
            for (int letra = 0; letra < 4; letra++)
            for (int linha = 0; linha < 7; linha++)
            for (int coluna = 0; coluna < 5; coluna++)
            {
                if ((desenho[letra * 7 + linha] & (16 >> coluna)) == 0) continue;
                int x = 25 + letra * 21 + coluna * 3, y = 5 + (6 - linha) * 3;
                for (int dy = 0; dy < 3; dy++)
                for (int dx = 0; dx < 3; dx++)
                    pixels[(y + dy) * largura + x + dx] = letras;
            }
            textura.Apply(true, true);
            return textura;
        }
    }
}
