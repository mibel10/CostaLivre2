using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private readonly List<MeshRenderer> leitosVisuais = new(4);
        private static readonly float[] DegrausDoLeito = { 0f, .55f, 1.7f, 3.4f, 6f, 9.5f };
        private static readonly float[] AlturasDoLeito = { -.79f, -.92f, -1.17f, -1.74f, -2.68f, -4.5f };

        // As faixas pertencem ao mesmo perfil das bordas da praia. O material
        // pertence à cena e a publicação ocorre só na montagem, não por frame.
        private readonly Vector4[] faixasDoMar = new Vector4[8];
        private static readonly int CostaFaixasDoMar = Shader.PropertyToID("_CostaFaixasDoMar");
        private static readonly int CostaTotalDoMar = Shader.PropertyToID("_CostaTotalDoMar");
        private int totalDeFaixasDoMar;

        private void PublicarFaixasDoMar()
        {
            if (water == null) return;
            water.SetVectorArray(CostaFaixasDoMar, faixasDoMar);
            water.SetFloat(CostaTotalDoMar, totalDeFaixasDoMar);
        }

        internal void RegistrarLinhaDoMar(Vector3 inicio, Vector3 fim)
        {
            if (totalDeFaixasDoMar >= faixasDoMar.Length || inicio == fim) return;
            bool paraleloAoZ = Mathf.Abs(fim.z - inicio.z) > Mathf.Abs(fim.x - inicio.x);
            float a = paraleloAoZ ? inicio.z : inicio.x;
            float b = paraleloAoZ ? fim.z : fim.x;
            faixasDoMar[totalDeFaixasDoMar++] = new Vector4(Mathf.Min(a, b), Mathf.Max(a, b),
                paraleloAoZ ? inicio.x : inicio.z, paraleloAoZ ? 1f : 0f);
            PublicarFaixasDoMar();
        }

        internal void LeitoDeAreia(Vector3 inicio, Vector3 fim, Vector3 oceano, Color areia)
        {
            if (Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox)
                return;
            const int colunas = 13;
            int linhas = DegrausDoLeito.Length;
            var vertices = new Vector3[colunas * linhas];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(colunas - 1) * (linhas - 1) * 6];

            // Faixa contínua da própria praia, abaixo da menor maré. Não
            // adiciona colisores, navegação, terreno caminhável ou entidades.
            for (int x = 0; x < colunas; ++x)
            {
                Vector3 baseDaPraia = Vector3.Lerp(inicio, fim, x / (float)(colunas - 1));
                for (int z = 0; z < linhas; ++z)
                {
                    int indice = x * linhas + z;
                    Vector3 ponto = baseDaPraia + oceano * DegrausDoLeito[z];
                    float ondaDaAreia = .14f * Mathf.Sin((ponto.x + ponto.z) * .96f + z * .73f) *
                        Mathf.Sin(x * (Mathf.PI / (colunas - 1))) * Mathf.Min(1f, z * .5f);
                    ponto.y = AlturasDoLeito[z] + ondaDaAreia;
                    vertices[indice] = ponto;
                    uv[indice] = new Vector2(ponto.x * .45f, ponto.z * .45f);
                    if (x == colunas - 1 || z == linhas - 1) continue;
                    int f = (x * (linhas - 1) + z) * 6;
                    indices[f] = indices[f + 3] = indice;
                    indices[f + 1] = indice + linhas;
                    indices[f + 2] = indices[f + 4] = indice + linhas + 1;
                    indices[f + 5] = indice + 1;
                }
            }

            var malha = new Mesh { name = "Leito submerso de areia", vertices = vertices, triangles = indices, uv = uv };
            malha.RecalculateNormals();
            models.Add(malha);
            var fundo = new GameObject(malha.name);
            fundo.transform.SetParent(root, false);
            fundo.AddComponent<MeshFilter>().sharedMesh = malha;
            var renderer = fundo.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SolidMaterial(areia, Finish.Standard);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = waterOptica;
            leitosVisuais.Add(renderer);
        }
    }
}
