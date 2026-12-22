using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class HarborLoadingScreen
    {
        private static readonly Color Night = new(0.015f, 0.039f, 0.055f);
        private static readonly Color Paper = new(0.99f, 0.95f, 0.87f);
        private static readonly Color Muted = new(0.77f, 0.83f, 0.83f);
        private static readonly Color Amber = new(1f, 0.72f, 0.45f);
        private readonly bool comArte;
        private static readonly (string En,string Pt)[] Dicas =
        {
            ("Tip · Use the map to set a route.", "Dica · Use o mapa para marcar um destino."),
            ("Tip · Collect your own vehicles at a garage.", "Dica · Retire seus carros numa garagem."),
            ("Tip · Explore local activities in Free Roam.", "Dica · Explore as atividades no Modo Livre."),
            ("Tip · Adjust controls and graphics in Options.", "Dica · Ajuste controles e gráficos em Opções."),
            ("Tip · Use the same game version to join a friend.","Dica · Use a mesma versão para entrar com amigos."),
            ("Tip · Drive gently for passenger comfort ratings.","Dica · Dirija suavemente para ganhar nota de conforto."),
            ("Tip · A warning means your car needs attention.","Dica · Ao receber aviso do carro, pare em segurança.")
        };
        private ResourceRequest imageRequest;

        internal HarborLoadingScreen(bool comArte = true) => this.comArte = comArte;
        private Texture2D fade, previa;
        private GUIStyle title, label, button;
        private float started;
        private int ultimoSegundoVisivel = -1, ultimoProgressoVisivel = -1;
        private bool idiomaDoTempo;
        private string tempoDecorrido;
        private string localDaFoto;
        private string destino;
        private string prefixoDoPostal, nomeDoPostal;
        private string ultimaFase, faseComDestino;
        private bool mostrarDestino;
        private int slotDaPrevia = -1;
        private CostaCheckpoint pontoDaPrevia;
        private int quadroDaPrevia;
        private int quadroPintado = -1;

        internal void Begin(int slot = -1, CostaCheckpoint ponto = null)
        {
            started = Time.unscaledTime;
            ultimoSegundoVisivel = ultimoProgressoVisivel = -1;
            if (previa != null)
                UnityEngine.Object.Destroy(previa);
            previa = null;
            slotDaPrevia=comArte?slot:-1;
            pontoDaPrevia=comArte?ponto:null;
            quadroDaPrevia = Time.frameCount;
            quadroPintado = -1;
            destino = ponto != null ? CostaCity.RegionName(ponto.position) : "";
            localDaFoto = "Santa Luz";
            nomeDoPostal = faseComDestino = null;
            mostrarDestino = !string.IsNullOrEmpty(destino) &&
                !string.Equals(localDaFoto, destino, StringComparison.OrdinalIgnoreCase);
            // Foto original do jogo. Prévia vinculada à identidade exata do checkpoint,
            // em vez de mostrar uma imagem genérica rotulada como outra região.
            // A decodificação da prévia fica para depois do primeiro quadro (ver Draw).
            if (comArte)
                imageRequest ??= Resources.LoadAsync<Texture2D>("Harbor/SantaLuzLoading");
        }

        internal void Draw(string phase, bool failed, Action retry, float progresso, bool reduzirMovimento,
            string erroDaRecarga)
        {
            if (title == null)
                CreateStyles();
            bool repintar = Event.current.type == EventType.Repaint;
            progresso = float.IsFinite(progresso) ? Mathf.Clamp01(progresso) : 0f;

            Rect screen = new(0, 0, Screen.width, Screen.height);
            Paint(screen, Night);
            if (repintar && !failed && slotDaPrevia >= 0 && previa == null)
            {
                if (quadroPintado < 0)
                    quadroPintado = Time.frameCount;
                else if (Time.frameCount > quadroDaPrevia && Time.frameCount > quadroPintado)
                {
                    previa = CostaSlots.LerPrevia(slotDaPrevia, pontoDaPrevia);
                    if (previa != null)
                    {
                        localDaFoto = destino;
                        nomeDoPostal = null;
                        mostrarDestino = false;
                    }
                    slotDaPrevia = -1;
                    pontoDaPrevia = null;
                }
            }
            Texture2D artwork = previa ?? (imageRequest is { isDone: true } ? imageRequest.asset as Texture2D : null);
            float decorrido = Mathf.Max(0f, Time.unscaledTime - started);
            float tempo = reduzirMovimento ? 0f : decorrido;
            if (artwork != null && repintar)
            {
                float travel = reduzirMovimento ? 0f : Mathf.SmoothStep(0, 1, tempo / 24f);
                float overscan = .035f * travel * screen.width;
                Color previous = GUI.color;
                GUI.color = new Color(1, 1, 1, reduzirMovimento ? 1f :
                    Mathf.SmoothStep(0f, 1f, tempo / .55f));
                GUI.DrawTexture(new Rect(-overscan, -overscan*.5f, screen.width + overscan*2, screen.height + overscan), artwork,
                    ScaleMode.ScaleAndCrop);
                GUI.color = previous;
            }
            if(artwork!=null)
            {
                Paint(screen,new Color(.021f,.032f,.043f,.24f));
                if(repintar)GUI.DrawTexture(new Rect(0,screen.height*.31f,screen.width,screen.height*.69f),fade);
            }
            else
            {
                // Capa leve: horizonte de duas cores sólidas, sem requisitar
                // foto, shader adicional ou sombra. Mantém o título legível.
                Paint(new Rect(0,0,screen.width,screen.height*.37f),new Color(.065f,.16f,.21f));
                Paint(new Rect(0,screen.height*.37f,screen.width,screen.height*.004f),new Color(.30f,.58f,.59f));
            }

            Rect safe = SafeAreaFitter.AreaDaTela;
            if (safe.width <= 0 || safe.height <= 0)
                safe = screen;
            float scale = Mathf.Max(0.35f, Mathf.Min(Mathf.Min(safe.width / 500f, safe.height / 340f), 1.35f));
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(safe.x, screen.height - safe.yMax, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            float width = safe.width / scale;
            float height = safe.height / scale;
            const float margin = 27;
            float panelWidth = Mathf.Min(550, width - margin * 2);
            float top = height - 181;
            Paint(new Rect(margin, top, 39, 3), Amber);
            // O IMGUI repete Draw entre eventos do mesmo quadro. Refaça o texto
            // apenas na chegada da foto, na troca de idioma ou na mudança de etapa.
            string nome = L("Brazilian coast", "Litoral brasileiro");
            if (artwork != null)
            {
                string prefixo = L("POSTCARD  /  ", "CARTÃO-POSTAL  /  ");
                if (nomeDoPostal == null || prefixo != prefixoDoPostal)
                {
                    prefixoDoPostal = prefixo;
                    nomeDoPostal = prefixo + localDaFoto;
                }
                nome = nomeDoPostal;
            }
            if (!failed && mostrarDestino)
            {
                if (faseComDestino == null || ultimaFase != phase)
                {
                    ultimaFase = phase;
                    faseComDestino = destino + "  ·  " + phase;
                }
                phase = faseComDestino;
            }
            GUI.Label(new Rect(margin, top + 2, panelWidth, 25), nome, label);
            GUI.Label(new Rect(margin - 1, top + 24, panelWidth + 5, 54), "Costa Livre 2", title);
            GUI.Label(new Rect(margin, top + 78, panelWidth, 41),
                failed ? erroDaRecarga ?? L("Could not load the city.", "Não foi possível carregar a cidade.") : phase, label);
            if (failed)
            {
                Rect bounds = new(margin, top + 123, 206, 46);
                Paint(bounds, Amber);
                if (CostaUi.Button(bounds, L("Back to menu", "Voltar ao menu"), button, focusId: 7730))
                    retry();
            }
            else
            {
                // A trilha avança pelas etapas concluídas. Antes da primeira,
                // texturas e troca de slot têm estado indeterminado, sem percentual.
                const int trechos = 8;
                float largura = (panelWidth - (trechos - 1) * 4f) / trechos;
                float pulso = reduzirMovimento || progresso > 0f ? 1f :
                    Mathf.Lerp(.36f, .88f, Mathf.PingPong(tempo * .8f, 1f));
                for (int i = 0; i < trechos; i++)
                {
                    float fracao = Mathf.Clamp01(progresso * trechos - i);
                    var faixa = new Rect(margin + i * (largura + 4f), top + 130f, largura, 5f);
                    Paint(faixa, new Color(.61f, .72f, .72f, .31f));
                    if (fracao > 0f)
                        Paint(new Rect(faixa.x, faixa.y, faixa.width * fracao, faixa.height), Amber);
                    else if (progresso <= 0f)
                        Paint(faixa, new Color(Amber.r, Amber.g, Amber.b, pulso * .44f));
                }
                MostrarTempoDecorrido(new Rect(margin, top + 141f, panelWidth, 24f), decorrido, progresso);
                if (repintar && decorrido >= 8f && height >= 340f && panelWidth >= 430f)
                {
                    int i = reduzirMovimento ? 0 : Mathf.FloorToInt((decorrido - 8f) / 9f) % Dicas.Length;
                    Rect cartao = new(margin, top - 40f, panelWidth, 34f);
                    Paint(cartao,new Color(Night.r,Night.g,Night.b,.82f));
                    Paint(new Rect(cartao.x,cartao.y,2f,cartao.height),Amber);
                    GUI.Label(new Rect(cartao.x + 8f,cartao.y+2f,cartao.width-16f,cartao.height-4f),
                        L(Dicas[i].En,Dicas[i].Pt),label);
                }
            }

            GUI.matrix = matrix;
        }

        internal static int PercentualDeEtapas(float progresso) =>
            !float.IsFinite(progresso) || progresso <= 0f ? -1 : progresso >= 1f ? 100 :
                Mathf.Min(99, Mathf.FloorToInt(progresso * 100f));

        private void MostrarTempoDecorrido(Rect area, float decorrido, float progresso)
        {
            if (Event.current.type != EventType.Repaint) return;
            int percentual = PercentualDeEtapas(progresso);
            int segundos = decorrido >= 8f ? Mathf.FloorToInt(decorrido) : -1;
            if (segundos < 0 && percentual < 0) return;
            if (ultimoSegundoVisivel != segundos || ultimoProgressoVisivel != percentual || idiomaDoTempo != Portuguese)
            {
                ultimoSegundoVisivel = segundos;
                ultimoProgressoVisivel = percentual;
                idiomaDoTempo = Portuguese;
                tempoDecorrido = segundos < 0 ? "" : L("Time elapsed: ", "Tempo decorrido: ") + $"{segundos / 60}:{segundos % 60:00}";
                if (percentual >= 0)
                    tempoDecorrido += (segundos >= 0 ? "  ·  " : "") + L($"Stages: {percentual}%", $"Etapas: {percentual}%");
            }
            GUI.Label(area, tempoDecorrido, label);
        }

        internal void Release()
        {
            slotDaPrevia = -1;
            pontoDaPrevia = null;
            if (imageRequest is { isDone: true, asset: Texture2D artwork })
                Resources.UnloadAsset(artwork);
            UnityEngine.Object.Destroy(previa);
            UnityEngine.Object.Destroy(fade);
        }

        private void CreateStyles()
        {
            title = Style(49, Paper, TextAnchor.MiddleLeft);
            label = Style(16, Muted, TextAnchor.MiddleLeft);
            label.wordWrap = true;
            button = Style(15, Night, TextAnchor.MiddleCenter);
            if(!comArte)return; // a capa leve não amostra textura de gradiente.
            fade = new Texture2D(1, 32, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            var colors = new Color[fade.height];
            for (int row = 0; row < fade.height; row++)
            {
                float strength = 1 - row / (fade.height - 1f);
                colors[row] = new Color(Night.r, Night.g, Night.b, Mathf.SmoothStep(0, 0.98f, strength));
            }
            fade.SetPixels(colors);
            fade.Apply(false, true);
        }

        private static GUIStyle Style(int size, Color color, TextAnchor alignment) => new(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = FontStyle.Bold,
            alignment = alignment,
            padding = new RectOffset(),
            normal = { textColor = color }
        };

        private static void Paint(Rect bounds, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
