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
        private ResourceRequest imageRequest;
        private Texture2D fade, previa;
        private GUIStyle title, label, button;
        private float started;
        private string localDaFoto;
        private string destino;
        private int slotDaPrevia = -1;
        private CostaCheckpoint pontoDaPrevia;
        private int quadroDaPrevia;
        private int quadroPintado = -1;

        internal void Begin(int slot = -1, CostaCheckpoint ponto = null)
        {
            started = Time.unscaledTime;
            if (previa != null)
                UnityEngine.Object.Destroy(previa);
            previa = null;
            slotDaPrevia = slot;
            pontoDaPrevia = ponto;
            quadroDaPrevia = Time.frameCount;
            quadroPintado = -1;
            destino = ponto != null ? CostaCity.RegionName(ponto.position) : "";
            localDaFoto = "Santa Luz";
            // Foto original do jogo. Prévia vinculada à identidade exata do checkpoint,
            // em vez de mostrar uma imagem genérica rotulada como outra região.
            // A decodificação da prévia fica para depois do primeiro quadro (ver Draw).
            imageRequest ??= Resources.LoadAsync<Texture2D>("Harbor/SantaLuzLoading");
        }

        internal void Draw(string phase, bool failed, Action retry)
        {
            if (title == null)
                CreateStyles();

            Rect screen = new(0, 0, Screen.width, Screen.height);
            Paint(screen, Night);
            if (slotDaPrevia >= 0 && previa == null)
            {
                if (quadroPintado < 0)
                    quadroPintado = Time.frameCount;
                else if (Time.frameCount > quadroDaPrevia && Time.frameCount > quadroPintado)
                {
                    previa = CostaSlots.LerPrevia(slotDaPrevia, pontoDaPrevia);
                    if (previa != null)
                        localDaFoto = destino;
                    slotDaPrevia = -1;
                    pontoDaPrevia = null;
                }
            }
            Texture2D artwork = previa ?? (imageRequest is { isDone: true } ? imageRequest.asset as Texture2D : null);
            if (artwork != null)
            {
                float travel = Mathf.SmoothStep(0, 1, (Time.unscaledTime - started) / 24f);
                float overscan = .035f * travel * Screen.width;
                Color previous = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - started) / .55f));
                GUI.DrawTexture(new Rect(-overscan, -overscan*.5f, screen.width + overscan*2, screen.height + overscan), artwork,
                    ScaleMode.ScaleAndCrop);
                GUI.color = previous;
            }
            Paint(screen, new Color(0.012f, 0.033f, 0.047f, 0.24f));
            GUI.DrawTexture(new Rect(0, Screen.height * 0.31f, Screen.width, Screen.height * 0.69f), fade);

            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0)
                safe = screen;
            float scale = Mathf.Max(0.35f, Mathf.Min(safe.width / 500f, safe.height / 340f, 1.35f));
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            float width = safe.width / scale;
            float height = safe.height / scale;
            const float margin = 27;
            float panelWidth = Mathf.Min(550, width - margin * 2);
            float top = height - 163;
            Paint(new Rect(margin, top, 39, 3), Amber);
            string nome = artwork == null ? L("Brazilian coast", "Litoral brasileiro")
                : L("POSTCARD  /  ", "CARTÃO-POSTAL  /  ") + localDaFoto;
            if (!string.IsNullOrEmpty(destino) && !string.Equals(localDaFoto, destino, StringComparison.OrdinalIgnoreCase))
                phase = destino + "  ·  " + phase;
            GUI.Label(new Rect(margin, top + 2, panelWidth, 25), nome, label);
            GUI.Label(new Rect(margin - 1, top + 24, panelWidth + 5, 54), "Costa Livre 2", title);
            GUI.Label(new Rect(margin, top + 78, panelWidth, 41),
                failed ? L("Could not load the city.", "Não foi possível carregar a cidade.") : phase, label);
            if (failed)
            {
                Rect bounds = new(margin, top + 123, 168, 31);
                Paint(bounds, Amber);
                if (CostaUi.Button(bounds, L("Back to menu", "Voltar ao menu"), button))
                    retry();
            }
            else
            {
                // A Unity não fornece percentual global para assets, geração e restauração do save.
                Paint(new Rect(margin, top + 127, panelWidth, 4), new Color(0.61f, 0.72f, 0.72f, 0.31f));
                float trecho = panelWidth * .24f;
                float pulse = Mathf.SmoothStep(0, 1, Mathf.PingPong((Time.unscaledTime - started) * .8f, 1f));
                Paint(new Rect(margin + (panelWidth - trecho) * pulse, top + 127, trecho, 4), Amber);
            }

            GUI.matrix = matrix;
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
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
