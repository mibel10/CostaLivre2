using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Gerador procedural único (no carregamento) de texturas PBR tileáveis:
    // asfalto gasto com trincas, tijolo envelhecido com argamassa e concreto com sujeira.
    // Custo de FPS em tempo de execução: zero (apenas substitui/completa mapas já usados pela URP/Lit).
    internal static class CostaPbrProcedural
    {
        private static readonly List<Texture2D> Criadas = new();

        internal static bool Suporta(string textureSet) =>
            textureSet is "Asphalt" or "TijoloDaOrla" or "Concrete";

        internal static (Texture2D Color, Texture2D Normal, Texture2D Response) Gerar(string textureSet)
        {
            int size = Application.isMobilePlatform || HarborGraphics.PerfilLeveDoLauncher ? 256 : 512;
            return textureSet switch
            {
                "Asphalt" => GerarAsfalto(size),
                "TijoloDaOrla" => GerarTijolo(size),
                "Concrete" => GerarConcreto(size),
                _ => default
            };
        }

        internal static void Liberar()
        {
            for (int i = 0; i < Criadas.Count; i++)
                if (Criadas[i] != null) Object.Destroy(Criadas[i]);
            Criadas.Clear();
        }

        private static float Hash(int x, int y, int seed, int period)
        {
            int px = ((x % period) + period) % period;
            int py = ((y % period) + period) % period;
            unchecked
            {
                uint h = (uint)(px * 374761393 + py * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
            }
        }

        private static float ValueNoiseTile(float u, float v, int freq, int seed)
        {
            float fx = u * freq;
            float fy = v * freq;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float a = Hash(x0, y0, seed, freq);
            float b = Hash(x0 + 1, y0, seed, freq);
            float c = Hash(x0, y0 + 1, seed, freq);
            float d = Hash(x0 + 1, y0 + 1, seed, freq);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        private static float FbmTile(float u, float v, int baseFreq, int seed)
        {
            float sum = 0f, amp = 0.55f, norm = 0f;
            int freq = baseFreq;
            for (int i = 0; i < 4; i++)
            {
                sum += ValueNoiseTile(u, v, freq, seed + i * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2;
            }
            return sum / norm;
        }

        private static (Texture2D Color, Texture2D Normal, Texture2D Response) Finalizar(
            string nome, Color32[] albedo, float[] alturas, Color32[] resposta, int size, float forcaNormal, int aniso)
        {
            var colorTex = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
            {
                name = $"Costa PBR {nome} Color",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = aniso
            };
            colorTex.SetPixels32(albedo);
            colorTex.Apply(true, true);

            var normalTex = GerarMapaNormal(nome, alturas, size, forcaNormal, aniso);

            var respTex = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = $"Costa PBR {nome} Response",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = aniso
            };
            respTex.SetPixels32(resposta);
            respTex.Apply(true, true);

            Criadas.Add(colorTex);
            Criadas.Add(normalTex);
            Criadas.Add(respTex);
            return (colorTex, normalTex, respTex);
        }

        private static Texture2D GerarMapaNormal(string nome, float[] alturas, int size, float forca, int aniso)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (alturas[y * size + xp] - alturas[y * size + xm]) * forca;
                    float dy = (alturas[yp * size + x] - alturas[ym * size + x]) * forca;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    pixels[y * size + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f), 0, 255),
                        255);
                }
            }
            var normalTex = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = $"Costa PBR {nome} Normal",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = aniso
            };
            normalTex.SetPixels32(pixels);
            normalTex.Apply(true, true);
            return normalTex;
        }

        private static (Texture2D, Texture2D, Texture2D) GerarAsfalto(int size)
        {
            var albedo = new Color32[size * size];
            var resposta = new Color32[size * size];
            var alturas = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float macro = FbmTile(u, v, 4, 11);
                    float grao = ValueNoiseTile(u, v, 64, 29);
                    float micro = ValueNoiseTile(u, v, 128, 47);
                    float pedra = grao * 0.65f + micro * 0.35f;

                    // Micro-trincas de desgaste e remendos sutis.
                    float trincaBase = Mathf.Abs(FbmTile(u + macro * 0.06f, v - macro * 0.05f, 8, 73) - 0.5f);
                    float trinca = 1f - Mathf.SmoothStep(0.008f, 0.032f, trincaBase);
                    float sujeira = Mathf.SmoothStep(0.56f, 0.86f, FbmTile(u, v, 6, 97));

                    // Leve trilha de pneus polida pelo trânsito.
                    float trilha = 0.5f + 0.5f * Mathf.Cos(u * Mathf.PI * 4f);
                    float lum = 0.14f + macro * 0.07f + (pedra - 0.5f) * 0.10f - trinca * 0.09f - sujeira * 0.03f;
                    lum = Mathf.Clamp(lum, 0.04f, 0.34f);

                    float r = lum + sujeira * 0.04f;
                    float g = lum + sujeira * 0.025f;
                    float b = lum + 0.006f;

                    int idx = y * size + x;
                    alturas[idx] = Mathf.Clamp01(0.52f + (pedra - 0.5f) * 0.55f + (macro - 0.5f) * 0.2f - trinca * 0.42f);
                    albedo[idx] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(r) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(b) * 255f),
                        255);
                    // R=metallic, G=AO, A=smoothness (trilhas ligeiramente mais lisas, trincas/sujeira opacas).
                    byte ao = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.92f - trinca * 0.48f - sujeira * 0.16f) * 255f);
                    byte smooth = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.16f + trilha * 0.14f + (1f - pedra) * 0.08f - trinca * 0.12f - sujeira * 0.10f) * 255f);
                    resposta[idx] = new Color32(0, ao, 0, smooth);
                }
            }
            return Finalizar("Asphalt", albedo, alturas, resposta, size, 3.6f, 8);
        }

        private static (Texture2D, Texture2D, Texture2D) GerarTijolo(int size)
        {
            var albedo = new Color32[size * size];
            var resposta = new Color32[size * size];
            var alturas = new float[size * size];
            const int cols = 6;
            const int rows = 12;

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                int row = Mathf.FloorToInt(v * rows);
                float lv = v * rows - row;
                float shift = (row & 1) * 0.5f;

                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float shiftedU = u * cols + shift;
                    int col = Mathf.FloorToInt(shiftedU);
                    float lu = shiftedU - col;

                    float desgaste = FbmTile(u, v, 8, 131);
                    float poro = ValueNoiseTile(u, v, 64, 157);
                    float umidade = Mathf.SmoothStep(0.54f, 0.88f, FbmTile(u, v, 4, 181));

                    float bordaU = Mathf.Min(lu, 1f - lu);
                    float bordaV = Mathf.Min(lv, 1f - lv);
                    float argamassa = 1f - Mathf.Min(
                        Mathf.SmoothStep(0.03f, 0.068f + desgaste * 0.015f, bordaU),
                        Mathf.SmoothStep(0.06f, 0.125f + desgaste * 0.02f, bordaV));

                    float tom = Hash(col, row, 211, cols * 2);
                    float r = Mathf.Lerp(0.46f, 0.64f, tom) + (poro - 0.5f) * 0.09f;
                    float g = Mathf.Lerp(0.21f, 0.34f, tom) + (poro - 0.5f) * 0.07f;
                    float b = Mathf.Lerp(0.16f, 0.25f, tom) + (poro - 0.5f) * 0.05f;

                    float suj = umidade * 0.22f;
                    r -= suj * 0.7f; g -= suj * 0.6f; b -= suj * 0.45f;

                    // Argamassa clara-suja.
                    float mr = 0.52f - umidade * 0.14f + (poro - 0.5f) * 0.06f;
                    float mg = 0.49f - umidade * 0.13f + (poro - 0.5f) * 0.06f;
                    float mb = 0.43f - umidade * 0.11f + (poro - 0.5f) * 0.05f;

                    int idx = y * size + x;
                    alturas[idx] = Mathf.Lerp(0.78f + (poro - 0.5f) * 0.22f - (desgaste - 0.5f) * 0.15f, 0.18f, argamassa);
                    albedo[idx] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Lerp(r, mr, argamassa)) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Lerp(g, mg, argamassa)) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Lerp(b, mb, argamassa)) * 255f),
                        255);
                    byte ao = (byte)Mathf.RoundToInt(Mathf.Clamp01(1f - argamassa * 0.42f - umidade * 0.18f) * 255f);
                    byte smooth = (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Lerp(0.20f + umidade * 0.12f, 0.06f, argamassa)) * 255f);
                    resposta[idx] = new Color32(0, ao, 0, smooth);
                }
            }
            return Finalizar("TijoloDaOrla", albedo, alturas, resposta, size, 4.4f, 4);
        }

        private static (Texture2D, Texture2D, Texture2D) GerarConcreto(int size)
        {
            var albedo = new Color32[size * size];
            var resposta = new Color32[size * size];
            var alturas = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float macro = FbmTile(u, v, 4, 233);
                    float grao = ValueNoiseTile(u, v, 64, 257);
                    float sujeira = Mathf.SmoothStep(0.50f, 0.85f, FbmTile(u, v, 6, 277));

                    // Juntas de dilatação sutis 2x2.
                    float jx = Mathf.Min(Mathf.Repeat(u * 2f, 1f), 1f - Mathf.Repeat(u * 2f, 1f));
                    float jy = Mathf.Min(Mathf.Repeat(v * 2f, 1f), 1f - Mathf.Repeat(v * 2f, 1f));
                    float junta = 1f - Mathf.Min(Mathf.SmoothStep(0.008f, 0.022f, jx), Mathf.SmoothStep(0.008f, 0.022f, jy));

                    float baseC = 0.62f + (macro - 0.5f) * 0.12f + (grao - 0.5f) * 0.08f - sujeira * 0.15f - junta * 0.22f;
                    int idx = y * size + x;
                    alturas[idx] = Mathf.Clamp01(0.60f + (grao - 0.5f) * 0.28f + (macro - 0.5f) * 0.16f - junta * 0.45f);
                    albedo[idx] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(baseC + sujeira * 0.025f) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(baseC + sujeira * 0.01f) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(baseC - 0.015f) * 255f),
                        255);
                    byte ao = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.95f - junta * 0.45f - sujeira * 0.20f) * 255f);
                    byte smooth = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.14f + (1f - sujeira) * 0.08f - junta * 0.10f) * 255f);
                    resposta[idx] = new Color32(0, ao, 0, smooth);
                }
            }
            return Finalizar("Concrete", albedo, alturas, resposta, size, 2.8f, 4);
        }
    }
}
