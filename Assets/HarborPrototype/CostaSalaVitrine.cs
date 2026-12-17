using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    internal sealed class CostaSalaVitrine
    {
        internal const int PorPagina = 3;
        private const int Largura = 432;
        private const int Altura = 192;
        private const int Layer = CostaItemPreview.Layer;

        private sealed class Modelo
        {
            internal HarborCharacter corpo;
            internal CostaLook roupa;
            internal (int id, int outfit, bool police, long fashion, int vaga) visual;
        }

        private readonly HarborBlockout arte;
        private readonly Transform dono;
        private readonly Modelo[] modelos = new Modelo[PorPagina];
        private readonly List<Transform> hierarquia = new(128);
        private readonly List<CostaSession.RosterEntry> pessoas = new(CostaSession.MaxPlayers);
        private readonly CostaSession.RosterEntry[] exibidos = new CostaSession.RosterEntry[PorPagina];
        private readonly bool[] visuais = new bool[PorPagina];
        private Transform palco;
        private Camera camera;
        private RenderTexture superficie;
        private float proximoQuadro;
        private int paginaExibida = -1;
        private int? focoId;
        private CostaVehicle carroExibido;
        private int indiceExibido = -1;
        private long ajusteExibido;
        internal string CarroExibido => indiceExibido < 0 ? null :
            CostaDealership.FindListing(indiceExibido, out var ficha) ? ficha.Name : null;

        internal CostaSalaVitrine(HarborBlockout arte, Transform dono)
        {
            this.arte = arte;
            this.dono = dono;
        }

        internal bool Suportada { get; } =
            SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
            SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32);

        internal Texture Quadro => superficie != null && superficie.IsCreated() ? superficie : null;
        internal int Pagina => paginaExibida;
        internal int Paginas { get; private set; } = 1;
        internal int Total { get; private set; }
        internal bool TemAlgumVisual { get; private set; }
        internal CostaSession.RosterEntry Pessoa(int i) => exibidos[i];
        internal bool TemVisual(int i) => visuais[i];

        internal bool Focado(int i) => focoId.HasValue && exibidos[i]?.id == focoId.Value;

        private int IndiceDoFoco()
        {
            for (int i = 0; i < PorPagina; i++)
                if (Focado(i)) return i;
            focoId = null;
            return -1;
        }

        internal void AlternarFoco(int i)
        {
            if (exibidos[i] == null) return;
            focoId = Focado(i) ? null : exibidos[i].id;
            if (indiceExibido >= 0) LiberarCarro();
            proximoQuadro = 0f;
        }

        internal void Ocultar(bool liberarTextura = false)
        {
            if (liberarTextura && superficie != null && superficie.IsCreated())
            {
                camera.enabled = false;
                superficie.Release();
            }
            if (palco != null && palco.gameObject.activeSelf)
                palco.gameObject.SetActive(false);
            paginaExibida = -1;
            focoId = null;
            LiberarCarro();
        }

        internal void Atualizar(CostaSession sessao, int pagina, bool garagem)
        {
            if (camera != null)
                camera.enabled = false;
            float agora = Time.unscaledTime;
            if (paginaExibida == pagina && agora < proximoQuadro)
                return;

            if (paginaExibida != pagina)
                focoId = null;
            proximoQuadro = agora + .125f;
            pessoas.Clear();
            foreach (var entrada in sessao.SquadRoster)
                Inserir(pessoas, entrada);
            Total = pessoas.Count;
            Paginas = Mathf.Max(1, (Total + PorPagina - 1) / PorPagina);
            paginaExibida = Mathf.Clamp(pagina, 0, Paginas - 1);

            if (garagem)
            {
                AtualizarGaragem(sessao, agora);
                return;
            }
            LiberarCarro();
            bool criarModelo = true;
            TemAlgumVisual = false;
            for (int i = 0; i < PorPagina; i++)
            {
                int indice = paginaExibida * PorPagina + i;
                var pessoa = indice < pessoas.Count ? pessoas[indice] : null;
                exibidos[i] = pessoa;
                visuais[i] = BuscarVisual(pessoa, sessao.Players, out var visual);
                TemAlgumVisual |= visuais[i];
                if (visuais[i] && Suportada && (modelos[i] != null || criarModelo))
                {
                    if (modelos[i] == null)
                        criarModelo = false;
                    Posicionar(i, visual);
                }
                else if (modelos[i] != null)
                    modelos[i].corpo.Root.gameObject.SetActive(false);
            }
            int foco = IndiceDoFoco();
            if (camera != null && Suportada && Total > 0)
            {
                if (!superficie.IsCreated())
                    superficie.Create();
                bool focar = foco >= 0 && foco < PorPagina && visuais[foco];
                camera.transform.localPosition = new Vector3(focar ? (foco - 1) * 1.78f : 0f,
                    focar ? 1.24f : 1.06f, -5.1f);
                camera.transform.localRotation = Quaternion.identity;
                camera.orthographicSize = focar ? .69f : 1.19f;
                camera.enabled = superficie.IsCreated();
            }
        }

        private void AtualizarGaragem(CostaSession sessao, float agora)
        {
            for (int i = 0; i < PorPagina; i++)
            {
                int indice = paginaExibida * PorPagina + i;
                exibidos[i] = indice < pessoas.Count ? pessoas[indice] : null;
                visuais[i] = false;
                if (modelos[i] != null)
                    modelos[i].corpo.Root.gameObject.SetActive(false);
            }
            TemAlgumVisual = false;
            int foco = IndiceDoFoco();
            if (!Suportada || foco < 0)
            {
                LiberarCarro();
                return;
            }
            var ficha = exibidos[foco];
            int id = ficha.veiculoEmUsoMaisUm - 1;
            var source = sessao.ModeloDaGaragem(id);
            if (source == null)
            {
                LiberarCarro();
                return;
            }
            if (palco == null)
                CriarPalco();
            if (!palco.gameObject.activeSelf)
                palco.gameObject.SetActive(true);
            if (indiceExibido != id)
            {
                LiberarCarro();
                carroExibido = new CostaVehicle(arte, palco, palco.TransformPoint(new Vector3(0f, 0f, -.2f)), 0f,
                    source.OriginalPaint, style: source.VisualStyle, preview: true, entregaOrla: source.TemAcabamentoDaOrla);
                indiceExibido = id;
                ajusteExibido = long.MinValue;
            }
            if (ajusteExibido != ficha.ajusteEmUso)
            {
                ajusteExibido = ficha.ajusteEmUso;
                carroExibido.ApplyBuild(ajusteExibido);
                carroExibido.Root.GetComponentsInChildren(true, hierarquia);
                foreach (Transform parte in hierarquia)
                {
                    parte.gameObject.layer = Layer;
                    if (parte.TryGetComponent(out Light luz))
                        luz.cullingMask = CostaItemPreview.Mask;
                }
                hierarquia.Clear();
            }
            carroExibido.Root.localRotation = Quaternion.Euler(0f, Mathf.Repeat(agora * 23f, 360f), 0f);
            camera.transform.localPosition = new Vector3(0f, 2.33f, -5.1f);
            camera.transform.localRotation = Quaternion.Euler(13f, 0f, 0f);
            camera.orthographicSize = 1.55f;
            if (!superficie.IsCreated())
                superficie.Create();
            TemAlgumVisual = camera.enabled = superficie.IsCreated();
        }

        private void LiberarCarro()
        {
            if (carroExibido == null)
                return;
            arte.LiberarVeiculoDePrevia(carroExibido);
            carroExibido = null;
            indiceExibido = -1;
        }

        private static void Inserir(List<CostaSession.RosterEntry> pessoas, CostaSession.RosterEntry pessoa)
        {
            if (pessoa == null || pessoa.id <= 0)
                return;
            int i = 0;
            while (i < pessoas.Count && pessoas[i].id < pessoa.id)
                i++;
            if (i == pessoas.Count || pessoas[i].id != pessoa.id)
                pessoas.Insert(i, pessoa);
        }

        internal static bool BuscarVisual(CostaSession.RosterEntry pessoa, CostaSession.Avatar[] proximos,
            out (int id, int outfit, bool police, long fashion, int vaga) visual)
        {
            visual = default;
            if (pessoa == null)
                return false;
            bool temRoupa = pessoa.visualRecebido && pessoa.outfit is >= 0 and <= 242 && CostaFashion.Valid(pessoa.fashion);
            int vaga = pessoa.visualSlot;
            // Um anfitrião anterior pode enviar a vaga apenas nos avatares próximos.
            if (!temRoupa || vaga == 0)
                foreach (var avatar in proximos)
                {
                    if (avatar == null || avatar.id != pessoa.id) continue;
                    if (avatar.visualSlot is >= 1 and <= CostaVagasVisuais.Total)
                        vaga = avatar.visualSlot;
                    if (temRoupa) break;
                    if (avatar.outfit is < 0 or > 242 || !CostaFashion.Valid(avatar.fashion)) return false;
                    visual = (avatar.id, avatar.outfit, avatar.police, avatar.fashion, vaga);
                    return true;
                }
            if (!temRoupa) return false;
            visual = (pessoa.id, pessoa.outfit, pessoa.police, pessoa.fashion, vaga);
            return true;
        }

        private void Posicionar(int lugar, (int id, int outfit, bool police, long fashion, int vaga) visual)
        {
            if (palco == null)
                CriarPalco();
            if (!palco.gameObject.activeSelf)
                palco.gameObject.SetActive(true);
            Modelo modelo = modelos[lugar];
            if (modelo == null)
            {
                HarborCharacter corpo = arte.Person("Participante da sala", palco,
                    palco.TransformPoint(new Vector3((lugar - 1) * 1.78f, 0, 0)), new Color(.95f, .93f, .88f));
                modelo = modelos[lugar] = new Modelo { corpo = corpo, roupa = new CostaLook(arte, corpo) };
                corpo.Root.localRotation = Quaternion.Euler(0, 180f, 0);
            }
            modelo.corpo.Root.gameObject.SetActive(true);
            if (modelo.visual != visual)
            {
                modelo.visual = visual;
                modelo.roupa.AplicarOnline(visual.vaga, visual.id, visual.outfit, visual.police, visual.fashion);
                modelo.corpo.Root.GetComponentsInChildren(true, hierarquia);
                foreach (Transform parte in hierarquia)
                    parte.gameObject.layer = Layer;
                hierarquia.Clear();
            }
            modelo.corpo.Animate(HarborCharacter.Motion.Idle);
        }

        private void CriarPalco()
        {
            palco = new GameObject("Vitrine da sala").transform;
            palco.SetParent(dono, false);
            palco.position = new Vector3(0, -4700, 0);
            Peca("Piso da orla", new(0, -.08f, .35f), new(7, .15f, 4.3f), new(.12f, .18f, .22f));
            Peca("Fachada da orla", new(0, 1.5f, 1.35f), new(7, 3.2f, .2f), new(.16f, .23f, .30f));
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 1.78f;
                Peca("Painel da fachada", new(x, 1.4f, 1.2f), new(1.61f, 2.80f, .14f), new(.23f, .35f, .40f));
                Peca("Friso da fachada", new(x, 2.32f, 1.1f), new(1.44f, .055f, .06f),
                    i == 0 ? new(.90f, .61f, .34f) : new(.30f, .65f, .64f));
            }

            superficie = new RenderTexture(Largura, Altura, 16, RenderTextureFormat.ARGB32)
                { name = "Imagem da sala", antiAliasing = 1 };
            superficie.Create();
            camera = new GameObject("Câmera da sala").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetParent(palco, false);
            camera.transform.localPosition = new Vector3(0, 1.06f, -5.1f);
            camera.cullingMask = CostaItemPreview.Mask;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new(.055f, .08f, .12f);
            camera.orthographic = true;
            camera.orthographicSize = 1.19f;
            camera.farClipPlane = 9f;
            camera.allowHDR = camera.allowMSAA = camera.useOcclusionCulling = false;
            camera.targetTexture = superficie;
            var dados = camera.GetUniversalAdditionalCameraData();
            dados.renderPostProcessing = dados.renderShadows = false;
            dados.volumeLayerMask = 0;
            Luz(new(-2.1f, 2.7f, -2.5f), new(1f, .82f, .67f), 4.6f);
            Luz(new(2.0f, 2.1f, -.75f), new(.60f, .85f, 1f), 3.3f);
        }

        private void Peca(string nome, Vector3 posicao, Vector3 escala, Color cor) =>
            arte.Part(palco, PrimitiveType.Cube, nome, posicao, escala, cor).layer = Layer;

        private void Luz(Vector3 posicao, Color cor, float intensidade)
        {
            Light luz = new GameObject("Luz da vitrine").AddComponent<Light>();
            luz.transform.SetParent(palco, false);
            luz.transform.localPosition = posicao;
            luz.type = LightType.Point;
            luz.range = 7f;
            luz.intensity = intensidade;
            luz.color = cor;
            luz.shadows = LightShadows.None;
            luz.cullingMask = CostaItemPreview.Mask;
        }

        internal void Liberar()
        {
            LiberarCarro();
            foreach (Modelo modelo in modelos)
                modelo?.corpo.Release();
            if (camera != null)
            {
                camera.enabled = false;
                camera.targetTexture = null;
            }
            if (palco != null)
                Object.Destroy(palco.gameObject);
            if (superficie != null)
            {
                superficie.Release();
                Object.Destroy(superficie);
            }
        }
    }
}
