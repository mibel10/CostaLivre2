using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Roda radial local de armas/rádio (Ideia 10 — PC/Xbox).
    // Nunca altera Time.timeScale diretamente: apenas informa a escala desejada
    // para que HarborRun aplique slow-motion exclusivamente em sessão solo.
    internal sealed class CostaRodaRadial
    {
        internal const float EscalaSlowMoSolo = .25f;
        internal enum Fatia { Pistola = 0, Pesada = 1, Faca = 2, Radio = 3 }

        internal bool Aberta { get; private set; }
        internal int Selecionada { get; private set; } = -1;
        internal float EscalaDesejada => Aberta ? EscalaSlowMoSolo : 1f;

        private float abertura;
        private Vector2 direcaoAcumulada;
        private GUIStyle estiloTitulo, estiloSub;
        private Texture2D fundoEscuro;
        private string cacheRadioTexto, cacheRadioRotulo, cacheBotao, cacheDicaTexto;
        private bool cacheRadioControle, cacheDicaControle, cacheDicaSlowMo, cacheDicaPt;

        internal void Abrir()
        {
            if (Aberta) return;
            Aberta = true;
            direcaoAcumulada = Vector2.zero;
        }

        internal bool Fechar(out Fatia escolhida)
        {
            escolhida = (Fatia)Mathf.Clamp(Selecionada, 0, 3);
            bool tinhaEscolha = Aberta && Selecionada >= 0;
            Aberta = false;
            Selecionada = -1;
            direcaoAcumulada = Vector2.zero;
            return tinhaEscolha;
        }

        internal void Cancelar()
        {
            Aberta = false;
            Selecionada = -1;
            abertura = 0f;
            direcaoAcumulada = Vector2.zero;
        }

        internal bool Atualizar(float dt, Vector2 deltaPonteiro, int armaAtual,
            Vector2 eixoControle = default, bool usandoControle = false)
        {
            float alvo = Aberta ? 1f : 0f;
            abertura = Mathf.MoveTowards(abertura, alvo, Mathf.Max(0f, dt) * 8.5f);
            if (!Aberta) return false;

            if (Selecionada < 0)
                Selecionada = armaAtual == HarborArsenal.Knife ? 2 : armaAtual > 0 ? 1 : 0;

            int nova;
            if (usandoControle)
            {
                if (eixoControle.sqrMagnitude < 0.20f) return false;
                if (Mathf.Abs(eixoControle.y) >= Mathf.Abs(eixoControle.x))
                    nova = eixoControle.y > 0f ? (int)Fatia.Pesada : (int)Fatia.Radio;
                else
                    nova = eixoControle.x < 0f ? (int)Fatia.Pistola : (int)Fatia.Faca;
            }
            else
            {
                direcaoAcumulada += deltaPonteiro;
                if (direcaoAcumulada.magnitude > 90f)
                    direcaoAcumulada = direcaoAcumulada.normalized * 90f;

                if (direcaoAcumulada.sqrMagnitude < 196f) return false;

                if (Mathf.Abs(direcaoAcumulada.y) >= Mathf.Abs(direcaoAcumulada.x))
                    nova = direcaoAcumulada.y < 0f ? (int)Fatia.Pesada : (int)Fatia.Radio;
                else
                    nova = direcaoAcumulada.x < 0f ? (int)Fatia.Pistola : (int)Fatia.Faca;
            }

            if (nova == Selecionada) return false;
            Selecionada = nova;
            return true;
        }

        internal void Desenhar(float w, float h, string radioAtual, bool armaPesadaPossuida, bool soloSlowMo,
            bool usandoControle = false, string botaoAbertura = "LB", bool altoContraste = false)
        {
            if (abertura <= .01f || Event.current.type != EventType.Repaint) return;

            if (fundoEscuro == null)
            {
                fundoEscuro = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                fundoEscuro.SetPixel(0, 0, Color.white);
                fundoEscuro.Apply();
            }
            if (estiloTitulo == null)
            {
                estiloTitulo = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 18
                };
                estiloSub = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12
                };
            }

            Color anterior = GUI.color;
            GUI.color = new Color(.03f, .05f, .08f, abertura * (altoContraste ? .76f : .52f));
            GUI.DrawTexture(new Rect(0, 0, w, h), fundoEscuro);

            float cx = w * .5f;
            float cy = h * .5f;
            float raio = Mathf.Min(w, h) * .17f * (.85f + .15f * abertura);

            string dicaPistola = usandoControle ? "←" : "1";
            string dicaPesada = armaPesadaPossuida ? (usandoControle ? "↑" : "2") : L("Locked", "Bloq.");
            string dicaFaca = usandoControle ? "→" : "3";
            string radioNorm = radioAtual ?? "";
            if (!ReferenceEquals(cacheRadioTexto, radioNorm) || cacheRadioControle != usandoControle)
            {
                cacheRadioTexto = radioNorm;
                cacheRadioControle = usandoControle;
                cacheRadioRotulo = usandoControle
                    ? (radioNorm.Length == 0 ? "↓" : "↓ · " + radioNorm)
                    : (radioNorm.Length == 0 ? "]" : radioNorm);
            }
            string dicaRadio = cacheRadioRotulo;

            DesenharCartao(cx - raio, cy, L("Pistol", "Pistola"), dicaPistola, Selecionada == 0, true, altoContraste);
            DesenharCartao(cx, cy - raio * .85f, L("Heavy", "Pesada"), dicaPesada, Selecionada == 1, armaPesadaPossuida, altoContraste);
            DesenharCartao(cx + raio, cy, L("Knife", "Faca"), dicaFaca, Selecionada == 2, true, altoContraste);
            DesenharCartao(cx, cy + raio * .85f, L("Radio +", "Rádio +"), dicaRadio, Selecionada == 3, true, altoContraste);

            estiloSub.normal.textColor = altoContraste
                ? new Color(1f, 1f, 1f, abertura)
                : new Color(.92f, .94f, .97f, abertura * .85f);
            string botao = string.IsNullOrEmpty(botaoAbertura) ? "LB" : botaoAbertura;
            bool pt = Portuguese;
            if (!ReferenceEquals(cacheBotao, botao) || cacheDicaControle != usandoControle ||
                cacheDicaSlowMo != soloSlowMo || cacheDicaPt != pt)
            {
                cacheBotao = botao;
                cacheDicaControle = usandoControle;
                cacheDicaSlowMo = soloSlowMo;
                cacheDicaPt = pt;
                cacheDicaTexto = usandoControle
                    ? (soloSlowMo
                        ? L($"Release {botao} · Right stick · Slow-mo", $"Solte {botao} · Analógico Dir. · Câmera lenta")
                        : L($"Release {botao} · Right stick", $"Solte {botao} · Analógico Dir."))
                    : (soloSlowMo
                        ? L("Release Alt to confirm · Slow-mo", "Solte Alt para confirmar · Câmera lenta")
                        : L("Release Alt to confirm", "Solte Alt para confirmar"));
            }
            GUI.Label(new Rect(cx - 190f, cy - 14f, 380f, 28f), cacheDicaTexto, estiloSub);

            GUI.color = anterior;
        }

        private void DesenharCartao(float x, float y, string titulo, string detalhe, bool ativo, bool disponivel, bool altoContraste)
        {
            const float largura = 136f;
            const float altura = 58f;
            Rect r = new(x - largura * .5f, y - altura * .5f, largura, altura);

            Color fundo = altoContraste
                ? (ativo ? new Color(1f, .90f, .35f, abertura * .98f)
                    : new Color(0f, 0f, 0f, abertura * (disponivel ? .94f : .62f)))
                : (ativo ? new Color(.95f, .76f, .28f, abertura * .90f)
                    : new Color(.07f, .10f, .14f, abertura * (disponivel ? .78f : .45f)));
            GUI.color = fundo;
            GUI.DrawTexture(r, fundoEscuro);
            if (altoContraste && (ativo || disponivel))
            {
                GUI.color = ativo ? new Color(1f, 1f, 1f, abertura) : new Color(.85f, .88f, .92f, abertura * .78f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), fundoEscuro);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), fundoEscuro);
                GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), fundoEscuro);
                GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), fundoEscuro);
            }

            Color texto = ativo
                ? new Color(.08f, .07f, .05f, abertura)
                : new Color(.95f, .96f, .98f, abertura * (disponivel ? .92f : .45f));
            estiloTitulo.normal.textColor = texto;
            estiloSub.normal.textColor = texto;
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x, r.y + 8f, r.width, 24f), titulo, estiloTitulo);
            GUI.Label(new Rect(r.x, r.y + 32f, r.width, 18f), detalhe, estiloSub);
        }

        internal void Liberar()
        {
            if (fundoEscuro != null)
            {
                Object.Destroy(fundoEscuro);
                fundoEscuro = null;
            }
        }
    }

    // Faixa cinematográfica de conclusão de missão (estilo Rockstar).
    internal sealed class CostaCartaoMissao
    {
        private const float Duracao = 3.6f;
        private float tempo = -1f;
        private string titulo = "";
        private string tituloCaixaAlta = "";
        private string subtitulo = "";
        private Texture2D barra;
        private GUIStyle estiloTitulo, estiloSub;

        internal bool Ativo => tempo >= 0f;

        internal void Exibir(string novoTitulo, string novoSubtitulo)
        {
            titulo = novoTitulo ?? "";
            tituloCaixaAlta = titulo.ToUpperInvariant();
            subtitulo = novoSubtitulo ?? "";
            tempo = 0f;
        }

        internal void Atualizar(float dt)
        {
            if (tempo < 0f) return;
            tempo += Mathf.Max(0f, dt);
            if (tempo >= Duracao) tempo = -1f;
        }

        internal void Desenhar(float w, float h)
        {
            if (tempo < 0f || Event.current.type != EventType.Repaint) return;
            if (barra == null)
            {
                barra = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                barra.SetPixel(0, 0, Color.white);
                barra.Apply();
            }
            if (estiloTitulo == null)
            {
                estiloTitulo = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 30
                };
                estiloSub = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 15
                };
            }

            float entrada = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tempo / .32f));
            float saida = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Duracao - .55f, Duracao, tempo));
            float alfa = entrada * saida;
            if (alfa <= .01f) return;

            float cy = h * .24f;
            float altura = 82f;
            Color anterior = GUI.color;
            GUI.color = new Color(.04f, .05f, .07f, alfa * .72f);
            GUI.DrawTexture(new Rect(0, cy - altura * .5f, w, altura), barra);
            GUI.color = new Color(.94f, .76f, .30f, alfa * .90f);
            GUI.DrawTexture(new Rect(0, cy - altura * .5f, w, 2f), barra);
            GUI.DrawTexture(new Rect(0, cy + altura * .5f - 2f, w, 2f), barra);

            GUI.color = Color.white;
            estiloTitulo.normal.textColor = new Color(.96f, .82f, .38f, alfa);
            estiloSub.normal.textColor = new Color(.95f, .95f, .93f, alfa * .92f);
            GUI.Label(new Rect(0, cy - 30f, w, 36f), tituloCaixaAlta, estiloTitulo);
            GUI.Label(new Rect(0, cy + 8f, w, 24f), subtitulo, estiloSub);
            GUI.color = anterior;
        }

        internal void Liberar()
        {
            if (barra != null)
            {
                Object.Destroy(barra);
                barra = null;
            }
        }
    }
}
