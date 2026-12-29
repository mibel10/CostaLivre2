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
        internal bool Visivel => Aberta || abertura > .01f;
        internal int Selecionada { get; private set; } = -1;
        internal float EscalaDesejada => Aberta ? EscalaSlowMoSolo : 1f;

        private float abertura;
        private int ultimaSelecionada = -1;
        private Vector2 direcaoAcumulada;
        private GUIStyle estiloTitulo, estiloSub, estiloTecla, estiloCentroTitulo, estiloCentroSub;
        private Texture2D fundoEscuro;
        private Texture2D anelBase;
        private Texture2D[] fatiasAtivas;
        private Texture2D pontoDirecao;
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
            if (Selecionada >= 0) ultimaSelecionada = Selecionada;
            Aberta = false;
            Selecionada = -1;
            direcaoAcumulada = Vector2.zero;
            return tinhaEscolha;
        }

        internal void Cancelar()
        {
            Aberta = false;
            Selecionada = -1;
            ultimaSelecionada = -1;
            abertura = 0f;
            direcaoAcumulada = Vector2.zero;
        }

        internal bool Atualizar(float dt, Vector2 deltaPonteiro, int armaAtual,
            Vector2 eixoControle = default, bool usandoControle = false)
        {
            float alvo = Aberta ? 1f : 0f;
            float velocidade = Aberta ? 10f : 12f;
            abertura = Mathf.MoveTowards(abertura, alvo, Mathf.Max(0f, dt) * velocidade);
            if (!Aberta)
            {
                if (abertura <= .01f) ultimaSelecionada = -1;
                return false;
            }

            if (Selecionada < 0)
            {
                Selecionada = armaAtual == HarborArsenal.Knife ? (int)Fatia.Faca
                    : armaAtual > 0 ? (int)Fatia.Pesada
                    : (int)Fatia.Pistola;
                ultimaSelecionada = Selecionada;
            }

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

                // No Input System, +Y do mouse é para cima na tela (Pesada no topo, Rádio embaixo).
                if (Mathf.Abs(direcaoAcumulada.y) >= Mathf.Abs(direcaoAcumulada.x))
                    nova = direcaoAcumulada.y > 0f ? (int)Fatia.Pesada : (int)Fatia.Radio;
                else
                    nova = direcaoAcumulada.x < 0f ? (int)Fatia.Pistola : (int)Fatia.Faca;
            }

            if (nova == Selecionada) return false;
            Selecionada = nova;
            ultimaSelecionada = nova;
            return true;
        }

        internal void Desenhar(float w, float h, string radioAtual, bool armaPesadaPossuida, bool soloSlowMo,
            string nomePesada = null, string municaoPistola = null, string municaoPesada = null,
            bool usandoControle = false, string botaoAbertura = "LB", bool altoContraste = false)
        {
            if (abertura <= .01f || Event.current.type != EventType.Repaint) return;

            GarantirRecursos();

            float suavizada = Mathf.SmoothStep(0f, 1f, abertura);
            float cx = w * .5f;
            float cy = h * .5f;
            float diametro = Mathf.Clamp(Mathf.Min(w, h) * .46f, 260f, 440f) * (.86f + .14f * suavizada);
            float raio = diametro * .5f;
            int ativa = Aberta ? Selecionada : ultimaSelecionada;

            Color anterior = GUI.color;

            // Escurecimento suave de fundo
            GUI.color = new Color(.02f, .04f, .07f, suavizada * (altoContraste ? .72f : .44f));
            GUI.DrawTexture(new Rect(0, 0, w, h), fundoEscuro);

            // Anel circular base com divisórias e cubo central
            Rect rectRoda = new(cx - raio, cy - raio, diametro, diametro);
            GUI.color = new Color(1f, 1f, 1f, suavizada);
            GUI.DrawTexture(rectRoda, anelBase);

            // Destaque radial da fatia selecionada
            if (ativa >= 0 && ativa < 4)
            {
                bool podeAtiva = ativa != (int)Fatia.Pesada || armaPesadaPossuida;
                Color corDestaque = podeAtiva
                    ? new Color(.22f, .82f, .76f, suavizada * .95f)
                    : new Color(.85f, .34f, .30f, suavizada * .70f);
                GUI.color = corDestaque;
                GUI.DrawTexture(rectRoda, fatiasAtivas[ativa]);
            }

            // Indicador direcional na borda do cubo central
            if (Aberta && direcaoAcumulada.sqrMagnitude > 25f)
            {
                Vector2 dir = direcaoAcumulada.normalized;
                float raioPonteiro = raio * .38f;
                float px = cx + dir.x * raioPonteiro;
                float py = cy - dir.y * raioPonteiro;
                float tam = 10f;
                GUI.color = new Color(.98f, .82f, .34f, suavizada);
                GUI.DrawTexture(new Rect(px - tam * .5f, py - tam * .5f, tam, tam), pontoDirecao);
            }

            // Rótulos das 4 fatias posicionados no meio do anel (68% do raio)
            float raioTexto = raio * .68f;
            string tituloPesada = string.IsNullOrEmpty(nomePesada) ? L("Heavy", "Pesada") : nomePesada;
            string subPistola = string.IsNullOrEmpty(municaoPistola) ? "1" : municaoPistola;
            string subPesada = armaPesadaPossuida
                ? (string.IsNullOrEmpty(municaoPesada) ? "2" : municaoPesada)
                : L("Locked", "Bloq.");
            string radioNorm = radioAtual ?? "";
            if (!ReferenceEquals(cacheRadioTexto, radioNorm) || cacheRadioControle != usandoControle)
            {
                cacheRadioTexto = radioNorm;
                cacheRadioControle = usandoControle;
                cacheRadioRotulo = radioNorm.Length == 0
                    ? (usandoControle ? "↓" : "]")
                    : Encurtar(radioNorm, 16);
            }
            string subRadio = cacheRadioRotulo;

            DesenharRotuloFatia(cx - raioTexto, cy, L("Pistol", "Pistola"), subPistola, usandoControle ? "←" : "1", ativa == 0, true, suavizada);
            DesenharRotuloFatia(cx, cy - raioTexto, tituloPesada, subPesada, usandoControle ? "↑" : "2", ativa == 1, armaPesadaPossuida, suavizada);
            DesenharRotuloFatia(cx + raioTexto, cy, L("Knife", "Faca"), L("Melee", "Corpo"), usandoControle ? "→" : "3", ativa == 2, true, suavizada);
            DesenharRotuloFatia(cx, cy + raioTexto, L("Radio +", "Rádio +"), subRadio, usandoControle ? "↓" : "]", ativa == 3, true, suavizada);

            // Centro da roda: item selecionado + dica
            string nomeCentro = ativa switch
            {
                0 => L("Pistol", "Pistola"),
                1 => armaPesadaPossuida ? tituloPesada : L("Locked", "Bloqueada"),
                2 => L("Knife", "Faca"),
                3 => L("Next station", "Próx. rádio"),
                _ => ""
            };
            float larguraCentro = raio * .70f;
            GUI.color = Color.white;
            estiloCentroTitulo.normal.textColor = new Color(.96f, .98f, 1f, suavizada);
            GUI.Label(new Rect(cx - larguraCentro * .5f, cy - 22f, larguraCentro, 24f), nomeCentro, estiloCentroTitulo);

            estiloCentroSub.normal.textColor = altoContraste
                ? new Color(1f, 1f, 1f, suavizada)
                : soloSlowMo
                    ? new Color(.96f, .80f, .36f, suavizada * .92f)
                    : new Color(.74f, .82f, .88f, suavizada * .86f);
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
                        ? L($"Release {botao} · Slow-mo", $"Solte {botao} · Lenta")
                        : L($"Release {botao}", $"Solte {botao}"))
                    : (soloSlowMo
                        ? L("Release Alt · Slow-mo", "Solte Alt · Lenta")
                        : L("Release Alt", "Solte Alt"));
            }
            GUI.Label(new Rect(cx - larguraCentro * .5f, cy + 3f, larguraCentro, 20f), cacheDicaTexto, estiloCentroSub);

            GUI.color = anterior;
        }

        private void DesenharRotuloFatia(float x, float y, string titulo, string detalhe, string tecla,
            bool ativo, bool disponivel, float alfa)
        {
            const float largura = 112f;
            Color corTitulo = ativo
                ? new Color(1f, 1f, 1f, alfa)
                : new Color(.90f, .94f, .97f, alfa * (disponivel ? .90f : .42f));
            Color corDetalhe = ativo
                ? new Color(.98f, .86f, .44f, alfa)
                : new Color(.64f, .73f, .80f, alfa * (disponivel ? .82f : .38f));

            // Badge de atalho discreta acima do título
            const float bw = 20f, bh = 16f;
            Rect rBadge = new(x - bw * .5f, y - 27f, bw, bh);
            GUI.color = ativo
                ? new Color(.98f, .80f, .32f, alfa * .95f)
                : new Color(.14f, .20f, .27f, alfa * (disponivel ? .85f : .40f));
            GUI.DrawTexture(rBadge, fundoEscuro);

            GUI.color = Color.white;
            estiloTecla.normal.textColor = ativo
                ? new Color(.06f, .08f, .10f, alfa)
                : new Color(.84f, .90f, .95f, alfa * (disponivel ? .90f : .45f));
            GUI.Label(rBadge, tecla, estiloTecla);

            estiloTitulo.normal.textColor = corTitulo;
            estiloSub.normal.textColor = corDetalhe;
            GUI.Label(new Rect(x - largura * .5f, y - 9f, largura, 22f), titulo, estiloTitulo);
            GUI.Label(new Rect(x - largura * .5f, y + 12f, largura, 17f), detalhe, estiloSub);
        }

        private static string Encurtar(string texto, int max) =>
            texto.Length <= max ? texto : texto.Substring(0, max - 1) + "…";

        private void GarantirRecursos()
        {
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
                    fontSize = 15
                };
                estiloSub = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11
                };
                estiloTecla = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 10
                };
                estiloCentroTitulo = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 15
                };
                estiloCentroSub = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11
                };
            }
            if (anelBase == null)
                GerarTexturasRadiais();
        }

        private void GerarTexturasRadiais()
        {
            const int S = 256;
            const float meio = (S - 1) * .5f;
            const float rExt = .96f;
            const float rInt = .37f;
            const float rHub = .33f;
            const float aa = 2.2f / meio;

            anelBase = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            fatiasAtivas = new Texture2D[4];
            Color32[][] pxFatias = new Color32[4][];
            for (int f = 0; f < 4; f++)
            {
                fatiasAtivas[f] = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                pxFatias[f] = new Color32[S * S];
            }
            Color32[] pxBase = new Color32[S * S];

            for (int y = 0; y < S; y++)
            {
                float ny = (y - meio) / meio; // +Y para cima na Texture2D
                for (int x = 0; x < S; x++)
                {
                    float nx = (x - meio) / meio;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    int idx = y * S + x;

                    // Máscara do anel externo e do cubo central
                    float foraExt = 1f - Smoothstep(rExt - aa, rExt + aa, dist);
                    float dentroInt = Smoothstep(rInt - aa, rInt + aa, dist);
                    float anel = foraExt * dentroInt;
                    float hub = 1f - Smoothstep(rHub - aa, rHub + aa, dist);

                    // Divisórias diagonais (45°) entre os 4 quadrantes
                    float diag = Mathf.Min(Mathf.Abs(nx - ny), Mathf.Abs(nx + ny)) * 0.70710678f;
                    float fenda = Smoothstep(.010f, .022f, diag);
                    float fatiaMask = anel * fenda;

                    // Borda externa e interna sutis
                    float bordaExt = Mathf.Clamp01(1f - Mathf.Abs(dist - rExt) / .016f) * fenda;
                    float bordaInt = Mathf.Clamp01(1f - Mathf.Abs(dist - rInt) / .014f) * fenda;
                    float bordaHub = Mathf.Clamp01(1f - Mathf.Abs(dist - rHub) / .014f);

                    Color cBase = Color.clear;
                    if (fatiaMask > .001f)
                    {
                        float grad = Mathf.Lerp(.08f, .13f, Mathf.InverseLerp(rInt, rExt, dist));
                        cBase = new Color(grad * .55f, grad * .78f, grad * 1.05f, fatiaMask * .82f);
                    }
                    if (hub > .001f)
                    {
                        Color cHub = new Color(.04f, .06f, .09f, hub * .88f);
                        cBase = Misturar(cBase, cHub);
                    }
                    float linha = Mathf.Max(bordaExt * .35f, Mathf.Max(bordaInt * .28f, bordaHub * .42f));
                    if (linha > .001f)
                        cBase = Misturar(cBase, new Color(.55f, .78f, .86f, linha));

                    pxBase[idx] = cBase;

                    // Fatia ativa: 0=Pistola (esq), 1=Pesada (topo), 2=Faca (dir), 3=Rádio (baixo)
                    if (fatiaMask > .001f)
                    {
                        int q;
                        if (Mathf.Abs(ny) >= Mathf.Abs(nx))
                            q = ny > 0f ? 1 : 3;
                        else
                            q = nx < 0f ? 0 : 2;

                        float arcoExterno = Mathf.Clamp01(1f - Mathf.Abs(dist - (rExt - .015f)) / .030f);
                        float preenchimento = Mathf.Lerp(.18f, .34f, Mathf.InverseLerp(rInt, rExt, dist));
                        float a = fatiaMask * Mathf.Clamp01(preenchimento + arcoExterno * .68f);
                        pxFatias[q][idx] = new Color(1f, 1f, 1f, a);
                    }
                }
            }

            anelBase.SetPixels32(pxBase);
            anelBase.Apply(false, true);
            for (int f = 0; f < 4; f++)
            {
                fatiasAtivas[f].SetPixels32(pxFatias[f]);
                fatiasAtivas[f].Apply(false, true);
            }

            // Círculo anti-aliased pequeno para o indicador direcional
            const int P = 24;
            const float pm = (P - 1) * .5f;
            pontoDirecao = new Texture2D(P, P, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color32[] pxPonto = new Color32[P * P];
            for (int y = 0; y < P; y++)
            {
                float ny = (y - pm) / pm;
                for (int x = 0; x < P; x++)
                {
                    float nx = (x - pm) / pm;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = 1f - Smoothstep(.65f, .98f, d);
                    pxPonto[y * P + x] = new Color(1f, 1f, 1f, a);
                }
            }
            pontoDirecao.SetPixels32(pxPonto);
            pontoDirecao.Apply(false, true);
        }

        private static float Smoothstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static Color Misturar(Color fundo, Color frente)
        {
            float a = frente.a + fundo.a * (1f - frente.a);
            if (a <= .0001f) return Color.clear;
            return new Color(
                (frente.r * frente.a + fundo.r * fundo.a * (1f - frente.a)) / a,
                (frente.g * frente.a + fundo.g * fundo.a * (1f - frente.a)) / a,
                (frente.b * frente.a + fundo.b * fundo.a * (1f - frente.a)) / a,
                a);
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
