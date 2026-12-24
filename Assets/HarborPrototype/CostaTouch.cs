using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    /// <summary>
    /// Mobile touch HUD controller and PUBG/COD Mobile-style visual layout editor with drag, size, opacity, presets, and foot/driving modes.
    /// </summary>
    internal sealed class CostaTouch
    {
        private CostaControlesHud.AmostraAnalogica analogoDaVista;
        internal enum Control
        {
            Move, Sprint, Crouch, Jump, Roll, Use, Aim, Fire, Reload, Swap, Map, Bag, Menu, Retry, Shoulder, Threaten, Holster, Accelerate, Reverse
        }


        private static readonly string[] English =
        {
            "Move", "Run", "Crouch", "Jump", "Roll", "Use / Car", "Aim", "Fire", "Reload",
            "Swap", "Map", "Bag", "Menu", "Retry", "Shoulder", "Threaten", "Holster", "Accelerate", "Reverse"
        };
        private static readonly string[] PortugueseNames =
        {
            "Mover", "Correr", "Agachar", "Pular", "Rolar", "Usar / Carro", "Mirar", "Atirar", "Recarregar",
            "Trocar", "Mapa", "Mochila", "Menu", "Repetir", "Ombro", "Ameaçar", "Guardar", "Acelerar", "Ré"
        };
        private static readonly Vector2[] DefaultCenters =
        {
            new(.13f,.76f), new(.24f,.57f), new(.66f,.88f), new(.89f,.77f), new(.77f,.80f),
            new(.91f,.56f), new(.80f,.61f), new(.92f,.39f), new(.72f,.70f), new(.58f,.87f),
            new(.76f,.13f), new(.85f,.13f), new(.94f,.13f), new(.50f,.77f), new(.65f,.13f),
            new(.64f,.56f), new(.52f,.87f), new(.94f,.88f), new(.65f,.88f)
        };

        private static readonly Vector2[] CentrosAndroid =
        {
            new(.14f,.82f), new(.26f,.56f), new(.55f,.90f), new(.94f,.90f), new(.81f,.90f),
            new(.94f,.62f), new(.81f,.62f), new(.94f,.76f), new(.81f,.76f), new(.68f,.76f),
            new(.68f,.48f), new(.81f,.48f), new(.94f,.48f), new(.15f,.48f), new(.55f,.48f),
            new(.68f,.62f), new(.68f,.90f), new(.94f,.88f), new(.65f,.88f)
        };
        private static bool Android => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android;
        private static Vector2 CentroPadrao(int i, bool dirigindo)
        {
            if (!Android)
                return DefaultCenters[i];
            if (!dirigindo)
                return CentrosAndroid[i];
            return (Control)i switch
            {
                Control.Jump => new(.80f, .88f),
                Control.Sprint => new(.80f, .70f),
                Control.Roll => new(.65f, .70f),
                Control.Use => new(.94f, .70f),
                Control.Fire => new(.94f, .56f),
                Control.Aim => new(.81f, .55f),
                Control.Reload => new(.69f, .56f),
                Control.Map => new(.55f, .42f),
                Control.Bag => new(.26f, .42f),
                Control.Menu => new(.50f, .70f),
                _ => CentrosAndroid[i]
            };
        }

        private static Vector2 CentroDeCarroAnterior(int i) => (Control)i switch
        {
            Control.Jump => new(.90f, .84f),
            Control.Sprint => new(.77f, .84f),
            Control.Roll => new(.64f, .84f),
            Control.Use => new(.93f, .62f),
            Control.Fire => new(.81f, .62f),
            Control.Aim => new(.69f, .62f),
            _ => CentrosAndroid[i]
        };

        private struct LimiteDeToque
        {
            internal ulong Revisao;
            internal Vector2 Centro;
            internal float Tamanho;
            internal Rect Area;
        }

        private sealed class Disposicao
        {
            internal LimiteDeToque[] Limites;
            internal ulong RevisaoDosLimites;
            internal readonly Vector2[] Centros = new Vector2[DefaultCenters.Length];
            internal readonly float[] Tamanhos = new float[DefaultCenters.Length];
            internal readonly float[] Opacidades = new float[DefaultCenters.Length];

            internal Disposicao(Disposicao anterior) => Copiar(anterior);

            internal void Copiar(Disposicao anterior)
            {
                anterior.Centros.CopyTo(Centros, 0);
                anterior.Tamanhos.CopyTo(Tamanhos, 0);
                anterior.Opacidades.CopyTo(Opacidades, 0);
            }

            internal Disposicao(bool dirigindo)
            {
                string prefixo = dirigindo ? "CostaTouchCarro" : "CostaTouch";
                bool espelharPedaisNovos = Android && dirigindo &&
                    PlayerPrefs.GetFloat($"{prefixo}PosX{(int)Control.Move}", .14f) > .5f;
                for (int i = 0; i < Centros.Length; i++)
                {
                    Vector2 padrao = CentroPadrao(i, dirigindo);
                    if (espelharPedaisNovos && (Control)i is Control.Accelerate or Control.Reverse)
                        padrao.x = 1f - padrao.x;
                    var salvo = new Vector2(
                        Mathf.Clamp(PlayerPrefs.GetFloat($"{prefixo}PosX{i}", padrao.x), .05f, .95f),
                        Mathf.Clamp(PlayerPrefs.GetFloat($"{prefixo}PosY{i}", padrao.y), .08f, .93f));
                    bool presetAntigo = Android && !dirigindo && salvo == DefaultCenters[i];
                    if (presetAntigo) salvo = padrao;
                    if (Android && dirigindo && (Control)i is not (Control.Accelerate or Control.Reverse))
                    {
                        Vector2 anterior = CentroDeCarroAnterior(i);
                        static bool MesmoCentro(Vector2 a, Vector2 b) =>
                            Mathf.Abs(a.x - b.x) < .0001f && Mathf.Abs(a.y - b.y) < .0001f;
                        if (MesmoCentro(salvo, anterior)) salvo = padrao;
                        else if (MesmoCentro(salvo, new Vector2(1f - anterior.x, anterior.y)))
                            salvo = new(1f - padrao.x, padrao.y);
                    }
                    Centros[i] = salvo;
                    Tamanhos[i] = Mathf.Clamp(PlayerPrefs.GetFloat($"{prefixo}Size{i}", DefaultSize(i)), .065f, i == 0 ? .34f : .20f);
                    if (presetAntigo && Mathf.Approximately(Tamanhos[i], i == 0 ? .26f : i == (int)Control.Fire ? .145f : .10f))
                        Tamanhos[i] = DefaultSize(i);
                    Opacidades[i] = Mathf.Clamp(PlayerPrefs.GetFloat($"{prefixo}Alpha{i}", .85f), .25f, 1f);
                }
            }

            internal void Salvar(bool dirigindo)
            {
                string prefixo = dirigindo ? "CostaTouchCarro" : "CostaTouch";
                for (int i = 0; i < Centros.Length; i++)
                {
                    PlayerPrefs.SetFloat($"{prefixo}PosX{i}", Centros[i].x);
                    PlayerPrefs.SetFloat($"{prefixo}PosY{i}", Centros[i].y);
                    PlayerPrefs.SetFloat($"{prefixo}Size{i}", Tamanhos[i]);
                    PlayerPrefs.SetFloat($"{prefixo}Alpha{i}", Opacidades[i]);
                }
            }
        }

        private readonly Disposicao aPe = new(false);
        private readonly Disposicao carro = Android ? new(true) : null;
        private Disposicao DisposicaoAtual(bool dirigindo) => dirigindo && carro != null ? carro : aPe;
        private readonly bool[] down = new bool[DefaultCenters.Length];
        private readonly bool[] pressed = new bool[DefaultCenters.Length];
        private readonly int[] fingers = new int[DefaultCenters.Length];

        private int lookFinger = -1;
        private int selected;
        private int draggingIndex = -1;
        private int dragFingerId = -1;
        private Vector2 dragOffset;
        private bool editorDrivingPreview;
        private bool editorPassageiro;
        private Disposicao edicaoAnteriorAPe, edicaoAnteriorCarro;
        private int contextoAnterior = -1;
        private CostaControlesHud.DuploToqueCamera gestoCentralizar;
        private bool gestoCameraHabilitado;
        internal bool RecentrarCamera {get;private set;}
        private Vector2 NormalizarGestoCamera(Vector2 ponto)
        {
            float divisor=Mathf.Max(1f,Mathf.Min(layoutArea.width,layoutArea.height));
            return (ponto-layoutArea.position)/divisor;
        }

        private int telaAnterior = -1;
        private bool entradaResetada;
        private bool editorToolbarBottom = !Android;
        private CostaControlesHud.PreviaCamera previaAreaDaCamera;

        private readonly CostaTouchIcons icons = new();
        private Vector2 stickOffset;
        private Rect layoutArea, areaDosControles;
        private (Rect Area, Rect Controles, float Escala) recorteDaCaptura;
        private (Rect Area, int Largura, int Altura, float Escala) entradaDoRecorte;
        private bool recorteCalculado;
        private ulong revisaoDoRecorte;
        private float escalaHudDoRecorte = 1f;
        private int AlturaDoRecorte => Android ? entradaDoRecorte.Altura : Screen.height;
        private GUIStyle editorTitleStyle;
        private GUIStyle editorButtonStyle, editorDetalhe;
        private float ultimoTamanho = -1f, ultimaOpacidade = -1f;
        private string tamanhoEditor, opacidadeEditor;
        private static readonly Color Menta = new(.38f, .94f, .80f);
        private static readonly Color Azul = new(.075f, .17f, .225f);
        private static readonly Color Fundo = new(.024f, .069f, .111f, .985f);

        internal float ZonaAPe { get; set; } = .12f;
        internal Vector2 Move { get; private set; }
        internal Vector2 Look { get; private set; }
        private static bool? forceEnabled;

        internal static bool ForceEnabled
        {
            get => forceEnabled ??= PlayerPrefs.GetInt("CostaTouchForce", 0) == 1;
            set
            {
                forceEnabled = value;
                PlayerPrefs.SetInt("CostaTouchForce", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        internal static bool Available => CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox &&
            (Application.isMobilePlatform || ForceEnabled);

        internal CostaTouch()
        {
            FitLayout();
            ResetInput();
        }

        private void FitLayout()
        {
            if (Android)
            {
                // Guarde a geometria, não a duração do quadro: orientação, notch
                // ou escala podem mudar entre o desenho e a leitura do toque.
                var entrada = (Area: Screen.safeArea, Largura: Screen.width, Altura: Screen.height,
                    Escala: CostaTvSettings.EscalaHud);
                if (recorteCalculado && entrada == entradaDoRecorte)
                    return;
                entradaDoRecorte = entrada;
                recorteCalculado = true;
                var layout = new CostaHudLayout(CostaHudLayout.Plataforma.Android, entrada.Area,
                    entrada.Largura, entrada.Altura, entrada.Escala, 0);
                layoutArea = layout.Safe.Area;
                escalaHudDoRecorte = layout.Safe.Scale;
                areaDosControles = layout.AreaDosControles;
                ++revisaoDoRecorte;
            }
            else
                areaDosControles = layoutArea = SafeAreaFitter.AreaDaTela;
        }

        private static float DefaultSize(int i) => Android
            ? i == 0 ? .24f : i == (int)Control.Fire ? .125f : .105f
            : i == 0 ? .26f : i == (int)Control.Fire ? .145f : .10f;

        internal bool AnalogoNaDireita(bool dirigindo) =>
            Bounds((int)Control.Move, dirigindo).center.x > layoutArea.center.x;
        internal bool DedoOcupado(int id) => id >= 0 && (id == lookFinger || Array.IndexOf(fingers, id) >= 0);

        internal bool Down(Control control) => down[(int)control];
        internal bool Pressed(Control control) => pressed[(int)control];
        internal bool PedalAtivo => Down(Control.Accelerate) || Down(Control.Reverse);
        internal float EixoDosPedais => ResolverPedais(Down(Control.Accelerate), Down(Control.Reverse), Down(Control.Jump));
        internal static float ResolverPedais(bool acelerar, bool re, bool frear) =>
            frear || acelerar == re ? 0f : acelerar ? 1f : -1f;

        internal void ResetInput()
        {
            if (entradaResetada) return;
            entradaResetada = true;
            gestoCentralizar.Cancelar();RecentrarCamera=false;
            Array.Fill(fingers, -1);
            Array.Clear(down, 0, down.Length);
            Array.Clear(pressed, 0, pressed.Length);
            lookFinger = -1;
            contextoAnterior = telaAnterior = -1;
            Move = Look = stickOffset = Vector2.zero;
        }

        // Mesma visibilidade na captura e no desenho. As posições salvas nunca mudam com o contexto.
        private bool ocultarArmaGuardada, ocultarRecarga, reservarChatNaCamera;
        internal bool ContextoDaCopa { get; set; }
        private bool DisponivelNoContexto(int indice) =>
            ContextoDaCopa ? (Control)indice is Control.Move or Control.Jump or Control.Use or Control.Roll or Control.Menu :
            VisivelComArmaGuardada((Control)indice, ocultarArmaGuardada) &&
            (!ocultarRecarga || (Control)indice != Control.Reload);

        internal static bool VisivelComArmaGuardada(Control controle, bool ocultar) =>
            !ocultar || controle is not (Control.Aim or Control.Fire or Control.Holster or Control.Shoulder);

        // Dispositivos fora do padrão podem anunciar dezenas de slots. Reusar
        // só o espaço numérico: não guardar referências ao dispositivo nem
        // consultar uma posição que não tenha sido escrita nesta atualização.
        private (int Slot, int Id, bool Iniciou, bool Breve)[] espacoExtra;

        // A lista do Input System é ordenada por slot, não pela hora do evento.
        // No mesmo quadro o substituto pode chegar antes do Ended do dono antigo.
        // Reutilizar down como marca de continuidade antes de processar os inícios.
        // Só os contatos ativos ou breves passam à segunda etapa.
        private int PrepararCapturas(Touchscreen tela, Span<(int Slot, int Id, bool Iniciou, bool Breve)> amostras)
        {
            var slots = tela.touches;
            int total = 0;
            Array.Clear(down, 0, down.Length);
            bool manterOlhar=false,terminouOlhar=false;
            int donoAnterior=lookFinger;
            for (int i = 0; i < slots.Count; i++)
            {
                var dedo = slots[i];
                bool ativo = dedo.press.isPressed;
                bool iniciou = dedo.press.wasPressedThisFrame;
                if(gestoCameraHabilitado&&donoAnterior>=0&&dedo.touchId.ReadValue()==donoAnterior&&
                    !ativo&&dedo.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Ended&&!iniciou)
                {
                    Vector2 p=NormalizarGestoCamera(dedo.position.ReadValue());
                    RecentrarCamera|=gestoCentralizar.Terminar(donoAnterior,Time.unscaledTimeAsDouble,p.x,p.y);
                    terminouOlhar=true;
                }
                // Um toque muito curto pode chegar e terminar no mesmo quadro.
                if (!ativo && !(iniciou && dedo.press.wasReleasedThisFrame &&
                    dedo.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended)) continue;
                int id = dedo.touchId.ReadValue();
                if (id < 0) continue; // Não confundir o ID inválido com uma vaga livre.
                amostras[total++] = (i, id, iniciou, !ativo);
                if (iniciou) continue;
                if (lookFinger == id) manterOlhar = true;
                int indice = Array.IndexOf(fingers, id);
                if (indice >= 0) down[indice] = true;
            }
            if(!manterOlhar)
            {
                if(donoAnterior>=0&&!terminouOlhar)gestoCentralizar.Cancelar();
                lookFinger=-1;
            }
            for (int i = 0; i < fingers.Length; i++)
                if (!down[i]) fingers[i] = -1;
            return total;
        }

        internal void Update(bool gameplay, bool driving, bool retry, bool nitro = false, bool hop = false, bool navegando = false, bool reinicioMissao = false, bool passageiro = false, bool disparoNoVeiculo = true, bool armaGuardada = false, bool recargaNecessaria = true, bool chatOnline = false)
        {
            RecentrarCamera=false;
            reservarChatNaCamera = chatOnline;
            ocultarArmaGuardada = !navegando && Android && armaGuardada && (!driving || !disparoNoVeiculo) && !CostaHudContexto.Fixado(HudFixo.ControlesDeCombate);
            ocultarRecarga = !recargaNecessaria && (driving || Android && !CostaHudContexto.Fixado(HudFixo.ControlesDeCombate));
            var screen = Available && gameplay && Application.isFocused ? Touchscreen.current : null;
            if (screen is not { added: true, enabled: true })
            {
                ResetInput();
                return;
            }

            int contexto = retry ? 4 : navegando ? 3 : passageiro ? 2 : driving ? 1 : 0;
            FitLayout();
            var recorteAtual = (layoutArea, areaDosControles, escalaHudDoRecorte);
            // Draw também reajusta a geometria, mas só Update possui os dedos.
            // Compare com o recorte que capturou o gesto, não com o último desenho.
            if (telaAnterior != screen.deviceId || Android && contexto != contextoAnterior ||
                recorteDaCaptura != recorteAtual)
                ResetInput();
            recorteDaCaptura = recorteAtual;
            entradaResetada = false;
            telaAnterior = screen.deviceId;
            contextoAnterior = contexto;
            gestoCameraHabilitado=Android&&driving&&!navegando&&!passageiro&&!retry&&!ContextoDaCopa;
            if(!gestoCameraHabilitado)gestoCentralizar.Cancelar();
            var slots = screen.touches;
            const int limitePilha = 64;
            if (slots.Count > limitePilha && (espacoExtra == null || espacoExtra.Length < slots.Count))
                espacoExtra = new (int, int, bool, bool)[slots.Count];
            Span<(int Slot, int Id, bool Iniciou, bool Breve)> amostras = slots.Count <= limitePilha
                ? stackalloc (int, int, bool, bool)[slots.Count]
                : espacoExtra;
            int total = PrepararCapturas(screen, amostras);
            Array.Clear(pressed, 0, pressed.Length);
            Move = Look = stickOffset = Vector2.zero;
            // Sem contatos, PrepararCapturas já soltou os dedos e zerou down.
            if (total == 0)
                return;
            Array.Clear(down, 0, down.Length);
            bool? moverNaDireitaDaAmostra = null;
            uint? visiveisDaAmostra = null;
            Span<Rect> alvosDaAmostra=stackalloc Rect[fingers.Length];
            bool disposicaoDaAmostra=driving&&!navegando&&!retry;
            bool android = Android;
            for (int contato = 0; contato < total; contato++)
            {
                var (slot, id, iniciou, toqueBreve) = amostras[contato];
                var finger = slots[slot];
                int button = iniciou ? -1 : Array.IndexOf(fingers, id);
                if (iniciou)
                {
                    Vector2 inicio = finger.startPosition.ReadValue();
                    Vector2 origem = PontoDoRecorte(inicio);
                    bool sobreBotao = false;
                    float melhor = float.PositiveInfinity;
                    if (!visiveisDaAmostra.HasValue)
                    {
                        uint mascara = 0;
                        Disposicao disposicao=DisposicaoAtual(disposicaoDaAmostra);
                        for(int i=0;i<fingers.Length;i++)
                            if(DisponivelNoContexto(i)&&Visible(i,driving,retry,nitro,hop,navegando,
                                reinicioMissao,passageiro,disparoNoVeiculo))
                            {
                                mascara|=1u<<i;
                                alvosDaAmostra[i]=Bounds(i,disposicao);
                            }
                        visiveisDaAmostra=mascara;
                    }
                    for (int i = fingers.Length - 1; i >= 0; i--)
                    {
                        if ((visiveisDaAmostra.Value & (1u << i)) == 0) continue;
                        Rect alvo=alvosDaAmostra[i];
                        if (!alvo.Contains(origem)) continue;
                        float distancia = (alvo.center - origem).sqrMagnitude / Mathf.Max(1f, alvo.width * alvo.width);
                        // As quinas transparentes não roubam a câmera. O manche
                        // mantém sua área quadrada para facilitar encontrá-lo pelo tato.
                        if (android && i != (int)Control.Move && distancia > .25f) continue;
                        sobreBotao = true;
                        // Alguns layouts antigos preservam sobreposições:
                        // outro botão visível e livre ainda pode receber o toque.
                        if (fingers[i] >= 0 || distancia >= melhor ||
                            toqueBreve && (Control)i is Control.Move or Control.Accelerate or Control.Reverse) continue;
                        button = i;
                        melhor = distancia;
                        if (!android) break;
                    }
                    if (button >= 0)
                    {
                        fingers[button] = id;
                        pressed[button] = true;
                    }
                    // Um dedo iniciado sobre um botão sem vaga não se torna
                    // uma entrada de câmera, nem ao sair arrastando do botão.
                    if(sobreBotao&&gestoCameraHabilitado)
                    {
                        // Se o outro toque aciona um botão no mesmo quadro,
                        // prefira esse comando. Uma confirmação já levantada
                        // pela captura anterior não pode mover a câmera junto.
                        gestoCentralizar.Cancelar();RecentrarCamera=false;
                    }
                    if((!toqueBreve||gestoCameraHabilitado)&&!sobreBotao&&lookFinger<0&&!retry)
                    {
                        bool moverNaDireita=moverNaDireitaDaAmostra??=AnalogoNaDireita(driving&&!navegando);
                        float x=(inicio.x-layoutArea.xMin)/Mathf.Max(1f,layoutArea.width);
                        if(Android?AreaLivreDaCamera(layoutArea,areaDosControles,inicio,moverNaDireita,escalaHudDoRecorte,reservarChatNaCamera):
                            moverNaDireita?x<.67f:x>.33f)
                        {
                            if(!toqueBreve)lookFinger=id;
                            if(gestoCameraHabilitado)
                            {
                                Vector2 p=NormalizarGestoCamera(inicio);
                                gestoCentralizar.Comecar(id,Time.unscaledTimeAsDouble,p.x,p.y);
                                if(toqueBreve)
                                {
                                    p=NormalizarGestoCamera(finger.position.ReadValue());
                                    RecentrarCamera|=gestoCentralizar.Terminar(id,Time.unscaledTimeAsDouble,p.x,p.y);
                                }
                            }
                        }
                        else if(gestoCameraHabilitado)gestoCentralizar.Cancelar();
                    }
                }
                if (button >= 0 && (DisponivelNoContexto(button) || (Control)button == Control.Holster) && Visible(button, driving, retry, nitro, hop, navegando, reinicioMissao, passageiro, disparoNoVeiculo))
                {
                    down[button] = true;
                    if (button == (int)Control.Move)
                    {
                        Vector2 p = PontoDoRecorte(finger.position.ReadValue());
                        Rect area=visiveisDaAmostra.HasValue&&(visiveisDaAmostra.Value&(1u<<button))!=0?
                            alvosDaAmostra[button]:Bounds(button,disposicaoDaAmostra);
                        float travel = area.width * .32f;
                        var eixo = analogoDaVista.Ler(p.x - area.center.x, area.center.y - p.y,
                            travel, driving || navegando, ZonaAPe);
                        Move = new Vector2(eixo.X, eixo.Y);
                        stickOffset = new Vector2(eixo.X, -eixo.Y) * travel;
                    }
                }
                if (button >= 0 && toqueBreve)
                    fingers[button] = -1;
                if (lookFinger == id)
                {
                    if(gestoCameraHabilitado)
                    {
                        Vector2 p=NormalizarGestoCamera(finger.position.ReadValue());
                        gestoCentralizar.Mover(id,p.x,p.y);
                    }
                    Vector2 delta = finger.delta.ReadValue();
                    var seguro=CostaControlesHud.DeltaDeToque(delta.x,delta.y,Screen.width,Screen.height);
                    Look=new Vector2(seguro.X,seguro.Y);
                }
            }
            for (int i = 0; i < fingers.Length; i++)
                if (!down[i])
                    fingers[i] = -1;
        }

        internal static bool AreaLivreDaCamera(Rect segura, Rect faixaDosBotoes, Vector2 inicio, bool canhoto, float escalaHud = 1f, bool reservarChat = true)
        {
            if (!segura.Contains(inicio) || !(segura.width > 0f && segura.height > 0f)) return false;
            float x = (inicio.x - segura.xMin) / segura.width;
            float y = (segura.yMax - inicio.y) / segura.height;
            if (y < .08f || y > .98f) return false;
            // Centro superior livre para olhar. Manter as colunas do mapa
            // e dos indicadores intocadas e excluir a faixa de gestos do SO.
            if (!faixaDosBotoes.Contains(inicio))
            {
                if (!FaixaSuperiorDaCamera(segura, escalaHud, out float esquerda, out float direita)) return false;
                return x >= esquerda && x <= direita;
            }
            // A coluna de chat/PTT fica ao lado do manche (x=.286 ou .714).
            if (CostaControlesHud.BloqueioDaColunaSocial(x, y, canhoto, reservarChat)) return false;
            return canhoto ? x <= .75f : x >= .25f;
        }

        private static bool FaixaSuperiorDaCamera(Rect segura, float escalaHud, out float esquerda, out float direita)
        {
            esquerda = direita = 0f;
            if (!float.IsFinite(escalaHud) || escalaHud <= 0f || segura.width <= 0f) return false;
            float tamanhoDoMapa = Mathf.Clamp(segura.width / escalaHud * .222f, 102f, 140f);
            float margem = CostaHudLayout.MargemAndroid + 14f;
            esquerda = Mathf.Max(.18f, (tamanhoDoMapa + margem) * escalaHud / segura.width);
            direita = Mathf.Min(.82f, 1f - (CostaHudLayout.LarguraMedidor + margem) * escalaHud / segura.width);
            return esquerda <= direita;
        }

        // Só no editor. Mostra as zonas em que um gesto pode começar;
        // os botões continuam desenhados por cima e têm prioridade na entrada.
        private void DesenharAreaDaCamera()
        {
            Rect segura = layoutArea;
            if (segura.width <= 0f || segura.height <= 0f) return;
            bool canhoto = AnalogoNaDireita(editorDrivingPreview);
            float X(float x) => segura.xMin + segura.width * x;
            float Y(float y) => segura.yMax - segura.height * y;
            Rect Caixa(float esq,float baixo,float dir,float alto) =>
                Rect.MinMaxRect(esq, baixo, Mathf.Max(esq,dir), Mathf.Max(baixo,alto));
            Rect Intersecao(Rect a,Rect b) => Caixa(Mathf.Max(a.xMin,b.xMin), Mathf.Max(a.yMin,b.yMin),
                Mathf.Min(a.xMax,b.xMax), Mathf.Min(a.yMax,b.yMax));
            void Pintar(Rect r)
            {
                if (r.width <= 0f || r.height <= 0f) return;
                var tela=new Rect(r.x,AlturaDoRecorte-r.yMax,r.width,r.height);
                GUI.DrawTexture(tela,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0f,
                    new Color(.21f,.83f,.68f,.17f),0f,0f);
                // Uma borda baixa mostra exatamente a zona de início do
                // gesto no editor; não adiciona painel na partida.
                float e=Mathf.Min(2f,Mathf.Min(tela.width,tela.height)*.12f);
                Color borda=new(.31f,.96f,.79f,.46f);
                GUI.DrawTexture(new Rect(tela.x,tela.y,tela.width,e),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0f,borda,0f,0f);
                GUI.DrawTexture(new Rect(tela.x,tela.yMax-e,tela.width,e),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0f,borda,0f,0f);
            }
            void PintarFora(Rect r,Rect bloqueio)
            {
                Rect corte = Intersecao(r,bloqueio);
                if (corte.width <= 0f || corte.height <= 0f) { Pintar(r); return; }
                Pintar(Caixa(r.xMin,r.yMin,corte.xMin,r.yMax));
                Pintar(Caixa(corte.xMax,r.yMin,r.xMax,r.yMax));
                Pintar(Caixa(corte.xMin,r.yMin,corte.xMax,corte.yMin));
                Pintar(Caixa(corte.xMin,corte.yMax,corte.xMax,r.yMax));
            }
            if (FaixaSuperiorDaCamera(segura,escalaHudDoRecorte,out float esq,out float dir))
                PintarFora(Caixa(X(esq),Y(.98f),X(dir),Y(.08f)),areaDosControles);
            Rect interna = Intersecao(areaDosControles,Caixa(X(canhoto ? 0f : .25f),Y(.98f),
                X(canhoto ? .75f : 1f),Y(.08f)));
            float chat = canhoto ? .714f : .286f;
            if (previaAreaDaCamera == CostaControlesHud.PreviaCamera.Online) PintarFora(interna,Caixa(X(chat-.045f),Y(.93f),X(chat+.045f),Y(.60f)));
            else Pintar(interna);
        }

        internal static bool Visible(int index, bool driving, bool retry, bool nitro = true, bool hop = true, bool navegando = false, bool reinicioMissao = false, bool passageiro = false, bool disparoNoVeiculo = true)
        {
            Control control = (Control)index;
            if (retry)
                return control == Control.Retry || control == Control.Menu;
            if (navegando)
                return control is Control.Move or Control.Jump or Control.Use or Control.Map or Control.Bag or Control.Menu or Control.Shoulder;
            if (control == Control.Retry)
                return reinicioMissao;
            if (control is Control.Accelerate or Control.Reverse)
                return Android && driving && !passageiro;
            if (!driving)
                return true;
            return control is Control.Use or Control.Menu or Control.Map or Control.Bag
                || disparoNoVeiculo && (control is Control.Fire or Control.Aim or Control.Reload)
                || !passageiro && (control is Control.Move or Control.Jump
                    || nitro && control == Control.Sprint || hop && control == Control.Roll);
        }

        private Rect Bounds(int i, bool dirigindo)
        {
            return Bounds(i, DisposicaoAtual(dirigindo));
        }

        private Rect Bounds(int i, Disposicao disposicao)
        {
            Vector2 centro = disposicao.Centros[i];
            float tamanho = disposicao.Tamanhos[i];
            if (Android && recorteCalculado && layoutArea.width > 0f)
            {
                var limites = disposicao.Limites ??= new LimiteDeToque[DefaultCenters.Length];
                ref var limite = ref limites[i];
                if (limite.Revisao == revisaoDoRecorte && limite.Centro.x == centro.x &&
                    limite.Centro.y == centro.y && limite.Tamanho == tamanho)
                    return limite.Area;
                Rect area = CostaHudLayout.BotaoDeToque(layoutArea, areaDosControles, centro, tamanho, AlturaDoRecorte);
                limite = new LimiteDeToque { Revisao = revisaoDoRecorte, Centro = centro, Tamanho = tamanho, Area = area };
                ++disposicao.RevisaoDosLimites;
                return area;
            }
            Rect safe = layoutArea.width > 0 ? layoutArea : Screen.safeArea;
            return CostaHudLayout.BotaoDeToque(safe, areaDosControles, centro, tamanho, AlturaDoRecorte);
        }

        private bool VisivelNoEditor(int i) => Visible(i, editorDrivingPreview, false, reinicioMissao: true, passageiro: editorPassageiro);

        internal void CancelarEdicao()
        {
            if (edicaoAnteriorAPe != null)
                aPe.Copiar(edicaoAnteriorAPe);
            if (edicaoAnteriorCarro != null)
                carro.Copiar(edicaoAnteriorCarro);
            edicaoAnteriorAPe = edicaoAnteriorCarro = null;
            draggingIndex = dragFingerId = -1;
            ResetInput();
        }

        private (int A, int B, bool Dirigir)? PrimeiroConflito()
        {
            Span<Rect> retangulos = stackalloc Rect[fingers.Length];
            for (int modo = 0; modo < 2; modo++)
            {
                bool dirigindo = modo != 0;
                Disposicao atual = DisposicaoAtual(dirigindo);
                Disposicao anterior = dirigindo && carro != null ? edicaoAnteriorCarro : edicaoAnteriorAPe;
                for (int i = 0; i < fingers.Length; i++)
                    retangulos[i] = Bounds(i, atual);
                for (int a = 0; a < fingers.Length; a++)
                for (int b = a + 1; b < fingers.Length; b++)
                {
                    bool simultaneos = Visible(a, dirigindo, false, reinicioMissao: true) &&
                        Visible(b, dirigindo, false, reinicioMissao: true);
                    bool derrota = !dirigindo && Visible(a, false, true) && Visible(b, false, true);
                    if ((!simultaneos && !derrota) || !retangulos[a].Overlaps(retangulos[b]))
                        continue;
                    bool jaSobrepostos = Bounds(a, anterior).Overlaps(Bounds(b, anterior));
                    if (!jaSobrepostos || atual.Centros[a] != anterior.Centros[a] || atual.Centros[b] != anterior.Centros[b] ||
                        atual.Tamanhos[a] != anterior.Tamanhos[a] || atual.Tamanhos[b] != anterior.Tamanhos[b])
                        return (a, b, dirigindo);
                }
            }
            return null;
        }

        internal static Vector2 ScreenPoint(Vector2 p) => new(p.x, Screen.height - p.y);
        private Vector2 PontoDoRecorte(Vector2 p) => new(p.x, AlturaDoRecorte - p.y);
        private static string Title(int i, bool dirigindo) => !dirigindo ? L(English[i], PortugueseNames[i]) : (Control)i switch
        {
            Control.Move => L("Steer / Accelerate", "Dirigir / Acelerar"),
            Control.Jump => L("Brake", "Frear"),
            Control.Sprint => "Nitro",
            Control.Use => L("Exit vehicle", "Sair do veículo"),
            Control.Roll => L("Hop / wheelie", "Salto / grau"),
            _ => L(English[i], PortugueseNames[i])
        };

        internal void Draw(bool driving, bool retry, bool nitro = false, bool hop = false, bool navegando = false,
            bool reinicioMissao = false, bool passageiro = false, bool disparoNoVeiculo = true, bool conversar = false)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            FitLayout();
            bool disponivelCarro=driving&&!navegando&&!retry;
            var disposicao=DisposicaoAtual(disponivelCarro);
            for(int i=0;i<fingers.Length;i++)
                if((DisponivelNoContexto(i)||down[i]&&(Control)i==Control.Holster)&&
                    Visible(i,driving,retry,nitro,hop,navegando,reinicioMissao,passageiro,disparoNoVeiculo))
                    DrawButton(i,down[i],disponivelCarro,false,conversar,disposicao:disposicao);
        }

        private static int IconeDoBotao(int i, bool dirigindo, bool conversar) =>
            conversar && (Control)i == Control.Use ? CostaTouchIcons.Conversar :
            !dirigindo ? i : (Control)i switch
            {
                Control.Jump => CostaTouchIcons.PedalFreio,
                Control.Use when Android => CostaTouchIcons.SairDoVeiculo,
                _ => i
            };

        internal Texture2D IconeDaGuia(Control controle, bool dirigindo) =>
            icons.Icon(IconeDoBotao((int)controle, dirigindo, conversar: false));

        private readonly CostaControlesHud.CaixaGuia[] obstaculosDaGuia =
            new CostaControlesHud.CaixaGuia[DefaultCenters.Length];

        private sealed class GuiaMemorizada
        {
            internal Rect Area, Cartao;
            internal float Largura, Altura, Folga;
            internal Disposicao Disposicao;
            internal ulong Recorte, Limites;
            internal uint Mascara;
            internal bool Achou;
        }

        private readonly GuiaMemorizada[] guiasMemorizadas = new GuiaMemorizada[2];
        private int proximaGuiaMemorizada;

        private static bool MesmoNumeroDaGuia(float a, float b) =>
            BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b);

        private bool PosicionarGuiaMemorizada(Rect area, float largura, float altura, float folga,
            int n, Disposicao dispo, uint mascara, bool memorizar, out Rect cartao)
        {
            // A revisão é atualizada por Bounds antes de chegar aqui; mesma
            // máscara e revisão significam os mesmos obstáculos na mesma ordem.
            if (memorizar)
            {
                foreach (GuiaMemorizada guia in guiasMemorizadas)
                {
                    if (guia == null || !ReferenceEquals(guia.Disposicao, dispo) ||
                        guia.Recorte != revisaoDoRecorte || guia.Limites != dispo.RevisaoDosLimites ||
                        guia.Mascara != mascara ||
                        !MesmoNumeroDaGuia(guia.Area.x, area.x) || !MesmoNumeroDaGuia(guia.Area.y, area.y) ||
                        !MesmoNumeroDaGuia(guia.Area.width, area.width) || !MesmoNumeroDaGuia(guia.Area.height, area.height) ||
                        !MesmoNumeroDaGuia(guia.Largura, largura) || !MesmoNumeroDaGuia(guia.Altura, altura) ||
                        !MesmoNumeroDaGuia(guia.Folga, folga))
                        continue;
                    cartao = guia.Cartao;
                    return guia.Achou;
                }
            }

            bool achou = CostaControlesHud.PosicaoDaGuia(
                new CostaControlesHud.CaixaGuia(area.x, area.y, area.width, area.height), largura, altura, folga,
                new ReadOnlySpan<CostaControlesHud.CaixaGuia>(obstaculosDaGuia, 0, n), out var posicao);
            cartao = new Rect(posicao.X, posicao.Y, posicao.W, posicao.H);
            if (memorizar)
            {
                // Duas medidas guardam o cartão normal e a alternativa compacta.
                var nova = guiasMemorizadas[proximaGuiaMemorizada] ??= new GuiaMemorizada();
                proximaGuiaMemorizada ^= 1;
                nova.Area = area;
                nova.Cartao = cartao;
                nova.Largura = largura;
                nova.Altura = altura;
                nova.Folga = folga;
                nova.Disposicao = dispo;
                nova.Recorte = revisaoDoRecorte;
                nova.Limites = dispo.RevisaoDosLimites;
                nova.Mascara = mascara;
                nova.Achou = achou;
            }
            return achou;
        }

        internal bool PosicionarGuia(Rect area, float largura, float altura, float folga,
            bool dirigindo, bool lancha, bool nitro, bool hop, bool reinicioMissao,
            bool passageiro, bool disparoNoVeiculo, out Rect cartao)
        {
            FitLayout();
            int n = 0;
            uint mascara = 0;
            Disposicao dispo = DisposicaoAtual(dirigindo && !lancha);
            for (int i = 0; i < DefaultCenters.Length; ++i)
            {
                if ((!DisponivelNoContexto(i) && !(down[i] && (Control)i == Control.Holster)) ||
                    !Visible(i, dirigindo, false, nitro, hop, lancha, reinicioMissao, passageiro, disparoNoVeiculo))
                    continue;
                Rect b = Bounds(i, dispo);
                mascara |= 1u << i;
                obstaculosDaGuia[n++] = new CostaControlesHud.CaixaGuia(b.x, b.y, b.width, b.height);
            }
            bool memorizar = Android && recorteCalculado && layoutArea.width > 0f && DefaultCenters.Length <= 32;
            return PosicionarGuiaMemorizada(area, largura, altura, folga, n, dispo, mascara, memorizar, out cartao);
        }

        internal bool EspacoLivreParaGuia(Rect candidato, bool dirigindo, bool lancha)
        {
            FitLayout();
            // A guia mantém folga inclusive para comandos ocultos que podem
            // aparecer imediatamente após uma interação ou troca de equipamento.
            for (int i = 0; i < DefaultCenters.Length; ++i)
                if (DisponivelNoContexto(i) && Visible(i, dirigindo, false, navegando: lancha) &&
                    candidato.Overlaps(Bounds(i, dirigindo && !lancha))) return false;
            return true;
        }

        private void DrawButton(int i,bool highlighted,bool driving,bool editorMode,bool conversar=false,bool sobreposto=false,
            Disposicao disposicao=null)
        {
            disposicao??=DisposicaoAtual(driving);
            Rect area=Bounds(i,disposicao);
            float opacity=disposicao.Opacidades[i];
            float a = editorMode ? Mathf.Max(0.45f, opacity) : opacity;
            // Ícone legível, mas fundo discreto quando o polegar não está nele.
            bool discreto = Android && !editorMode && !highlighted;
            Color tint = CostaTouchIcons.CategoryTint(i);
            Color previous = GUI.color;
            GUI.color = highlighted
                ? new Color(tint.r * 0.45f, tint.g * 0.45f, tint.b * 0.45f, Mathf.Min(1f, a + 0.12f))
                : new Color(0.05f, 0.08f, 0.11f, (discreto ? .39f : .65f) * a);
            GUI.DrawTexture(area, icons.Round);
            GUI.color = highlighted
                ? editorMode ? new Color(Menta.r, Menta.g, Menta.b, 1f) : new Color(1f, 0.85f, 0.35f, 0.98f)
                : new Color(tint.r, tint.g, tint.b, (discreto ? .53f : .78f) * a);
            GUI.DrawTexture(area, icons.Rim);

            if (i == (int)Control.Move)
            {
                float thumbSize = area.width * 0.36f;
                Vector2 center = area.center + stickOffset;
                if (Android)
                {
                    // Régua física no próprio manche: o brilho acompanha o eixo efetivo
                    // depois da zona morta, inclusive no modo de direção e no canhoto.
                    float curso = area.width * .32f;
                    float lado = area.width * .044f;
                    void Marca(float x, float y)
                    {
                        float forca = Mathf.Clamp01((x * stickOffset.x + y * stickOffset.y) / curso);
                        GUI.color = new Color(tint.r, tint.g, tint.b, (.32f + forca * .68f) * a);
                        Vector2 ponto = area.center + new Vector2(x, y) * (area.width * .406f);
                        GUI.DrawTexture(new Rect(ponto.x - lado * .5f, ponto.y - lado * .5f, lado, lado), icons.Round);
                    }
                    Marca(0, -1);
                    Marca(-1, 0);
                    Marca(1, 0);
                    Marca(0, 1);
                    if (highlighted && !editorMode)
                    {
                        GUI.color = new Color(Menta.r, Menta.g, Menta.b, .52f * a);
                        GUI.DrawTexture(new Rect(center.x - thumbSize * .6f, center.y - thumbSize * .6f,
                            thumbSize * 1.2f, thumbSize * 1.2f), icons.Rim);
                    }
                }
                Rect thumb = new(center.x - thumbSize * 0.5f, center.y - thumbSize * 0.5f, thumbSize, thumbSize);
                GUI.color = new Color(tint.r, tint.g, tint.b, 0.85f * a);
                GUI.DrawTexture(thumb, icons.Round);
            }
            else
            {
                GUI.color = new Color(0.97f, 0.98f, 0.96f, 0.95f * a);
                GUI.DrawTexture(area, icons.Icon(IconeDoBotao(i, driving, conversar)));
            }
            if (sobreposto)
            {
                float lado = Mathf.Min(area.width, Mathf.Clamp(area.width * .29f, 14f, 27f));
                var aviso = new Rect(area.xMax - lado, area.y, lado, lado);
                GUI.color = new Color(.14f, .045f, .03f, .98f);
                GUI.DrawTexture(aviso, Texture2D.whiteTexture);
                GUI.color = new Color(1f, .83f, .49f, 1f);
                float x = aviso.center.x - 1f;
                GUI.DrawTexture(new Rect(x, aviso.y + lado * .20f, 2f, lado * .41f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x, aviso.y + lado * .73f, 2f, 2f), Texture2D.whiteTexture);
            }
            GUI.color = previous;
        }

        internal void Release() => icons.Release();

        private void ApplyPreset(int preset)
        {
            Disposicao disposicao = DisposicaoAtual(editorDrivingPreview);
            Vector2[] centers = disposicao.Centros;
            float[] sizes = disposicao.Tamanhos;
            float[] alphas = disposicao.Opacidades;
            if (preset == 3)
            {
                // Trocar as mãos preserva o tamanho, a opacidade e os ajustes
                // do usuário, em vez de aplicar o layout padrão novamente.
                for (int i = 0; i < centers.Length; i++)
                    centers[i].x = CostaControlesHud.EspelharCentro(centers[i].x);
                return;
            }
            for (int i = 0; i < centers.Length; i++)
            {
                centers[i] = CentroPadrao(i, editorDrivingPreview);
                sizes[i] = DefaultSize(i);
                alphas[i] = 0.85f;
            }
            if (preset == 1 && Android)
            {
                // A faixa superior é do HUD. Reutilizar a grade de cada modo em vez de
                // empilhar controles ao limitar Y pela área segura (inclui recortes).
                centers[(int)Control.Fire] = new Vector2(.10f, .48f);
                sizes[(int)Control.Fire] = .14f;
                centers[(int)Control.Retry] = new Vector2(.40f, .48f);
                if (!editorDrivingPreview)
                {
                    centers[(int)Control.Bag] = centers[(int)Control.Aim];
                    centers[(int)Control.Aim] = new Vector2(.81f, .48f);
                }
                else centers[(int)Control.Aim] = new Vector2(.81f, .55f);
                sizes[(int)Control.Aim] = .125f;
            }
            else if (preset == 1)
            {
                centers[(int)Control.Fire] = new Vector2(0.14f, Android ? .48f : .22f);
                sizes[(int)Control.Fire] = 0.14f;
                centers[(int)Control.Aim] = new Vector2(0.86f, 0.24f);
                sizes[(int)Control.Aim] = 0.125f;
                centers[(int)Control.Jump] = new Vector2(0.89f, 0.62f);
                centers[(int)Control.Crouch] = new Vector2(0.76f, 0.78f);
            }
            else if (preset == 2) // Compact
            {
                for (int i = 0; i < fingers.Length; i++)
                {
                    sizes[i] = i == 0 ? 0.22f : 0.088f;
                    alphas[i] = 0.72f;
                }
            }
        }

        private void HandleEditorDrag(Rect toolbarRect, float scale, Vector2 origem)
        {
            Rect scaledToolbar = new(origem.x + toolbarRect.x * scale, origem.y + toolbarRect.y * scale,
                toolbarRect.width * scale, toolbarRect.height * scale);

            // O ramo de toque só vale com dedo pressionado ou arrasto de toque
            // em curso; senão o mouse (laptop com tela sensível, tablet + Dex)
            // nunca alcança o fallback abaixo. Arrasto com mouse tem
            // dragFingerId < 0 e continua pelo ramo do mouse.
            bool arrastoDeMouse = draggingIndex >= 0 && dragFingerId < 0;
            bool arrastoDeToque = draggingIndex >= 0 && dragFingerId >= 0;
            bool dedoPressionado = false;
            Touchscreen tela = Available ? Touchscreen.current : null;
            if (tela != null && !arrastoDeMouse)
                foreach (var finger in tela.touches)
                    if (finger.press.isPressed || finger.press.wasPressedThisFrame)
                    {
                        dedoPressionado = true;
                        break;
                    }
            if (tela != null && !arrastoDeMouse && (arrastoDeToque || dedoPressionado))
            {
                if (Event.current.type != EventType.Repaint) return;
                bool encontrado = false;
                foreach (var finger in tela.touches)
                {
                    int id = finger.touchId.ReadValue();
                    Vector2 p = PontoDoRecorte(finger.position.ReadValue());
                    if (draggingIndex < 0 && CostaUi.DedoDoEditor(id) && finger.press.wasPressedThisFrame &&
                        finger.phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Canceled)
                    {
                        Vector2 inicio = PontoDoRecorte(finger.startPosition.ReadValue());
                        if (scaledToolbar.Contains(inicio))
                            continue;
                        for (int i = fingers.Length - 1; i >= 0; i--)
                        {
                            if (!VisivelNoEditor(i))
                                continue;
                            Rect b = Bounds(i, editorDrivingPreview);
                            if (b.Contains(inicio))
                            {
                                selected = i;
                                draggingIndex = i;
                                dragFingerId = id;
                                dragOffset = b.center - inicio;
                                break;
                            }
                        }
                    }
                    if (draggingIndex >= 0 && dragFingerId == id)
                    {
                        encontrado = true;
                        if (finger.press.isPressed)
                            MoveButtonTo(draggingIndex, p + dragOffset);
                        else
                        {
                            draggingIndex = -1;
                            dragFingerId = -1;
                        }
                    }
                }
                if (!encontrado)
                    draggingIndex = dragFingerId = -1;
                return;
            }
            if (arrastoDeToque)
                draggingIndex = dragFingerId = -1;

            Event e = Event.current;
            Vector2 mouse = GUIUtility.GUIToScreenPoint(e.mousePosition);
            if (e.type == EventType.MouseDown && e.button == 0 && !scaledToolbar.Contains(mouse))
            {
                for (int i = fingers.Length - 1; i >= 0; i--)
                {
                    if (!VisivelNoEditor(i))
                        continue;
                    Rect b = Bounds(i, editorDrivingPreview);
                    if (b.Contains(mouse))
                    {
                        selected = i;
                        draggingIndex = i;
                        dragFingerId = -1;
                        dragOffset = b.center - mouse;
                        e.Use();
                        break;
                    }
                }
            }
            else if (e.type == EventType.MouseDrag && draggingIndex >= 0)
            {
                MoveButtonTo(draggingIndex, mouse + dragOffset);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && draggingIndex >= 0)
            {
                draggingIndex = dragFingerId = -1;
                e.Use();
            }
        }

        private void MoveButtonTo(int index, Vector2 screenCenter)
        {
            Rect safe = layoutArea.width > 0 ? layoutArea : Screen.safeArea;
            float nx = Mathf.Clamp((screenCenter.x - safe.x) / Mathf.Max(1f, safe.width), 0.05f, 0.95f);
            float ny = Mathf.Clamp((screenCenter.y - (AlturaDoRecorte - safe.yMax)) / Mathf.Max(1f, safe.height), 0.08f, 0.93f);
            DisposicaoAtual(editorDrivingPreview).Centros[index] = new Vector2(nx, ny);
        }

        private static void Cartao(Rect r, Color cor)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, cor, 0f, 7f);
        }

        private bool BotaoEditor(Rect r, string texto, int id, bool destaque = false)
        {
            bool foco = GUI.enabled && (CostaUi.Hovering(r) ||
                !CostaUi.PointerActive && r.Contains(Event.current.mousePosition));
            Color fundo = destaque ? Menta : Azul;
            Cartao(r, foco ? Color.Lerp(fundo, Color.white, .14f) : fundo);
            Color antes = GUI.contentColor;
            GUI.contentColor = destaque ? Fundo : Color.white;
            bool pressionou = CostaUi.Button(r, texto, editorButtonStyle, focusId: 0x5100000 + id, animarEscala: false);
            GUI.contentColor = antes;
            return pressionou;
        }

        internal bool DrawEditor()
        {
            Rect anterior = layoutArea;
            ulong revisaoAnterior = revisaoDoRecorte;
            FitLayout();
            if (anterior != layoutArea || revisaoAnterior != revisaoDoRecorte || !Application.isFocused) draggingIndex = dragFingerId = -1;
            edicaoAnteriorAPe ??= new Disposicao(aPe);
            if (carro != null)
                edicaoAnteriorCarro ??= new Disposicao(carro);

            Vector2 origem = new(layoutArea.xMin, AlturaDoRecorte - layoutArea.yMax);
            var folha = new CostaInterfaceNativa.Editor(layoutArea.width, layoutArea.height,
                Android ? layoutArea.height - areaDosControles.height : layoutArea.height, editorToolbarBottom);
            float x = folha.X + 14, y = folha.Y + 8;
            Rect toolbar = new(folha.X, folha.Y, CostaInterfaceNativa.Editor.Largura, CostaInterfaceNativa.Editor.Altura);
            if (Application.isFocused)
                HandleEditorDrag(toolbar, folha.Escala, origem);

            if (Event.current.type == EventType.Repaint)
            {
                if (Android && previaAreaDaCamera != CostaControlesHud.PreviaCamera.Oculta) DesenharAreaDaCamera();
                var visual = PrimeiroConflito();
                for (int i = 0; i < fingers.Length; i++)
                    if (VisivelNoEditor(i))
                        DrawButton(i, i == selected, editorDrivingPreview, true, sobreposto:
                            visual is { } parVisual && parVisual.Dirigir == editorDrivingPreview &&
                            (i == parVisual.A || i == parVisual.B));
            }

            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(origem, Quaternion.identity, new Vector3(folha.Escala, folha.Escala, 1f));
            editorTitleStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft, fontSize = 16, fontStyle = FontStyle.Bold,
                normal = { textColor = Menta }, clipping = TextClipping.Clip
            };
            editorDetalhe ??= new GUIStyle(editorTitleStyle) { fontSize = 13, normal = { textColor = Color.white } };
            editorButtonStyle ??= new GUIStyle
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 15, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            Cartao(toolbar, Fundo);

            string areaDaCamera = previaAreaDaCamera switch
            {
                CostaControlesHud.PreviaCamera.Solo => L("Camera: solo", "Câmera: solo"),
                CostaControlesHud.PreviaCamera.Online => L("Camera: online", "Câm.: online"),
                _ => L("Camera area", "Área câmera")
            };
            if (Android && BotaoEditor(new Rect(x + 224, y, 119, 38),
                areaDaCamera, 10, previaAreaDaCamera != CostaControlesHud.PreviaCamera.Oculta))
                previaAreaDaCamera = CostaControlesHud.ProximaPreviaCamera(previaAreaDaCamera);
            string previa = editorPassageiro ? L("Passenger  ›", "Passageiro  ›") :
                editorDrivingPreview ? L("Driver  ›", "Motorista  ›") : L("On foot  ›", "A pé  ›");
            if (BotaoEditor(new Rect(x + 350, y, 158, 38), previa, 0))
            {
                bool proximoPassageiro = editorDrivingPreview && !editorPassageiro;
                editorDrivingPreview = !editorPassageiro;
                editorPassageiro = proximoPassageiro;
                draggingIndex = dragFingerId = -1;
                if (!VisivelNoEditor(selected))
                    selected = (int)(editorPassageiro ? Control.Use : Control.Move);
            }
            if (BotaoEditor(new Rect(x + 516, y, 160, 38), editorToolbarBottom ?
                L("Move up ↑", "Painel acima ↑") : L("Move down ↓", "Painel abaixo ↓"), 1))
                editorToolbarBottom = !editorToolbarBottom;

            Disposicao disposicao = DisposicaoAtual(editorDrivingPreview);
            float[] sizes = disposicao.Tamanhos;
            float[] alphas = disposicao.Opacidades;
            GUI.Label(new Rect(x, y + 43, 86, 38), L("Size", "Tamanho"), editorDetalhe);
            sizes[selected] = CostaUi.Slider(new Rect(x + 85, y + 43, 195, 38),
                sizes[selected], .065f, selected == 0 ? .34f : .20f, orla: true);
            GUI.Label(new Rect(x + 350, y + 43, 89, 38), L("Opacity", "Opacidade"), editorDetalhe);
            alphas[selected] = CostaUi.Slider(new Rect(x + 440, y + 43, 182, 38),
                alphas[selected], .25f, 1f, orla: true);
            if (Event.current.type == EventType.Repaint)
            {
                if (ultimoTamanho != sizes[selected])
                    tamanhoEditor = (ultimoTamanho = sizes[selected]).ToString("P1");
                if (ultimaOpacidade != alphas[selected])
                    opacidadeEditor = (ultimaOpacidade = alphas[selected]).ToString("P0");
                GUI.Label(new Rect(x + 283, y + 43, 60, 38), tamanhoEditor, editorDetalhe);
                GUI.Label(new Rect(x + 626, y + 43, 50, 38), opacidadeEditor, editorDetalhe);
            }
            if (BotaoEditor(new Rect(x, y + 87, 163, 40), L("2 fingers", "2 dedos"), 2)) ApplyPreset(0);
            if (BotaoEditor(new Rect(x + 171, y + 87, 163, 40), L("4-finger claw", "Garra 4 dedos"), 3)) ApplyPreset(1);
            if (BotaoEditor(new Rect(x + 342, y + 87, 163, 40), L("Compact", "Compacto"), 4)) ApplyPreset(2);
            if (BotaoEditor(new Rect(x + 513, y + 87, 163, 40), L("Mirror layout", "Espelhar layout"), 5)) ApplyPreset(3);

            if (BotaoEditor(new Rect(x, y + 135, 163, 41), L("Reset button", "Restaurar botão"), 6))
            {
                disposicao.Centros[selected] = CentroPadrao(selected, editorDrivingPreview);
                sizes[selected] = DefaultSize(selected);
                alphas[selected] = 0.85f;
            }
            if (BotaoEditor(new Rect(x + 171, y + 135, 163, 41), L("Reset layout", "Restaurar layout"), 7))
                ApplyPreset(0);

            bool cancelar = BotaoEditor(new Rect(x + 342, y + 135, 163, 41), L("Cancel", "Cancelar"), 8);
            var conflito = PrimeiroConflito();
            if (conflito is { } par)
            {
                string a = Title(par.A, par.Dirigir), b = Title(par.B, par.Dirigir);
                GUI.Label(new Rect(x, y - 1, Android ? 216 : 343, 21), par.Dirigir ? L("Overlap · Driver", "Sobreposição · Motorista")
                    : L("Overlap · On foot", "Sobreposição · A pé"), editorTitleStyle);
                GUI.Label(new Rect(x, y + 19, Android ? 216 : 343, 20), $"{a} / {b}", editorDetalhe);
            }
            else
            {
                GUI.Label(new Rect(x, y - 1, Android ? 216 : 343, 21), Title(selected, editorDrivingPreview), editorTitleStyle);
                GUI.Label(new Rect(x, y + 19, Android ? 216 : 343, 20), L("Drag to reposition", "Arraste o botão para mover"), editorDetalhe);
            }
            bool habilitado = GUI.enabled;
            GUI.enabled &= conflito == null;
            bool done = BotaoEditor(new Rect(x + 513, y + 135, 163, 41), conflito == null ? L("Save & close", "Salvar e sair") : L("Separate buttons", "Separe os botões"), 9, conflito == null);
            GUI.enabled = habilitado;
            GUI.matrix = old;

            if (cancelar)
            {
                CancelarEdicao();
                return true;
            }
            if (done)
            {
                draggingIndex = dragFingerId = -1;
                aPe.Salvar(false);
                carro?.Salvar(true);
                PlayerPrefs.Save();
                edicaoAnteriorAPe = edicaoAnteriorCarro = null;
                ResetInput();
            }
            return done;
        }
    }
}
