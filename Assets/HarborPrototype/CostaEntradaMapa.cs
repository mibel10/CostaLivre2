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

        internal void Abrir()
        {
            this = default;
            abriu = true;
            quadroAbertura = Time.frameCount;
        }

        internal bool PodeInteragir => Application.isFocused && GUI.enabled &&
            (!abriu || quadroAbertura != Time.frameCount);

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
