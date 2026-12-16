using UnityEngine;
using UnityEngine.InputSystem;

namespace CostaLivre
{
    // Por mapa, não global: uma entrada que abriu o painel não pode também
    // marcar um destino. O IMGUI pode passar por Layout várias vezes no quadro.
    internal struct CostaEntradaMapa
    {
        private bool abriu, leuToque;
        private int quadroAbertura, quadroToque, tela, alturaTela;
        private Rect recorte, quadro;
        private CostaControlesHud.ArrastoDoMapa arrasto;
        private bool leuControle, esperarManche, esperarGatilhos;
        private int quadroControle, controle;

        internal void Abrir()
        {
            this = default;
            abriu = true;
            quadroAbertura = Time.frameCount;
        }

        internal bool PodeInteragir => Application.isFocused && GUI.enabled &&
            (!abriu || quadroAbertura != Time.frameCount);

        // Ao entrar dirigindo, RT ainda pode estar acelerando e o analógico
        // movendo a câmera. Cada comando volta ao neutro de forma independente.
        internal (Vector2 Passo, float Zoom, bool Marcar) LerControle(Gamepad pad)
        {
            if (!Application.isFocused || !GUI.enabled || CostaUi.TouchPointer || !CostaUi.PadValido(pad))
            {
                leuControle = false;
                return default;
            }
            int atual = Time.frameCount;
            if (leuControle && quadroControle == atual) return default;
            bool novo = !leuControle || controle != pad.deviceId || atual != quadroControle + 1 ||
                abriu && quadroAbertura == atual;
            leuControle = true;
            quadroControle = atual;
            controle = pad.deviceId;

            Vector2 eixo = pad.rightStick.ReadValue();
            float lt = pad.leftTrigger.ReadValue(), rt = pad.rightTrigger.ReadValue();
            bool movendo = eixo.sqrMagnitude > .05f && float.IsFinite(eixo.sqrMagnitude);
            esperarManche = (novo || esperarManche) && movendo;
            // Os dois gatilhos pressionados se anulam, mas nenhum foi solto.
            esperarGatilhos = (novo || esperarGatilhos) && (lt > .05f || rt > .05f);
            float diferenca = rt - lt;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .1f);
            Vector2 passo = !esperarManche && movendo ? eixo * (180f * dt) : Vector2.zero;
            float zoom = !esperarGatilhos && Mathf.Abs(diferenca) > .05f && float.IsFinite(diferenca)
                ? diferenca * dt * 2f : 0f;
            return (passo, zoom, !novo && pad.buttonWest.wasPressedThisFrame);
        }

        internal static bool TocouMiniMapa(Rect area)
        {
            if (!Application.isFocused || !GUI.enabled || !CostaTouch.Available ||
                Touchscreen.current is not { added: true, enabled: true } dispositivo) return false;
            foreach (var dedo in dispositivo.touches)
            {
                if (!dedo.press.wasPressedThisFrame ||
                    !dedo.press.isPressed && dedo.phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Ended)
                    continue;
                Vector2 inicio = GUIUtility.ScreenToGUIPoint(CostaTouch.ScreenPoint(dedo.startPosition.ReadValue()));
                if (area.Contains(inicio)) return true;
            }
            return false;
        }

        // "area" já está no grupo do mapa; "segura" está em pixels físicos.
        // Um recorte alterado, outro dispositivo ou uma pausa invalida o traço.
        internal (Vector2 Delta, Vector2? Marcar) LerToque(Rect area, Rect segura)
        {
            if (!PodeInteragir || !CostaTouch.Available ||
                Touchscreen.current is not { added: true, enabled: true } dispositivo)
            {
                arrasto = default;
                return default;
            }
            int atual = Time.frameCount;
            if (leuToque && atual == quadroToque) return default;
            if (atual != quadroToque + 1 || tela != dispositivo.deviceId ||
                recorte != segura || quadro != area || alturaTela != Screen.height)
                arrasto = default;
            leuToque = true;
            quadroToque = atual;
            tela = dispositivo.deviceId;
            alturaTela = Screen.height;
            recorte = segura;
            quadro = area;

            var dedos = dispositivo.touches;
            int slot = -1;
            // Um slot inativo pode reter o ID e a fase do último quadro.
            // Procure antes o dono real; a ordem dos slots não é a dos eventos.
            if (arrasto.EmCurso)
            {
                for (int i = 0; i < dedos.Count; ++i)
                {
                    var dedo = dedos[i];
                    if ((!dedo.press.isPressed && !dedo.press.wasReleasedThisFrame) ||
                        dedo.touchId.ReadValue() != arrasto.Dedo) continue;
                    // ID reciclado: nunca herdar o deslocamento do contato antigo.
                    if (!dedo.press.wasPressedThisFrame) slot = i;
                    break;
                }
            }
            if (slot < 0)
            {
                arrasto = default;
                for (int i = 0; i < dedos.Count; ++i)
                {
                    var dedo = dedos[i];
                    if (!dedo.press.wasPressedThisFrame ||
                        !dedo.press.isPressed && dedo.phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Ended)
                        continue;
                    Vector2 inicio = GUIUtility.ScreenToGUIPoint(CostaTouch.ScreenPoint(dedo.startPosition.ReadValue()));
                    if (!area.Contains(inicio)) continue;
                    arrasto.Iniciar(dedo.touchId.ReadValue(), inicio.x, inicio.y);
                    slot = i;
                    break;
                }
            }
            if (slot < 0) return default;
            var dono = dedos[slot];
            Vector2 ponto = GUIUtility.ScreenToGUIPoint(CostaTouch.ScreenPoint(dono.position.ReadValue()));
            bool terminou = dono.press.wasReleasedThisFrame &&
                dono.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended;
            var trecho = arrasto.Mover(ponto.x, ponto.y, dono.press.isPressed, terminou, area.Contains(ponto));
            return (new Vector2(trecho.X, trecho.Y), trecho.Marcar ? ponto : (Vector2?)null);
        }
    }
}
