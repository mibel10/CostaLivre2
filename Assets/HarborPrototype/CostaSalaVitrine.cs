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
        private bool anteriorGaragem, anteriorReducao;
        private CostaProntidaoDaGaragem.QuadroDeVitrine quadroDoCarro;
        private CostaProntidaoDaGaragem.QuadroDeAvatares quadroDosAvatares;
        internal string CarroExibido => indiceExibido < 0 ? null :
            CostaDealership.FindListing(indiceExibido, out var ficha) ? ficha.Name : null;

        internal CostaSalaVitrine(HarborBlockout arte, Transform dono)
        {
            this.arte = arte;
            this.dono = dono;
        }

        private readonly bool suporteDoDispositivo =
            SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
            SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32);
        private bool falhaVisual;
        internal bool Suportada => suporteDoDispositivo && !falhaVisual;

        internal Texture Quadro => Suportada && superficie != null && superficie.IsCreated() ? superficie : null;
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
            quadroDosAvatares.Invalidar();
            if (indiceExibido >= 0) LiberarCarro();
            proximoQuadro = 0f;
        }

        internal void Ocultar(bool liberarTextura = false)
        {
            if (camera != null && camera.enabled) camera.enabled=false;
            quadroDoCarro.Invalidar();
            quadroDosAvatares.Invalidar();
            if (liberarTextura && superficie != null && superficie.IsCreated())
            {
                superficie.Release();
            }
            if (palco != null && palco.gameObject.activeSelf)
                palco.gameObject.SetActive(false);
            paginaExibida = -1;
            focoId = null;
            LiberarCarro();
        }

        internal void Atualizar(CostaSession sessao, int pagina, bool garagem, bool reduzirMovimento)
        {
            if (camera != null && camera.enabled)
                camera.enabled = false;
            float agora = Time.unscaledTime;
            bool mudouAba=anteriorGaragem!=garagem || anteriorReducao!=reduzirMovimento;
            if(mudouAba)quadroDosAvatares.Invalidar();
            if (paginaExibida == pagina && !mudouAba && agora < proximoQuadro)
                return;
            anteriorGaragem=garagem;
            anteriorReducao=reduzirMovimento;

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
                try { AtualizarGaragem(sessao, agora, reduzirMovimento); }
                catch (System.Exception erro) when (FalhaDePrevia(erro)) { DesativarVisual(erro); }
                return;
            }
            LiberarCarro();
            bool criarModelo=true,mudaramModelos=mudouAba;
            TemAlgumVisual=false;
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
                    try { mudaramModelos|=Posicionar(i,visual,reduzirMovimento,mudouAba); }
                    catch (System.Exception erro) when (FalhaDePrevia(erro)) { DesativarVisual(erro); }
                }
                else if(modelos[i]!=null&&modelos[i].corpo.Root.gameObject.activeSelf)
                {
                    modelos[i].corpo.Root.gameObject.SetActive(false);
                    mudaramModelos=true;
                }
            }
            int foco = IndiceDoFoco();
            if (camera != null && Suportada && Total > 0)
            {
                bool textura=superficie.IsCreated();
                if(!quadroDosAvatares.Precisa(reduzirMovimento,textura,paginaExibida,foco,mudaramModelos))return;
                if (!textura && !superficie.Create())
                {
                    DesativarVisual(new System.InvalidOperationException("Alvo de prévia indisponível."));
                    return;
                }
                bool focar = foco >= 0 && foco < PorPagina && visuais[foco];
                camera.transform.localPosition = new Vector3(focar ? (foco - 1) * 1.78f : 0f,
                    focar ? 1.24f : 1.06f, -5.1f);
                camera.transform.localRotation = Quaternion.identity;
                camera.orthographicSize = focar ? .69f : 1.19f;
                camera.enabled=superficie.IsCreated();
                quadroDosAvatares.Publicar(reduzirMovimento,camera.enabled,paginaExibida,foco);
            }
            else quadroDosAvatares.Invalidar();
        }

        private void AtualizarGaragem(CostaSession sessao, float agora, bool reduzirMovimento)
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
            bool textura=superficie.IsCreated();
            if (quadroDoCarro.Precisa(reduzirMovimento,textura,id,ajusteExibido))
            {
                // Vista de três quartos no modo sem movimento; mantém a
                // resolução original, a luz e os detalhes do carro.
                carroExibido.Root.localRotation = Quaternion.Euler(0f,
                    reduzirMovimento ? 155f : Mathf.Repeat(agora * 23f, 360f), 0f);
                camera.transform.localPosition = new Vector3(0f, 2.33f, -5.1f);
                camera.transform.localRotation = Quaternion.Euler(13f, 0f, 0f);
                camera.orthographicSize = 1.55f;
                if (!textura && !(textura=superficie.Create()))
                {
                    DesativarVisual(new System.InvalidOperationException("Alvo de prévia indisponível."));
                    return;
                }
                camera.enabled=textura;
                quadroDoCarro.Publicar(reduzirMovimento,textura,id,ajusteExibido);
            }
            TemAlgumVisual = true;
        }

        private static bool FalhaDePrevia(System.Exception erro) =>
            erro is UnityException or System.InvalidOperationException or System.ArgumentException or System.NotSupportedException;

        // Uma visualização é opcional. Se a GPU/Unity recusar o alvo ou a
        // montagem, mantenha os dados da sala atualizáveis e os convites vivos.
        private void DesativarVisual(System.Exception erro)
        {
            if (falhaVisual) return;
            falhaVisual=true;
            Debug.LogWarning("Costa: vitrine social sem 3D ("+erro.GetType().Name+").");
            try { Liberar(); }
            catch (System.Exception limpeza) when (FalhaDePrevia(limpeza))
            {
                if (camera!=null) camera.enabled=false;
                if (palco!=null) palco.gameObject.SetActive(false);
                camera=null; superficie=null; palco=null; carroExibido=null;
                indiceExibido=-1;
                System.Array.Clear(modelos,0,modelos.Length);
            }
            quadroDoCarro.Invalidar();
        }

        private void LiberarCarro()
        {
            quadroDoCarro.Invalidar();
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

        private bool Posicionar(int lugar,(int id,int outfit,bool police,long fashion,int vaga) visual,
            bool reduzirMovimento,bool restaurarPose)
        {
            if(palco==null)CriarPalco();
            bool mudou=restaurarPose||!palco.gameObject.activeSelf;
            if(!palco.gameObject.activeSelf)palco.gameObject.SetActive(true);
            Modelo modelo=modelos[lugar];
            if(modelo==null)
            {
                mudou=true;
                HarborCharacter corpo = arte.Person("Participante da sala", palco,
                    palco.TransformPoint(new Vector3((lugar - 1) * 1.78f, 0, 0)), new Color(.95f, .93f, .88f));
                modelo = modelos[lugar] = new Modelo { corpo = corpo, roupa = new CostaLook(arte, corpo) };
                corpo.Root.localRotation = Quaternion.Euler(0, 180f, 0);
            }
            if(!modelo.corpo.Root.gameObject.activeSelf)
            {
                modelo.corpo.Root.gameObject.SetActive(true);
                mudou=true;
            }
            if(modelo.visual!=visual)
            {
                mudou=true;
                modelo.visual=visual;
                modelo.roupa.AplicarOnline(visual.vaga, visual.id, visual.outfit, visual.police, visual.fashion);
                modelo.corpo.Root.GetComponentsInChildren(true, hierarquia);
                foreach (Transform parte in hierarquia)
                    parte.gameObject.layer = Layer;
                hierarquia.Clear();
            }
            if(reduzirMovimento)
            {
                if(mudou)modelo.corpo.Animate(HarborCharacter.Motion.Idle,progress:0f,snap:true);
            }
            else modelo.corpo.Animate(HarborCharacter.Motion.Idle);
            return mudou;
        }

        private void CriarPalco()
        {
            palco = new GameObject("Vitrine da sala").transform;
            palco.SetParent(dono, false);
            palco.position = new Vector3(0, -4700, 0);
            Peca("Piso de porcelanato da vitrine", new(0,-.08f,.35f),new(7,.15f,4.3f),new(.22f,.22f,.23f));
            Peca("Fachada da orla",new(0,1.5f,1.35f),new(7,3.2f,.2f),new(.105f,.16f,.20f));
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 1.78f;
                Color painel=i==0?new(.29f,.32f,.34f):i<0?new(.18f,.30f,.33f):new(.22f,.29f,.32f);
                Peca("Painel fosco da fachada",new(x,1.4f,1.2f),new(1.61f,2.8f,.14f),painel);
                Peca("Friso da fachada", new(x, 2.32f, 1.1f), new(1.44f, .055f, .06f),
                    i==0?new(.76f,.54f,.25f):new(.38f,.70f,.67f),HarborBlockout.Finish.Metal);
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

        private void Peca(string nome,Vector3 posicao,Vector3 escala,Color cor,
            HarborBlockout.Finish acabamento=HarborBlockout.Finish.Standard) =>
            arte.Part(palco,PrimitiveType.Cube,nome,posicao,escala,cor,finish:acabamento).layer=Layer;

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
            for (int i=0;i<modelos.Length;i++)
            {
                modelos[i]?.corpo.Release();
                modelos[i]=null;
            }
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
            camera=null;
            palco=null;
            superficie=null;
            quadroDoCarro.Invalidar();
            quadroDosAvatares.Invalidar();
        }
    }
}
