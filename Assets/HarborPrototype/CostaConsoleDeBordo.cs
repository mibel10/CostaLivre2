using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private Mesh tunelDosEsportivos, telaDosEsportivos;
        private Material materialTelaDosEsportivos;
        private Texture2D grafismoDosEsportivos;

        internal void MontarConsoleEsportivo(Transform cabine, Color carbono)
        {
            if (tunelDosEsportivos == null)
                CostaConsoleDeBordo.Malhas(out tunelDosEsportivos, out telaDosEsportivos);

            FinishedModel(cabine, tunelDosEsportivos, carbono, Finish.Standard, true);
            var tela = FinishedModel(cabine, telaDosEsportivos, carbono, Finish.Standard, true)
                .GetComponent<Renderer>();
            tela.sharedMaterial = MaterialDoConsoleEsportivo();
            tela.shadowCastingMode = ShadowCastingMode.Off;
            tela.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private Material MaterialDoConsoleEsportivo()
        {
            if (materialTelaDosEsportivos != null) return materialTelaDosEsportivos;
            // A variante emissiva já está empacotada nos presets leves. A luz
            // fica no grafismo: nada ilumina o asfalto, o vidro ou outro carro.
            var material = NovaSuperficie(ModeloLampadaRua());
            material.name = "Console esportivo · LCD fosco";
            material.color = new Color(.34f, .38f, .42f);
            material.SetFloat("_Smoothness", .20f);
            grafismoDosEsportivos = CostaConsoleDeBordo.Grafismo();
            material.mainTexture = grafismoDosEsportivos;
            if (material.HasProperty("_EmissionMap") && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", grafismoDosEsportivos);
                // Intensidade linear calibrada, sem a conversão sRGB de SetColor.
                material.SetVector("_EmissionColor", new Vector4(.20f, .275f, .30f, 1f));
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return materialTelaDosEsportivos = material;
        }

        private void LiberarConsoleEsportivo()
        {
            UnityEngine.Object.Destroy(tunelDosEsportivos);
            UnityEngine.Object.Destroy(telaDosEsportivos);
            UnityEngine.Object.Destroy(materialTelaDosEsportivos);
            UnityEngine.Object.Destroy(grafismoDosEsportivos);
            tunelDosEsportivos = telaDosEsportivos = null;
            materialTelaDosEsportivos = null;
            grafismoDosEsportivos = null;
        }
    }

    internal static class CostaConsoleDeBordo
    {
        private const float InicioDaRampa = .60f, FimDaRampa = .915f;
        private const float InicioDaAltura = .566f, FimDaAltura = .655f;
        private const float BaseDoTunel = .366f, EixoDoTunel = -.060f;

        internal static void Malhas(out Mesh tunel, out Mesh tela)
        {
            // O bloco antigo flutuava junto ao banco, ao lado da câmera.
            // Um túnel baixo nasce junto ao piso e termina sob o para-brisa.
            var v = new List<Vector3>(40);
            var uv = new List<Vector2>(40);
            var tris = new List<int>(60);
            Vector3[] a = Secao(-.205f, .146f, .530f);
            Vector3[] b = Secao(InicioDaRampa, .124f, InicioDaAltura);
            Vector3[] c = Secao(FimDaRampa, .105f, FimDaAltura);
            Face(a[0], a[3], a[2], a[1]);
            Faixa(a, b);
            Faixa(b, c);
            Face(c[0], c[1], c[2], c[3]);
            tunel = Criar("Console central esportivo");

            v.Clear();
            uv.Clear();
            tris.Clear();
            const float esquerda = EixoDoTunel - .077f, direita = EixoDoTunel + .077f;
            Face(Ponto(esquerda, .735f), Ponto(esquerda, .870f),
                Ponto(direita, .892f), Ponto(direita, .757f), tela: true);
            tela = Criar("Tela do console");

            Vector3[] Secao(float z, float metade, float altura) => new Vector3[]
            {
                new(EixoDoTunel - metade, BaseDoTunel, z), new(EixoDoTunel + metade, BaseDoTunel, z),
                new(EixoDoTunel + metade, altura, z), new(EixoDoTunel - metade, altura, z)
            };
            Vector3 Ponto(float x, float z) => new(x,
                Mathf.Lerp(InicioDaAltura, FimDaAltura, Mathf.InverseLerp(InicioDaRampa, FimDaRampa, z)) + .002f, z);

            void Faixa(Vector3[] de, Vector3[] ate)
            {
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Face(de[i], de[j], ate[j], ate[i]);
                }
            }

            void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 s, bool tela = false)
            {
                int i = v.Count;
                v.Add(p); v.Add(q); v.Add(r); v.Add(s);
                uv.Add(new Vector2(0f, 0f));
                uv.Add(tela ? new Vector2(0f, 1f) : new Vector2(1f, 0f));
                uv.Add(new Vector2(1f, 1f));
                uv.Add(tela ? new Vector2(1f, 0f) : new Vector2(0f, 1f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            Mesh Criar(string nome)
            {
                var malha = new Mesh { name = nome };
                malha.SetVertices(v);
                malha.SetUVs(0, uv);
                malha.SetTriangles(tris, 0, true);
                malha.RecalculateNormals();
                malha.UploadMeshData(true);
                return malha;
            }
        }

        internal static Texture2D Grafismo()
        {
            const int largura = 64, altura = 32;
            var textura = new Texture2D(largura, altura, TextureFormat.RGBA32, true, false)
            {
                name = "Grafismo do console da Orla",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            var pixels = textura.GetPixelData<Color32>(0).AsSpan();
            var fundo = new Color32(12, 24, 32, 255);
            var bisel = new Color32(28, 36, 43, 255);
            var sulco = new Color32(31, 58, 66, 255);
            var marca = new Color32(74, 124, 135, 255);
            var onda = new Color32(123, 189, 196, 255);
            var ambar = new Color32(184, 114, 65, 255);
            for (int y = 0; y < altura; y++)
            for (int x = 0; x < largura; x++)
            {
                bool chanfro = (x < 5 || x >= 59) && (y < 5 || y >= 27);
                bool borda = x < 3 || x >= 61 || y < 3 || y >= 29 || chanfro;
                pixels[y * largura + x] = borda ? bisel : fundo;
            }

            // Mostrador da cabine, apenas decorativo. Traços grossos
            // sobrevivem à resolução dinâmica sem depender de fontes do SO.
            Faixa(pixels, 6, 22, 58, 24, sulco);
            Faixa(pixels, 7, 25, 21, 27, marca);
            Faixa(pixels, 47, 25, 57, 27, sulco);
            Faixa(pixels, 52, 25, 57, 27, ambar);
            Faixa(pixels, 6, 8, 58, 9, sulco);
            for (int i = 0; i < 8; i++)
            {
                int x = 7 + i * 7;
                int h = i switch { 1 => 6, 2 => 10, 3 => 7, 4 => 12, 5 => 9, 6 => 5, _ => 4 };
                Faixa(pixels, x, 9, x + 4, 9 + h, i is 2 or 4 or 5 ? onda : marca);
                Faixa(pixels, x, 5, x + 3, 6, i >= 6 ? ambar : sulco);
            }
            textura.Apply(true, true);
            return textura;

            static void Faixa(System.Span<Color32> destino, int x0, int y0, int x1, int y1, Color32 cor)
            {
                for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    destino[y * largura + x] = cor;
            }
        }
    }
}
