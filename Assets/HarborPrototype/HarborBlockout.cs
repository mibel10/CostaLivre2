using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        internal readonly CostaOrlaModels Orla = new();
        internal CostaMirrors Mirrors { get; set; }
        internal GameObject PortaoDoPier { get; private set; }
        internal enum Finish { Standard, Glass, Paint, Metal, Rubber, Tecido, VidroTransparente, VidroPredio, Jeans, Couro }
        internal static readonly Vector3 Spawn = new(-11, 0, -14);
        internal static readonly Vector3 Cargo = new(17, 0, 12);
        internal static readonly Vector3 Safehouse = new(-20, 0, -11);
        internal static readonly Color Amber = new(0.94f, 0.67f, 0.43f);
        internal static readonly Color Mint = new(0.67f, 0.83f, 0.76f);

        internal static readonly Vector2[] WarehouseCenters = { new(-11, 8), new(CostaOrlaPorto.Camara.X, CostaOrlaPorto.Camara.Z), new(-10.5f, -7.5f), new(8.5f, -9.5f) };

        internal readonly CostaWorldDamage Damage = new();
        internal readonly CostaAcousticScene Acoustics = new();
        private readonly Transform root;
        private readonly Shader shader;
        private readonly Material surfaceTemplate = Resources.Load<Material>("Harbor/HarborSurface");
        private readonly Material responseTemplate = Resources.Load<Material>("Harbor/HarborSurfaceResponse");
        private readonly Dictionary<(Color, Finish), Material> palette = new();
        private readonly Dictionary<(string, Color, Vector2, CostaPacoteHd.Grupo), Material> surfaces = new();
        private readonly Dictionary<Material, Material> runningLightMaterials = new();
        private readonly Dictionary<string, (Texture2D Color, Texture2D Normal, Texture2D Response)> maps = new();
        private struct PavimentoMolhado
        {
            internal Color Tinta;
            internal Material Material;
            internal CostaReguaVisual.Piso Piso;
            internal bool Mascara;
            internal CostaReguaVisual.RegistroFilme Registro;
        }
        private readonly List<PavimentoMolhado> pavimentos = new();
        private readonly int brilhoDoPiso = Shader.PropertyToID("_Smoothness");
        private readonly int relevoDoPiso = Shader.PropertyToID("_BumpScale");
        private float wetness;
        private readonly List<Mesh> models = new();
        // Só peças avulsas criadas por FinishedModel podem sair antes do cenário.
        // O álbum, a frota e os primitivos nunca entram neste conjunto.
        private readonly HashSet<Mesh> malhasAvulsas = new();
        private const float RenderCellSize = CostaRegioesExternas.Celula;
        private readonly CostaExteriorStreaming exterior = new();

        private readonly HashSet<GameObject> decoration = new();
        private readonly List<(Vector3 Position, Vector3 Size, Material Material, ReflectionProbeUsage Reflections, bool Fine)> cubeDetails = new();
        private Mesh cubeMesh;
        private Mesh bancoRegua, toldoPerfil, fonteBacia, fonteFriso, fontePedestal, fonteCoroa, luminariaLitoranea;
        private bool collectingCity;
        private bool decorationFinished;
        private readonly List<NavMeshBuildSource> walkableGeometry = new();
        private List<BoxCollider> volumesFixos = new();
        private Mesh discoDeColisao;
        private const int AreaBloqueada = 1; // Not Walkable em NavMeshAreas.asset

        private HarborCharacter.Art characterArt;
        internal void ObservarAtores(Camera primeira, Camera segunda) => characterArt?.Observar(primeira, segunda);
        private Font signFont;
        private Material signMaterial, raisedSignMaterial;
        private Renderer bay;
        private Renderer eastOcean, marAberto, marEntreSerras;
        private Renderer aguaDaOrlaDeCalado;
        private Material bayBase;
        private Material water;
        // Consultar coordenadas do mapa na autoridade não deve inicializar shaders.
        private readonly int CoastWater = Shader.PropertyToID("_Coast");
        private readonly int CoastDaylight = Shader.PropertyToID("_Daylight");
        private readonly int faseDaOnda = Shader.PropertyToID("_CostaEspuma");
        private CostaClimaVisual.RelogioDaEspuma espuma;
        private CostaClimaVisual.EntradaDoMar entradaDoMar;
        private float waterDaylight = float.NaN;
        private Vector4 lastCoast;
        private bool waterInitialized, waterOptica;
        private Material detailTemplate;
        private Material wearMaterial;
        private Texture2D muralTexture;
        private Material muralMaterial;
        private readonly Mesh[] muralMeshes = new Mesh[4];
        private readonly Dictionary<Color, Material> neonMaterials = new();
        private readonly Material[] placasNoturnas = new Material[4];
        private bool procurouShaderDoLetreiro;
        private Shader shaderDoLetreiro;
        // Oito apartam. × três agendas + três vitrines. UV2 sobrevive à
        // combinação; a aparência não muda entre pixels ou câmeras.
        private const int PerfisDeMoradia = 24;
        private readonly Mesh[] vidrosDoBairro = new Mesh[PerfisDeMoradia + 3];
        private Mesh distantCanopy, galhoDistante;
        private Mesh distantPalm, sombraDaPalma, frondeCosteira, vegetacaoDeRestinga;
        private Material materialJanelaDistante;
        private bool carregouJanelaDistante;
        private Material modeloLampadaRua;
        private bool carregouModeloLampadaRua;
        private Shader vidroCosteiro;
        private bool carregouVidroCosteiro;
        private bool carregouMaterialUltra;
        private bool carregouWearDecal;
        private readonly Mesh[] wearMeshes = new Mesh[4];
        private HarborStreetLights streetLights;
        private bool ultra;
        private bool detailedSurfaces;
        private float ventoDaOrla, proximoVentoDaCidade;
        private readonly CostaRondaDoVento rondaDoVento = new();
        private readonly List<(Transform Part,Vector3 Ponto,Quaternion Base,float Strength,float Phase,float Deriva,
            bool EmMovimento,CostaClimaVisual.EnvelopeDoVento Envelope)> cityWind=new(180);
        private Vector3 observadorDoVento;
        private Vector3? segundaVistaDoVento;
        private bool observadorDoVentoValido;
        private ulong revisaoDoEnvelopeDoVento;

        internal HarborBlockout(Transform root, Shader shader)
        {
            this.root = root;
            bool hdrp = GraphicsSettings.currentRenderPipeline != null &&
                GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("HDRenderPipeline");
            if (hdrp && ModeloValido(surfaceTemplate) &&
                (shader == null || !shader.isSupported || shader.name.StartsWith("Universal Render Pipeline/")))
                shader = surfaceTemplate.shader;
            this.shader = shader;
        }

        internal IEnumerable<float> MontarPorto(CostaWorldBuildSlice fatia)
        {
            collectingCity = true;
            decorationFinished = false;
            Color road = new(0.32f, 0.33f, 0.35f);
            Color concrete = new(0.84f, 0.80f, 0.72f);
            Color waterColor = new(0.06f, 0.48f, 0.56f);
            Color paint = new(0.90f, 0.78f, 0.40f);

            bay = Box("Bay", new(34, -0.65f, 0), new(130, 0.15f, 124), waterColor, bake: false).GetComponent<Renderer>();
            // Extensão visual sem piso acústico nem colisão além da área navegável.
            marAberto = Box("Mar aberto", new(538, -.66f, 390), new(642, .15f, 1780),
                waterColor, bake: false).GetComponent<Renderer>();
            marAberto.shadowCastingMode = ShadowCastingMode.Off;
            // Lâmina inferior nos recortes entre as encostas e a costa, sem
            // colisão, sem piso acústico e sem alterar a água navegável.
            marEntreSerras = Box("Enseadas", new(100, -.91f, 724), new(236, .15f, 1112),
                waterColor, bake: false).GetComponent<Renderer>();
            marEntreSerras.shadowCastingMode = ShadowCastingMode.Off;
            eastOcean = Box("Coastal ocean", new(148, -0.65f, 390), new(140, 0.15f, 920), waterColor, bake: false).GetComponent<Renderer>();
            aguaDaOrlaDeCalado = Box("Mar da orla de Calado", new(64, -.65f, 265), new(28, .15f, 130),
                waterColor, bake: false).GetComponent<Renderer>();
            Acoustics.AddFloor(bay.bounds, CostaAcousticScene.Floor.Water);
            Acoustics.AddFloor(eastOcean.bounds, CostaAcousticScene.Floor.Water);
            Acoustics.AddFloor(aguaDaOrlaDeCalado.bounds, CostaAcousticScene.Floor.Water);
            bayBase = bay.sharedMaterial;
            ApplyWater();
            if (fatia.Exhausted) { yield return .14f; fatia.BeginFrame(); }
            Box("Harbor streets", new(0, -0.25f, 0), new(50, 0.5f, 44), road, true, "Asphalt", new(21, 19));
            for (int i = 0; i < 8; i++)
            {
                var point = new Vector3(-19 + 5.3f * i, 0.004f, i % 2 == 0 ? -1.4f : 2.3f);
                Wear(i % 3, point, i % 3 == 2 ? new Vector2(3.4f, 8f) : new Vector2(3.2f, 2.7f),
                    Quaternion.Euler(90, 0, i * 57));
            }
            Wear(3, new Vector3(24.52f, 0.72f, 8), new Vector2(3.8f, 1.2f), Quaternion.Euler(0, 90, 0));
            if (fatia.Exhausted) { yield return .23f; fatia.BeginFrame(); }
            GameObject crate = Box("Loose dock crate", new(14.4f, 0.26f, 5.2f), new(0.56f, 0.52f, 0.51f),
                new Color(.36f, .26f, .16f), true, bake: false);
            Damage.Mark(crate, CostaWorldDamage.Surface.Wood, 36);
            GameObject cap = Box("Replaceable concrete cap", new(23.17f, .22f, 5.5f),
                new(.30f, .28f, .55f), new Color(.53f, .51f, .46f), true, "Concrete", Vector2.one, bake: false);
            Damage.Mark(cap, CostaWorldDamage.Surface.Concrete, 80);
            Box("Quay edge", new(23.7f, 0.04f, 0), new(2.6f, 0.08f, 44), concrete, false, "ConcretoExposto", new(3, 28));
            MarkFootFloor(Box("Quay maintenance plate", new(22.85f, .084f, 3.18f), new(1.28f,.016f, 2.08f),
                new Color(.39f,.42f,.41f), finish: Finish.Metal), CostaAcousticScene.Floor.Metal);
            MarkFootFloor(Box("Utility cover", new(-4.4f, .010f, -2.04f), new(.95f,.014f,.94f),
                new Color(.29f,.32f,.32f), finish: Finish.Metal), CostaAcousticScene.Floor.Metal);
            Box("Parapeito do cais sul", new(24.7f, .68f, -6f), new(.35f, 1.36f, 32), concrete, true, "Concrete", new(18, 1));
            Box("Parapeito do cais norte", new(24.7f, .68f, 18f), new(.35f, 1.36f, 8), concrete, true, "Concrete", new(5, 1));
            PortaoDoPier = Box("Portão do píer", new(24.7f, .68f, 12f), new(.35f, 1.36f, 4), concrete, true,
                "Concrete", new(2, 1), bake: false);

            if (fatia.Exhausted) { yield return .33f; fatia.BeginFrame(); }
            for (int i = -4; i <= 4; i++)
            {
                if (i != 0)
                {
                    Box("Lane stripe", new(i * 5, 0.015f, 0), new(2.25f, 0.03f, 0.12f), paint);
                    Box("Lane stripe", new(0, 0.015f, i * 4.5f), new(0.12f, 0.03f, 2.1f), paint);
                }
                Part(root, PrimitiveType.Cylinder, "Mooring bollard", new(23.4f, 0.34f, i * 4.4f),
                    new(0.27f, 0.34f, 0.27f), new Color(0.20f, 0.20f, 0.18f), solid: true);
                AddNavigationBox(root.TransformPoint(new Vector3(23.4f, .34f, i * 4.4f)),
                    root.rotation, new(.27f, .68f, .27f), AreaBloqueada);
            }

            if (fatia.Exhausted) { yield return .44f; fatia.BeginFrame(); }
            Warehouse(0, "REDE & CABO", 6.0f, new Color(0.42f, 0.70f, 0.66f));
            if (fatia.Exhausted) { yield return .51f; fatia.BeginFrame(); }
            Warehouse(1, "CÂMARA FRIA", 5.2f, new Color(0.50f, 0.71f, 0.83f));
            if (fatia.Exhausted) { yield return .58f; fatia.BeginFrame(); }
            Warehouse(2, "OFICINA NAVAL", 4.1f, new Color(0.88f, 0.73f, 0.42f));
            if (fatia.Exhausted) { yield return .65f; fatia.BeginFrame(); }
            Warehouse(3, "ARMAZÉM 04", 5.7f, new Color(0.84f, 0.52f, 0.42f));

            if (fatia.Exhausted) { yield return .72f; fatia.BeginFrame(); }
            Container(new Vector3(20, 0, 5.5f), new Color(0.22f, 0.54f, 0.68f));
            Container(new Vector3(20, 0, -6.5f), new Color(0.82f, 0.39f, 0.30f));
            Container(new Vector3(13, 0, 17.5f), new Color(0.28f, 0.62f, 0.46f));
            Container(new Vector3(-17.5f, 0, 13.5f), new Color(0.86f, 0.65f, 0.28f));
            Mural(0, new Vector3(-11f, 2.35f, 12.28f), new Vector2(4.6f, 2.4f), 180f);
            Mural(3, new Vector3(8.5f, 2.15f, -5.22f), new Vector2(4.2f, 2.2f), 180f);
            if (fatia.Exhausted) { yield return .88f; fatia.BeginFrame(); }
            DressQuay();

            if (fatia.Exhausted) { yield return .94f; fatia.BeginFrame(); }
            Pad("Cargo pickup", Cargo, Amber);
            Pad("Safehouse", Safehouse, Mint);
            Box("Safehouse wall", Safehouse + new Vector3(-2.1f, 1.2f, 0),
                new Vector3(0.5f, 2.4f, 4), new Color(0.62f, 0.74f, 0.71f), true, "Concrete", new(3, 2));
            Box("Safehouse sign", Safehouse + new Vector3(-1.82f, 1.9f, 0),
                new Vector3(0.07f, 0.25f, 2.3f), Mint);
        }

        // Não acrescentar duas amostras de fragmento nas superfícies secundárias
        // em aparelhos de pouca memória. O material sem máscara usa valores médios.
        private static bool CarregarResposta(string nome) =>
            nome == "TijoloDaOrla"
                ? !Application.isMobilePlatform && !HarborGraphics.PerfilLeveDoLauncher &&
                    !(SystemInfo.systemMemorySize is > 0 and <= 4096)
                : nome is not ("CaisCalcada" or "CaisMadeira" or "TintaViaria") ||
                    !(HarborGraphics.PerfilLeveDoLauncher || SystemInfo.systemMemorySize is > 0 and <= 4096);

        internal IEnumerator<object> PreloadWorldTextures()
        {
            var names = new[] { "Asphalt", "Concrete", "Steel", "TintaViaria", "CaisCalcada", "CaisMadeira", "TijoloDaOrla" };
            bool xbox = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            bool leve = xbox || Application.isMobilePlatform || HarborGraphics.PerfilLeveDoLauncher ||
                SystemInfo.systemMemorySize is > 0 and <= 4096;
            // O Xbox pode ter menos memória disponível para o app do que a RAM
            // informada pelo hardware. Preserve os mapas, mas faça um upload por vez.
            int lote = leve ? 1 : 3;
            var requests = new ResourceRequest[lote, 3];
            for (int inicio = 0; inicio < names.Length; inicio += lote)
            {
                int quantidade = Mathf.Min(lote, names.Length - inicio);
                for (int i = 0; i < quantidade; i++)
                {
                    string nome = names[inicio + i];
                    if (maps.ContainsKey(nome))
                        continue;
                    bool resposta = CarregarResposta(nome);
                    for (int j = 0; j < 3; j++)
                    {
                        string sufixo = j == 0 ? "Color" : j == 1 ? "Normal" : "Response";
                        var pedido = j != 2 || resposta ? Resources.LoadAsync<Texture2D>($"Harbor/{nome}{sufixo}") : null;
                        requests[i, j] = pedido;
                        // Ceda um quadro mesmo quando o cache respondeu de imediato.
                        if (xbox && pedido != null)
                            yield return pedido;
                    }
                }
                for (int i = 0; i < quantidade; i++)
                {
                    string nome = names[inicio + i];
                    if (maps.ContainsKey(nome))
                        continue;
                    for (int j = 0; j < 3; j++)
                        if (requests[i, j] is { isDone: false })
                            yield return requests[i, j];
                    maps[nome] = (requests[i, 0]?.asset as Texture2D, requests[i, 1]?.asset as Texture2D,
                        requests[i, 2]?.asset as Texture2D);
                    if ((maps[nome].Color == null || maps[nome].Normal == null || maps[nome].Response == null)
                        && CostaPbrProcedural.Suporta(nome))
                    {
                        var pbr = CostaPbrProcedural.Gerar(nome);
                        var atual = maps[nome];
                        maps[nome] = (atual.Color != null ? atual.Color : pbr.Color,
                            atual.Normal != null ? atual.Normal : pbr.Normal,
                            atual.Response != null ? atual.Response : pbr.Response);
                    }
                }
                // Mesmo com cache quente, distribuir a primeira montagem do porto.
                if (leve && inicio + lote < names.Length)
                    yield return null;
            }
        }

        internal void TreeDetail(Transform tree, Renderer first, Renderer second)
        {
            if (distantCanopy == null)
                distantCanopy = MalhaDoAtelie("CidadeFlora", "CopaDistante");
            if (distantCanopy == null)
            {
                const int sides = 12;
                var vertices = new Vector3[sides * 3 + 2];
                vertices[0] = Vector3.down * .5f;
                vertices[^1] = Vector3.up * .5f;
                var indices = new int[sides * 18];
                for (int j = 0; j < sides; j++)
                {
                    float angle = 2 * Mathf.PI * j / sides;
                    Vector3 equador = new(Mathf.Sin(angle) * .5f, 0f, Mathf.Cos(angle) * .5f);
                    const float diagonal = .70710678f;
                    vertices[1 + j] = equador * diagonal + Vector3.down * (.5f * diagonal);
                    vertices[1 + sides + j] = equador;
                    vertices[1 + sides * 2 + j] = equador * diagonal + Vector3.up * (.5f * diagonal);
                    int a = 1 + j, b = 1 + (j + 1) % sides, c = a + sides, d = b + sides;
                    int e = c + sides, f = d + sides;
                    int at = j * 18;
                    indices[at] = 0; indices[at + 1] = b; indices[at + 2] = a;
                    indices[at + 3] = a; indices[at + 4] = b; indices[at + 5] = c;
                    indices[at + 6] = c; indices[at + 7] = b; indices[at + 8] = d;
                    indices[at + 9] = c; indices[at + 10] = d; indices[at + 11] = e;
                    indices[at + 12] = e; indices[at + 13] = d; indices[at + 14] = f;
                    indices[at + 15] = e; indices[at + 16] = f; indices[at + 17] = vertices.Length - 1;
                }
                distantCanopy = new Mesh { name = "Shared tree canopy LOD", vertices = vertices, triangles = indices };
                distantCanopy.RecalculateNormals();
                distantCanopy.RecalculateBounds();
                distantCanopy.UploadMeshData(true);
                models.Add(distantCanopy);
            }
            if (galhoDistante == null)
            {
                galhoDistante = MalhaDoAtelie("CidadeFlora", "GalhoDistante");
                if (galhoDistante == null) galhoDistante = distantCanopy;
            }
            ConfigurarLodArvore(tree, new[] { first, second },
                new[] { CopaSimples(first, distantCanopy), CopaSimples(second, galhoDistante) });
            RegistrarVento(first.transform, 1.35f);
            RegistrarVento(second.transform, 2.1f);

            static Renderer CopaSimples(Renderer original, Mesh contorno)
            {
                var proxy = new GameObject("Copa distante");
                // O LODGroup seleciona renderizadores, não GameObjects. Herdar
                // o mesmo pivô conserva o vento na transição sem outra inscrição.
                proxy.transform.SetParent(original.transform, false);
                proxy.AddComponent<MeshFilter>().sharedMesh = contorno;
                var renderer = proxy.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = original.sharedMaterial;
                renderer.shadowCastingMode = original.shadowCastingMode;
                renderer.receiveShadows = original.receiveShadows;
                return renderer;
            }
        }

        internal void CurvarFronde(GameObject folha)
        {
            if (frondeCosteira == null)
                frondeCosteira = MalhaDoAtelie("CidadeFlora", Application.isMobilePlatform ? "PalmaMovel" : "Palma");
            if (frondeCosteira == null)
            {
                // A nervura curva para baixo e a lâmina afina nas duas pontas.
                frondeCosteira = CriarFolha("Fronde costeira", .47f, .30f);
                models.Add(frondeCosteira);
            }
            folha.GetComponent<MeshFilter>().sharedMesh = frondeCosteira;
        }

        private static Mesh CriarFolha(string name, float width, float bow)
        {
            var points = new Vector3[10];
            var triangles = new int[48];
            for (int i = 0; i < 5; i++)
            {
                float t = i * .25f;
                float half = Mathf.Max(.04f, Mathf.Sin(Mathf.PI * t)) * width;
                var center = new Vector3(.18f * t * t, bow * (t - 3f * t * t), t - .5f);
                points[i * 2] = center + new Vector3(-half, -.12f * half, 0f);
                points[i * 2 + 1] = center + new Vector3(half, .12f * half, 0f);
                if (i == 4) continue;
                int k = i * 12, v = i * 2;
                // Foliage is visible from street level and from rooftops.
                triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
                triangles[k + 6] = v; triangles[k + 7] = v + 1; triangles[k + 8] = v + 2;
                triangles[k + 9] = v + 1; triangles[k + 10] = v + 3; triangles[k + 11] = v + 2;
            }
            // Separate the backs so recalculating normals does not cancel opposing normals.
            var twoSided = new Vector3[20];
            for (int i = 0; i < points.Length; i++) { twoSided[i] = points[i]; twoSided[i + 10] = points[i]; }
            for (int i = 0; i < triangles.Length; i++)
                if (i % 12 >= 6) triangles[i] += points.Length;
            var mesh = new Mesh { name = name, vertices = twoSided, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        internal void Restinga(Vector3 position, int variant) =>
            Restinga(position, variant, variant * 19f, Vector3.one * (.75f + .16f * (variant % 4)));

        internal void Restinga(Vector3 position, int variant, float giro, Vector3 porte)
        {
            if (vegetacaoDeRestinga == null)
                vegetacaoDeRestinga = MalhaDoAtelie("CidadeFlora", "Bromelia");
            if (vegetacaoDeRestinga == null)
            {
                Mesh blade = CriarFolha("Folha de restinga", .42f, .28f);
                var leaves = new CombineInstance[7];
                for (int i = 0; i < leaves.Length; i++)
                {
                    var rotation = Quaternion.Euler(-44f - (i % 3) * 10f, i * 51.4f, 0f);
                    leaves[i] = new CombineInstance
                    {
                        mesh = blade,
                        transform = Matrix4x4.TRS(rotation * Vector3.forward * .35f, rotation,
                            new Vector3(.16f, .52f, .72f + (i % 3) * .12f))
                    };
                }
                vegetacaoDeRestinga = new Mesh { name = "Restinga partilhada" };
                vegetacaoDeRestinga.CombineMeshes(leaves);
                models.Add(vegetacaoDeRestinga);
                Object.Destroy(blade);
            }

            var plant = new GameObject("Restinga");
            plant.transform.SetParent(root, false);
            plant.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, giro, 0f));
            plant.transform.localScale = porte;
            plant.AddComponent<MeshFilter>().sharedMesh = vegetacaoDeRestinga;
            var renderer = plant.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SolidMaterial(variant % 2 == 0 ? new Color(.34f, .46f, .23f)
                : new Color(.42f, .49f, .30f), Finish.Standard);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            decoration.Add(plant);
        }

        internal void PalmDetail(Transform tree, Renderer[] fronds, Vector3 center, float giroDaCopa, float porteDaCopa,
            float inclinacaoDaCopa)
        {
            if (distantPalm == null)
            {
                // Reúne as folhas pelos dois materiais e mantém a silhueta das palmeiras.
                var partes = new[] { new CombineInstance[3], new CombineInstance[2] };
                var economica = MalhaDoAtelie("CidadeFlora", Application.isMobilePlatform ? "PalmaLongeMovel" : "PalmaLonge");
                Matrix4x4 local = Matrix4x4.Translate(-center) * tree.worldToLocalMatrix;
                for (int i = 0; i < fronds.Length; i++)
                    partes[i % 2][i / 2] = new CombineInstance
                    {
                        mesh = economica ?? fronds[i].GetComponent<MeshFilter>().sharedMesh,
                        transform = local * fronds[i].localToWorldMatrix
                    };
                Mesh escura = new(), clara = new();
                escura.CombineMeshes(partes[0]);
                clara.CombineMeshes(partes[1]);
                distantPalm = new Mesh { name = "Shared palm canopy LOD" };
                var copas = new[] { new CombineInstance { mesh = escura }, new CombineInstance { mesh = clara } };
                distantPalm.CombineMeshes(copas, mergeSubMeshes: false, useMatrices: false);
                sombraDaPalma = new Mesh { name = "Contorno estável da palmeira" };
                sombraDaPalma.CombineMeshes(copas, mergeSubMeshes: true, useMatrices: false);
                sombraDaPalma.UploadMeshData(true);
                models.Add(sombraDaPalma);
                Object.Destroy(escura);
                Object.Destroy(clara);
                distantPalm.UploadMeshData(true);
                models.Add(distantPalm);
            }

            var proxy = new GameObject("Palm canopy LOD");
            proxy.transform.SetParent(tree, false);
            proxy.transform.localPosition = center;
            proxy.AddComponent<MeshFilter>().sharedMesh = distantPalm;
            Renderer simple = proxy.AddComponent<MeshRenderer>();
            simple.sharedMaterials = new[] { fronds[0].sharedMaterial, fronds[1].sharedMaterial };
            Transform contornoFixo = null;
            // Uma silhueta fixa no atlas de sombras. Não misturar os recortes
            // estreitos que balançam ao vento nem duplicar sombra na transição.
            if (fronds[0].shadowCastingMode != ShadowCastingMode.Off)
            {
                var contorno = new GameObject("Sombra · copa");
                contorno.transform.SetParent(tree, false);
                contorno.transform.localPosition = center;
                contorno.AddComponent<MeshFilter>().sharedMesh = sombraDaPalma;
                var r = contorno.AddComponent<MeshRenderer>();
                r.sharedMaterial = fronds[0].sharedMaterial;
                r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                contornoFixo = contorno.transform;
            }
            if (giroDaCopa != 0f || porteDaCopa != 1f || inclinacaoDaCopa != 0f)
            {
                // O cache acima sempre guarda a copa neutra. Aplicar a mesma
                // transformação na copa próxima, no LOD e no contorno de sombra.
                var giro = Quaternion.Euler(inclinacaoDaCopa,giroDaCopa,0f);
                Ajustar(proxy.transform);
                if (contornoFixo != null) Ajustar(contornoFixo);
                foreach (var folha in fronds) Ajustar(folha.transform);

                void Ajustar(Transform t)
                {
                    var posicao = center + giro * ((t.localPosition - center) * porteDaCopa);
                    t.SetLocalPositionAndRotation(posicao,giro*t.localRotation);
                    t.localScale *= porteDaCopa;
                }
            }
            simple.shadowCastingMode = ShadowCastingMode.Off;
            ConfigurarLodArvore(tree, fronds, new[] { simple });
            for (int i = 0; i < fronds.Length; i++)
            {
                fronds[i].shadowCastingMode = ShadowCastingMode.Off;
                RegistrarVento(fronds[i].transform, 3.3f + (i & 1) * .45f);
            }
        }

        private static void ConfigurarLodArvore(Transform tree, Renderer[] close, Renderer[] simple)
        {
            bool mobile = Application.isMobilePlatform;
            bool android = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android;
            var group = tree.gameObject.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = false;
            // Fade é fração do intervalo do LOD0, não da altura da copa.
            // O LOD final vai até o corte da câmera: não deixar o tronco sem folhas.
            float inicio = android ? .111f : mobile ? .073f : .056f;
            float mistura = CostaPerfisVisuais.FaixaDeLod(1f, inicio, mobile ? .23f : .36f);
            group.SetLODs(new[] {
                new LOD(inicio, close) { fadeTransitionWidth = mistura },
                new LOD(0f, simple)
            });
            group.RecalculateBounds();
        }

        // Uma cápsula escalada abaixo do diâmetro vira uma esfera. Nas fontes
        // isso criava uma parede invisível de mais de 3 m sobre a lâmina d'água.
        internal void ColisaoCircular(string nome, Vector3 centro, float diametro, float altura)
        {
            if (discoDeColisao == null)
            {
                var dados = CostaPrismaDeColisao.Disco();
                var vertices = new Vector3[dados.Vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    var v = dados.Vertices[i];
                    vertices[i] = new(v.X, v.Y, v.Z);
                }
                discoDeColisao = new Mesh { name = "Colisão circular", vertices = vertices, triangles = dados.Faces };
                models.Add(discoDeColisao);
            }
            Transform obj = new GameObject(nome).transform;
            obj.SetParent(root, false);
            obj.localPosition = centro;
            obj.localScale = new(diametro, altura, diametro);
            MeshCollider corpo = obj.gameObject.AddComponent<MeshCollider>();
            corpo.convex = true;
            corpo.sharedMesh = discoDeColisao;
            if (volumesFixos != null)
                walkableGeometry.Add(new NavMeshBuildSource {
                    shape = NavMeshBuildSourceShape.Mesh, sourceObject = discoDeColisao,
                    transform = obj.localToWorldMatrix, area = AreaBloqueada
                });
        }

        // Adiar a captura até o fim da montagem: a cidade inclina, redimensiona
        // e reposiciona alguns sólidos depois de Box(). Nunca assar objetos móveis.
        internal IEnumerable<float> PrepararColisoes(CostaWorldBuildSlice fatia)
        {
            Physics.SyncTransforms();
            fatia.BeginFrame();
            int total = volumesFixos.Count;
            for (int i = 0; i < total; i++)
            {
                var caixa = volumesFixos[i];
                if (caixa != null && caixa.enabled && !caixa.isTrigger && caixa.gameObject.activeInHierarchy)
                {
                    Transform t = caixa.transform;
                    Vector3 medida = Vector3.Scale(t.lossyScale, caixa.size);
                    medida = new(Mathf.Abs(medida.x), Mathf.Abs(medida.y), Mathf.Abs(medida.z));
                    if (medida.x > 0 && medida.y > 0 && medida.z > 0)
                    {
                        // No último crescimento, não duplicar o vetor se nem todas as
                        // caixas restantes poderiam preencher a capacidade dobrada.
                        int montadas = walkableGeometry.Count;
                        int faltam = total - i;
                        if (montadas > faltam && montadas == walkableGeometry.Capacity)
                            walkableGeometry.Capacity = montadas + faltam;
                        AddNavigationBox(t.TransformPoint(caixa.center), t.rotation, medida);
                    }
                }
                if ((i & 31) == 31 && fatia.Exhausted)
                {
                    yield return (i + 1f) / total;
                    fatia.BeginFrame();
                }
            }
            volumesFixos = null;
        }

        internal AsyncOperation BuildNavigation(NavMeshData data)
        {
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.24f;
            // A área antiga terminava em x=82, antes da marina e da ilha. Sem
            // ligação artificial sobre o mar: as duas superfícies são disjuntas.
            Bounds limites = default;
            limites.SetMinMax(new Vector3(-156f, -20f, -76f),
                new Vector3(CostaArquipelago.Ilha.xMax + 6f, 26f, CostaCity.HighwayEnd + 7f));
            return NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, walkableGeometry, limites);
        }

        internal void AddNavigationBox(Vector3 position, Quaternion rotation, Vector3 size, int area = 0)
        {
            if (volumesFixos == null) return;
            walkableGeometry.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                transform = Matrix4x4.TRS(position, rotation, Vector3.one),
                size = size,
                area = area
            });
        }

        internal void ReleaseNavigationSources()
        {
            walkableGeometry.Clear();
            walkableGeometry.TrimExcess();
        }

        internal HarborCharacter Person(string name, Transform parent, Vector3 position, Color tint, bool usarProtagonista = false)
        {
            var corpo = new HarborCharacter(characterArt ??= new HarborCharacter.Art(), name, parent, position, Surface("Walker", tint, Vector2.one), usarProtagonista);
            MontarFigura(corpo, name, usarProtagonista);
            return corpo;
        }

        internal GameObject[] PoliceUniform(HarborCharacter officer, bool elite = false)
        {
            var farda = FardaDaRonda(officer, elite);
            if (farda != null) return farda;

            // O kit anterior continua disponível se o álbum não estiver íntegro.
            Color navy = new(0.072f, 0.102f, 0.155f);
            Color armor = new(0.14f, 0.18f, 0.225f);
            Color badge = new(0.65f, 0.73f, 0.77f);
            Transform root = officer.Root;
            Transform helmet = Part(root, PrimitiveType.Sphere, "Police helmet", new(0, 1.68f, 0.015f),
                new(0.223f, 0.168f, 0.25f), navy).transform;
            helmet.SetParent(officer.Head, true);
            Transform brim = Part(root, PrimitiveType.Cube, "Police visor", new(0, 1.65f, 0.098f),
                new(0.207f, 0.032f, 0.142f), navy).transform;
            brim.SetParent(officer.Head, true);

            Transform vest = new GameObject("Uniform protective vest").transform;
            vest.SetParent(root, false);
            vest.localPosition = new Vector3(0, 1.27f, 0);
            if (!ExporAtelie(vest, "Oficina", "Uniforme", armor))
            {
                Model(vest, "Front vest", armor, new(0.045f, 0.17f, -0.19f, 0.17f),
                    new(0.14f, 0.169f, -0.174f, 0.155f), new(0.163f, 0.142f, -0.146f, 0.131f));
                Model(vest, "Back vest", armor, new(-0.155f, 0.144f, -0.158f, 0.137f),
                    new(-0.132f, 0.172f, -0.176f, 0.160f), new(-0.040f, 0.155f, -0.178f, 0.163f));
            }
            Part(vest, PrimitiveType.Cube, "Chest badge", new(0.09f, 0.083f, 0.166f), new(0.072f, 0.038f, 0.011f), badge);
            Part(vest, PrimitiveType.Cube, "Reflective back stripe", new(0, 0.058f, -0.158f),
                new(0.249f, 0.043f, 0.009f), badge);
            Part(vest, PrimitiveType.Cube, "Duty radio", new(-0.130f, 0.11f, 0.143f),
                new(0.063f, 0.12f, 0.055f), navy);
            vest.SetParent(officer.Chest, true);
            return new[] { helmet.gameObject, brim.gameObject, vest.gameObject };
        }

        internal GameObject Pack(Transform wearer, Transform chest)
        {
            Color canvas = new(0.21f, 0.23f, 0.19f);
            GameObject pack = new GameObject("Cargo backpack");
            pack.transform.SetParent(wearer, false);
            pack.transform.localPosition = new Vector3(0, 1.13f, -0.17f);
            pack.transform.SetParent(chest, true);
            // Lona fosca e bolso de lona mais clara, sem brilho de plástico.
            // As duas peças existentes usam o microrelevo compartilhado do tecido.
            Part(pack.transform, PrimitiveType.Capsule, "Canvas shell", new(0, 0.02f, -0.04f),
                new(0.32f, 0.25f, 0.21f), canvas,finish:Finish.Tecido);
            Part(pack.transform, PrimitiveType.Cube, "Front pocket", new(0, -0.072f, -0.14f),
                new(0.24f, 0.18f, 0.07f), new Color(0.32f,0.33f,0.25f),finish:Finish.Tecido);
            return pack;
        }

        internal GameObject Case()
        {
            GameObject cargo = Box("Cargo case", Cargo + Vector3.up * 0.39f, new(0.91f, 0.50f, 0.66f), Amber);
            Part(cargo.transform, PrimitiveType.Cube, "Case stripe", new(0, 0.05f, -0.51f),
                new(0.7f, 0.28f, 0.04f), new Color(0.17f, 0.22f, 0.25f));
            return cargo;
        }

        internal Transform WeaponModel(Transform model, int slot, float length, Color body)
        {
            Color metal = new(0.13f, 0.17f, 0.21f);
            float width = slot == 0 ? 0.028f : slot == 1 ? 0.042f : 0.048f;
            Model(model, "Contoured receiver", body,
                new(-0.075f, width * 0.70f, -0.056f, 0.048f),
                new(-0.027f, width, -0.066f, 0.063f),
                new(length * 0.23f, width, -0.055f, 0.062f),
                new(length * 0.50f, width * 0.84f, -0.046f, 0.045f),
                new(length * 0.58f, width * 0.68f, -0.031f, 0.032f));
            Transform grip = Model(model, "Angled grip", metal,
                new(-0.065f, 0.031f, -0.16f, -0.066f), new(-0.031f, 0.039f, -0.18f, -0.039f),
                new(0.031f, 0.036f, -0.163f, -0.037f), new(0.058f, 0.026f, -0.13f, -0.06f));
            grip.localRotation = Quaternion.Euler(13, 0, 0);
            Part(model, PrimitiveType.Cube, "Trigger guard", new(0, -0.085f, 0.097f),
                new(0.055f, 0.025f, 0.13f), metal);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int detail = 0; detail < 5; detail++)
                {
                    Part(model, PrimitiveType.Cube, "Receiver serration", new(side * width, 0.028f, 0.025f + detail * 0.016f),
                        new(0.006f, 0.04f, 0.006f), metal);
                }
            }
            Transform barrel = Part(model, PrimitiveType.Cylinder, "Barrel", new(0, 0.026f, length * 0.70f),
                new(slot == 1 ? 0.095f : 0.064f, length * 0.275f, 0.064f), metal).transform;
            barrel.localRotation = Quaternion.Euler(90, 0, 0);

            if (slot > 0)
            {
                Model(model, "Tapered stock", body, new(-0.34f, 0.039f, -0.081f, 0.056f),
                    new(-0.27f, 0.047f, -0.080f, 0.059f), new(-0.12f, 0.029f, -0.037f, 0.037f),
                    new(-0.04f, 0.040f, -0.037f, 0.041f));
                Part(model, PrimitiveType.Cube, "Pad", new(0, -0.04f, -0.33f),
                    new(0.12f, 0.18f, 0.05f), metal);
            }

            if (slot == 1)
            {
                Part(model, PrimitiveType.Cube, "Reload action", new(0, -.035f, length * .61f),
                    new(.094f, .073f, .19f), body);
                Part(model, PrimitiveType.Cube, "Reload prop", new(-.055f, -.078f, length * .31f),
                    new(.026f, .027f, .092f), new Color(.50f, .20f, .13f)).SetActive(false);
            }
            else
            {
                Vector3 reloadSeat = slot == 0 ? new Vector3(0, -.165f, -.027f)
                    : new Vector3(0, -.13f, length * .32f);
                Part(model, PrimitiveType.Cube, "Reload prop", reloadSeat,
                    slot == 0 ? new Vector3(.05f, .07f, .06f) : new Vector3(.075f, .16f, .105f), metal);
                Part(model, PrimitiveType.Cube, "Reload action",
                    slot == 4 ? new Vector3(.054f, .044f, .105f) : new Vector3(0, .065f, .054f),
                    slot == 4 ? new Vector3(.065f, .027f, .047f) : new Vector3(.047f, .019f, .088f), metal);
            }

            if (slot == 4)
            {
                Part(model, PrimitiveType.Cube, "Scope mount", new(0, 0.09f, 0.20f),
                    new(0.08f, 0.12f, 0.15f), metal);
                Transform scope = Part(model, PrimitiveType.Cylinder, "Scope", new(0, 0.17f, 0.20f),
                    new(0.11f, 0.17f, 0.11f), metal).transform;
                scope.localRotation = Quaternion.Euler(90, 0, 0);
            }

            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(model, false);
            muzzle.localPosition = new Vector3(0, 0.026f, length);
            return muzzle;
        }

        internal Transform WeaponFlash(Transform parent)
        {
            return Part(parent, PrimitiveType.Sphere, "Muzzle flash", Vector3.zero,
                new(0.115f, 0.115f, 0.21f), Amber).transform;
        }

        internal void ReleaseModel(Mesh mesh)
        {
            if (malhasAvulsas.Remove(mesh))
                Object.Destroy(mesh);
        }

        internal void LiberarVeiculoTemporario(CostaVehicle modelo)
        {
            if (modelo == null) return;
            Mirrors?.RetirarVeiculo(modelo);
            modelo.RetirarSuperficieTemporaria(Damage);
            LiberarVeiculoDePrevia(modelo);
        }

        internal void LiberarVeiculoDePrevia(CostaVehicle modelo)
        {
            if (modelo == null || modelo.Root == null) return;
            var raiz = modelo.Root;
            raiz.gameObject.SetActive(false);
            if (malhasAvulsas.Count != 0)
            {
                using var emprestimo = UnityEngine.Pool.ListPool<MeshFilter>.Get(out var filtros);
                raiz.GetComponentsInChildren(true, filtros);
                foreach (var filtro in filtros)
                    if (filtro != null) ReleaseModel(filtro.sharedMesh);
            }
            Object.Destroy(raiz.gameObject);
        }

        internal Material RunningLightMaterial(Material source)
        {
            if (!runningLightMaterials.TryGetValue(source, out Material material))
            {
                // Use the existing emissive asset so the variant is present in player builds.
                var template = ModeloLampadaRua();
                material = new Material(ModeloValido(template) ? template : source);
                material.color = source.color;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                runningLightMaterials.Add(source, material);
            }
            return material;
        }

        internal IEnumerable<float> AnteciparVizinhanca(Vector3 ponto) => exterior.Preparar(ponto);

        internal void AtualizarExterior(Camera vista, Camera segunda, int pressao, bool memoria, float alcanceDetalhes) =>
            exterior.Atualizar(vista, segunda, pressao, memoria, alcanceDetalhes);

        internal void ReleaseMaterials()
        {
            LiberarPacoteUltra();
            LiberarVernizesVeiculares();
            pacoteHd?.Encerrar();
            foreach (Material material in paletaHd.Values)
                Object.Destroy(material);
            paletaHd.Clear();
            RestaurarTexturasDaPista();
            LiberarConsoleEsportivo();
            LiberarLaminaDePiscina();
            LiberarBandeirolas();
            LiberarVisuaisDaOficina();
            LiberarArosDaOficina();
            LiberarPlacaDaEquipe();
            exterior.Liberar();
            Orla.Release();
            atelie.Clear();
            modelosDeRuaValidados.Clear();
            foreach (var malha in malhasAvulsas)
                Object.Destroy(malha);
            malhasAvulsas.Clear();
            modulosMetricos.Clear();
            recortesDaVia.Clear();
            pavimentos.Clear();
            leitosVisuais.Clear();
            Object.Destroy(water);
            Object.Destroy(materialJanelaDistante);
            Object.Destroy(impressaoRua);
            Object.Destroy(wearMaterial);
            Object.Destroy(muralMaterial);
            Object.Destroy(muralTexture);
            streetLights?.Release();
            CostaPbrProcedural.Liberar();
            // Unity já pode ter invalidado o material durante a troca de cena.
            // A inscrição no evento estático, porém, continua viva até removê-la.
            Font.textureRebuilt -= RefreshSignAtlas;
            Object.Destroy(signMaterial);
            Object.Destroy(raisedSignMaterial);
            foreach (Material material in neonMaterials.Values)
                Object.Destroy(material);
            foreach (Material vidro in janelasDoHorizonte)
                Object.Destroy(vidro);
            foreach (Material placa in placasNoturnas)
                Object.Destroy(placa);
            foreach (Material material in runningLightMaterials.Values)
                Object.Destroy(material);
            tintasDeAsa?.LiberarReserva();
            foreach (Material material in palette.Values)
                Object.Destroy(material);
            foreach (Material material in surfaces.Values)
                Object.Destroy(material);
            foreach (Mesh model in models)
                Object.Destroy(model);
        }

        private void Warehouse(int index, string sign, float height, Color color)
        {
            Vector2 center = WarehouseCenters[index];
            float x = center.x;
            float z = center.y;
            const float width = 10.5f;
            const float depth = 8.5f;
            float facade = z - depth / 2;
            Color trim = new(0.20f, 0.23f, 0.24f);
            Box("Flashing", new(x, height + 0.05f, z), new(width + 0.28f, 0.18f, depth + 0.25f), trim);
            // Na câmara fria, CostaCity monta paredes, balcão e duas portas
            // na mesma planta, antes de consolidar o lote e o NavMesh.
            if (index != CostaOrlaPorto.GalpaoFrio)
            {
                Box(sign, new(x, height / 2, z), new(width, height, depth), color, true, "Concrete", new(5.5f, 3), macico: true);
                Box("Foundation", new(x, 0.23f, facade - 0.04f), new(width, 0.46f, 0.11f),
                    new Color(0.53f, 0.56f, 0.52f), false, "Concrete", new(6, 1));
                Box("Loading frame", new(x + 2, 1.4f, facade - 0.052f), new(2.96f, 2.8f, 0.15f), trim);
                Box("Roll-up shutter", new(x + 2, 1.36f, facade - 0.134f), new(2.68f, 2.58f, 0.05f),
                    new Color(0.66f, 0.69f, 0.68f), false, "Steel", new(1, 2));
            }
            Box("Sign backing", new(x - 1.85f, 2.60f, facade - 0.13f), new(4.27f, 0.55f, 0.12f), trim);
            Sign(sign, new(x - 1.85f, 2.60f, facade - 0.201f), 0.11f, new Color(0.79f, 0.77f, 0.67f));
            for (int window = -1; window <= 1; window++)
            {
                float offset = x + window * 2.7f;
                Box("Steel window frame", new(offset, height - 0.80f, facade - 0.08f),
                    new(1.86f, 0.64f, 0.16f), trim);
                for (int pane = -1; pane <= 1; pane++)
                {
                    // A bandeira central mais alta enquadra o vão industrial.
                    bool centroDoVidro = pane == 0;
                    float alturaDoVidro = centroDoVidro ? .53f : .405f;
                    Box("Frosted glass", new(offset + pane * .615f, height - .80f + (alturaDoVidro - .46f) * .5f, facade - .168f),
                        new(centroDoVidro ? .70f : .40f, alturaDoVidro, .025f), new Color(.26f, .34f, .36f));
                }
            }
            for (int pillar = -1; pillar <= 1; pillar += 2)
            {
                Box("Corner reinforcement", new(x + pillar * 4.84f, height / 2, facade - 0.08f),
                    new(0.30f, height - 0.17f, 0.16f), color, false, "Concrete", new(1, 3));
            }
            Box("Roof ventilation", new(x - 2.1f, height + 0.42f, z + 0.8f),
                new(2, 0.66f, 1.55f), trim, false, "Steel", Vector2.one);
        }

        private void Container(Vector3 center, Color color)
        {
            Box("Shipping container", center + Vector3.up * 1.05f, new(2.2f, 2.1f, 4.1f),
                color, true, "Steel", new(3, 1.6f));
            Color rails = color * 0.48f;
            // A emenda vertical e os dois puxadores dão leitura às portas no cais.
            BatchDecoration(center + new Vector3(0, 1.05f, -2.057f), new(.044f, 1.74f, .030f), rails);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Container top rail", center + new Vector3(side * 1.1f, 2.05f, 0), new(0.1f, 0.13f, 4.14f), rails);
                Box("Container base rail", center + new Vector3(side * 1.1f, 0.10f, 0), new(0.1f, 0.12f, 4.14f), rails);
                for (int end = -1; end <= 1; end += 2)
                {
                    Box("Container corner", center + new Vector3(side * 1.06f, 1.05f, end * 2.05f),
                        new(0.12f, 2.08f, 0.11f), rails);
                }
                Box("Door locking bar", center + new Vector3(side * 0.7f, 1.03f, -2.055f),
                    new(0.035f, 1.8f, 0.035f), rails);
                BatchDecoration(center + new Vector3(side * .55f, side < 0 ? .82f : .96f, -2.068f),
                    new(.335f, .063f, .049f), new Color(.24f, .28f, .30f));
            }
        }

        private void DressQuay()
        {
            Color steel = new(0.24f, 0.28f, 0.30f);
            Color crane = new(0.84f, 0.42f, 0.22f);
            for (int i = -2; i <= 2; i++)
            {
                float z = 7.5f * i + 2;
                Box("Lamp column", new(23.3f, 2.7f, z), new(0.10f, 5.4f, 0.10f), steel, true);
                Box("Lamp arm", new(22.7f, 5.37f, z), new(1.29f, 0.12f, 0.10f), steel);
                Box("Lamp head", new(22.06f, 5.31f, z), new(0.34f, 0.11f, 0.22f), steel);
                StreetLampDiffuser(new Vector3(22.06f, 5.25f, z), new Vector3(0.27f, 0.025f, 0.17f));
            }

            Box("Pier beyond the parapet", new(29.5f, -0.30f, 12), new(9.5f, 0.58f, 17),
                new Color(0.68f, 0.68f, 0.63f), true, "Concrete", new(6, 10));
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Crane leg", new(29, 5.8f, 12 + side * 3),
                    new(0.55f, 11.6f, 0.55f), crane, false, "Steel", new(1, 8));
                Box("Crane top beam", new(32, 11.6f, 12 + side * 3),
                    new(13.8f, 0.49f, 0.57f), crane);
                for (int bar = 0; bar < 6; bar++)
                {
                    Transform brace = Box("Crane boom brace", new(26.3f + bar * 2.2f, 12.11f, 12 + side * 3),
                        new(2.65f, 0.12f, 0.11f), steel).transform;
                    brace.localRotation = Quaternion.Euler(0, 0, bar % 2 == 0 ? 24 : -24);
                }
            }
            Box("Crane crossbar", new(29, 11.3f, 12), new(0.59f, 0.59f, 6.4f), crane);
            Box("Crane hoist", new(35, 11.35f, 12), new(1.5f, 0.8f, 6.3f), steel);
            Box("Crane cable", new(35, 8.7f, 12), new(0.04f, 4.85f, 0.04f), steel);
            Box("Crane block", new(35, 6.2f, 12), new(0.26f, 0.42f, 0.26f), crane);

            Sign("CAIS 02", new(23.7f, 1.16f, -7.5f), 0.11f,
                new Color(0.09f, 0.12f, 0.13f), 90);
        }

        internal TextMesh Sign(string caption, Vector3 position, float size, Color color, float yaw = 0, bool raised = false)
        {
            if (signFont == null || signMaterial == null)
            {
                signFont = CostaFonteDaInterface.Fonte();
                Shader signShader = Resources.Load<Shader>("Harbor/CitySign");
                if (signFont == null || signFont.material == null) return null;
                signMaterial = signShader != null && signShader.isSupported
                    ? new Material(signShader) : new Material(signFont.material);
                signMaterial.mainTexture = signFont.material.mainTexture;
                if (Application.isPlaying)
                {
                    Font.textureRebuilt -= RefreshSignAtlas;
                    Font.textureRebuilt += RefreshSignAtlas;
                }
            }
            signFont.RequestCharactersInTexture(caption, 72, FontStyle.Bold);
            RefreshSignAtlas(signFont);
            GameObject plaque = new GameObject(caption);
            plaque.transform.SetParent(root, false);
            plaque.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            TextMesh type = plaque.AddComponent<TextMesh>();
            type.font = signFont;
            type.text = caption;
            type.fontSize = 72;
            type.fontStyle = FontStyle.Bold;
            type.alignment = TextAlignment.Center;
            type.anchor = TextAnchor.MiddleCenter;
            type.characterSize = size * 0.23f;
            type.color = color;
            MeshRenderer renderer = plaque.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = plaque.AddComponent<MeshRenderer>();
            if (raised && raisedSignMaterial == null)
            {
                raisedSignMaterial = new Material(signMaterial) { name = "Letras em relevo" };
                raisedSignMaterial.EnableKeyword("_COSTA_RAISED_SIGN");
            }
            renderer.sharedMaterial = raised ? raisedSignMaterial : signMaterial;
            return type;
        }

        private void RefreshSignAtlas(Font font)
        {
            if (font == null || font != signFont || signMaterial == null || font.material == null)
                return;
            signMaterial.mainTexture = font.material.mainTexture;
            if (raisedSignMaterial != null)
                raisedSignMaterial.mainTexture = signMaterial.mainTexture;
        }

        private void Pad(string name, Vector3 center, Color color)
        {
            Box(name + " pad", center + Vector3.up * 0.023f, new(3.4f, 0.045f, 2.8f),
                new Color(0.18f, 0.24f, 0.27f));
            for (int side = -1; side <= 1; side += 2)
            {
                Box(name + " border", center + new Vector3(side * 1.65f, 0.046f, 0),
                    new(0.1f, 0.04f, 2.8f), color);
                Box(name + " border", center + new Vector3(0, 0.046f, side * 1.35f),
                    new(3.4f, 0.04f, 0.1f), color);
            }
        }

        internal GameObject Box(string name, Vector3 position, Vector3 size, Color color, bool solid = false,
            string surface = null, Vector2 tiling = default, bool bake = true, Finish finish = Finish.Standard, bool macico = false)
        {
            GameObject box = Part(root, PrimitiveType.Cube, name, position, size, color, solid, finish,
                out var renderer, out var collider);
            if (cubeMesh == null)
                cubeMesh = box.GetComponent<MeshFilter>().sharedMesh;
            if (surface != null || name is "Beiral da rua" or "Walkable roof cap")
            {
                var acabamento = AssentarRevestimento(box, name, position, size, color, surface, tiling);
                if (acabamento != null) renderer.sharedMaterial = acabamento;
                if (surface == "Asphalt" || surface == "Steel")
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
            }
            if (solid && surface == "Asphalt")
                Acoustics.AddAsphalt(collider);
            if (solid && (surface == "Steel" || surface == "Asphalt"))
                Damage.MarcarSuperficie(collider, surface == "Steel" ? CostaWorldDamage.Surface.Metal : CostaWorldDamage.Surface.Concrete);
            bool casca = collectingCity && solid && !VidroTransparente(finish) &&
                (surface == "Asphalt" || size.y >= 2.4f && Mathf.Max(size.x, size.z) >= 4.5f);
            if (casca)
                exterior.RegistrarCasca(box, SolidMaterial(color, Finish.Standard), fachada: surface != "Asphalt", macico: macico);
            else if (collectingCity && bake && !VidroTransparente(finish) && Mathf.Max(size.x, size.z) <= RenderCellSize)
                decoration.Add(box);
            if (solid && bake && volumesFixos != null)
                // A pose continua capturada só no fim. Aqui já temos a
                // referência do colisor configurado pelo primitivo.
                volumesFixos.Add(collider as BoxCollider ?? box.GetComponent<BoxCollider>());
            return box;
        }

        internal void MarkFootFloor(GameObject part, CostaAcousticScene.Floor floor) =>
            Acoustics.AddFloor(part.GetComponent<Renderer>().bounds, floor);

        // Mesmas células e materiais da cidade, sem GameObject por tábua/fio/fatia.
        // Apenas malhas opacas e legíveis. Todas as posições continuam no espaço de root.
        private readonly List<(Vector3 Centro, Mesh Forma, Matrix4x4 Mundo, Material Cor)> modulosUrbanos = new();

        // Os arrays do catálogo são imutáveis durante a construção. Só guarda
        // resultados válidos da fase de montagem; módulos tardios mantêm a validação.
        private readonly HashSet<PecaDoAtelie[]> modelosDeRuaValidados = new();

        internal bool MontarNaRua(string album, string nome, Vector3 centro, Color tinta,
            bool inverter = false, Vector3 escala = default)
        {
            if (!album.StartsWith("Cidade", System.StringComparison.Ordinal)) return false;
            var partes = ConsultarAtelie(album, nome);
            if (partes == null || partes.Length == 0) return false;
            if (decorationFinished || !modelosDeRuaValidados.Contains(partes))
            {
                foreach (var p in partes)
                    if (!p.Malha || !p.Malha.isReadable || VidroTransparente(p.Acabamento) || p.Eixo != 0 || p.Pivo != Vector3.zero)
                        return false;
                if (!decorationFinished) modelosDeRuaValidados.Add(partes);
            }
            if (escala == default) escala = Vector3.one;
            var giro = inverter ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            var matriz = decorationFinished ? default : Matrix4x4.TRS(centro, giro, escala);
            foreach (var p in partes)
            {
                var material = SolidMaterial(p.Cor.a == 0 ? tinta : (Color)p.Cor, p.Acabamento);
                if (decorationFinished)
                    MeshDaCidade(nome, p.Malha, centro, escala, giro, material, false);
                else
                    modulosUrbanos.Add((centro, p.Malha, matriz, material));
            }
            return true;
        }

        internal void BatchDecoration(Vector3 position, Vector3 size, Color color, Finish finish = Finish.Standard, bool fine = false)
        {
            var reflections = finish == Finish.Standard ? ReflectionProbeUsage.BlendProbes : ReflectionProbeUsage.BlendProbesAndSkybox;
            Material material = SolidMaterial(color, finish);
            // Após FinishDecoration a fila nunca é descarregada de novo: cria o cubo na hora.
            if (decorationFinished)
                CriarDetalheTardio(position, size, material, reflections);
            else
                cubeDetails.Add((position, size, material, reflections, fine));
        }

        private void RegistrarVento(Transform part, float strength)
        {
            Vector3 position = part.position;
            float phase = Mathf.Repeat(position.x * 1.27f + position.z * 2.03f, 6.283185f);
            // As folhas, bandeiras e placas são montadas em estruturas fixas.
            rondaDoVento.Inserir(position.x, position.z);
            cityWind.Add((part, position, part.localRotation, strength, phase,
                CostaAderecosVivos.DerivaDoVento(position),false,default));
        }

        private void RecolherDoVento(int indice)
        {
            var item = cityWind[indice];
            if (!item.EmMovimento) return;
            if (item.Part != null) item.Part.localRotation = item.Base;
            item.EmMovimento = false;
            cityWind[indice] = item;
        }

        internal void AtualizarVentoDaCidade(Vector3 observer, bool title, Vector3? segundo = null)
        {
            float tick = Time.unscaledTime;
            if ((!title && Time.timeScale == 0f) || tick < proximoVentoDaCidade ||
                !float.IsFinite(observer.x) || !float.IsFinite(observer.y) || !float.IsFinite(observer.z)) return;
            bool mobile = Application.isMobilePlatform;
            proximoVentoDaCidade = tick + (mobile ? .029f : .022f);
            float now = title ? tick : Time.time;
            float faseLenta = now * .53f, faseRapida = now * 1.34f, faseVibracao = now * 3.23f;
            float gust = 1f + 1.6f * ventoDaOrla;
            if(!observadorDoVentoValido||!observadorDoVento.Equals(observer)||
                !System.Nullable.Equals(segundaVistaDoVento,segundo))
            {
                observadorDoVentoValido=true;observadorDoVento=observer;
                segundaVistaDoVento=segundo;revisaoDoEnvelopeDoVento++;
            }
            rondaDoVento.Atualizar(observer.x, observer.z, segundo?.x, segundo?.z);
            for (int i = 0; i < rondaDoVento.Saidas; ++i)
                RecolherDoVento(rondaDoVento.IndiceQueSaiu(i));
            int batch = mobile ? 144 : 240, count = rondaDoVento.Candidatos;
            for (int i = 0; i < batch && i < count; ++i)
            {
                int indice = rondaDoVento.Proximo();
                var item = cityWind[indice];
                // O pivô e as coordenadas dos observadores são a chave exata.
                // A fase temporal/rajada continua sendo calculada por quadro.
                if(!item.Envelope.Ler(revisaoDoEnvelopeDoVento,out bool fora,out float fade))
                {
                    Vector3 p=item.Ponto;
                    float dist2=(p-observer).sqrMagnitude;
                    if(segundo.HasValue)dist2=Mathf.Min(dist2,(p-segundo.Value).sqrMagnitude);
                    fora=dist2>=CostaRondaDoVento.Raio*CostaRondaDoVento.Raio;
                    fade=fora?0f:dist2<=28f*28f?1f:
                        1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(28f*28f,48f*48f,dist2));
                    item.Envelope.Gravar(revisaoDoEnvelopeDoVento,fora,fade);
                    cityWind[indice]=item;
                }
                if(fora){RecolherDoVento(indice);continue;}
                if(item.Part==null)continue;
                if(!item.EmMovimento){item.EmMovimento=true;cityWind[indice]=item;}
                float wind = gust * fade * item.Strength * (.76f * CostaAderecosVivos.CampoDeVento(item.Deriva, faseLenta, faseRapida) +
                    .24f * Mathf.Sin(faseVibracao + item.Phase));
                item.Part.localRotation = item.Base * Quaternion.Euler(wind, wind * .32f, wind * .58f);
            }
        }

        private Texture2D tramaDasBandeirolas;
        private readonly Dictionary<Color,Material> paletaDeBandeirolas=new();
        private Material MaterialDaBandeirola(Color cor)
        {
            if(paletaDeBandeirolas.TryGetValue(cor,out Material pronto))return pronto;
            Material baseTecido=SolidMaterial(cor,Finish.Tecido);
            if(!baseTecido.HasProperty("_BaseColorMap")&&!baseTecido.HasProperty("_BaseMap")&&!baseTecido.HasProperty("_MainTex"))return baseTecido;
            if(tramaDasBandeirolas==null)
            {
                const int lado=32;
                tramaDasBandeirolas=new Texture2D(lado,lado,TextureFormat.RGBA32,true)
                {
                    name="Bandeirola · trama tingida",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear
                };
                var tex=tramaDasBandeirolas.GetPixelData<Color32>(0).AsSpan();
                for(int y=0;y<lado;y++)
                for(int x=0;x<lado;x++)
                {
                    byte c=(byte)Mathf.RoundToInt(CostaClimaVisual.TramaDaBandeirola((x+.5f)/lado,(y+.5f)/lado)*255f);
                    tex[y*lado+x]=new Color32(c,c,c,255);
                }
                tramaDasBandeirolas.Apply(true,true);
            }
            pronto=NovaSuperficie(baseTecido);
            // Preserva a repetição do normal e o acabamento fosco originais.
            DefinirMapaBase(pronto,tramaDasBandeirolas);
            pronto.name="Lona tingida · bandeirola";
            paletaDeBandeirolas.Add(cor,pronto);
            return pronto;
        }

        private void LiberarBandeirolas()
        {
            foreach(Material m in paletaDeBandeirolas.Values)Object.Destroy(m);
            paletaDeBandeirolas.Clear();
            Object.Destroy(tramaDasBandeirolas);
            tramaDasBandeirolas=null;
        }

        internal void FaixaDeTecido(Vector3 top, Color canvas)
        {
            BatchDecoration(top + Vector3.down * .96f, new(.085f,1.98f,.085f), new(.23f,.25f,.24f), Finish.Metal);
            BatchDecoration(top + Vector3.right * .43f, new(.87f,.047f,.047f), new(.23f,.25f,.24f), Finish.Metal);
            // Hinge at the rod so the cloth swings without pulling the support mesh.
            var hinge = new GameObject("Eixo da bandeirola").transform;
            hinge.SetParent(root, false);
            hinge.localPosition = top + Vector3.right * .45f;
            var lona=Part(hinge,PrimitiveType.Cube,"Bandeirola de lona",new(0f,-.23f,0f),
                new(.79f,.45f,.028f),canvas,finish:Finish.Tecido).GetComponent<MeshRenderer>();
            lona.sharedMaterial=MaterialDaBandeirola(canvas);
            lona.shadowCastingMode=ShadowCastingMode.Off;
            RegistrarVento(hinge, 5.7f);
        }

        private GameObject MeshDaCidade(string name, Mesh mesh, Vector3 position, Vector3 scale, Quaternion rotation, Material material,
            bool staticDetail = true)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root, false);
            obj.transform.SetLocalPositionAndRotation(position, rotation);
            obj.transform.localScale = scale;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (collectingCity && staticDetail) decoration.Add(obj);
            return obj;
        }

        private void CriarDetalheTardio(Vector3 position, Vector3 size, Material material, ReflectionProbeUsage reflections)
        {
            if (cubeMesh == null)
            {
                GameObject modelo = Part(root, PrimitiveType.Cube, "Detalhe tardio", position, size, Color.white);
                cubeMesh = modelo.GetComponent<MeshFilter>().sharedMesh;
                Renderer rendererModelo = modelo.GetComponent<Renderer>();
                rendererModelo.sharedMaterial = material;
                rendererModelo.reflectionProbeUsage = reflections;
                return;
            }
            var detalhe = new GameObject("Detalhe tardio");
            detalhe.transform.SetParent(root, false);
            detalhe.transform.localPosition = position;
            detalhe.transform.localScale = size;
            detalhe.AddComponent<MeshFilter>().sharedMesh = cubeMesh;
            var renderer = detalhe.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.reflectionProbeUsage = reflections;
        }

        internal void BancoDaPraca(Vector3 position, Color trim)
        {
            if (bancoRegua == null)
            {
                bancoRegua = CostaMesh.Loft("Régua boleada de madeira",
                    new(-1.48f, .053f, -.027f, .025f), new(-1.40f,.066f,-.036f,.036f),
                    new(1.40f,.066f,-.036f,.036f), new(1.48f,.053f,-.027f,.025f));
                models.Add(bancoRegua);
            }
            ImprimirRua(Marca.Contato, position + Vector3.up * .08f, 3.95f, 1.39f);
            var obstacle = new GameObject("Plaza bench");
            obstacle.transform.SetParent(root, false);
            obstacle.transform.localPosition = position + Vector3.up * .36f;
            obstacle.AddComponent<BoxCollider>().size = new(3f, .72f, 1f);
            AddNavigationBox(obstacle.transform.position, obstacle.transform.rotation, new(3f,.72f,1f), AreaBloqueada);
            Color cast = Color.Lerp(trim, new Color(.16f,.19f,.19f), .76f);
            Color seat = new(.56f,.35f,.22f);
            for (int leg = -1; leg <= 1; leg += 2)
            {
                BatchDecoration(position + new Vector3(leg*1.06f,.20f,0), new(.11f,.39f,.48f),cast,Finish.Metal);
                BatchDecoration(position + new Vector3(leg*1.06f,.05f,0), new(.20f,.075f,.54f),cast,Finish.Metal);
                BatchDecoration(position + new Vector3(leg*1.06f,.58f,.26f), new(.083f,.49f,.082f),cast,Finish.Metal);
            }
            var flat = Quaternion.Euler(0,90,0);
            var upright = flat * Quaternion.Euler(0,0,77f);
            Material madeira = Surface("CaisMadeira", Color.Lerp(Color.white, seat, .31f), Vector2.one);
            for (int i = 0; i < 4; i++)
                MeshDaCidade("Banco • assento chanfrado", bancoRegua, position + new Vector3(0,.40f,-.235f + i*.143f),
                    Vector3.one, flat, madeira);
            for (int i = 0; i < 3; i++)
                MeshDaCidade("Banco • encosto chanfrado", bancoRegua, position + new Vector3(0,.56f+i*.14f,.27f+i*.024f),
                    Vector3.one, upright, madeira);
        }

        internal void FonteDaPraca(Vector3 point, Color stone, Color glaze)
        {
            if (fonteBacia == null)
            {
                fonteBacia = CostaMesh.PerfilCircular("Fonte da maré • bacia", 28,
                    new(3.23f, .01f), new(3.34f, .07f), new(3.34f, .14f), new(3.22f, .19f),
                    new(3.19f, .41f), new(3.32f, .47f), new(3.35f, .53f), new(3.32f, .57f),
                    new(3.12f, .57f), new(3.065f, .52f), new(3.06f, .46f));
                fonteFriso = CostaMesh.PerfilCircular("Fonte da maré • friso esmaltado", 28,
                    new(3.221f, .24f), new(3.206f, .35f));
                fontePedestal = CostaMesh.PerfilCircular("Fonte da maré • pedestal", 20,
                    new(.45f, .52f), new(.46f, .59f), new(.37f, .64f), new(.26f, .73f),
                    new(.19f, 1.01f), new(.27f, 1.11f), new(.53f, 1.21f), new(.54f, 1.26f),
                    new(.49f, 1.31f), new(.42f, 1.31f), new(.38f, 1.26f), new(.08f, 1.24f));
                fonteCoroa = CostaMesh.PerfilCircular("Fonte da maré • coroa de bronze", 12,
                    new(.11f, 1.24f), new(.10f, 1.30f), new(.145f, 1.34f), new(.12f, 1.38f),
                    new(.042f, 1.38f), new(.031f, 1.36f));
                models.AddRange(new[] { fonteBacia, fonteFriso, fontePedestal, fonteCoroa });
            }
            Material limestone = Surface("Concrete", stone, new Vector2(14f, 1f));
            MeshDaCidade("Fonte • bacia de pedra lavrada", fonteBacia, point, Vector3.one, Quaternion.identity, limestone);
            MeshDaCidade("Fonte • friso de cerâmica", fonteFriso, point, Vector3.one, Quaternion.identity,
                SolidMaterial(glaze, Finish.Glass));
            MeshDaCidade("Fonte • pedestal esculpido", fontePedestal, point, Vector3.one, Quaternion.identity, limestone);
            MeshDaCidade("Fonte • bico de bronze", fonteCoroa, point, Vector3.one, Quaternion.identity,
                SolidMaterial(new(.50f, .34f, .17f), Finish.Metal));
        }

        internal void ToldoDaFachada(Vector3 front, float width, Color canvas, int listras = 1)
        {
            if (toldoPerfil == null)
            {
                toldoPerfil = CostaMesh.Loft("Perfil costeiro de toldo",
                    new(-1.04f, .484f,-.244f,-.196f), new(-.96f,.5f,-.114f,-.061f),
                    new(-.65f,.5f,-.015f,.04f), new(-.29f,.5f,.123f,.177f), new(.035f,.5f,.234f,.29f));
                models.Add(toldoPerfil);
            }
            MarcarAbrigo(front + new Vector3(0, -.014f, -.5f), width, 1.03f);
            if (listras == 1)
            {
                MeshDaCidade("Toldo inclinado • lona com aba", toldoPerfil, front, new(width,1,1), Quaternion.identity,
                    SolidMaterial(canvas, Finish.Tecido));
                return;
            }
            float faixa = width / listras;
            Color creme = Color.Lerp(new Color(.93f,.82f,.61f), canvas, .22f);
            for (int i=0;i<listras;i++)
            {
                Vector3 ponto = front + Vector3.right*((i+.5f)*faixa-width*.5f);
                // O mesmo perfil têxtil, agrupado em até dois materiais por célula.
                modulosUrbanos.Add((ponto, toldoPerfil, Matrix4x4.TRS(ponto,Quaternion.identity,new(faixa,1f,1f)),
                    SolidMaterial(i%2==0 ? canvas : creme, Finish.Tecido)));
            }
        }

        internal static int PerfilVidro(int x, int y, int z, bool vitrine)
        {
            if (vitrine) return 2;
            unchecked
            {
                uint seed = (uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u;
                seed ^= seed >> 16;
                seed *= 0x7feb352du;
                seed ^= seed >> 15;
                int moradia = (int)(seed & 7u);
                int agenda = (int)((seed >> 8) % 3u);
                return moradia + agenda * 8;
            }
        }

        internal void JanelaDistante(Vector3 position, Vector2 size, Color fallback, int perfilComercial = -1)
        {
            if (!carregouJanelaDistante)
            {
                carregouJanelaDistante = true;
                Shader window = Resources.Load<Shader>("Harbor/CostaJanelaDistante");
                if (window != null && window.isSupported)
                {
                    materialJanelaDistante = new Material(window);
                    var atlas = Resources.Load<Texture2D>("Harbor/CostaVitrines");
                    if (atlas != null)
                    {
                        materialJanelaDistante.SetTexture("_CostaVitrines", atlas);
                        materialJanelaDistante.SetFloat("_CostaVitrinesDisponiveis", 1f);
                    }
                    var moradias = Resources.Load<Texture2D>("Harbor/CostaMoradias");
                    if (moradias != null)
                    {
                        materialJanelaDistante.SetTexture("_CostaMoradias", moradias);
                        materialJanelaDistante.SetFloat("_CostaMoradiasDisponiveis", 1f);
                    }
                }
            }
            if (materialJanelaDistante == null)
            {
                BatchDecoration(position, new Vector3(size.x, size.y, .029f), fallback, finish: Finish.Glass);
                return;
            }
            int variante = perfilComercial >= 0 ? PerfisDeMoradia + Mathf.Clamp(perfilComercial, 0, 2) :
                PerfilVidro(Mathf.RoundToInt(position.x * 4f), Mathf.RoundToInt(position.y * 4f),
                    Mathf.RoundToInt(position.z * 4f), false);
            Mesh malhaJanelaDistante = vidrosDoBairro[variante];
            if (malhaJanelaDistante == null)
            {
                malhaJanelaDistante = new Mesh
                {
                    name = "Fachada com profundidade virtual",
                    vertices = new Vector3[] { new(-.5f,-.5f,0), new(-.5f,.5f,0), new(.5f,.5f,0), new(.5f,-.5f,0) },
                    uv = new Vector2[] { new(0,0), new(0,1), new(1,1), new(1,0) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                Vector2 controle = variante < PerfisDeMoradia ? new(variante, 0f) : new(0f, variante - PerfisDeMoradia + 1f);
                malhaJanelaDistante.uv2 = new[] { controle, controle, controle, controle };
                vidrosDoBairro[variante] = malhaJanelaDistante;
                malhaJanelaDistante.RecalculateNormals();
                models.Add(malhaJanelaDistante);
            }
            var windowObject = new GameObject("Janela de fachada");
            windowObject.transform.SetParent(root, false);
            windowObject.transform.localPosition = position;
            windowObject.transform.localScale = new Vector3(size.x, size.y, 1);
            windowObject.AddComponent<MeshFilter>().sharedMesh = malhaJanelaDistante;
            var renderer = windowObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = materialJanelaDistante;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            decoration.Add(windowObject);
        }

        internal void LetreiroComercial(Vector3 posicao, Vector3 tamanho, Color cor, int regiao)
        {
            if (!procurouShaderDoLetreiro)
            {
                procurouShaderDoLetreiro = true;
                shaderDoLetreiro = Resources.Load<Shader>("Harbor/CostaLetreiroNoturno");
            }
            if (shaderDoLetreiro == null || !shaderDoLetreiro.isSupported)
            {
                BatchDecoration(posicao, tamanho, cor);
                return;
            }
            int estilo = Mathf.Clamp(regiao + 1, 0, placasNoturnas.Length - 1);
            Material placa = placasNoturnas[estilo];
            if (placa == null)
            {
                Color luz = estilo switch
                {
                    0 => new(.99f,.71f,.38f), // Santa Luz, lâmpada âmbar
                    1 => new(.93f,.77f,.53f), // Calado, creme
                    2 => new(.44f,.85f,.98f), // Vértice, luz fria
                    _ => new(.97f,.48f,.78f) // Costa Rosa, assinatura magenta
                };
                placa = placasNoturnas[estilo] = new Material(shaderDoLetreiro)
                    { name = "Letreiro comercial por região", color = cor };
                placa.SetColor("_CostaLuzLetreiro", luz);
            }
            // A placa substitui o painel diurno sem adicionar geometria nem
            // iluminação em tempo real. Bate com o mesmo lote de decoração.
            if (decorationFinished)
                CriarDetalheTardio(posicao, tamanho, placa, ReflectionProbeUsage.Off);
            else
                cubeDetails.Add((posicao, tamanho, placa, ReflectionProbeUsage.Off, false));
        }

        internal void NeonTrim(Vector3 position, Vector3 size, Color glow)
        {
            Material material = MaterialNeon(glow);
            // Após FinishDecoration a fila nunca é descarregada de novo: cria o cubo na hora.
            if (decorationFinished)
                CriarDetalheTardio(position, size, material, ReflectionProbeUsage.Off);
            else
                cubeDetails.Add((position, size, material, ReflectionProbeUsage.Off, false));
        }

        // O dono dos materiais é o catálogo da cena, inclusive nos eventos
        // temporários. Nunca obter Renderer.material (instância privada) no carro.
        internal Material MaterialDeCena(Color cor) => SolidMaterial(cor, Finish.Standard);

        private static bool ModeloValido(Material modelo) =>
            modelo != null && modelo.shader != null && modelo.shader.isSupported;

        private Material NovaSuperficie(Material modelo)
        {
            if (ModeloValido(modelo)) return new Material(modelo);
            return ModeloValido(surfaceTemplate) ? new Material(surfaceTemplate) : new Material(shader);
        }

        private static void DefinirMapaBase(Material material, Texture textura, Vector2? escala = null)
        {
            if (material == null) return;
            if (material.HasProperty("_BaseColorMap"))
            {
                material.SetTexture("_BaseColorMap", textura);
                if (escala.HasValue) material.SetTextureScale("_BaseColorMap", escala.Value);
            }
            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", textura);
                if (escala.HasValue) material.SetTextureScale("_BaseMap", escala.Value);
            }
            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", textura);
                if (escala.HasValue) material.SetTextureScale("_MainTex", escala.Value);
            }
        }

        private static void DefinirEscalaNormal(Material material, float escala)
        {
            if (material == null) return;
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", escala);
            if (material.HasProperty("_NormalScale")) material.SetFloat("_NormalScale", escala);
        }

        private static void DefinirNormal(Material material, Texture textura, float escala)
        {
            if (material == null) return;
            if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", textura);
            if (material.HasProperty("_NormalMap")) material.SetTexture("_NormalMap", textura);
            DefinirEscalaNormal(material, escala);
        }

        internal Material MaterialNeon(Color glow)
        {
            if (!neonMaterials.TryGetValue(glow, out Material material))
            {
                var template = ModeloLampadaRua();
                material = NovaSuperficie(template);
                material.name = "Tropical neon trim";
                material.color = glow;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", glow * 2.1f);
                if (CostaHdrpRayTracing.HdrpAtivo)
                {
                    if (material.HasProperty("_UseEmissiveIntensity"))
                        material.SetFloat("_UseEmissiveIntensity", 1f);
                    if (material.HasProperty("_EmissiveIntensity"))
                        material.SetFloat("_EmissiveIntensity", 28f);
                    if (material.HasProperty("_EmissiveColorLDR"))
                        material.SetColor("_EmissiveColorLDR", glow);
                    if (material.HasProperty("_EmissiveColor"))
                        material.SetColor("_EmissiveColor", glow * 28f);
                }
                else if (material.HasProperty("_EmissiveColor"))
                {
                    material.SetColor("_EmissiveColor", glow * 2.1f);
                }
                neonMaterials.Add(glow, material);
            }
            return material;
        }

        private Material ModeloLampadaRua()
        {
            if (!carregouModeloLampadaRua)
            {
                carregouModeloLampadaRua = true;
                modeloLampadaRua = Resources.Load<Material>("Harbor/StreetLamp");
            }
            return modeloLampadaRua;
        }

        private Material ModeloUltra()
        {
            if (!carregouMaterialUltra)
            {
                carregouMaterialUltra = true;
                detailTemplate = Resources.Load<Material>("Harbor/HarborSurfaceResponseUltra");
            }
            return detailTemplate;
        }

        private Shader ModeloVidroCosteiro()
        {
            if (!carregouVidroCosteiro)
            {
                carregouVidroCosteiro = true;
                vidroCosteiro = Resources.Load<Shader>("Harbor/CoastalAutoGlass");
            }
            return vidroCosteiro;
        }

        internal void Mural(int design, Vector3 position, Vector2 size, float yaw = 0f)
        {
            design = ((design % 4) + 4) % 4;
            if (muralMaterial == null)
            {
                muralTexture = CreateMuralAtlas();
                muralMaterial = NovaSuperficie(surfaceTemplate);
                muralMaterial.name = "Brazilian street mural atlas";
                muralMaterial.color = Color.white;
                DefinirMapaBase(muralMaterial, muralTexture);
                muralMaterial.SetFloat("_Smoothness", 0.14f);
            }
            if (muralMeshes[design] == null)
            {
                float u = (design % 2) * 0.5f;
                float v = (1 - design / 2) * 0.5f;
                var mesh = new Mesh
                {
                    name = "Street mural quad " + design,
                    vertices = new Vector3[] { new(-0.5f, -0.5f, 0), new(-0.5f, 0.5f, 0), new(0.5f, 0.5f, 0), new(0.5f, -0.5f, 0) },
                    uv = new Vector2[] { new(u, v), new(u, v + 0.5f), new(u + 0.5f, v + 0.5f), new(u + 0.5f, v) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                mesh.RecalculateNormals();
                muralMeshes[design] = mesh;
                models.Add(mesh);
            }
            GameObject plaque = new GameObject("Street art mural");
            plaque.transform.SetParent(root, false);
            plaque.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            plaque.transform.localScale = new Vector3(size.x, size.y, 1f);
            plaque.AddComponent<MeshFilter>().sharedMesh = muralMeshes[design];
            MeshRenderer renderer = plaque.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = muralMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            decoration.Add(plaque);
        }

        private static Texture2D CreateMuralAtlas()
        {
            const int size = 256;
            const int half = size / 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Tropical mural atlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            // Pintar só o mip base RGBA32, antes de Apply gerar os demais e liberar a vista.
            var pixels = tex.GetPixelData<Color32>(0).AsSpan();

            for (int y = 0; y < size; y++)
            {
                int tileY = y < half ? 1 : 0;
                float ly = (y % half) / (float)half;
                for (int x = 0; x < size; x++)
                {
                    int tileX = x < half ? 0 : 1;
                    float lx = (x % half) / (float)half;
                    int tile = tileY * 2 + tileX;
                    Color c;
                    if (tile == 0)
                    {
                        // Tropical sunset + turquoise waves + palm silhouette
                        c = Color.Lerp(new Color(0.95f, 0.50f, 0.34f), new Color(0.32f, 0.24f, 0.56f), ly);
                        float sunDist = Vector2.Distance(new Vector2(lx, ly), new Vector2(0.55f, 0.62f));
                        if (sunDist < 0.22f)
                            c = Color.Lerp(new Color(0.98f, 0.84f, 0.36f), new Color(0.96f, 0.48f, 0.30f), sunDist / 0.22f);
                        float wave = 0.28f + 0.055f * Mathf.Sin(lx * 18f);
                        if (ly < wave)
                            c = ly < wave - 0.06f ? new Color(0.06f, 0.42f, 0.54f) : new Color(0.14f, 0.72f, 0.74f);
                        if (Mathf.Abs(lx - (0.20f + ly * 0.08f)) < 0.025f && ly < 0.78f)
                            c = new Color(0.12f, 0.14f, 0.18f);
                    }
                    else if (tile == 1)
                    {
                        // Geometric tropical foliage & arara color blocks
                        float diag = lx * 1.15f + ly * 0.85f;
                        c = diag < 0.65f ? new Color(0.15f, 0.56f, 0.44f)
                            : diag < 1.10f ? new Color(0.94f, 0.76f, 0.24f)
                            : diag < 1.50f ? new Color(0.18f, 0.46f, 0.76f)
                            : new Color(0.88f, 0.36f, 0.32f);
                        float leaf = Mathf.Sin((lx * 9f + ly * 5f)) * Mathf.Cos((ly * 8f - lx * 4f));
                        if (leaf > 0.48f)
                            c = Color.Lerp(c, new Color(0.96f, 0.92f, 0.80f), 0.55f);
                    }
                    else if (tile == 2)
                    {
                        // Urban Costa Rosa/Rio diagonal street art with bold rings
                        c = new Color(0.14f, 0.16f, 0.22f);
                        float stripe = Mathf.Repeat(lx * 3.5f - ly * 2.2f, 1f);
                        if (stripe < 0.24f) c = new Color(0.92f, 0.34f, 0.56f);
                        else if (stripe < 0.48f) c = new Color(0.16f, 0.76f, 0.78f);
                        else if (stripe < 0.66f) c = new Color(0.96f, 0.72f, 0.26f);
                        float ring = Mathf.Abs(Vector2.Distance(new Vector2(lx, ly), new Vector2(0.5f, 0.5f)) - 0.28f);
                        if (ring < 0.045f)
                            c = new Color(0.96f, 0.94f, 0.88f);
                    }
                    else
                    {
                        // Coastal azulejo & terracotta mosaic
                        float gx = Mathf.Repeat(lx * 4f, 1f) - 0.5f;
                        float gy = Mathf.Repeat(ly * 4f, 1f) - 0.5f;
                        float diamond = Mathf.Abs(gx) + Mathf.Abs(gy);
                        c = diamond < 0.22f ? new Color(0.92f, 0.68f, 0.28f)
                            : diamond < 0.42f ? new Color(0.12f, 0.52f, 0.68f)
                            : diamond < 0.58f ? new Color(0.92f, 0.89f, 0.82f)
                            : new Color(0.80f, 0.42f, 0.32f);
                    }
                    // Subtle plaster grain & dark border frame
                    float edge = Mathf.Min(Mathf.Min(lx, 1f - lx), Mathf.Min(ly, 1f - ly));
                    if (edge < 0.03f)
                        c *= 0.42f;
                    float grain = (((x * 37 + y * 17) & 15) / 15f - 0.5f) * 0.045f;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(c.r + grain),
                        Mathf.Clamp01(c.g + grain),
                        Mathf.Clamp01(c.b + grain), 1f);
                }
            }
            tex.Apply(true, true);
            return tex;
        }

        internal void CarenagemDoPoste(Transform parent, Vector3 direction, Color color)
        {
            if (luminariaLitoranea == null)
            {
                luminariaLitoranea = CostaMesh.Loft("Luminária da orla • carenagem",
                    new(-.044f, .071f, -.092f, .058f), new(.17f, .09f, -.078f, .099f),
                    new(.33f, .183f, -.081f, .120f), new(.52f, .221f, -.083f, .133f),
                    new(.94f, .218f, -.081f, .085f), new(1.115f, .126f, -.075f, .022f));
                models.Add(luminariaLitoranea);
            }
            var shell = new GameObject("Luminária • liga pintada");
            shell.transform.SetParent(parent, false);
            shell.transform.SetLocalPositionAndRotation(Vector3.up * 4.66f,
                Quaternion.LookRotation(direction, Vector3.up));
            shell.AddComponent<MeshFilter>().sharedMesh = luminariaLitoranea;
            var renderer = shell.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SolidMaterial(color, Finish.Paint);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        internal void StreetLampDiffuser(Vector3 position, Vector3 size, CostaKnockdownProp poste = null)
        {
            streetLights ??= new HarborStreetLights(root, shader);
            GameObject part = Box("Street lamp diffuser", position, size, Color.gray, bake: poste == null);
            var lente = part.GetComponent<MeshRenderer>();
            lente.sharedMaterial = streetLights.Add(part.transform.position - Vector3.up * .08f, out int id);
            if (poste != null)
            {
                poste.LigarPoste(streetLights, id, lente);
                streetLights.Lotes.Registrar(poste, id);
            }
        }

        internal CostaLotesDePostes LotesDePostes => streetLights?.Lotes;

        internal void UpdateStreetLights(float night, Vector3 view, int budget, bool sombrasDePoste, Vector3? vista2 = null)
        {
            streetLights?.Update(night, view, budget, sombrasDePoste, vista2);
            AjustarPadaria(night);
        }

        internal void Wear(int design, Vector3 position, Vector2 size, Quaternion rotation)
        {
            // Mantém a sinalização pintada e as marcas maiores. Evita a camada repetida de desgaste fino.
            if (CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android && design == 0)
                return;
            if (wearMaterial == null)
            {
                if (!carregouWearDecal)
                {
                    carregouWearDecal = true;
                    Material decal = Resources.Load<Material>("Harbor/WearDecal");
                    if (decal != null)
                        wearMaterial = new Material(decal);
                }
                if (wearMaterial == null)
                    return;
            }

            if (wearMeshes[design] == null)
            {
                float x = (design % 2) * 0.5f;
                float y = (1 - design / 2) * 0.5f;
                var mesh = new Mesh
                {
                    name = "Street wear atlas quad",
                    vertices = new Vector3[] { new(-0.5f,-0.5f,0), new(-0.5f,0.5f,0), new(0.5f,0.5f,0), new(0.5f,-0.5f,0) },
                    uv = new Vector2[] { new(x,y), new(x,y+0.5f), new(x+0.5f,y+0.5f), new(x+0.5f,y) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                mesh.RecalculateNormals();
                wearMeshes[design] = mesh;
                models.Add(mesh);
            }

            GameObject patch = new GameObject("Street surface wear");
            patch.transform.SetParent(root, false);
            patch.transform.SetLocalPositionAndRotation(position, rotation);
            patch.transform.localScale = new Vector3(size.x, size.y, 1);
            patch.AddComponent<MeshFilter>().sharedMesh = wearMeshes[design];
            MeshRenderer renderer = patch.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = wearMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            decoration.Add(patch);
        }

        internal IEnumerable<float> FinishDecoration()
        {
            collectingCity = false;
            decorationFinished = true;
            modelosDeRuaValidados.Clear();
            LotesDePostes?.Finalizar();
            var groups = new Dictionary<(Vector2Int Cell, Material Material, ShadowCastingMode Shadow, bool ReceiveShadows,
                ReflectionProbeUsage Reflections, LightProbeUsage LightProbes, bool Fine), CostaLotesDeCenario.Grupo>();
            var pecas = new CostaLotesDeCenario();
            int total = decoration.Count + cubeDetails.Count + modulosUrbanos.Count;
            int processed = 0;
            double deadline = Time.realtimeSinceStartupAsDouble + .004;
            foreach (GameObject part in decoration)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline)
                {
                    yield return .36f * processed / total;
                    deadline = Time.realtimeSinceStartupAsDouble + .004;
                }
                processed++;
                if (!part.activeSelf) continue;
                var transform = part.transform;
                if (transform.parent != root || transform.childCount != 0 ||
                    !part.TryGetComponent(out MeshRenderer renderer) || renderer.HasPropertyBlock() ||
                    !part.TryGetComponent(out MeshFilter filtro) || filtro.sharedMesh == null || !filtro.sharedMesh.isReadable)
                    continue;
                Material material = renderer.sharedMaterial;
                if (material == null || material != wearMaterial && material != impressaoRua && material.renderQueue >= (int)RenderQueue.Transparent)
                    continue;
                // Em cada peça da decoração, o centro e a transformação do
                // lote precisam vir da mesma leitura da pose local.
                transform.GetLocalPositionAndRotation(out var posicao, out var rotacao);
                Add(posicao, material, renderer.shadowCastingMode, renderer.receiveShadows,
                    renderer.reflectionProbeUsage, renderer.lightProbeUsage, filtro.sharedMesh,
                    Matrix4x4.TRS(posicao, rotacao, transform.localScale), renderer);
            }
            foreach (var detail in cubeDetails)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline)
                {
                    yield return .36f * processed / total;
                    deadline = Time.realtimeSinceStartupAsDouble + .004;
                }
                processed++;
                Add(detail.Position, detail.Material, ShadowCastingMode.Off, true, detail.Reflections, LightProbeUsage.BlendProbes,
                    cubeMesh, Matrix4x4.TRS(detail.Position, Quaternion.identity, detail.Size), null, detail.Fine);
            }
            foreach (var p in modulosUrbanos)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline)
                {
                    yield return .36f * processed / total;
                    deadline = Time.realtimeSinceStartupAsDouble + .004;
                }
                processed++;
                Add(p.Centro, p.Cor, ShadowCastingMode.Off, true, ReflectionProbeUsage.BlendProbes,
                    LightProbeUsage.BlendProbes, p.Forma, p.Mundo, null);
            }
            // Estas filas são descartadas uma única vez. Clear sozinho mantém
            // as matrizes e a capacidade das listas presas durante a partida.
            modulosUrbanos.Clear();
            modulosUrbanos.TrimExcess();
            decoration.Clear();
            decoration.TrimExcess();
            cubeDetails.Clear();
            cubeDetails.TrimExcess();

            processed = 0;
            foreach (var entry in groups)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline)
                {
                    yield return .36f + .64f * processed / groups.Count;
                    deadline = Time.realtimeSinceStartupAsDouble + .004;
                }
                processed++;
                var pieces = entry.Value;
                if (pieces.Quantidade == 1 && pecas.Original(pieces.Primeiro) != null)
                    continue;

                Vector3 cellCenter = new((entry.Key.Cell.x + .5f) * RenderCellSize, 0,
                    (entry.Key.Cell.y + .5f) * RenderCellSize);
                Matrix4x4 toCell = Matrix4x4.Translate(-cellCenter);
                bool regional = entry.Key.Shadow == ShadowCastingMode.Off;
                bool desgaste = entry.Key.Material == wearMaterial || entry.Key.Material == impressaoRua;
                bool superficieLocal = desgaste || entry.Key.Material == materialJanelaDistante;
                for (int i = pieces.Primeiro; regional && i >= 0; i = pecas.Proxima(i))
                {
                    if (Time.realtimeSinceStartupAsDouble >= deadline)
                    {
                        yield return .36f + .64f * processed / groups.Count;
                        deadline = Time.realtimeSinceStartupAsDouble + .004;
                    }
                    // Só as janelas virtuais e o desgaste foram criados
                    // exclusivamente para desenho, sem estado ou interação.
                    var original = pecas.Original(i);
                    regional = original == null || superficieLocal && !original.TryGetComponent<Collider>(out _);
                }
                float threshold = entry.Key.Fine ? (Application.isMobilePlatform ? .11f : .064f)
                    : desgaste ? .075f : 0f;
                int cursor = pieces.Primeiro;
                if (regional)
                {
                    // Mesmas partes de 96 de Registrar, sem uma cópia do grupo inteiro.
                    for (int inicio = 0; inicio < pieces.Quantidade; inicio += 96)
                    {
                        if (Time.realtimeSinceStartupAsDouble >= deadline)
                        {
                            yield return .36f + .64f * processed / groups.Count;
                            deadline = Time.realtimeSinceStartupAsDouble + .004;
                        }
                        int tamanho = Mathf.Min(96, pieces.Quantidade - inicio);
                        var grupo = pecas.Reunir(ref cursor, tamanho, toCell, true, out _);
                        exterior.Registrar(root, cellCenter, entry.Key.Material, entry.Key.ReceiveShadows,
                            entry.Key.Reflections, entry.Key.LightProbes, grupo, threshold);
                    }
                    for (int i = pieces.Primeiro; i >= 0; i = pecas.Proxima(i))
                    {
                        var original = pecas.Original(i);
                        if (original == null) continue;
                        original.enabled = false;
                        Object.Destroy(original.gameObject);
                    }
                    continue;
                }

                var batch = new GameObject("Static city geometry");
                batch.transform.SetParent(root, false);
                batch.transform.localPosition = cellCenter;
                var mesh = new Mesh { name = "Static city geometry" };
                // Registre a alocação antes de ceder a execução da montagem.
                // O mundo ainda precisa destruir esta malha ao cancelar/abortar a cena.
                models.Add(mesh);
                const int fatia = CostaLotesDeCenario.MaximoEstatico;
                if (pieces.Quantidade <= fatia)
                {
                    var fontes = pecas.Reunir(ref cursor, pieces.Quantidade, toCell, false, out long vertices);
                    if (vertices > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
                    mesh.CombineMeshes(fontes);
                }
                else
                {
                    // A última fatia pode ser parcial. Só esta operação retém
                    // os intermediários, inclusive ao ceder um quadro.
                    var intermediates = new CombineInstance[(pieces.Quantidade - 1) / fatia + 1];
                    int prontos = 0;
                    long vertices = 0;
                    try
                    {
                        for (int inicio = 0; inicio < pieces.Quantidade; inicio += fatia)
                        {
                            if (Time.realtimeSinceStartupAsDouble >= deadline)
                            {
                                yield return .36f + .64f * processed / groups.Count;
                                deadline = Time.realtimeSinceStartupAsDouble + .004;
                            }
                            int tamanho = Mathf.Min(fatia, pieces.Quantidade - inicio);
                            var chunk = pecas.Reunir(ref cursor, tamanho, toCell, false, out long chunkVertices);
                            vertices += chunkVertices;
                            var intermediate = new Mesh();
                            intermediates[prontos++] = new CombineInstance { mesh = intermediate, transform = Matrix4x4.identity };
                            if (chunkVertices > ushort.MaxValue) intermediate.indexFormat = IndexFormat.UInt32;
                            intermediate.CombineMeshes(chunk);
                        }
                        if (vertices > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
                        mesh.CombineMeshes(intermediates);
                    }
                    finally
                    {
                        for (int i = 0; i < prontos; i++) Object.Destroy(intermediates[i].mesh);
                    }
                }
                mesh.UploadMeshData(true);
                batch.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = batch.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = entry.Key.Material;
                renderer.shadowCastingMode = entry.Key.Shadow;
                renderer.receiveShadows = entry.Key.ReceiveShadows;
                renderer.reflectionProbeUsage = entry.Key.Reflections;
                renderer.lightProbeUsage = entry.Key.LightProbes;
                if (threshold > 0)
                {
                    var lod = batch.AddComponent<LODGroup>();
                    lod.fadeMode = LODFadeMode.CrossFade;
                    lod.animateCrossFading = false;
                    Vector3 extensao = mesh.bounds.size;
                    bool leve = Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
                    float h = CostaCorteDeQuadras<MeshRenderer>.Limiar(threshold,
                        Mathf.Max(extensao.x, Mathf.Max(extensao.y, extensao.z)), leve);
                    lod.SetLODs(new[] { new LOD(h, new Renderer[] { renderer }) {
                        fadeTransitionWidth = CostaPerfisVisuais.FaixaDeLod(1f, h, leve ? .19f : .26f) } });
                    lod.RecalculateBounds();
                }
                for (int i = pieces.Primeiro; i >= 0; i = pecas.Proxima(i))
                {
                    var piece = pecas.Original(i);
                    if (piece == null)
                        continue;
                    // Keep the original collider and object identity for physics and surface queries.
                    if (piece.TryGetComponent(out Collider collider) && collider.enabled)
                    {
                        piece.enabled = false;
                        Object.Destroy(piece);
                        Object.Destroy(piece.GetComponent<MeshFilter>());
                    }
                    else
                    {
                        piece.gameObject.SetActive(false);
                        Object.Destroy(piece.gameObject);
                    }
                }
            }

            void Add(Vector3 center, Material material, ShadowCastingMode shadow, bool receive, ReflectionProbeUsage reflections,
                LightProbeUsage probes, Mesh mesh, Matrix4x4 local, MeshRenderer original, bool fine = false)
            {
                if (mesh == null || !mesh.isReadable) return;
                var cell = new Vector2Int(Mathf.FloorToInt(center.x / RenderCellSize), Mathf.FloorToInt(center.z / RenderCellSize));
                var key = (cell, material, shadow, receive, reflections, probes, fine);
                if (!groups.TryGetValue(key, out var pieces))
                    groups.Add(key, pieces = new());
                pecas.Adicionar(pieces, mesh, local, original);
            }

        }

        internal Material MaterialDoConvidado(Color cor) => Surface("Convidados", cor, Vector2.one);

        private Material Surface(string surface, Color color, Vector2 tiling,
            CostaPacoteHd.Grupo grupoHd = CostaPacoteHd.Grupo.Nenhum)
        {
            if (tiling == Vector2.zero) tiling = Vector2.one;
            var key = (surface, color, tiling, grupoHd);
            if (surfaces.TryGetValue(key, out Material material))
                return material;

            bool pedraDePerto = surface == "BordaDeConcreto";
            bool areiaExposta = surface == "AreiaExposta";
            string textureSet = pedraDePerto ? "Concrete" : surface == "Acostamento" ? "Asphalt" :
                surface is "ExposedPaving" or "LadrilhoInterno" ? "CaisCalcada" :
                surface is "ConcretoExposto" or "AreiaExposta" ? "Concrete" : surface == "CaisMadeiraExposta" ? "CaisMadeira" : surface;
            if (!maps.TryGetValue(textureSet, out var textures))
            {
                var cor = Resources.Load<Texture2D>($"Harbor/{textureSet}Color");
                var norm = Resources.Load<Texture2D>($"Harbor/{textureSet}Normal");
                var resp = CarregarResposta(textureSet) ? Resources.Load<Texture2D>($"Harbor/{textureSet}Response") : null;
                // Texturas PBR procedurais (asfalto gasto/trincado, tijolo com argamassa e concreto com sujeira).
                if ((cor == null || norm == null || resp == null) && CostaPbrProcedural.Suporta(textureSet))
                {
                    var pbr = CostaPbrProcedural.Gerar(textureSet);
                    if (cor == null) cor = pbr.Color;
                    if (norm == null) norm = pbr.Normal;
                    if (resp == null) resp = pbr.Response;
                }
                textures = (cor, norm, resp);
                maps.Add(textureSet, textures);
            }
            // A areia usa somente o microrelevo do concreto que já está em
            // memória; não pinta placas de cimento nem lê máscara de concreto.
            bool mascara = !areiaExposta && textures.Response != null;
            material = NovaSuperficie(mascara ? responseTemplate : surfaceTemplate);
            material.color = color;
            DefinirMapaBase(material, areiaExposta ? null : textures.Color, tiling);
            // URP/Lit multiplica A da máscara por _Smoothness. O mesmo
            // ladrilho é poroso na fachada e polido no piso interno.
            float brilho = surface switch
            {
                "AreiaExposta" => .19f,
                "LadrilhoInterno" => mascara ? .49f : .35f,
                "TijoloDaOrla" => mascara ? .54f : .18f,
                "CaisMadeira" or "CaisMadeiraExposta" => mascara ? 1f : .29f,
                "Steel" => mascara ? 1f : .48f,
                _ => mascara ? 1f : .16f
            };
            material.SetFloat("_Smoothness", brilho);
            if (mascara)
            {
                material.SetTexture("_MetallicGlossMap", textures.Response);
                material.SetTexture("_OcclusionMap", textures.Response);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.EnableKeyword("_OCCLUSIONMAP");
                material.SetFloat("_OcclusionStrength", 0.8f);
            }
            if (areiaExposta)
            {
                material.SetTexture("_MetallicGlossMap", null);
                material.SetTexture("_OcclusionMap", null);
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.DisableKeyword("_OCCLUSIONMAP");
            }
            bool normalDaAreia = !areiaExposta || !Application.isMobilePlatform &&
                !HarborGraphics.PerfilLeveDoLauncher;
            if (textures.Normal != null && normalDaAreia)
            {
                DefinirNormal(material, textures.Normal, RelevoDaSuperficie(surface, false));
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
            }
            else
            {
                DefinirNormal(material, null, 1f);
                material.DisableKeyword("_NORMALMAP");
                material.DisableKeyword("_NORMALMAP_TANGENT_SPACE");
            }
            if (pedraDePerto)
            {
                material.SetFloat("_OcclusionStrength", .92f);
                material.SetFloat("_Smoothness", textures.Response != null ? .79f : .16f);
            }
            if (surface is "Walker" or "Convidados")
            {
                // Roupa e pele não recebem o grão de concreto do Ultra. Reflexos
                // largos em vez de microbrilho nos planos estilizados do rosto.
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Smoothness", .40f);
                DefinirEscalaNormal(material, .42f);
            }
            surfaces.Add(key, material);
            if (detailedSurfaces)
                ApplySurfaceDetail(surface, material);
            if (surface is "Asphalt" or "Acostamento" or "TintaViaria" or "ExposedPaving" or "ConcretoExposto" or "CaisMadeiraExposta" or "AreiaExposta")
            {
                var tipo = surface switch
                {
                    "TintaViaria" => CostaReguaVisual.Piso.Faixa,
                    "ExposedPaving" => CostaReguaVisual.Piso.Passeio,
                    "ConcretoExposto" => CostaReguaVisual.Piso.Concreto,
                    "CaisMadeiraExposta" => CostaReguaVisual.Piso.Madeira,
                    "AreiaExposta" => CostaReguaVisual.Piso.Areia,
                    _ => CostaReguaVisual.Piso.Asfalto
                };
                // O albedo já contém o betume escuro. Reaplicar a cor inteira
                // da antiga caixa achatava os meios-tons em luz linear.
                if (tipo == CostaReguaVisual.Piso.Asfalto && textures.Color != null)
                    color = surface == "Acostamento" ? new Color(1f, .965f, .89f) : Color.Lerp(Color.white, color, .12f);
                var pavimento = new PavimentoMolhado { Tinta = color, Material = material, Piso = tipo, Mascara = mascara };
                MolharPiso(ref pavimento, true);
                pavimentos.Add(pavimento);
            }
            if (grupoHd != CostaPacoteHd.Grupo.Nenhum) PacoteHd.Registrar(material, grupoHd);
            else if (surface == "Asphalt") RegistrarMaterialUltra(material, CostaPacoteUltra.Grupo.Asfalto);
            else if (surface == "LadrilhoInterno") RegistrarMaterialUltra(material, CostaPacoteUltra.Grupo.Azulejo);
            return material;
        }

        internal void SetSurfaceWetness(float value, bool forcar = false)
        {
            bool mudou = wetness != value;
            wetness = value;
            if (!mudou && !forcar) return;
            if (impressaoRua != null) impressaoRua.SetFloat(ChuvaNaRua, value);
            for (int i = 0; i < pavimentos.Count; i++)
            {
                var p = pavimentos[i];
                MolharPiso(ref p, forcar);
                pavimentos[i] = p;
            }
        }

        private void MolharPiso(ref PavimentoMolhado p, bool forcar)
        {
            var estado = CostaReguaVisual.Filme(p.Piso, p.Tinta, wetness, p.Mascara, detailedSurfaces,
                CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android);
            if (CostaHdrpRayTracing.HdrpAtivo && p.Piso == CostaReguaVisual.Piso.Asfalto && wetness > 0.05f)
            {
                float brilhoMolhado = Mathf.Lerp(0.78f, 0.90f, Mathf.Clamp01(wetness));
                estado.Brilho = Mathf.Lerp(estado.Brilho, brilhoMolhado, Mathf.Clamp01(wetness * 1.4f));
            }
            int mudancas = p.Registro.Mudancas(estado, forcar);
            if ((mudancas & 1) != 0) p.Material.color = estado.Cor;
            if ((mudancas & 2) != 0) p.Material.SetFloat(brilhoDoPiso, estado.Brilho);
            if ((mudancas & 4) != 0) p.Material.SetFloat(relevoDoPiso, estado.Relevo);
        }

        internal void SetUltraVisuals(bool enabled, bool fullTextures)
        {
            if (ultra != enabled)
            {
                ultra = enabled;
                ApplyWater();
            }

            bool detail = enabled && fullTextures && CostaHudLayout.Atual != CostaHudLayout.Plataforma.Android;
            if (detailedSurfaces == detail)
                return;
            detailedSurfaces = detail;
            AmostraMicrorelevo? amostra = null;
            foreach (var entry in surfaces)
                ApplySurfaceDetail(entry.Key.Item1, entry.Value, ref amostra);
            SetSurfaceWetness(wetness, forcar: true);
        }

        // A mesma maré que chegou ao shader, não a hora estimada.
        internal float DeslocamentoDaMareVisual=>water!=null&&waterInitialized?lastCoast.x:0f;

        internal void SetWaterDaylight(float hour, float rain, int preset, CostaClimaVisual.CenaDaAgua cena)
        {
            if (water == null)
            {
                ventoDaOrla = Mathf.Clamp01(rain);
                return;
            }
            bool temDetalhe = preset > 1;
            if (!entradaDoMar.Mudou(hour, rain, temDetalhe, cena))
                return;
            ventoDaOrla = Mathf.Clamp01(rain);
            float light = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.25f, 0.40f, HarborDaylight.SolarHeight(hour)));
            float tide = CostaClimaVisual.MareDaOrla(hour, rain);
            float detail = temDetalhe ? 1f : 0f;
            float azul = HarborDaylight.HoraAzul(hour);
            // Compare against the last value sent, so tiny frame deltas still accumulate.
            bool novaCena = !waterInitialized || cena != espuma.Cena;
            if (novaCena || Mathf.Abs(lastCoast.x - tide) >= .002f ||
                Mathf.Abs(lastCoast.y - rain) >= .002f || lastCoast.z != detail ||
                Mathf.Abs(lastCoast.w - azul) >= .005f)
            {
                if (novaCena || rain != lastCoast.y)
                {
                    // _Time.y da URP em Play usa o mesmo relógio escalado de Time.time.
                    espuma = new CostaClimaVisual.RelogioDaEspuma(espuma, cena, Time.time, rain);
                    water.SetVector(faseDaOnda, new Vector4(espuma.Inicio, espuma.Fase, espuma.Ritmo, 0f));
                }
                lastCoast = new Vector4(tide, rain, detail, azul);
                water.SetVector(CoastWater, lastCoast);
                waterInitialized = true;
            }
            if (Mathf.Abs(waterDaylight - light) < .005f)
                return;
            waterDaylight = light;
            water.SetFloat(CoastDaylight, light);
        }

        internal void SetWaterOptica(bool ativa)
        {
            if (water == null || waterOptica == ativa)
                return;
            waterOptica = ativa;
            // Na faixa transparente o terreno opaco e as respectivas cópias
            // de cor/profundidade já existem. Ainda escrevemos a profundidade
            // da água para testar vidro, chuva e espuma que chegam depois.
            water.renderQueue = ativa ? (int)RenderQueue.Transparent - 65 : (int)RenderQueue.Geometry;
            foreach (var leito in leitosVisuais)
                if (leito != null) leito.enabled = ativa;
            if (ativa) water.EnableKeyword("COSTA_AGUA_PROFUNDIDADE");
            else water.DisableKeyword("COSTA_AGUA_PROFUNDIDADE");
        }

        private void ApplyWater()
        {
            if (bay == null)
                return;
            if (water == null && Resources.Load<Shader>("Harbor/CoastalWater") is Shader waterShader)
            {
                water = new Material(waterShader);
                entradaDoMar = default;
                waterInitialized = false;
                waterDaylight = float.NaN;
                PublicarFaixasDoMar();
            }
            Material activeWater = water != null ? water : bayBase;
            bay.sharedMaterial = activeWater;
            if (eastOcean != null)
                eastOcean.sharedMaterial = activeWater;
            if (marAberto != null) marAberto.sharedMaterial = activeWater;
            if (marEntreSerras != null) marEntreSerras.sharedMaterial = activeWater;
            if (aguaDaOrlaDeCalado != null)
                aguaDaOrlaDeCalado.sharedMaterial = activeWater;
        }

        // A troca de preset não deve trocar a rugosidade de uma superfície
        // por aquela de outra. Inclui o retorno do Ultra a um perfil simples.
        private static float RelevoDaSuperficie(string superficie, bool detalhe) => superficie switch
        {
            "Walker" or "Convidados" => .42f,
            "BordaDeConcreto" => Application.isMobilePlatform ? .76f : .97f,
            "Steel" => detalhe ? .70f : .53f,
            "TijoloDaOrla" => .74f,
            "AreiaExposta" => .32f,
            "LadrilhoInterno" => detalhe ? .67f : .51f,
            "CaisMadeira" or "CaisMadeiraExposta" => detalhe ? .89f : .75f,
            _ => detalhe ? .91f : .72f
        };

        private readonly struct AmostraMicrorelevo
        {
            internal readonly Texture Albedo, Normal;
            internal readonly float ForcaAlbedo, ForcaNormal;

            internal AmostraMicrorelevo(Material modelo)
            {
                Albedo = modelo.GetTexture("_DetailAlbedoMap");
                Normal = modelo.GetTexture("_DetailNormalMap");
                ForcaAlbedo = modelo.GetFloat("_DetailAlbedoMapScale");
                ForcaNormal = modelo.GetFloat("_DetailNormalMapScale");
            }
        }

        private void ApplySurfaceDetail(string surface, Material material)
        {
            AmostraMicrorelevo? amostra = null;
            ApplySurfaceDetail(surface, material, ref amostra);
        }

        private void ApplySurfaceDetail(string surface, Material material, ref AmostraMicrorelevo? amostra)
        {
            // O barro já traz seu microrelevo. Não sobrepor detalhe de concreto.
            if (surface is "Walker" or "Convidados" or "TijoloDaOrla" or "AreiaExposta")
                return;

            if (detailedSurfaces)
                detailTemplate = ModeloUltra();
            bool useDetail = detailedSurfaces && detailTemplate != null && pacoteHd?.MaterialEmHd(material) != true && pacoteUltra?.MaterialEmUltra(material) != true;
            const string albedo = "_DetailAlbedoMap";
            const string normal = "_DetailNormalMap";
            // O modelo-fonte não pertence ao lote de materiais que estamos alterando.
            if (useDetail) amostra ??= new AmostraMicrorelevo(detailTemplate);
            material.SetTexture(albedo, useDetail ? amostra.Value.Albedo : null);
            material.SetTexture(normal, useDetail ? amostra.Value.Normal : null);
            DefinirEscalaNormal(material, RelevoDaSuperficie(surface, useDetail));
            if (useDetail)
            {
                Vector2 tiling = Vector2.one * (surface == "Steel" ? 2.5f : 3.2f);
                material.SetTextureScale(albedo, tiling);
                material.SetFloat("_DetailAlbedoMapScale", amostra.Value.ForcaAlbedo);
                material.SetFloat("_DetailNormalMapScale", amostra.Value.ForcaNormal);
                material.EnableKeyword("_DETAIL_SCALED");
            }
            else
                material.DisableKeyword("_DETAIL_SCALED");
        }

        internal Transform Model(Transform parent, string name, Color color, params CostaMesh.Section[] section) =>
            FinishedModel(parent, name, color, Finish.Standard, section);

        internal Transform FinishedModel(Transform parent, string name, Color color, Finish finish, params CostaMesh.Section[] section) =>
            FinishedModel(parent, CostaMesh.Loft(name, section), color, finish);

        internal Transform FinishedModel(Transform parent, Mesh mesh, Color color, Finish finish, bool sharedFleetMesh = false)
        {
            GameObject part = new GameObject(mesh.name);
            part.transform.SetParent(parent, false);
            if (!sharedFleetMesh) malhasAvulsas.Add(mesh);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            Renderer renderer = part.AddComponent<MeshRenderer>();
            AplicarAcabamento(renderer, SolidMaterial(color, finish), finish);
            return part.transform;
        }

        private static bool VidroTransparente(Finish finish) => finish is Finish.VidroTransparente or Finish.VidroPredio;

        private static void AplicarAcabamento(Renderer renderer, Material material, Finish finish)
        {
            renderer.sharedMaterial = material;
            if (finish is Finish.Rubber or Finish.Tecido)
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            else if (finish != Finish.Standard)
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
            if (VidroTransparente(finish))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private Material SolidMaterial(Color color, Finish finish)
        {
            var key = (color, finish);
            var grupoHd = ConstruindoCarroHd ? GrupoDoAcabamento(finish) : CostaPacoteHd.Grupo.Nenhum;
            var materiais = grupoHd == CostaPacoteHd.Grupo.Nenhum ? palette : paletaHd;
            if (!materiais.TryGetValue(key, out Material material))
            {
                Shader acabamento = VidroTransparente(finish) ? ModeloVidroCosteiro() : null;
                if (acabamento != null && !acabamento.isSupported) acabamento = null;
                material = new Material(acabamento != null ? acabamento :
                    finish == Finish.Standard || !ModeloValido(surfaceTemplate) ? shader : surfaceTemplate.shader);
                if (acabamento != null)
                {
                    if (color.a >= 1f)
                        color.a = finish == Finish.VidroPredio ? .21f : .24f;
                    material.SetFloat("_VidroFachada", finish == Finish.VidroPredio ? 1f : 0f);
                }
                material.color = color;
                bool hdrp = CostaHdrpRayTracing.HdrpAtivo;
                float smoothness = finish switch
                {
                    Finish.Glass => hdrp ? .95f : .96f,
                    Finish.Paint => hdrp ? .86f : .88f,
                    Finish.Metal => .68f,
                    Finish.Rubber => .095f, Finish.Tecido => .16f, Finish.Jeans => .10f, Finish.Couro => .36f,
                    Finish.VidroTransparente => .84f, Finish.VidroPredio => .95f, _ => .25f
                };
                material.SetFloat("_Smoothness", smoothness);
                if (hdrp && finish == Finish.Paint && material.HasProperty("_CoatMask"))
                {
                    material.SetFloat("_CoatMask", 0.85f);
                    material.EnableKeyword("_MATERIAL_FEATURE_CLEAR_COAT");
                }
                // Paint is a dielectric coating; its smoother outer surface still reflects the sky.
                material.SetFloat("_Metallic", finish == Finish.Metal ? .93f : finish == Finish.Paint ? .24f : 0f);
                if (finish is Finish.Paint or Finish.Metal or Finish.Tecido or Finish.Rubber or Finish.Jeans or Finish.Couro)
                {
                    detailTemplate = ModeloUltra();
                    if (detailTemplate != null)
                    {
                        var detailNormal = detailTemplate.GetTexture("_DetailNormalMap");
                        Vector2 detailScale = finish switch {
                            Finish.Jeans => new Vector2(8f, 13f), Finish.Couro => new Vector2(4f, 4f),
                            Finish.Paint or Finish.Tecido => Vector2.one * 6f, _ => Vector2.one * 2f };
                        float detailBump = finish switch {
                            Finish.Paint => hdrp ? .085f : .045f, Finish.Metal => .17f, Finish.Tecido => .29f,
                            Finish.Jeans => .36f, Finish.Couro => .16f, _ => .23f };
                        DefinirNormal(material, detailNormal, detailBump);
                        if (material.HasProperty("_BaseColorMap")) material.SetTextureScale("_BaseColorMap", detailScale);
                        if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", detailScale);
                        material.EnableKeyword("_NORMALMAP");
                        material.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
                    }
                }
                materiais.Add(key, material);
                if (grupoHd != CostaPacoteHd.Grupo.Nenhum) PacoteHd.Registrar(material, grupoHd);
            }
            else if (finish == Finish.Standard)
                tintasDeAsa?.Fixar(color);
            return material;
        }

        internal GameObject Part(Transform parent, PrimitiveType shape, string name, Vector3 position,
            Vector3 scale, Color color, bool solid = false, Finish finish = Finish.Standard) =>
            Part(parent, shape, name, position, scale, color, solid, finish, out _, out _);

        private GameObject Part(Transform parent, PrimitiveType shape, string name, Vector3 position,
            Vector3 scale, Color color, bool solid, Finish finish, out Renderer renderer, out Collider collider)
        {
            var part = CriarPrimitivo(parent, shape, name, position, scale, solid, out renderer, out collider);
            AplicarAcabamento(renderer, SolidMaterial(color, finish), finish);
            return part;
        }

        internal void Aerofolio(Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            CriarPrimitivo(parent, PrimitiveType.Cube, "Wing blade", position, scale, false, out var renderer, out _);
            var tinta = (tintasDeAsa ??= new()).Obter(this, renderer, color);
            AplicarAcabamento(renderer, tinta, Finish.Standard);
        }

        private GameObject CriarPrimitivo(Transform parent, PrimitiveType shape, string name, Vector3 position,
            Vector3 scale, bool solid, out Renderer renderer, out Collider collider)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            // Conservar o primitivo intacto para os lotes genéricos da cidade.
            // Colisores e pontos de fixação não dependem do modelo escolhido.
            if (shape == PrimitiveType.Cube && cubeMesh == null)
                cubeMesh = part.GetComponent<MeshFilter>().sharedMesh;
            Mesh talha = Talha(name, shape, scale);
            if (talha != null)
                part.GetComponent<MeshFilter>().sharedMesh = talha;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = solid;
                if (!solid && Application.isPlaying)
                    Object.Destroy(collider);
            }
            else if (solid)
            {
                throw new System.InvalidOperationException($"Missing collider for {shape} primitive '{name}'.");
            }

            renderer = part.GetComponent<Renderer>();
            if (!solid)
                renderer.shadowCastingMode = parent == root ? ShadowCastingMode.Off : ShadowCastingMode.On;
            return part;
        }
    }
}
