using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool chatOpen;
        private string chatDraft = "";
        private TouchScreenKeyboard chatKeyboard;
        private GUIStyle chatStyle;
        private GUIStyle chatInputStyle;
        private GUIStyle voicePillStyle;
        private readonly GUIContent chatMeasureContent = new();
        private readonly List<string> activeSpeakers = new(8);

        private void SendOnlineChat(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || session == null || !session.Online)
                return;
            if (vivoxVoice != null && vivoxVoice.IsInChannel && vivoxVoice.SendChannelMessage(raw))
                return;
            session.SendChat(raw);
        }

        private bool HandleChatInput()
        {
            if (!session.Online)
            {
                if (chatOpen)
                    CloseChat();
                return false;
            }

            if (chatKeyboard != null && chatKeyboard.status != TouchScreenKeyboard.Status.Visible)
            {
                if (chatKeyboard.status == TouchScreenKeyboard.Status.Done && !string.IsNullOrWhiteSpace(chatKeyboard.text))
                    SendOnlineChat(chatKeyboard.text);
                chatKeyboard = null;
                CloseChat();
                return true;
            }

            if (!chatOpen)
            {
                if (!inMenu && overlay == FieldOverlay.None && !deathScreen.BlocksGameplay
                    && Keyboard.current?.tKey.wasPressedThisFrame == true)
                {
                    OpenChat();
                    return true;
                }
                return false;
            }

            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                CloseChat();
                return true;
            }
            if (Keyboard.current?.enterKey.wasPressedThisFrame == true
                || Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true)
            {
                if (!string.IsNullOrWhiteSpace(chatDraft))
                    SendOnlineChat(chatDraft);
                CloseChat();
                return true;
            }
            return true;
        }

        private void OpenChat()
        {
            chatOpen = true;
            chatDraft = "";
            SetCursor(false);
            if (TouchScreenKeyboard.isSupported)
                chatKeyboard = TouchScreenKeyboard.Open("", TouchScreenKeyboardType.Default, false, false, false, false, L("Message...", "Mensagem..."), 110);
        }

        private void CloseChat()
        {
            chatOpen = false;
            chatDraft = "";
            if (!inMenu && overlay == FieldOverlay.None && !deathScreen.BlocksGameplay && Application.isFocused)
                SetCursor(true);
        }

        private void DesenharSinalDaEquipe(float largura, float altura, float agora)
        {
            var sinal = session.UltimoSinal;
            if (!session.Online || inMenu || followCamera == null || agora >= sinal.Expira
                || session.Local == null || session.Local.squad <= 0)
                return;
            Vector3 ponto = followCamera.WorldToViewportPoint(sinal.Posicao + Vector3.up * 1.35f);
            if (ponto.z <= 0f)
            {
                ponto.x = ponto.x > .5f ? .03f : .97f;
                ponto.y = .50f;
            }
            float distancia = Vector3.Distance(session.Local.pos, sinal.Posicao);
            float cx = Mathf.Clamp(ponto.x * largura, 88f, largura - 88f);
            float cy = Mathf.Clamp((1f - ponto.y) * altura, 68f, altura * .70f);
            Rect faixa = new(cx - 82f, cy, 164f, 24f);
            Color anterior = GUI.color;
            GUI.color = new Color(.06f, .16f, .20f, .92f);
            GUI.DrawTexture(faixa, Texture2D.whiteTexture);
            GUI.color = anterior;
            GUI.Label(new Rect(faixa.x + 7, faixa.y, faixa.width - 10, faixa.height),
                $"{CostaSession.NomeDoSinal(sinal.Tipo)} · {Mathf.RoundToInt(distancia)} m", voicePillStyle);
        }

        private void DrawOnlineChat()
        {
            if (session == null || (!session.Online && !session.Migrating))
                return;

            var messages = session.ChatMessages;
            bool showFeed = chatOpen;
            float now = Time.unscaledTime;
            for (int i = 0; !showFeed && i < messages.Count; i++)
                if (now - messages[i].Time < 10f)
                    showFeed = true;

            if (chatStyle == null)
            {
                chatStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    richText = false,
                    padding = new RectOffset(0, 0, 0, 0)
                };
                chatInputStyle = new GUIStyle(GUI.skin.textField) { fontSize = 14 };
                voicePillStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = false,
                    padding = new RectOffset(0, 0, 0, 0)
                };
            }

            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1000f, Screen.height / 580f), 0.9f, 1.5f);
            Matrix4x4 prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            if (Event.current.type == EventType.Repaint)
                DesenharSinalDaEquipe(w, h, now);
            float x = 18f;
            float boxW = Mathf.Min(380f, w * 0.46f);
            float bottomY = h - (CostaTouch.Available ? 148f : 74f);
            float feedTopY = bottomY - 12f;

            if (showFeed && Event.current.type == EventType.Repaint)
            {
                int drawn = 0;
                float cursorY = bottomY - 10f;
                for (int i = messages.Count - 1; i >= 0 && drawn < 6; i--)
                {
                    var msg = messages[i];
                    float age = now - msg.Time;
                    if (!chatOpen && age >= 10f)
                        continue;
                    float alpha = chatOpen ? 1f : Mathf.Clamp01(1f - Mathf.InverseLerp(8f, 10f, age));
                    string line = msg.System
                        ? LimitarTextoDoChat(msg.Text, 200)
                        : $"{LimitarTextoDoChat(msg.Sender, 32)}: {LimitarTextoDoChat(msg.Text, 200)}";
                    chatMeasureContent.text = line;
                    float textH = Mathf.Max(18f, chatStyle.CalcHeight(chatMeasureContent, boxW - 16f));
                    float boxH = textH + 6f;
                    float lineY = cursorY - boxH;
                    cursorY = lineY - 3f;

                    Color old = GUI.color;
                    GUI.color = new Color(0.03f, 0.055f, 0.085f, 0.74f * alpha);
                    GUI.DrawTexture(new Rect(x, lineY, boxW, boxH), Texture2D.whiteTexture);
                    GUI.color = msg.System
                        ? new Color(0.98f, 0.72f, 0.34f, 0.9f * alpha)
                        : new Color(0.18f, 0.82f, 0.80f, 0.85f * alpha);
                    GUI.DrawTexture(new Rect(x, lineY, 3f, boxH), Texture2D.whiteTexture);

                    bool isDm = !msg.System && msg.Sender != null && msg.Sender.StartsWith("[DM]");
                    chatStyle.normal.textColor = msg.System
                        ? new Color(0.98f, 0.76f, 0.36f, alpha)
                        : isDm
                            ? new Color(0.76f, 0.68f, 0.98f, alpha)
                            : new Color(0.96f, 0.96f, 0.94f, alpha);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(x + 9f, lineY + 3f, boxW - 15f, textH), line, chatStyle);
                    GUI.color = old;
                    feedTopY = lineY;
                    drawn++;
                }
            }

            if (vivoxVoice != null && session.Online && (chatOpen || vivoxVoice.IsInChannel))
            {
                vivoxVoice.CopyActiveSpeakers(activeSpeakers);
                if (activeSpeakers.Count > 0 || chatOpen || vivoxVoice.InputMuted || vivoxVoice.PushToTalk)
                {
                    string pttBind = pushToTalkBindingIndex >= 0 && bindings != null ? bindings.Name(pushToTalkBindingIndex) : "B";
                    string micTag = !vivoxVoice.IsInChannel
                        ? vivoxVoice.Status
                        : vivoxVoice.InputMuted
                            ? L("MIC MUTED", "MIC MUDO")
                            : vivoxVoice.PushToTalk
                                ? (vivoxVoice.IsTransmitting ? L("TRANSMITTING", "TRANSMITINDO") : $"PTT [{pttBind}]")
                                : L("VOICE ON", "VOZ ATIVA");
                    string pillText = activeSpeakers.Count > 0
                        ? micTag + " · " + string.Join(", ", activeSpeakers)
                        : micTag;
                    float pillY = (showFeed ? feedTopY : bottomY - 10f) - 24f;
                    Color old = GUI.color;
                    GUI.color = new Color(0.04f, 0.08f, 0.11f, 0.78f);
                    GUI.DrawTexture(new Rect(x, pillY, boxW, 20f), Texture2D.whiteTexture);
                    voicePillStyle.normal.textColor = (vivoxVoice.IsTransmitting && vivoxVoice.PushToTalk) || activeSpeakers.Count > 0
                        ? new Color(0.24f, 0.92f, 0.78f)
                        : vivoxVoice.InputMuted
                            ? new Color(0.96f, 0.56f, 0.42f)
                            : new Color(0.75f, 0.82f, 0.84f);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(x + 8f, pillY, boxW - 14f, 20f), pillText, voicePillStyle);
                    GUI.color = old;
                }
            }

            if (chatOpen)
            {
                touchPttHeld = false;
                Rect inputRect = new(x, bottomY - 4f, boxW - 76f, 28f);
                GUI.SetNextControlName("CostaChatInput");
                chatDraft = GUI.TextField(inputRect, chatDraft, 160, chatInputStyle);
                GUI.FocusControl("CostaChatInput");
                if (CostaUi.Button(new Rect(inputRect.xMax + 4f, bottomY - 4f, 72f, 28f), L("Send", "Enviar"), chatInputStyle))
                {
                    if (!string.IsNullOrWhiteSpace(chatDraft))
                        SendOnlineChat(chatDraft);
                    CloseChat();
                }
            }
            else if (CostaTouch.Available && session.Online)
            {
                if (CostaUi.Button(new Rect(x, bottomY - 4f, 72f, 28f), "Chat", chatInputStyle))
                    OpenChat();

                if (vivoxVoice != null && vivoxVoice.IsInChannel && vivoxVoice.PushToTalk)
                {
                    Rect pttRect = new(x + 78f, bottomY - 4f, 108f, 28f);
                    bool held = IsTouchHoldingGuiRect(pttRect, scale);
                    touchPttHeld = held;
                    Color old = GUI.color;
                    GUI.color = held ? new Color(0.18f, 0.82f, 0.80f, 0.92f) : new Color(0.08f, 0.14f, 0.18f, 0.85f);
                    GUI.DrawTexture(pttRect, Texture2D.whiteTexture);
                    GUI.color = old;
                    GUI.Label(pttRect, held ? L("Talking…", "Falando…") : L("Hold PTT", "Segurar PTT"), voicePillStyle);
                }
                else
                {
                    touchPttHeld = false;
                }
            }

            GUI.matrix = prev;
        }

        // Defesa local na exibição: o caminho externo (Vivox) não tem o teto do envio; limitar antes de medir/desenhar.
        private static string LimitarTextoDoChat(string texto, int limite)
        {
            if (string.IsNullOrEmpty(texto))
                return "";
            string limpo = texto.Replace('\r', ' ').Replace('\n', ' ');
            return limpo.Length > limite ? limpo.Substring(0, limite) : limpo;
        }

        private static bool IsTouchHoldingGuiRect(Rect guiRect, float scale)
        {
            Touchscreen ts = Touchscreen.current;
            if (ts == null)
                return false;
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touchControl = touches[i];
                if (!touchControl.press.isPressed)
                    continue;
                Vector2 pos = touchControl.position.ReadValue();
                float gx = pos.x / scale;
                float gy = (Screen.height - pos.y) / scale;
                if (guiRect.Contains(new Vector2(gx, gy)))
                    return true;
            }
            return false;
        }
    }
}
