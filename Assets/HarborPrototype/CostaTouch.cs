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
        internal enum Control
        {
            Move, Sprint, Crouch, Jump, Roll, Use, Aim, Fire, Reload, Swap, Map, Bag, Menu, Retry, Shoulder, Threaten, Holster
        }

        internal enum CenaConvidada { Nenhuma, Movimento, Pose, Revelacao, Batida }

        private static readonly string[] English =
        {
            "Move", "Run", "Crouch", "Jump", "Roll", "Use / Car", "Aim", "Fire", "Reload",
            "Swap", "Map", "Bag", "Menu", "Retry", "Shoulder", "Threaten", "Holster"
        };
        private static readonly string[] PortugueseNames =
        {
            "Mover", "Correr", "Agachar", "Pular", "Rolar", "Usar / Carro", "Mirar", "Atirar", "Recarregar",
            "Trocar", "Mapa", "Mochila", "Menu", "Repetir", "Ombro", "Ameaçar", "Guardar"
        };
        private static readonly Vector2[] DefaultCenters =
        {
            new(.13f,.76f), new(.24f,.57f), new(.66f,.88f), new(.89f,.77f), new(.77f,.80f),
            new(.91f,.56f), new(.80f,.61f), new(.92f,.39f), new(.72f,.70f), new(.58f,.87f),
            new(.76f,.13f), new(.85f,.13f), new(.94f,.13f), new(.50f,.77f), new(.65f,.13f),
            new(.64f,.56f), new(.52f,.87f)
        };

        private static readonly Vector2[] CentrosAndroid =
        {
            new(.14f,.82f), new(.26f,.56f), new(.55f,.90f), new(.94f,.90f), new(.81f,.90f),
            new(.94f,.62f), new(.81f,.62f), new(.94f,.76f), new(.81f,.76f), new(.68f,.76f),
            new(.68f,.48f), new(.81f,.48f), new(.94f,.48f), new(.15f,.48f), new(.55f,.48f),
            new(.68f,.62f), new(.68f,.90f)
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
                Control.Jump => new(.90f, .84f),
                Control.Sprint => new(.77f, .84f),
                Control.Roll => new(.64f, .84f),
                Control.Use => new(.93f, .62f),
                Control.Fire => new(.81f, .62f),
                Control.Aim => new(.69f, .62f),
                _ => CentrosAndroid[i]
            };
        }

        private sealed class Disposicao
        {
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
                for (int i = 0; i < Centros.Length; i++)
                {
                    Vector2 padrao = CentroPadrao(i, dirigindo);
                    var salvo = new Vector2(
                        Mathf.Clamp(PlayerPrefs.GetFloat($"{prefixo}PosX{i}", padrao.x), .05f, .95f),
                        Mathf.Clamp(PlayerPrefs.GetFloat($"{prefixo}PosY{i}", padrao.y), .08f, .93f));
                    bool presetAntigo = Android && !dirigindo && salvo == DefaultCenters[i];
                    Centros[i] = presetAntigo ? padrao : salvo;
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
        private bool editorToolbarBottom = true;

        private readonly CostaTouchIcons icons = new();
        private Vector2 stickOffset;
        private Rect layoutArea, areaDosControles;
        private GUIStyle editorTitleStyle;
        private GUIStyle editorButtonStyle;
        private Texture2D darkPanelTex;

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
                var layout = CostaHudLayout.Current;
                layoutArea = layout.Safe.Area;
                areaDosControles = layout.AreaDosControles;
            }
            else
                areaDosControles = layoutArea = new SafeAreaFitter(Screen.safeArea, Screen.width, Screen.height).Area;
        }

        private static float DefaultSize(int i) => Android
            ? i == 0 ? .24f : i == (int)Control.Fire ? .125f : .105f
            : i == 0 ? .26f : i == (int)Control.Fire ? .145f : .10f;

        internal bool AnalogoNaDireita(bool dirigindo) =>
            Bounds((int)Control.Move, dirigindo).center.x > layoutArea.center.x;
        internal bool DedoOcupado(int id) => id == lookFinger || Array.IndexOf(fingers, id) >= 0;

        internal bool Down(Control control) => down[(int)control];
        internal bool Pressed(Control control) => pressed[(int)control];

        internal void ResetInput()
        {
            Array.Fill(fingers, -1);
            Array.Clear(down, 0, down.Length);
            Array.Clear(pressed, 0, pressed.Length);
            lookFinger = -1;
            contextoAnterior = -1;
            Move = Look = stickOffset = Vector2.zero;
        }

        // Mesma visibilidade na captura e no desenho. As posições salvas nunca mudam com o contexto.
        private bool ocultarArmaGuardada;
        private bool DisponivelNoContexto(int indice) => VisivelComArmaGuardada((Control)indice, ocultarArmaGuardada);

        internal static bool VisivelComArmaGuardada(Control controle, bool ocultar) =>
            !ocultar || controle is not (Control.Aim or Control.Fire or Control.Holster);

        internal void Update(bool gameplay, bool driving, bool retry, bool nitro = false, bool hop = false, bool navegando = false, bool reinicioMissao = false, bool passageiro = false, bool disparoNoVeiculo = true, CenaConvidada cena = CenaConvidada.Nenhuma, bool armaGuardada = false)
        {
            ocultarArmaGuardada = Android && armaGuardada && !CostaHudContexto.Fixado(HudFixo.ControlesDeCombate);
            var screen = Touchscreen.current;
            if (!Available || !gameplay || screen == null)
            {
                ResetInput();
                return;
            }

            int contexto = cena != CenaConvidada.Nenhuma ? 5 : retry ? 4 : navegando ? 3 : passageiro ? 2 : driving ? 1 : 0;
            if (Android && contexto != contextoAnterior)
                ResetInput();
            contextoAnterior = contexto;
            FitLayout();
            Array.Clear(pressed, 0, pressed.Length);
            Array.Clear(down, 0, down.Length);
            Move = Look = stickOffset = Vector2.zero;
            bool keepLook = false;
            foreach (var finger in screen.touches)
            {
                int id = finger.touchId.ReadValue();
                int button = Array.IndexOf(fingers, id);
                bool iniciou = finger.press.wasPressedThisFrame;
                // Um toque muito curto pode chegar e terminar no mesmo quadro.
                bool toqueBreve = iniciou && !finger.press.isPressed && finger.press.wasReleasedThisFrame;
                if (!finger.press.isPressed && !toqueBreve)
                {
                    if (button >= 0)
                        fingers[button] = -1;
                    if (lookFinger == id)
                        lookFinger = -1;
                    continue;
                }

                Vector2 p = ScreenPoint(finger.position.ReadValue());
                if (iniciou)
                {
                    // O sistema pode reciclar o ID sem um quadro intermediário vazio.
                    if (button >= 0)
                        fingers[button] = -1;
                    button = -1;
                    if (lookFinger == id)
                        lookFinger = -1;
                    Vector2 origem = ScreenPoint(finger.startPosition.ReadValue());
                    for (int i = fingers.Length - 1; i >= 0; i--)
                    {
                        if (fingers[i] < 0 && DisponivelNoContexto(i) && Visible(i, driving, retry, nitro, hop, navegando, reinicioMissao, passageiro, disparoNoVeiculo, cena) && Bounds(i, driving && !navegando && !retry).Contains(origem))
                        {
                            if (toqueBreve && (Control)i == Control.Move)
                                break;
                            button = i;
                            fingers[i] = id;
                            pressed[i] = true;
                            break;
                        }
                    }
                    bool moverNaDireita = AnalogoNaDireita(driving && !navegando);
                    float limiarDeCamera = layoutArea.xMin + layoutArea.width * (moverNaDireita ? .67f : .33f);
                    if (!toqueBreve && cena == CenaConvidada.Nenhuma && button < 0 && lookFinger < 0 &&
                        (moverNaDireita ? origem.x < limiarDeCamera : origem.x > limiarDeCamera) && !retry &&
                        (!Android || origem.y >= Screen.height - areaDosControles.yMax))
                        lookFinger = id;
                }
                if (button >= 0 && (DisponivelNoContexto(button) || (Control)button == Control.Holster) && Visible(button, driving, retry, nitro, hop, navegando, reinicioMissao, passageiro, disparoNoVeiculo, cena))
                {
                    down[button] = true;
                    if (button == (int)Control.Move)
                    {
                        Rect area = Bounds(button, driving && !navegando && !retry);
                        float travel = area.width * .32f;
                        var eixo = CostaControlesHud.Analogo(p.x - area.center.x, area.center.y - p.y,
                            travel, driving || navegando);
                        Move = new Vector2(eixo.X, eixo.Y);
                        stickOffset = new Vector2(eixo.X, -eixo.Y) * travel;
                    }
                }
                if (button >= 0 && toqueBreve)
                    fingers[button] = -1;
                if (lookFinger == id)
                {
                    Look = finger.delta.ReadValue();
                    keepLook = true;
                }
            }
            for (int i = 0; i < fingers.Length; i++)
                if (!down[i])
                    fingers[i] = -1;
            if (!keepLook)
                lookFinger = -1;
        }

        internal static bool Visible(int index, bool driving, bool retry, bool nitro = true, bool hop = true, bool navegando = false, bool reinicioMissao = false, bool passageiro = false, bool disparoNoVeiculo = true, CenaConvidada cena = CenaConvidada.Nenhuma)
        {
            Control control = (Control)index;
            if (cena != CenaConvidada.Nenhuma)
                return control == Control.Menu || cena != CenaConvidada.Revelacao && control == Control.Move ||
                    (cena is CenaConvidada.Pose or CenaConvidada.Batida) && control == Control.Use;
            if (retry)
                return control == Control.Retry || control == Control.Menu;
            if (navegando)
                return control is Control.Move or Control.Jump or Control.Use or Control.Map or Control.Bag or Control.Menu;
            if (control == Control.Retry)
                return reinicioMissao;
            if (!driving)
                return true;
            return control is Control.Use or Control.Menu or Control.Map or Control.Bag
                || disparoNoVeiculo && (control is Control.Fire or Control.Aim)
                || !passageiro && (control is Control.Move or Control.Jump
                    || nitro && control == Control.Sprint || hop && control == Control.Roll);
        }

        private Rect Bounds(int i, bool dirigindo)
        {
            return Bounds(i, DisposicaoAtual(dirigindo));
        }

        private Rect Bounds(int i, Disposicao disposicao)
        {
            Rect safe = layoutArea.width > 0 ? layoutArea : Screen.safeArea;
            return CostaHudLayout.BotaoDeToque(safe, areaDosControles, disposicao.Centros[i], disposicao.Tamanhos[i], Screen.height);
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
            for (int modo = 0; modo < 2; modo++)
            {
                bool dirigindo = modo != 0;
                Disposicao atual = DisposicaoAtual(dirigindo);
                Disposicao anterior = dirigindo && carro != null ? edicaoAnteriorCarro : edicaoAnteriorAPe;
                for (int a = 0; a < fingers.Length; a++)
                for (int b = a + 1; b < fingers.Length; b++)
                {
                    bool simultaneos = Visible(a, dirigindo, false, reinicioMissao: true) &&
                        Visible(b, dirigindo, false, reinicioMissao: true);
                    bool derrota = !dirigindo && Visible(a, false, true) && Visible(b, false, true);
                    if ((!simultaneos && !derrota) || !Bounds(a, atual).Overlaps(Bounds(b, atual)))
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
        private static string Title(int i, bool dirigindo) => !dirigindo ? L(English[i], PortugueseNames[i]) : (Control)i switch
        {
            Control.Move => L("Steer / Accelerate", "Dirigir / Acelerar"),
            Control.Jump => L("Brake", "Frear"),
            Control.Sprint => "Nitro",
            Control.Use => L("Exit vehicle", "Sair do veículo"),
            Control.Roll => L("Vehicle hop", "Salto do veículo"),
            _ => L(English[i], PortugueseNames[i])
        };

        internal void Draw(bool driving, bool retry, bool nitro = false, bool hop = false, bool navegando = false, bool reinicioMissao = false, bool passageiro = false, bool disparoNoVeiculo = true, CenaConvidada cena = CenaConvidada.Nenhuma)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            FitLayout();
            for (int i = 0; i < fingers.Length; i++)
                if ((DisponivelNoContexto(i) || down[i] && (Control)i == Control.Holster) &&
                    Visible(i, driving, retry, nitro, hop, navegando, reinicioMissao, passageiro, disparoNoVeiculo, cena))
                    DrawButton(i, down[i], driving && !navegando && !retry, false, cena);
        }

        private void DrawButton(int i, bool highlighted, bool driving, bool editorMode, CenaConvidada cena = CenaConvidada.Nenhuma)
        {
            Rect area = Bounds(i, driving);
            float opacity = DisposicaoAtual(driving).Opacidades[i];
            float a = editorMode ? Mathf.Max(0.45f, opacity) : opacity;
            Color tint = CostaTouchIcons.CategoryTint(i);
            Color previous = GUI.color;
            GUI.color = highlighted
                ? new Color(tint.r * 0.45f, tint.g * 0.45f, tint.b * 0.45f, Mathf.Min(1f, a + 0.12f))
                : new Color(0.05f, 0.08f, 0.11f, 0.65f * a);
            GUI.DrawTexture(area, icons.Round);
            GUI.color = highlighted
                ? new Color(1f, 0.85f, 0.35f, 0.98f)
                : new Color(tint.r, tint.g, tint.b, 0.78f * a);
            GUI.DrawTexture(area, icons.Rim);

            if (i == (int)Control.Move)
            {
                float thumbSize = area.width * 0.36f;
                Vector2 center = area.center + stickOffset;
                Rect thumb = new(center.x - thumbSize * 0.5f, center.y - thumbSize * 0.5f, thumbSize, thumbSize);
                GUI.color = new Color(tint.r, tint.g, tint.b, 0.85f * a);
                GUI.DrawTexture(thumb, icons.Round);
            }
            else
            {
                GUI.color = new Color(0.97f, 0.98f, 0.96f, 0.95f * a);
                int iconIndex = driving ? (Control)i switch
                {
                    Control.Jump => CostaTouchIcons.PedalFreio,
                    Control.Use when Android => CostaTouchIcons.SairDoVeiculo,
                    _ => i
                } : cena == CenaConvidada.Pose && i == (int)Control.Use ? (int)Control.Swap : i;
                GUI.DrawTexture(area, icons.Icon(iconIndex));
            }
            GUI.color = previous;
        }

        internal void Release()
        {
            icons.Release();
            if (darkPanelTex != null)
                UnityEngine.Object.Destroy(darkPanelTex);
        }

        private void ApplyPreset(int preset)
        {
            Disposicao disposicao = DisposicaoAtual(editorDrivingPreview);
            Vector2[] centers = disposicao.Centros;
            float[] sizes = disposicao.Tamanhos;
            float[] alphas = disposicao.Opacidades;
            for (int i = 0; i < centers.Length; i++)
            {
                centers[i] = CentroPadrao(i, editorDrivingPreview);
                sizes[i] = DefaultSize(i);
                alphas[i] = 0.85f;
            }
            if (preset == 3)
            {
                for (int i = 0; i < centers.Length; i++)
                    centers[i].x = 1f - centers[i].x;
            }
            else if (preset == 1 && Android)
            {
                // A faixa superior é do HUD. Reutilizar a grade de cada modo em vez de
                // empilhar controles ao limitar Y pela área segura (inclui recortes).
                centers[(int)Control.Fire] = new Vector2(.10f, .48f);
                sizes[(int)Control.Fire] = .14f;
                centers[(int)Control.Retry] = new Vector2(.40f, .48f);
                centers[(int)Control.Bag] = centers[(int)Control.Aim];
                centers[(int)Control.Aim] = new Vector2(.81f, .48f);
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
                foreach (var finger in tela.touches)
                {
                    int id = finger.touchId.ReadValue();
                    Vector2 p = ScreenPoint(finger.position.ReadValue());
                    if (draggingIndex < 0 && finger.press.wasPressedThisFrame && !scaledToolbar.Contains(p))
                    {
                        for (int i = fingers.Length - 1; i >= 0; i--)
                        {
                            if (!VisivelNoEditor(i))
                                continue;
                            Rect b = Bounds(i, editorDrivingPreview);
                            if (b.Contains(p))
                            {
                                selected = i;
                                draggingIndex = i;
                                dragFingerId = id;
                                dragOffset = b.center - p;
                                break;
                            }
                        }
                    }
                    if (draggingIndex >= 0 && dragFingerId == id)
                    {
                        if (finger.press.isPressed)
                            MoveButtonTo(draggingIndex, p + dragOffset);
                        else
                        {
                            draggingIndex = -1;
                            dragFingerId = -1;
                        }
                    }
                }
                return;
            }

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
            float ny = Mathf.Clamp((screenCenter.y - (Screen.height - safe.yMax)) / Mathf.Max(1f, safe.height), 0.08f, 0.93f);
            DisposicaoAtual(editorDrivingPreview).Centros[index] = new Vector2(nx, ny);
        }

        internal bool DrawEditor()
        {
            FitLayout();
            edicaoAnteriorAPe ??= new Disposicao(aPe);
            if (carro != null)
                edicaoAnteriorCarro ??= new Disposicao(carro);
            if (Event.current.type == EventType.Repaint)
                for (int i = 0; i < fingers.Length; i++)
                    if (VisivelNoEditor(i))
                        DrawButton(i, i == selected, editorDrivingPreview, true);

            Vector2 origem = new(layoutArea.xMin, Screen.height - layoutArea.yMax);
            float scale = Mathf.Min(layoutArea.width / 820f, layoutArea.height / 470f);
            float w = layoutArea.width / scale;
            float h = layoutArea.height / scale;
            float panelW = Mathf.Min(540f, w - 24f);
            float panelH = 172f;
            float panelX = (w - panelW) * 0.5f;
            float panelY = editorToolbarBottom ? h - panelH - 12f : 12f;
            Rect toolbar = new(panelX, panelY, panelW, panelH);

            HandleEditorDrag(toolbar, scale, origem);

            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(origem, Quaternion.identity, new Vector3(scale, scale, 1f));

            if (darkPanelTex == null)
            {
                darkPanelTex = new Texture2D(1, 1);
                darkPanelTex.SetPixel(0, 0, new Color(0.05f, 0.08f, 0.11f, 0.92f));
                darkPanelTex.Apply();
            }
            editorTitleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            editorTitleStyle.normal.textColor = new Color(0.95f, 0.97f, 0.98f);
            editorButtonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };

            GUI.DrawTexture(toolbar, darkPanelTex);
            float lx = panelX + 12f;
            float ly = panelY + 8f;
            GUI.Label(new Rect(lx, ly, 230f, 22f),
                L($"HUD Editor · {Title(selected, editorDrivingPreview)}", $"Editor HUD · {Title(selected, editorDrivingPreview)}"), editorTitleStyle);

            string previa = editorPassageiro ? L("Passenger", "Passageiro") :
                editorDrivingPreview ? L("Driver", "Motorista") : L("On foot", "A pé");
            if (CostaUi.Button(new Rect(panelX + panelW - 172f, ly, 110f, 24f), previa, editorButtonStyle))
            {
                bool proximoPassageiro = editorDrivingPreview && !editorPassageiro;
                editorDrivingPreview = !editorPassageiro;
                editorPassageiro = proximoPassageiro;
                draggingIndex = dragFingerId = -1;
                if (!VisivelNoEditor(selected))
                    selected = (int)(editorPassageiro ? Control.Use : Control.Move);
            }
            Disposicao disposicao = DisposicaoAtual(editorDrivingPreview);
            float[] sizes = disposicao.Tamanhos;
            float[] alphas = disposicao.Opacidades;

            if (CostaUi.Button(new Rect(panelX + panelW - 54f, ly, 42f, 24f),
                editorToolbarBottom ? "▲" : "▼", editorButtonStyle))
                editorToolbarBottom = !editorToolbarBottom;

            // Size & Opacity sliders
            GUI.Label(new Rect(lx, ly + 32f, 80f, 20f), L("Size", "Tamanho"));
            float requested = CostaUi.Slider(new Rect(lx + 72f, ly + 35f, 165f, 18f),
                sizes[selected], .065f, selected == 0 ? .34f : .20f);
            if (!Mathf.Approximately(requested, sizes[selected]))
                sizes[selected] = requested;

            GUI.Label(new Rect(lx + 255f, ly + 32f, 80f, 20f), L("Opacity", "Opacidade"));
            alphas[selected] = CostaUi.Slider(new Rect(lx + 332f, ly + 35f, panelW - 356f, 18f),
                alphas[selected], 0.25f, 1.0f);

            // Presets row
            float row2 = ly + 64f;
            if (CostaUi.Button(new Rect(lx, row2, 108f, 26f), L("2-Finger", "2 Dedos"), editorButtonStyle))
                ApplyPreset(0);
            if (CostaUi.Button(new Rect(lx + 114f, row2, 108f, 26f), L("4-Finger Claw", "Garra 4 Dedos"), editorButtonStyle))
                ApplyPreset(1);
            if (CostaUi.Button(new Rect(lx + 228f, row2, 100f, 26f), L("Compact", "Compacto"), editorButtonStyle))
                ApplyPreset(2);
            if (CostaUi.Button(new Rect(lx + 334f, row2, 100f, 26f), L("Left-handed", "Canhoto"), editorButtonStyle))
                ApplyPreset(3);

            // Actions row
            float row3 = ly + 100f;
            if (CostaUi.Button(new Rect(lx, row3, 124f, 30f), L("Reset button", "Resetar botão"), editorButtonStyle))
            {
                disposicao.Centros[selected] = CentroPadrao(selected, editorDrivingPreview);
                sizes[selected] = DefaultSize(selected);
                alphas[selected] = 0.85f;
            }
            if (CostaUi.Button(new Rect(lx + 132f, row3, 124f, 30f), L("Reset layout", "Restaurar layout"), editorButtonStyle))
                ApplyPreset(0);

            bool cancelar = CostaUi.Button(new Rect(lx + 263f, row3, 84f, 30f), L("Cancel", "Cancelar"), editorButtonStyle);
            var conflito = PrimeiroConflito();
            if (conflito is { } par)
            {
                string a = Title(par.A, par.Dirigir), b = Title(par.B, par.Dirigir);
                string modo = par.Dirigir ? L("Driving", "Dirigindo") : L("On foot", "A pé");
                GUI.Label(new Rect(lx, ly + 132f, panelW - 22f, 22f),
                    L($"{modo}: {a} / {b} overlap. Move or resize.", $"{modo}: {a} / {b} sobrepostos. Mova ou reduza."), editorTitleStyle);
            }
            bool habilitado = GUI.enabled;
            GUI.enabled &= conflito == null;
            bool done = CostaUi.Button(new Rect(panelX + panelW - 150f, row3, 138f, 30f),
                L("Save & Close", "Salvar e Sair"), editorButtonStyle);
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
