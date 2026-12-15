using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        private SkinnedMeshRenderer casacoInicial;
        internal bool TemModeloDePartida => protagonista != null;

        // Os pesos são locais ao molde, não aos índices de importação do FBX.
        // O controle de roupa continua em VisualCalado, inclusive na prévia da loja.
        internal Transform[] OssosDoFigurino() => new[] { Chest, coluna, Head, leftShoulder, rightShoulder };

        internal void VestirFigura(Mesh malha, Transform[] ossos, Material paleta, bool inicial)
        {
            var roupa = new GameObject(malha.name);
            roupa.transform.SetParent(Root, false);
            var pele = roupa.AddComponent<SkinnedMeshRenderer>();
            pele.enabled = !inicial;
            pele.sharedMaterial = paleta;
            pele.sharedMesh = malha;
            pele.bones = ossos;
            pele.rootBone = Root;
            // Inclui a cambalhota e a inclinação na moto sem atualizar fora da câmera.
            pele.localBounds = new Bounds(Vector3.up * .96f, new Vector3(2.2f, 2.35f, 2.6f));
            if (inicial)
                casacoInicial = pele;
        }
    }

    internal sealed partial class HarborBlockout
    {
        // Malhas sob demanda, por mundo: só os rigs em uso recebem uma pele
        // adicional, com uma única submalha, sem material instanciado por ator.
        private readonly Dictionary<string, Mesh> figurasDaCosta = new();
        private Material paletaDasFiguras;

        private void MontarFigura(HarborCharacter corpo, string nome, bool inicial)
        {
            string molde = inicial && corpo.TemModeloDePartida ? "MareAlta" : null;
            if (molde == null) return;
            if (paletaDasFiguras == null)
                paletaDasFiguras = Resources.Load<Material>(CostaProtagonista.RecursoMaterialDio);
            if (paletaDasFiguras == null || paletaDasFiguras.shader == null || !paletaDasFiguras.shader.isSupported)
                return;

            var ossos = corpo.OssosDoFigurino();
            foreach (Transform osso in ossos)
                if (osso == null) return;
            if (!figurasDaCosta.TryGetValue(molde, out var malha))
            {
                string album = "Proa";
                string recurso = "Harbor/Atelie" + album + (Application.isMobilePlatform ? "Leve" : "");
                var arquivo = Resources.Load<TextAsset>(recurso);
                if (arquivo == null) return;
                try
                {
                    var catalogo = LerAtelie(arquivo.bytes);
                    if (catalogo.TryGetValue(molde, out var pecas))
                        malha = CosturarFigura(molde, pecas, ossos, corpo.Root);
                }
                catch (System.Exception e) when (e is IOException or InvalidDataException or System.ArgumentException or System.FormatException)
                {
                    Debug.LogWarning($"Figurino {molde}: {e.Message}; mantido o visual original.");
                }
                finally { Resources.UnloadAsset(arquivo); }
                figurasDaCosta.Add(molde, malha);
            }
            if (malha != null)
                corpo.VestirFigura(malha, ossos, paletaDasFiguras, inicial);
        }

        // 0 = corte do tronco; 1 = gola/peito; 2 = cabeça; 3/4 = mangas.
        internal static BoneWeight PesoDeCostura(int eixo, Vector3 local)
        {
            if (eixo == 0)
            {
                float baixo = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.04f, 1.30f, local.y));
                return baixo > .5f
                    ? new BoneWeight { boneIndex0 = 1, weight0 = baixo, boneIndex1 = 0, weight1 = 1f - baixo }
                    : new BoneWeight { boneIndex0 = 0, weight0 = 1f - baixo, boneIndex1 = 1, weight1 = baixo };
            }
            return new BoneWeight { boneIndex0 = eixo == 1 ? 0 : eixo, weight0 = 1f };
        }

        private Mesh CosturarFigura(string molde, DadosDaPeca[] pecas, Transform[] ossos, Transform raiz)
        {
            int n = 0, m = 0;
            foreach (var p in pecas)
            {
                n += p.Posicoes.Length;
                m += p.Indices.Length;
                if (p.Eixo >= ossos.Length || n > 16000 || m > 30000)
                    throw new InvalidDataException("peça fora do orçamento ou eixo inválido");
            }

            var posicoes = new Vector3[n];
            var normais = new Vector3[n];
            var uv = new Vector2[n];
            var cores = new Color32[n];
            var pesos = new BoneWeight[n];
            var indices = new int[m];
            int v = 0, t = 0;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            foreach (var p in pecas)
            {
                Color32 tinta = linear ? (Color32)((Color)p.Cor).linear : p.Cor;
                foreach (int indice in p.Indices)
                    indices[t++] = v + indice;
                for (int i = 0; i < p.Posicoes.Length; i++, v++)
                {
                    posicoes[v] = p.Posicoes[i] + p.Pivo;
                    normais[v] = p.Normais[i];
                    uv[v] = p.Uv[i];
                    cores[v] = tinta;
                    pesos[v] = PesoDeCostura(p.Eixo, posicoes[v]);
                }
            }

            // Capturado antes de Animate, no espaço comum do Walker, sem deslocamento
            // de mundo. A segunda instância reutiliza malha, não as referências de osso.
            var bind = new Matrix4x4[ossos.Length];
            for (int i = 0; i < ossos.Length; ++i)
                bind[i] = ossos[i].worldToLocalMatrix * raiz.localToWorldMatrix;
            var malha = new Mesh { name = "Costa · " + molde };
            models.Add(malha);
            malha.vertices = posicoes;
            malha.normals = normais;
            malha.uv = uv;
            malha.colors32 = cores;
            malha.bindposes = bind;
            malha.boneWeights = pesos;
            malha.triangles = indices;
            malha.UploadMeshData(true);
            return malha;
        }
    }
}
