using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static readonly Vector3 EmbarqueDaRoda = CostaCity.ParkWheel + new Vector3(1.8f, .046f, -4f);
        private bool passeioNaRoda;
        private int vistaDaRoda;
        private int cabineDaRoda, slotDaRoda;
        private CostaLedger.Account contaDaRoda;
        private CostaVoltaNaRoda voltaNaRoda;
        private GUIStyle rotuloDaRoda;

        private bool PodeEmbarcarNaRoda(Vector3 p)
        {
            Vector3 d = p - EmbarqueDaRoda;
            return CostaVoltaNaRoda.PodeEmbarcar(d.x,d.y,d.z) && EntradaFotoSegura23 && Lazer22Livre &&
                grounded && car == null && !pursuit && wantedLevel == 0 && !trocandoSlot && !photoActive &&
                !photoCapturePending && !photoFramePending && !Sliding && rollClock <= 0f &&
                !AberturaAtiva && !UsandoPlanoSolo && !BecoAtivo && !EventoSantaLuzAtivo &&
                !bandejaDoMorro.Ativa && !mototaxiDaMare.Ativo;
        }

        private string DicaDaRoda(Vector3 p, string usar) => PodeEmbarcarNaRoda(p)
            ? textoConducao.Acao(usar, L("Ride the Ferris wheel", "Passear na roda-gigante")) : "";

        private bool UsarRodaDoMirante()
        {
            if (!PodeEmbarcarNaRoda(player.transform.position) || city == null) return false;
            if (!city.AcharCabineParaPasseio(out cabineDaRoda)) return false;
            BeginPhotoMode();
            passeioNaRoda = true;
            contaDaRoda = jobs.Account;
            slotDaRoda = CostaSlots.Atual;
            voltaNaRoda = default;
            vistaDaRoda = 0;
            touch.ResetInput();
            EnquadrarGondola(0f, true);
            return true;
        }

        private bool SessaoDaRodaValida => passeioNaRoda && photoActive && !inMenu && overlay == FieldOverlay.None &&
            Application.isFocused && IsSinglePlayer && CampanhaPrincipalPausada && secondPlayer == null &&
            !trocandoSlot && !aplicativoSuspenso && !worldLoading && !blockingWorldLoad && !worldLoadFailed &&
            worldReady && enteredRun && !deathScreen.BlocksGameplay && followCamera != null && city != null &&
            contaDaRoda != null && ReferenceEquals(contaDaRoda, jobs?.Account) && slotDaRoda == CostaSlots.Atual;

        private void EnquadrarGondola(float dt, bool inicial)
        {
            if (!city.AvancarGondolaDoPasseio(cabineDaRoda, dt, out Vector3 p))
            {
                EndPhotoMode();
                return;
            }
            Quaternion rumo = Quaternion.Euler(8f, CostaVoltaNaRoda.Rumo(vistaDaRoda), 0f);
            Transform vista = followCamera.transform;
            vista.SetPositionAndRotation(p + new Vector3(0f,.66f,-.62f),
                inicial || menu.ReduzirMovimento ? rumo :
                    Quaternion.Slerp(vista.rotation, rumo, 1f - Mathf.Exp(-dt * 7f)));
            followCamera.fieldOfView = 58f;
        }

        private static Rect BotaoDaRoda(Rect a, bool sair)
        {
            float w = CostaVoltaNaRoda.LarguraBotao(a.width);
            return new Rect(sair ? a.xMax - 12f - w : a.x + 12f, Screen.height - a.yMax + 12f, w, 44f);
        }

        private bool AtualizarPasseioNaRoda()
        {
            var pad = CostaUi.MenuPad;
            bool sair = !SessaoDaRodaValida || Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                pad?.buttonEast.wasPressedThisFrame == true || pad?.selectButton.wasPressedThisFrame == true ||
                openMenu.WasPressedThisFrame();
            bool trocar = Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                pad?.buttonSouth.wasPressedThisFrame == true;
            if (CostaTouch.Available && Touchscreen.current != null)
                foreach (var toque in Touchscreen.current.touches)
                {
                    if (!toque.press.wasPressedThisFrame) continue;
                    var p = CostaTouch.ScreenPoint(toque.position.ReadValue());
                    var seguros = SafeAreaFitter.AreaDaTela;
                    sair |= BotaoDaRoda(seguros, true).Contains(p);
                    trocar |= BotaoDaRoda(seguros, false).Contains(p);
                }
            if (sair) { EndPhotoMode(); return true; }
            if (trocar) vistaDaRoda = CostaVoltaNaRoda.ProximaVista(vistaDaRoda);
            EnquadrarGondola(voltaNaRoda.Passo(Time.unscaledDeltaTime), false);
            if (voltaNaRoda.Completa) EndPhotoMode();
            return true;
        }

        private void DesenharPasseioDaRoda()
        {
            if (Event.current.type != EventType.Repaint) return;
            var a = SafeAreaFitter.AreaDaTela;
            rotuloDaRoda ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14,
                fontStyle = FontStyle.Bold, clipping = TextClipping.Clip };
            rotuloDaRoda.normal.textColor = Color.white;
            string vista = vistaDaRoda switch
            {
                1 => L("View · Coast", "Vista · Litoral"),
                2 => L("View · Mirante Park", "Vista · Parque Mirante"),
                _ => L("View · Santa Luz", "Vista · Santa Luz")
            };
            if (CostaTouch.Available)
            {
                DesenharRotuloDaRoda(BotaoDaRoda(a, false), L("View", "Vista"));
                DesenharRotuloDaRoda(BotaoDaRoda(a, true), L("Exit", "Sair"));
            }
            else
            {
                float w = Mathf.Min(a.width - 24f, 400f);
                DesenharRotuloDaRoda(new Rect(a.center.x - w*.5f, Screen.height-a.yMin-55f, w, 36f),
                    CostaUi.DicasDeControle ? L("A: View · B: Exit", "A: Vista · B: Sair") :
                    L("Space: View · Esc: Exit", "Espaço: Vista · Esc: Sair"));
            }
            float titulo = Mathf.Min(206f, a.width - 204f);
            if (titulo > 78f)
            {
                Rect placa = new(a.center.x-titulo*.5f, Screen.height-a.yMax+12f, titulo, 44f);
                DesenharRotuloDaRoda(placa, vista);
                if (a.height >= 66f)
                {
                    Color anterior = GUI.color;
                    Rect trilho = new(placa.x + 8f, placa.yMax - 5f, placa.width - 16f, 2f);
                    GUI.color = new Color(.28f,.35f,.39f,.85f);
                    GUI.DrawTexture(trilho, Texture2D.whiteTexture);
                    GUI.color = new Color(.37f,.86f,.72f,.95f);
                    trilho.width *= voltaNaRoda.Progresso;
                    GUI.DrawTexture(trilho, Texture2D.whiteTexture);
                    GUI.color = anterior;
                }
            }
        }

        private void DesenharRotuloDaRoda(Rect r, string legenda)
        {
            Color anterior = GUI.color;
            GUI.color = new Color(.025f,.065f,.085f,.88f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = anterior;
            GUI.Label(r, legenda, rotuloDaRoda);
        }
    }
}
