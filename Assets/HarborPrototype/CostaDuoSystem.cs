using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Dupla de Protagonistas estilo GTA V / GTA 6 (Lúcia & Jason):
    // - Roda radial de seleção ao segurar K
    // - Animação cinematográfica de câmera em 3 degraus subindo -> pan aéreo -> 3 degraus descendo
    // - Skin independente (outfit + fashion) aplicada a cada personagem na troca
    internal sealed class CostaDuoSystem
    {
        internal enum SwitchPhase { None, Ascending, Panning, Descending }

        internal bool WheelOpen { get; private set; }
        internal int HoveredIndex { get; private set; }
        internal SwitchPhase Phase { get; private set; }
        internal bool IsSwitching => Phase != SwitchPhase.None;
        internal CostaParceiroIa ParceiroIa { get; } = new();

        internal bool ChamarParceiro(int jogadoresHumanos, Vector3 pos) =>
            ParceiroIa.Chamar(jogadoresHumanos, pos.x, pos.z);

        internal OrdemParceiroIa AlternarOrdemParceiro(Vector3 ancora) =>
            ParceiroIa.AlternarOrdem(ancora.x, ancora.z);

        internal void SincronizarParceiro(int jogadoresHumanos) =>
            ParceiroIa.SincronizarSessao(jogadoresHumanos);

        private float phaseElapsed;
        private CostaDuoSave trocaPendente;
        private static readonly float[] AlturasSubida = { 18f, 52f, 118f };
        private static readonly float[] AlturasDescida = { 118f, 52f, 16f };
        private Vector3 fromPos, toPos;
        private float fromYaw, toYaw;
        private int lastZoomStep = -1;
        private Func<CostaDuoSave, bool> onMidSwitchApply;

        private GUIStyle bgStyle, titleStyle, subStyle, badgeStyle;

        internal static string NameOf(int index) => index == 0 ? "Lúcia" : "Jason";

        internal static Color AccentOf(int index) => index == 0
            ? new Color(0.95f, 0.36f, 0.54f)  // Lúcia: Costa Rosa Coral
            : new Color(0.24f, 0.78f, 0.88f); // Jason: Ciano Tático

        internal void Close()
        {
            WheelOpen = false;
            Phase = SwitchPhase.None;
            trocaPendente = null;
            onMidSwitchApply = null;
        }

        internal void OpenWheel(int currentIndex)
        {
            if (IsSwitching) return;
            WheelOpen = true;
            HoveredIndex = 1 - Mathf.Clamp(currentIndex, 0, 1);
        }

        internal void CloseWheel(bool confirm, CostaDuoSave save, Vector3 curPos, float curYaw, int curHealth,
            int curWeapon, CostaEffects effects, Func<CostaDuoSave, bool> applyProfile)
        {
            if (!WheelOpen) return;
            WheelOpen = false;
            if (!confirm || save == null || HoveredIndex == save.activeIndex) return;
            StartSwitch(save, HoveredIndex, curPos, curYaw, curHealth, curWeapon, effects, applyProfile);
        }

        internal void StartSwitch(CostaDuoSave save, int nextIndex, Vector3 curPos, float curYaw, int curHealth,
            int curWeapon, CostaEffects effects, Func<CostaDuoSave, bool> applyProfile)
        {
            if (save == null || IsSwitching) return;
            nextIndex = Mathf.Clamp(nextIndex, 0, 1);
            if (nextIndex == save.activeIndex) return;

            // O personagem ativo só muda depois de gravar esta cópia.
            var pronto = save.Copiar();
            var cur = pronto.profiles[save.activeIndex];
            cur.x = curPos.x;
            cur.y = curPos.y;
            cur.z = curPos.z;
            cur.yaw = curYaw;
            cur.health = Mathf.Clamp(curHealth, 1, 200);
            cur.equippedWeapon = curWeapon;

            pronto.activeIndex = nextIndex;
            trocaPendente = pronto;
            var nxt = pronto.profiles[nextIndex];
            fromPos = curPos;
            fromYaw = curYaw;
            toPos = new Vector3(nxt.x, nxt.y, nxt.z);
            toYaw = nxt.yaw;
            onMidSwitchApply = applyProfile;

            Phase = SwitchPhase.Ascending;
            phaseElapsed = 0f;
            lastZoomStep = -1;
            effects?.Play(CostaEffects.Cue.PanelOpen, 0.45f);
        }

        internal bool TickTransition(float dt, Camera cam, CostaDuoSave save, CostaEffects effects)
        {
            if (cam == null) return false;
            bool running = TickTransitionPose(dt, save, effects, out Vector3 pos, out Vector3 euler);
            if (IsSwitching || running)
                cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            return running;
        }

        internal bool TickTransitionPose(float dt, CostaDuoSave save, CostaEffects effects,
            out Vector3 camPos, out Vector3 camEuler)
        {
            camPos = default;
            camEuler = default;
            if (!IsSwitching || save == null) return false;
            phaseElapsed += dt;

            if (Phase == SwitchPhase.Ascending)
            {
                const float dur = 0.72f;
                int step = Mathf.Clamp(Mathf.FloorToInt((phaseElapsed / dur) * 3f), 0, 2);
                if (step != lastZoomStep)
                {
                    lastZoomStep = step;
                    effects?.Play(CostaEffects.Cue.Equip, 0.3f);
                }
                camPos = fromPos + new Vector3(0f, AlturasSubida[step], -6f - step * 4f);
                camEuler = new Vector3(72f + step * 5f, fromYaw, 0f);
                if (phaseElapsed >= dur)
                {
                    bool confirmado = onMidSwitchApply?.Invoke(trocaPendente) == true;
                    if (confirmado)
                    {
                        var alvo = trocaPendente.profiles[trocaPendente.activeIndex];
                        toPos = new Vector3(alvo.x, alvo.y, alvo.z);
                    }
                    else
                    {
                        toPos = fromPos;
                        toYaw = fromYaw;
                    }
                    Phase = confirmado ? SwitchPhase.Panning : SwitchPhase.Descending;
                    phaseElapsed = 0f;
                    lastZoomStep = -1;
                    trocaPendente = null;
                    onMidSwitchApply = null;
                }
                return true;
            }

            if (Phase == SwitchPhase.Panning)
            {
                const float dur = 0.65f;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseElapsed / dur));
                camPos = Vector3.Lerp(fromPos + Vector3.up * 118f, toPos + Vector3.up * 118f, t);
                camEuler = new Vector3(82f, Mathf.LerpAngle(fromYaw, toYaw, t), 0f);
                if (phaseElapsed >= dur)
                {
                    Phase = SwitchPhase.Descending;
                    phaseElapsed = 0f;
                    lastZoomStep = -1;
                }
                return true;
            }

            {
                const float dur = 0.66f;
                int step = Mathf.Clamp(Mathf.FloorToInt((phaseElapsed / dur) * 3f), 0, 2);
                if (step != lastZoomStep)
                {
                    lastZoomStep = step;
                    effects?.Play(CostaEffects.Cue.Equip, 0.32f);
                }
                camPos = toPos + new Vector3(0f, AlturasDescida[step], -14f + step * 4f);
                camEuler = new Vector3(74f - step * 18f, toYaw, 0f);
                if (phaseElapsed >= dur)
                {
                    Phase = SwitchPhase.None;
                    phaseElapsed = 0f;
                    effects?.Play(CostaEffects.Cue.PanelClose, 0.4f);
                    return false;
                }
                return true;
            }
        }

        internal void HandleWheelInput(Vector2 moveInput)
        {
            if (!WheelOpen) return;
            if (moveInput.x < -0.35f) HoveredIndex = 0;
            else if (moveInput.x > 0.35f) HoveredIndex = 1;
        }

        internal void DrawWheel(CostaDuoSave save)
        {
            if (!WheelOpen || save?.profiles == null) return;
            EnsureStyles();

            var safe = CostaHudLayout.Current.Safe;
            float cx = safe.Width - 138f;
            float cy = safe.Height - 138f;
            float r = 104f;

            // Fundo circular/octogonal da roda de seleção
            Color prev = GUI.color;
            GUI.color = new Color(0.03f, 0.05f, 0.07f, 0.90f);
            GUI.Box(new Rect(cx - r, cy - r, r * 2f, r * 2f), "", bgStyle);
            GUI.color = prev;

            GUI.Label(new Rect(cx - 80f, cy - r + 8f, 160f, 20f),
                L("SWITCH CHARACTER", "TROCAR PROTAGONISTA"), subStyle);

            for (int i = 0; i < 2; i++)
            {
                var p = save.profiles[i];
                float bx = i == 0 ? cx - 94f : cx + 6f;
                float by = cy - 42f;
                Rect card = new(bx, by, 88f, 92f);

                bool isHovered = HoveredIndex == i;
                bool isActive = save.activeIndex == i;
                Color accent = AccentOf(i);

                if (card.Contains(Event.current.mousePosition))
                    HoveredIndex = i;

                GUI.color = isHovered ? accent : new Color(0.14f, 0.19f, 0.23f, 0.95f);
                GUI.Box(card, "", bgStyle);
                GUI.color = prev;

                GUI.Label(new Rect(bx + 6f, by + 6f, 76f, 22f), p.name, titleStyle);
                GUI.Label(new Rect(bx + 6f, by + 26f, 76f, 16f),
                    isActive ? L("ACTIVE", "ATIVO") : L("READY", "PRONTO"), badgeStyle);

                // Barra de vida
                GUI.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
                GUI.DrawTexture(new Rect(bx + 8f, by + 48f, 72f, 6f), Texture2D.whiteTexture);
                GUI.color = accent;
                GUI.DrawTexture(new Rect(bx + 8f, by + 48f, 72f * Mathf.Clamp01(p.health / 100f), 6f), Texture2D.whiteTexture);
                GUI.color = prev;

                GUI.Label(new Rect(bx + 6f, by + 60f, 76f, 20f), $"${p.pocketCash:N0}", subStyle);
            }

            GUI.Label(new Rect(cx - 90f, cy + r - 28f, 180f, 20f),
                L("Release K or click", "Solte K para trocar"), subStyle);
        }

        private void EnsureStyles()
        {
            if (bgStyle != null) return;
            bgStyle = new GUIStyle(GUI.skin.box) { normal = { background = Texture2D.whiteTexture } };
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.82f, 0.88f, 0.90f) }
            };
            badgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = HarborBlockout.Amber }
            };
        }
    }
}
