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
        private const int MaxLinhasDoChat = 6;
        private string[] linhasDoChat;
        private int linhasVisiveisDoChat;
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
                if (chatOpen || chatKeyboard != null)
                    CloseChat(capturarCursor: false);
                return false;
            }

            if (chatOpen && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                CloseChat();
                return true;
            }

            if (chatKeyboard != null && chatKeyboard.status != TouchScreenKeyboard.Status.Visible)
            {
                if (chatOpen && chatKeyboard.status == TouchScreenKeyboard.Status.Done && !string.IsNullOrWhiteSpace(chatKeyboard.text))
                    SendOnlineChat(chatKeyboard.text);
                chatKeyboard = null;
                CloseChat();
                return true;
            }

            if (!chatOpen)
            {
                if (!inMenu && overlay == FieldOverlay.None && !deathScreen.BlocksGameplay
                    && Keyboard.current is { } teclado && bindings.AtalhoDaSala("<Keyboard>/t",
                        teclado.tKey.wasPressedThisFrame, teclado.enterKey.wasPressedThisFrame))
                {
                    OpenChat();
                    return true;
                }
                return false;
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
            InterromperPtt();
            chatOpen = true;
            chatDraft = "";
            SetCursor(false);
            if (TouchScreenKeyboard.isSupported)
                chatKeyboard = TouchScreenKeyboard.Open("", TouchScreenKeyboardType.Default, false, false, false, false, L("Message...", "Mensagem..."), 110);
        }

        private void CloseChat(bool capturarCursor = true)
        {
            chatOpen = false;
            chatDraft = "";
            if (chatKeyboard != null)
            {
                var teclado = chatKeyboard;
                chatKeyboard = null;
                teclado.active = false;
            }
            if (capturarCursor && !inMenu && overlay == FieldOverlay.None && !deathScreen.BlocksGameplay && Application.isFocused)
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

        private readonly System.Collections.Generic.List<string> falantesDaEtiqueta = new(8);
        private string microfoneDaEtiqueta, textoDaEtiqueta, teclaDaEtiquetaPtt, textoDaEtiquetaPtt;

        private string EtiquetaPtt(string tecla)
        {
            if (textoDaEtiquetaPtt == null || teclaDaEtiquetaPtt != tecla)
            {
                teclaDaEtiquetaPtt = tecla;
                textoDaEtiquetaPtt = $"PTT [{tecla}]";
            }
            return textoDaEtiquetaPtt;
        }

        private string EtiquetaDeVoz(string microfone)
        {
            if (activeSpeakers.Count == 0)
            {
                falantesDaEtiqueta.Clear();
                textoDaEtiqueta = microfoneDaEtiqueta = null;
                return microfone;
            }
            bool igual = textoDaEtiqueta != null && microfoneDaEtiqueta == microfone &&
                falantesDaEtiqueta.Count == activeSpeakers.Count;
            for (int i = 0; igual && i < activeSpeakers.Count; i++)
                igual = falantesDaEtiqueta[i] == activeSpeakers[i];
            if (igual) return textoDaEtiqueta;
            falantesDaEtiqueta.Clear();
            falantesDaEtiqueta.AddRange(activeSpeakers);
            microfoneDaEtiqueta = microfone;
            return textoDaEtiqueta = microfone + " · " + string.Join(", ", activeSpeakers);
        }

        private void DrawOnlineChat()
        {
            if (session == null || (!session.Online && !session.Migrating))
            {
                LiberarLinhasDoChat(0);
                if (textoDaEtiqueta != null)
                {
                    falantesDaEtiqueta.Clear();
                    textoDaEtiqueta = microfoneDaEtiqueta = null;
                }
                return;
            }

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

            if (!showFeed)
                LiberarLinhasDoChat(0);
            else if (Event.current.type == EventType.Repaint)
            {
                int drawn = 0;
                float cursorY = bottomY - 10f;
                for (int i = messages.Count - 1; i >= 0 && drawn < MaxLinhasDoChat; i--)
                {
                    var msg = messages[i];
                    float age = now - msg.Time;
                    if (!chatOpen && age >= 10f)
                        continue;
                    float alpha = chatOpen ? 1f : Mathf.Clamp01(1f - Mathf.InverseLerp(8f, 10f, age));
                    string line = LinhaDoChat(drawn, msg);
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
                LiberarLinhasDoChat(drawn);
            }

            // O selo não recebe eventos de entrada. Só precisa amostrar os
            // participantes e formatar texto no passe que realmente o desenha.
            if (Event.current.type==EventType.Repaint&&vivoxVoice!=null&&session.Online&&(chatOpen||vivoxVoice.IsInChannel))
            {
                vivoxVoice.CopyActiveSpeakers(activeSpeakers);
                if (activeSpeakers.Count>0||chatOpen||vivoxVoice.IsInChannel)
                {
                    string pttBind = CostaUi.DicasDeToque ? L("Hold", "Segurar") :
                        CostaUi.DicasDeControle ? !vivoxVoice.PttNoControle ? L("Enable in Voice", "Ative em Voz") :
                            CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ? L("Hold Menu", "Segure Menu") :
                            L("Hold Start", "Segure Start") :
                        pushToTalkBindingIndex >= 0 && bindings != null ? bindings.Name(pushToTalkBindingIndex) : "B";
                    string micTag = !vivoxVoice.IsInChannel
                        ? vivoxVoice.Status
                        : vivoxVoice.CapturaSuspensa
                            ? L("MIC PAUSED","MIC PAUSADO")
                        : vivoxVoice.InputMuted
                            ? L("MIC MUTED", "MIC MUDO")
                            : vivoxVoice.PushToTalk
                                ? (vivoxVoice.IsTransmitting ? L("TRANSMITTING", "TRANSMITINDO") : EtiquetaPtt(pttBind))
                                : vivoxVoice.IsTransmitting?L("MIC OPEN","MIC ABERTO"):
                                    L("MIC UNAVAILABLE","MIC INDISPONÍVEL");
                    string pillText = EtiquetaDeVoz(micTag);
                    float pillY = (showFeed ? feedTopY : bottomY - 10f) - 24f;
                    Color old = GUI.color;
                    GUI.color = new Color(0.04f, 0.08f, 0.11f, 0.78f);
                    GUI.DrawTexture(new Rect(x, pillY, boxW, 20f), Texture2D.whiteTexture);
                    // Mesmo com microfone aberto e silêncio, indique o estado.
                    GUI.color=vivoxVoice.InputMuted||vivoxVoice.CapturaSuspensa?new Color(.96f,.56f,.42f,.9f):
                        vivoxVoice.IsTransmitting?new Color(.24f,.92f,.78f,.9f):new Color(.45f,.54f,.57f,.7f);
                    GUI.DrawTexture(new Rect(x,pillY,3f,20f),Texture2D.whiteTexture);
                    voicePillStyle.normal.textColor = vivoxVoice.IsTransmitting || activeSpeakers.Count > 0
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
                var segura = CostaHudLayout.Current.Safe;
                var coluna = CostaControlesHud.ColunaDeVoz(segura.Area.width / scale, segura.Area.height / scale,
                    touch.AnalogoNaDireita(car != null && !EstouNaLancha));
                Rect chatRect = new(segura.TopLeft.x / scale + coluna.X, segura.TopLeft.y / scale + coluna.Y,
                    coluna.Largura, coluna.Altura);
                if (CostaUi.Button(chatRect, "Chat", chatInputStyle))
                    OpenChat();

                if (!chatOpen && vivoxVoice != null && vivoxVoice.IsInChannel && vivoxVoice.PushToTalk && !vivoxVoice.InputMuted)
                {
                    Rect pttRect = new(chatRect.x, chatRect.yMax + 6f, chatRect.width, chatRect.height);
                    if (Event.current.type == EventType.Repaint)
                    {
                        areaPtt = new Rect(pttRect.x * scale, Screen.height - pttRect.yMax * scale,
                            pttRect.width * scale, pttRect.height * scale);
                        quadroDoBotaoPtt = Time.frameCount;
                    }
                    bool held = gestoToquePtt.Capturado;
                    Color old = GUI.color;
                    GUI.color = held ? new Color(0.18f, 0.82f, 0.80f, 0.92f) : new Color(0.08f, 0.14f, 0.18f, 0.85f);
                    GUI.DrawTexture(pttRect, Texture2D.whiteTexture);
                    GUI.color = old;
                    GUI.Label(pttRect, held ? L("On Air", "No ar") : "PTT", voicePillStyle);
                }
                else if(!chatOpen&&vivoxVoice is {IsInChannel:true,CapturaSuspensa:false}&&(!vivoxVoice.PushToTalk||vivoxVoice.InputMuted))
                {
                    // A posição é a mesma do PTT. Não acrescente uma coluna
                    // à tela de toque quando a voz está aberta ou silenciada.
                    Rect micRect=new(chatRect.x,chatRect.yMax+6f,chatRect.width,chatRect.height);
                    if(CostaUi.Button(micRect,vivoxVoice.InputMuted?L("Mic on","Ativar mic"):L("Mute","Silenciar"),chatInputStyle))
                    {
                        InterromperPtt();
                        vivoxVoice.ToggleMicMute();
                    }
                }
            }

            GUI.matrix = prev;
        }

        // Só o rótulo final, nunca o texto bruto sem limite. A posição pode mudar
        // por chegada, expiração ou silêncio, mesmo se duas mensagens têm a mesma hora.
        private string LinhaDoChat(int indice, in CostaSession.ChatMessage mensagem)
        {
            linhasDoChat ??= new string[MaxLinhasDoChat];
            string anterior = linhasDoChat[indice];
            string autor = mensagem.Sender ?? "";
            string texto = mensagem.Text ?? "";
            int nome = mensagem.System ? 0 : System.Math.Min(autor.Length, 32);
            int inicio = mensagem.System ? 0 : nome + 2;
            int corpo = System.Math.Min(texto.Length, 200);
            if (anterior != null && anterior.Length == inicio + corpo &&
                (mensagem.System || (anterior[nome] == ':' && anterior[nome + 1] == ' ' &&
                    TrechoDoChatIgual(anterior, 0, autor, nome))) &&
                TrechoDoChatIgual(anterior, inicio, texto, corpo))
                return anterior;

            return linhasDoChat[indice] = mensagem.System
                ? LimitarTextoDoChat(texto, 200)
                : $"{LimitarTextoDoChat(autor, 32)}: {LimitarTextoDoChat(texto, 200)}";
        }

        private static bool TrechoDoChatIgual(string linha, int inicio, string bruto, int tamanho)
        {
            if (string.CompareOrdinal(linha, inicio, bruto, 0, tamanho) == 0)
                return true;
            for (int i = 0; i < tamanho; i++)
            {
                char c = bruto[i];
                if (linha[inicio + i] != (c == '\r' || c == '\n' ? ' ' : c))
                    return false;
            }
            return true;
        }

        private void LiberarLinhasDoChat(int manter)
        {
            if (manter < linhasVisiveisDoChat)
            {
                System.Array.Clear(linhasDoChat, manter, linhasVisiveisDoChat - manter);
                if (manter == 0)
                    chatMeasureContent.text = "";
            }
            linhasVisiveisDoChat = manter;
        }

        // Defesa local na exibição: o caminho externo (Vivox) não tem o teto do envio; limitar antes de medir/desenhar.
        private static string LimitarTextoDoChat(string texto, int limite)
        {
            if (string.IsNullOrEmpty(texto))
                return "";
            if (texto.Length > limite)
                texto = texto.Substring(0, limite);
            return texto.Replace('\r', ' ').Replace('\n', ' ');
        }

        private CostaControlesHud.GestoPtt gestoTeclaPtt, gestoControlePtt, gestoToquePtt;
        private Touchscreen telaDoGestoToquePtt;
        private Rect areaPtt;
        private int quadroDoBotaoPtt = -2, geracaoPtt;
        private bool entradaPttLiberada;

        private void InterromperPtt()
        {
            entradaPttLiberada = false;
            quadroDoBotaoPtt = -2;
            gestoTeclaPtt = gestoControlePtt = default;
            LimparToquePtt();
            if (vivoxVoice != null) vivoxVoice.CancelarPtt();
        }

        // LateUpdate: o mesmo quadro que abriu mapa, pausa ou chat já bloqueia a voz.
        private void AtualizarPtt()
        {
            if (vivoxVoice == null) return;
            if (!vivoxVoice.PushToTalk || !vivoxVoice.isActiveAndEnabled || !vivoxVoice.IsInChannel ||
                vivoxVoice.InputMuted || !worldReady || session?.Online != true || TransicaoDaSala ||
                !Application.isFocused || aplicativoSuspenso || pausedForFocus || inMenu || chatOpen ||
                overlay != FieldOverlay.None || entradaP1Suspensa || deathScreen.BlocksGameplay ||
                blockingWorldLoad || worldLoadFailed || trocandoSlot || cinematics?.Active == true || photoActive ||
                FalhaDaCampanhaAtiva || EmCenaDoCais || minigames?.BlocksWorld == true ||
                Time.timeScale <= 0f || openMenu?.IsPressed() == true)
            {
                InterromperPtt();
                return;
            }

            // Start confirma a volta pela pausa; essa mesma pressão nunca inicia PTT.
            if (!entradaPttLiberada || geracaoPtt != vivoxVoice.GeracaoPtt)
            {
                InterromperPtt();
                geracaoPtt = vivoxVoice.GeracaoPtt;
                entradaPttLiberada = true;
                return;
            }
            double agora = Time.unscaledTimeAsDouble;
            var dispositivo = pushToTalkKey?.activeControl?.device;
            bool tecla = gestoTeclaPtt.Ler(dispositivo?.deviceId ?? -1, pushToTalkKey?.WasPressedThisFrame() == true,
                (dispositivo is Keyboard or Mouse) && pushToTalkKey.IsPressed(), agora);
            // Start é reservado no controle: reiniciar só existe no solo, pausa é View.
            var pad = vivoxVoice.PttNoControle ? CostaUi.MenuPad : null;
            bool controle = gestoControlePtt.Ler(pad?.deviceId ?? -1, pad?.startButton.wasPressedThisFrame == true,
                pad?.startButton.isPressed == true, agora, controle: true);
            bool dedo = LerToquePtt(agora);
            vivoxVoice.SetPushToTalkHeld(tecla || controle || dedo);
        }

        private bool LerToquePtt(double agora)
        {
            var tela = Touchscreen.current;
            // O ID do contato só vale na tela que recebeu o início do gesto.
            if (!ReferenceEquals(telaDoGestoToquePtt, tela))
                LimparToquePtt();
            if (CostaTouch.Available && tela is { added: true, enabled: true } &&
                quadroDoBotaoPtt == Time.frameCount - 1)
            {
                foreach (var dedo in tela.touches)
                {
                    if (!dedo.press.isPressed) continue;
                    int id = dedo.touchId.ReadValue();
                    if ((gestoToquePtt.Capturado && gestoToquePtt.Id != id) || touch.DedoOcupado(id) ||
                        !areaPtt.Contains(dedo.position.ReadValue()) || !areaPtt.Contains(dedo.startPosition.ReadValue()))
                        continue;
                    if (gestoToquePtt.Ler(id, dedo.press.wasPressedThisFrame, true, agora))
                    {
                        telaDoGestoToquePtt = tela;
                        return true;
                    }
                }
            }
            LimparToquePtt();
            return false;
        }

        private void LimparToquePtt()
        {
            gestoToquePtt = default;
            telaDoGestoToquePtt = null;
        }
    }
}
