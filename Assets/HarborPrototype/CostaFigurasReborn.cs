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

        internal void VestirFigura(Mesh malha, Transform[] ossos, Material paleta, bool inicial, Material neutro)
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
            pele.localBounds = new Bounds(Vector3.up * .80f, new Vector3(2.2f, 2.70f, 2.6f));
            if (inicial)
                casacoInicial = pele;
            else if (neutro != null)
            {
                // A identificação pela cor agora está no colete. O matiz antigo
                // tingia também a pele, o cabelo e os olhos do Walker.
                foreach (var baseDoCorpo in skinRenderers)
                {
                    var materiais = baseDoCorpo.sharedMaterials;
                    System.Array.Fill(materiais, neutro);
                    baseDoCorpo.sharedMaterials = materiais;
                }
            }
        }
    }

    internal sealed partial class HarborBlockout
    {
        // Malhas sob demanda, por mundo: só os rigs em uso recebem uma pele
        // adicional, com uma única submalha, sem material instanciado por ator.
        private readonly Dictionary<(string,bool), Mesh> figurasDaCosta = new();
        internal System.Func<bool> CapricharFigurino;
        private Material paletaDasFiguras;

        // Nomes dos contatos são IDs de roteiro, e não traduções do HUD. Não
        // converta em busca parcial: os figurantes e os jogadores ficam de fora.
        internal static string ContatoDoFigurino(string nome) => nome switch
        {
            "Lia" or "Lia · Técnica do palco" or "Lia · Cooperativa" or "Lia · Imprensa" or
                "Lia · Beco" or "Lia · Porto" or "Lia · Museu" or "Lia · Hotel" or "Lia · Praça" => "Lia",
            "Duda" or "Duda · Mesa de som" or "Duda · Última balsa" or "Duda · Safehouse" => "Duda",
            "Rui" or "Rui · Apoio do píer" or "Rui · Rodovia" or "Rui · Oficina" or "Rui · Porto" => "Rui",
            "Rafa" or "Rafa · Aguardando no portão" or "Rafa · Costa Rosa" or "Rafa · Ponte" or
                "Rafa · Cais" or "Rafa · Marina" or "Rafa · Porto" or "Rafa · Praça" => "Rafa",
            "Varela" => "Varela",
            "Nando" or "Célia" or "Dona Luzia" or "Joana" or "Beto" or "Téo" => nome,
            _ => null
        };

        private void MontarFigura(HarborCharacter corpo, string nome, bool inicial)
        {
            string molde = inicial ? (corpo.TemModeloDePartida ? "MareAlta" : null) : ContatoDoFigurino(nome);
            if (molde == null) return;
            var papel = CostaElencoPrincipal.Papel(molde);
            corpo.AssinarRosto(papel);
            if (paletaDasFiguras == null)
                paletaDasFiguras = Resources.Load<Material>("Harbor/PaletaAtelie");
            if (paletaDasFiguras == null || paletaDasFiguras.shader == null || !paletaDasFiguras.shader.isSupported)
                return;

            var ossos = corpo.OssosDoFigurino();
            foreach (Transform osso in ossos)
                if (osso == null) return;
            bool leve = Application.isMobilePlatform || HarborGraphics.PerfilLeveDoLauncher || CapricharFigurino?.Invoke() == false;
            var chave = (molde, leve);
            if (!figurasDaCosta.TryGetValue(chave, out var malha))
            {
                string album = molde switch
                {
                    "MareAlta" => "Proa",
                    "Lia" or "Duda" or "Rui" or "Nando" or "Célia" => "Companhia",
                    _ => "Estiva"
                };
                string recurso = "Harbor/Atelie" + album + (leve ? "Leve" : "");
                var arquivo = Resources.Load<TextAsset>(recurso);
                if (arquivo == null) return;
                try
                {
                    var catalogo = LerAtelie(CostaLeitorDeMalhas.Fonte(arquivo));
                    // Um único carregamento por álbum (até seis silhuetas);
                    // não desserializar o grupo inteiro a cada nova conversa.
                    foreach (var par in catalogo)
                        if (!figurasDaCosta.ContainsKey((par.Key,leve)))
                            figurasDaCosta.Add((par.Key,leve), CosturarFigura(par.Key, par.Value, ossos, corpo.Rig));
                    figurasDaCosta.TryGetValue(chave, out malha);
                }
                catch (System.Exception e) when (e is IOException or InvalidDataException or System.ArgumentException or System.FormatException)
                {
                    Debug.LogWarning($"Figurino {molde}: {e.Message}; mantido o visual original.");
                }
                finally { Resources.UnloadAsset(arquivo); }
                if (!figurasDaCosta.ContainsKey(chave)) figurasDaCosta.Add(chave, null);
            }
            if (malha != null)
            {
                corpo.VestirFigura(malha, ossos, paletaDasFiguras, inicial,
                    inicial ? null : Surface("Walker", Color.white, Vector2.one));
                int atlas = CostaElencoPrincipal.Atlas(papel);
                if (!inicial && atlas != 0)
                    corpo.WearTexture(Resources.Load<Texture2D>($"Harbor/Wardrobe/rua-{atlas:00}"));
            }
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

        private Mesh CosturarFigura(string molde, DadosDaPeca[] pecas, Transform[] ossos, CostaRigReborn rig)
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
            // Até 16 mil vértices no molde inteiro, já contando o deslocamento de cada peça.
            var indices = new ushort[m];
            int v = 0, t = 0;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            foreach (var p in pecas)
            {
                Color32 tinta = linear ? (Color32)((Color)p.Cor).linear : p.Cor;
                foreach (int indice in p.Indices)
                    indices[t++] = (ushort)(v + indice);
                for (int i = 0; i < p.Posicoes.Length; i++, v++)
                {
                    posicoes[v] = p.Posicoes[i] + p.Pivo;
                    normais[v] = p.Normais[i];
                    uv[v] = p.Uv[i];
                    cores[v] = tinta;
                    pesos[v] = PesoDeCostura(p.Eixo, posicoes[v]);
                }
            }

            // O molde do rig não depende da transformação de mundo nem da pose
            // corrente. Cada instância reutiliza malha, não referências de osso.
            var bind = new Matrix4x4[ossos.Length];
            for (int i = 0; i < ossos.Length; ++i)
                bind[i] = rig.Encaixe(ossos[i]);
            var malha = new Mesh { name = "Costa · " + molde };
            models.Add(malha);
            malha.vertices = posicoes;
            malha.normals = normais;
            malha.uv = uv;
            malha.colors32 = cores;
            malha.bindposes = bind;
            malha.boneWeights = pesos;
            malha.SetTriangles(indices, 0);
            malha.UploadMeshData(true);
            return malha;
        }
    }
}
