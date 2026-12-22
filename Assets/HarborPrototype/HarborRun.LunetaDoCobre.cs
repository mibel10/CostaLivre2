using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using Luneta = CostaLivre.CostaLunetaDoCobre;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        internal static readonly Vector3 EntradaDaLuneta = CostaCity.VisitaFarol + new Vector3(-2.45f, 0f, .18f);
        private static readonly Vector3 CameraDoFarol = new(172.55f, 12.32f, 71.5f);
        private Luneta lunetaDoCobre;
        private CostaLedger.Account contaDaLuneta;
        private int slotDaLuneta;
        private bool lunetaAtiva, portuguesDaLuneta, dicasDeControleDaLuneta;
        private string nomeDaLuneta, legendaDaLuneta, ajudaDaLuneta;
        private GUIStyle tituloDaLuneta, subtituloDaLuneta, botaoDaLuneta;
        private static readonly Color FundoDaLuneta = new(.033f, .089f, .119f, .91f);
        private static readonly Color LinhaDaLuneta = new(.68f, .91f, .87f, .73f);

        private void MontarLunetaDoCobre()
        {
            Vector3 p = EntradaDaLuneta + new Vector3(.63f, 0f, 0f);
            var ferro = new Color(.18f, .25f, .25f);
            var cobre = new Color(.62f, .40f, .26f);
            harbor.Part(transform, PrimitiveType.Cylinder, "Pé da luneta", p + Vector3.up * .48f,
                new(.118f, .49f, .118f), ferro);
            harbor.Part(transform, PrimitiveType.Cylinder, "Base da luneta", p + Vector3.up * .055f,
                new(.42f, .048f, .42f), ferro);
            var tubo = harbor.Part(transform, PrimitiveType.Cylinder, "Tubo da luneta", p + Vector3.up * 1.02f,
                new(.18f, .33f, .18f), cobre, finish: HarborBlockout.Finish.Metal);
            tubo.transform.rotation = Quaternion.Euler(0f, 0f, 82f);
            harbor.Sign("LUNETA DO COBRE", p + new Vector3(-.08f, .68f, -.092f), .088f,
                new Color(.92f, .90f, .72f), 0f);
        }

        private bool ContextoDaLuneta => EntradaFotoSegura23 && Lazer22Livre && !photoActive &&
            !photoCapturePending && !photoFramePending && !AberturaAtiva && !UsandoPlanoSolo &&
            car == null && grounded && !Sliding && rollClock <= 0 && !pursuit && wantedLevel == 0 &&
            !mostrandoRegata && !pipasDasVelas.Ativa && !bandejaDoMorro.Ativa && !carrilhaoDaBrisa.Ativo &&
            !despachoDeCalado.Ativo && !mototaxiDaMare.Ativo && !circuitoDoMorro31.Ativo && !BecoAtivo &&
            !EventoSantaLuzAtivo && copaDaMare == null;
        private static bool NaLuneta(Vector3 p) => (p - EntradaDaLuneta).sqrMagnitude < 1.65f * 1.65f;
        private string DicaLuneta(Vector3 p, string usar) => NaLuneta(p) && ContextoDaLuneta
            ? textoConducao.Acao(usar, L("Look through the telescope", "Olhar pela luneta")) : "";

        private bool UsarLuneta()
        {
            if (!NaLuneta(player.transform.position) || !ContextoDaLuneta) return false;
            BeginPhotoMode();
            lunetaAtiva = true;
            contaDaLuneta = jobs.Account;
            slotDaLuneta = CostaSlots.Atual;
            lunetaDoCobre.Iniciar();
            followCamera.transform.SetPositionAndRotation(CameraDoFarol, RumoDaLuneta());
            followCamera.fieldOfView = lunetaDoCobre.Abertura;
            touch.ResetInput();
            AtualizarTextoDaLuneta();
            effects?.Play(CostaEffects.Cue.Lock, .29f);
            return true;
        }

        private Quaternion RumoDaLuneta()
        {
            Vector3 foco = lunetaDoCobre.Vista switch
            {
                Luneta.Panorama.Vila => CostaArquipelago.Vila + new Vector3(0f, .60f, 2.30f),
                Luneta.Panorama.Travessia => Vector3.Lerp(CostaArquipelago.AmarraDaIlha,
                    CostaArquipelago.AmarraDaMarina, .48f) + Vector3.up * .30f,
                _ => new Vector3(54.5f, 2.3f, 32.5f)
            };
            return Quaternion.LookRotation(foco - CameraDoFarol, Vector3.up);
        }

        private bool SessaoDaLunetaValida => photoActive && !inMenu && overlay == FieldOverlay.None &&
            !aplicativoSuspenso && !trocandoSlot && !worldLoading && !blockingWorldLoad && !worldLoadFailed &&
            enteredRun && IsSinglePlayer && CampanhaPrincipalPausada && followCamera != null &&
            !deathScreen.BlocksGameplay && contaDaLuneta != null && ReferenceEquals(contaDaLuneta, jobs?.Account) &&
            slotDaLuneta == CostaSlots.Atual;

        private bool AtualizarLunetaDoCobre()
        {
            var pad = CostaUi.MenuPad;
            if (!SessaoDaLunetaValida || Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                pad?.selectButton.wasPressedThisFrame == true || openMenu.WasPressedThisFrame())
            {
                EndPhotoMode();
                return true;
            }
            Vector2 entrada = move.ReadValue<Vector2>();
            int trocaToque = 0;
            float zoomToque = 0f;
            if (CostaTouch.Available && Touchscreen.current != null)
            {
                var layout = new LayoutDaLuneta(SafeAreaFitter.AreaDaTela);
                foreach (var dedo in Touchscreen.current.touches)
                {
                    if (!dedo.press.isPressed) continue;
                    Vector2 pos = CostaTouch.ScreenPoint(dedo.position.ReadValue());
                    bool apertou = dedo.press.wasPressedThisFrame;
                    if (apertou && layout.Sair.Contains(pos))
                    {
                        EndPhotoMode();
                        return true;
                    }
                    if (apertou && layout.Anterior.Contains(pos)) trocaToque--;
                    if (apertou && layout.Proxima.Contains(pos)) trocaToque++;
                    if (layout.Aproximar.Contains(pos)) zoomToque += 1f;
                    if (layout.Afastar.Contains(pos)) zoomToque -= 1f;
                }
            }
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .08f);
            bool mudou = lunetaDoCobre.Controlar(entrada.x, zoomToque != 0f ? zoomToque : entrada.y, dt, trocaToque);
            if (mudou || portuguesDaLuneta != Portuguese || dicasDeControleDaLuneta != CostaUi.DicasDeControle)
                AtualizarTextoDaLuneta();
            if (mudou) effects?.Play(CostaEffects.Cue.Lock, .26f);
            Transform vista = followCamera.transform;
            vista.SetPositionAndRotation(CameraDoFarol, Quaternion.Slerp(vista.rotation, RumoDaLuneta(), 1f - Mathf.Exp(-dt * 7.2f)));
            followCamera.fieldOfView = Mathf.Lerp(followCamera.fieldOfView, lunetaDoCobre.Abertura, 1f - Mathf.Exp(-dt * 12f));
            return true;
        }

        private void AtualizarTextoDaLuneta()
        {
            portuguesDaLuneta = Portuguese;
            dicasDeControleDaLuneta = CostaUi.DicasDeControle;
            string vista = lunetaDoCobre.Vista switch
            {
                Luneta.Panorama.Vila => L("Heron Island village", "Vila da Ilha das Garças"),
                Luneta.Panorama.Travessia => L("Ferry markers", "Boias da travessia"),
                _ => "Santa Luz"
            };
            nomeDaLuneta = L($"Copper telescope · {vista}", $"Luneta do Cobre · {vista}");
            var mare = Luneta.Leitura(InteriorHour, worldWeather.Rain);
            string tendencia = mare.Fase switch
            {
                Luneta.Mare.Subindo => L("rising", "subindo"),
                Luneta.Mare.Baixando => L("falling", "baixando"),
                _ => L("at the turn", "na virada")
            };
            float hora = CostaClimaVisual.Hora(InteriorHour, 12f);
            int minutos = Mathf.FloorToInt(hora * 60f);
            string horario = $"{minutos / 60:00}:{minutos % 60:00}";
            string nivel = mare.Cm > 0 ? $"+{mare.Cm}" : mare.Cm.ToString();
            legendaDaLuneta = L($"{horario} · Tide {nivel} cm ({tendencia})", $"{horario} · Maré {nivel} cm ({tendencia})");
            ajudaDaLuneta = dicasDeControleDaLuneta
                ? L("Left stick: ← → views, ↑ ↓ zoom · View: exit", "Analógico esquerdo: ← → vistas, ↑ ↓ zoom · Exibir: sair")
                : L("Move left/right to switch, up/down to zoom · Esc: exit",
                    "Mover esquerda/direita troca, cima/baixo dá zoom · Esc: sair");
        }

        private readonly struct LayoutDaLuneta
        {
            internal readonly Rect Cartao, Ajuda, Anterior, Proxima, Aproximar, Afastar, Sair;
            internal LayoutDaLuneta(Rect a)
            {
                float w = Mathf.Min(a.width - 20f, 352f), top = Screen.height - a.yMax, baixo = Screen.height - a.yMin;
                Cartao = new(a.center.x - w * .5f, top + 12f, w, 61f);
                Ajuda = new(a.center.x - w * .5f, baixo - 46f, w, 36f);
                float passo = Mathf.Min(1f, a.width / 392f);
                float x = a.center.x - 122f * passo;
                float y = baixo - 62f;
                Anterior = new(x, y, 50f * passo, 48f);
                Proxima = new(x + 64f * passo, y, 50f * passo, 48f);
                Afastar = new(x + 128f * passo, y, 50f * passo, 48f);
                Aproximar = new(x + 192f * passo, y, 50f * passo, 48f);
                Sair = new(a.xMax - 78f, top + 79f, 68f, 44f);
            }
        }

        private void DesenharLuneta()
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect a = SafeAreaFitter.AreaDaTela;
            var l = new LayoutDaLuneta(a);
            tituloDaLuneta ??= Rotulo(16);
            subtituloDaLuneta ??= Rotulo(13);
            botaoDaLuneta ??= Rotulo(16);
            Color anterior = GUI.color;
            GUI.color = Color.white;
            Bloco(l.Cartao, FundoDaLuneta, 8f);
            GUI.Label(new Rect(l.Cartao.x + 5f, l.Cartao.y + 5f, l.Cartao.width - 10f, 28f), nomeDaLuneta, tituloDaLuneta);
            GUI.Label(new Rect(l.Cartao.x + 5f, l.Cartao.y + 30f, l.Cartao.width - 10f, 23f), legendaDaLuneta, subtituloDaLuneta);
            // Marcas tradicionais de uma luneta, sem filtro ou novo passe de câmera.
            float x = a.center.x, y = Screen.height - a.center.y;
            Bloco(new Rect(x - 12f, y - .75f, 9f, 1.5f), LinhaDaLuneta, 0f);
            Bloco(new Rect(x + 3f, y - .75f, 9f, 1.5f), LinhaDaLuneta, 0f);
            Bloco(new Rect(x - .75f, y - 12f, 1.5f, 9f), LinhaDaLuneta, 0f);
            Bloco(new Rect(x - .75f, y + 3f, 1.5f, 9f), LinhaDaLuneta, 0f);
            if (CostaTouch.Available)
            {
                float legendaY = l.Anterior.yMin - 23f;
                if (legendaY >= l.Sair.yMax + 4f && l.Anterior.width >= 34f)
                {
                    Grupo(l.Anterior, l.Proxima, L("View", "Vista"));
                    Grupo(l.Afastar, l.Aproximar, "Zoom");
                }
                Botao(l.Anterior, "‹");
                Botao(l.Proxima, "›");
                Botao(l.Afastar, "−");
                Botao(l.Aproximar, "+");
                Botao(l.Sair, L("Exit", "Sair"));
            }
            else
            {
                Bloco(l.Ajuda, FundoDaLuneta, 7f);
                GUI.Label(l.Ajuda, ajudaDaLuneta, subtituloDaLuneta);
            }
            GUI.color = anterior;

            void Grupo(Rect primeiro, Rect ultimo, string texto)
            {
                Rect r = new(primeiro.xMin, primeiro.yMin - 23f, ultimo.xMax - primeiro.xMin, 20f);
                Bloco(r, FundoDaLuneta, 6f);
                GUI.Label(r, texto, subtituloDaLuneta);
            }
            void Botao(Rect r, string s) { Bloco(r, FundoDaLuneta, 6f); GUI.Label(r, s, botaoDaLuneta); }
            static void Bloco(Rect r, Color c, float raio) => GUI.DrawTexture(r, Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0, c, 0, raio);
            static GUIStyle Rotulo(int px) => new(GUI.skin.label)
            {
                fontSize = px, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip, wordWrap = false
            };
        }
    }
}
