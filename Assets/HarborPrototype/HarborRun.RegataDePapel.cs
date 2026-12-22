using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using Regata = CostaLivre.CostaRegataDePapel;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static readonly Vector3 EntradaDaRegata = new(42.9f, 0f, 17.1f);
        private Regata regataDePapel;
        private bool mostrandoRegata, pistaEspelhada;
        private float escalaAntesDaRegata, largadaRegata, retornoRegata;
        private int ultimoSinalRegata, recordeRegata;
        private string placarRegata, orientacaoRegata;
        private CostaUi.Origem origemRegata;
        private bool portuguesRegata;
        private GUIStyle regataTitulo, regataCorpo, regataControle;
        private static readonly Color MentaRegata = new(.38f, .95f, .76f);
        private static readonly Color CoralRegata = new(1f, .62f, .40f);

        private void MontarPlacaDaRegata()
        {
            Vector3 p = EntradaDaRegata + new Vector3(-.85f, 0f, -.65f);
            harbor.Part(transform, PrimitiveType.Cube, "Placa da Regata de Papel", p + Vector3.up * .95f,
                new(1.36f, .38f, .08f), new Color(.09f, .30f, .32f));
            harbor.Part(transform, PrimitiveType.Cube, "Estaca da Regata de Papel", p + Vector3.up * .46f,
                new(.095f, .92f, .09f), new Color(.22f, .31f, .27f));
            harbor.Sign("REGATA DE PAPEL", p + new Vector3(0f, .95f, .048f), .076f,
                new Color(.95f, .89f, .72f), yaw: 180f);
        }

        private bool ContextoDaRegata => Lazer22Livre && LazerExclusivoDisponivel(LazerAtividade.Regata) && !AberturaAtiva && !UsandoPlanoSolo && !photoActive &&
            cinematics?.Active != true && car == null && !usandoJet && !Sliding && !BecoAtivo &&
            !EventoSantaLuzAtivo && !circuitoDoMorro31.Ativo && !mototaxiDaMare.Ativo && !pipasDasVelas.Ativa &&
            !boliche22.Ativo && !ceu22.Ativo && copaDaMare == null && !pursuit && wantedLevel == 0 &&
            !trocandoSlot && !worldLoadFailed;
        private static bool PertoDaRegata(Vector3 pos) => (pos - EntradaDaRegata).sqrMagnitude <= 1.65f * 1.65f;
        private string DicaRegata(Vector3 pos, string usar) => PertoDaRegata(pos) && grounded && rollClock <= 0f && ContextoDaRegata
            ? textoConducao.Acao(usar, crouching ? L("Regatta practice", "Treino da regata") :
                L("Paper Boat Regatta · Crouch for practice", "Regata de Papel · Agache para treinar")) : "";

        private bool TentarRegata()
        {
            if (mostrandoRegata || !ContextoDaRegata || !grounded || rollClock > 0f || !PertoDaRegata(player.transform.position)) return false;
            bool treino = crouching;
            mostrandoRegata = true;
            escalaAntesDaRegata = Time.timeScale;
            Time.timeScale = 0f;
            ClearFootInput();
            touch.ResetInput();
            SetCursor(false);
            IniciarRegata(false, treino);
            return true;
        }

        private void IniciarRegata(bool espelhar, bool treino)
        {
            pistaEspelhada = espelhar;
            regataDePapel.Iniciar(espelhar, treino);
            largadaRegata = .90f;
            retornoRegata = 0f;
            ultimoSinalRegata = 0;
            AtualizarPlacarDaRegata();
            AtualizarComandosDaRegata();
        }

        private void EncerrarRegata()
        {
            if (!mostrandoRegata) return;
            mostrandoRegata = false;
            regataDePapel.Cancelar();
            Time.timeScale = escalaAntesDaRegata;
            touch?.ResetInput();
            if (isActiveAndEnabled) SetCursor(Application.isFocused && !inMenu && !pausedForFocus && !aplicativoSuspenso);
        }

        private bool AtualizarRegata()
        {
            if (!mostrandoRegata) return false;
            if (!ContextoDaRegata || !Application.isFocused || Pressed(openMenu, CostaTouch.Control.Menu) ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                EncerrarRegata();
                return true;
            }
            AtualizarOrigemDosAtalhos();
            if (origemRegata != CostaUi.Entrada || portuguesRegata != Portuguese) AtualizarComandosDaRegata();
            float dt = Mathf.Min(.10f, Time.unscaledDeltaTime);
            bool repetir = Pressed(interact, CostaTouch.Control.Use);
            bool freio = Held(jump, CostaTouch.Control.Jump);
            float leme = move.ReadValue<Vector2>().x;
            var layout = new RegataLayout(SafeAreaFitter.AreaDaTela, CostaTouch.Available);
            if (CostaTouch.Available && Touchscreen.current != null)
            {
                bool esq = false, dir = false;
                foreach (var dedo in Touchscreen.current.touches)
                {
                    bool segurando = dedo.press.isPressed;
                    bool pressionou = dedo.press.wasPressedThisFrame;
                    if (!segurando && !(pressionou && dedo.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended)) continue;
                    Vector2 onde = CostaTouch.ScreenPoint(dedo.position.ReadValue());
                    if (pressionou && layout.Sair.Contains(onde))
                    {
                        EncerrarRegata();
                        return true;
                    }
                    esq |= segurando && layout.Esquerda.Contains(onde);
                    dir |= segurando && layout.Direita.Contains(onde);
                    if (layout.Freio.Contains(onde))
                    {
                        freio |= segurando;
                        repetir |= pressionou;
                    }
                }
                if (esq || dir) leme = (dir ? 1f : 0f) - (esq ? 1f : 0f);
            }
            if (regataDePapel.Terminou)
            {
                if (repetir) IniciarRegata(!pistaEspelhada, regataDePapel.Treino);
                return true;
            }
            if (largadaRegata > 0f) { largadaRegata -= dt; return true; }
            retornoRegata = Mathf.Max(0f, retornoRegata - dt);
            int sinal = regataDePapel.Avancar(dt, leme, freio);
            if (sinal != 0)
            {
                ultimoSinalRegata = sinal;
                retornoRegata = .42f;
                if (regataDePapel.Terminou && !regataDePapel.Treino)
                    recordeRegata = Mathf.Max(recordeRegata, regataDePapel.Pontos);
                AtualizarPlacarDaRegata();
                if (sinal > 0) effects?.Play(regataDePapel.Terminou ? CostaEffects.Cue.Reward : CostaEffects.Cue.Lock, .32f);
            }
            return true;
        }

        private void AtualizarPlacarDaRegata()
        {
            int total = Regata.Total, pontos = regataDePapel.Pontos, portas = regataDePapel.Portas;
            string medalha = regataDePapel.Medalha switch
            {
                3 => L("Gold", "Ouro"), 2 => L("Silver", "Prata"), 1 => L("Bronze", "Bronze"),
                _ => L("Finished", "Concluída")
            };
            if (regataDePapel.Treino)
            {
                placarRegata = regataDePapel.Terminou
                    ? L($"Practice complete · {pontos}/{total}", $"Treino concluído · {pontos}/{total}")
                    : L($"Practice · {pontos} hits · Gate {Mathf.Min(total, portas + 1)}/{total}",
                        $"Treino · {pontos} acertos · Boia {Mathf.Min(total, portas + 1)}/{total}");
                return;
            }
            placarRegata = regataDePapel.Terminou
                ? L($"{medalha} · {pontos}/{total} · Best {recordeRegata}/{total} · Streak {regataDePapel.MelhorSerie}",
                    $"{medalha} · {pontos}/{total} · Recorde {recordeRegata}/{total} · Série {regataDePapel.MelhorSerie}")
                : L($"{pontos} hits · Gate {Mathf.Min(total, portas + 1)}/{total} · Streak {regataDePapel.Serie}",
                    $"{pontos} acertos · Boia {Mathf.Min(total, portas + 1)}/{total} · Série {regataDePapel.Serie}");
        }

        private void AtualizarComandosDaRegata()
        {
            origemRegata = CostaUi.Entrada;
            bool mudouIdioma = portuguesRegata != Portuguese;
            portuguesRegata = Portuguese;
            if (mudouIdioma) AtualizarPlacarDaRegata();
            bool controle = origemRegata == CostaUi.Origem.Controle;
            orientacaoRegata = controle
                ? L($"Left stick: steer · {padBindings.Badge(1)}: brake", $"Analógico esquerdo: guiar · {padBindings.Badge(1)}: frear")
                : L($"Move left/right · {bindings.Name(1)}: brake", $"Mover esquerda/direita · {bindings.Name(1)}: frear");
        }

        private readonly struct RegataLayout
        {
            internal readonly Rect Painel, Canal, Sair, Esquerda, Freio, Direita;
            internal RegataLayout(Rect safe, bool toque)
            {
                float w = Mathf.Min(530f, safe.width - 14f);
                float h = Mathf.Min(535f, safe.height - 12f);
                float x = safe.center.x - w * .5f, y = Screen.height - safe.center.y - h * .5f;
                Painel = new(x, y, w, h);
                Canal = new(x + 18f, y + 67f, w - 36f, Mathf.Max(35f, h - (toque ? 133f : 107f)));
                Sair = new(x + w - 80f, y + 7f, 72f, 32f);
                float bw = (w - 44f) / 3f;
                Esquerda = new(x + 12f, y + h - 53f, bw, 44f);
                Freio = new(Esquerda.xMax + 10f, Esquerda.y, bw, 44f);
                Direita = new(Freio.xMax + 10f, Esquerda.y, bw, 44f);
            }
        }

        private void DesenharRegata()
        {
            var l = new RegataLayout(SafeAreaFitter.AreaDaTela, CostaTouch.Available);
            regataTitulo ??= CriarRotulo(18, FontStyle.Bold, TextAnchor.MiddleLeft);
            regataCorpo ??= CriarRotulo(13, FontStyle.Bold, TextAnchor.MiddleCenter);
            regataControle ??= CriarRotulo(15, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (Event.current.type != EventType.Repaint)
            {
                if (!CostaTouch.Available && CostaUi.Button(l.Sair, L("Leave", "Sair"), GUI.skin.button)) EncerrarRegata();
                return;
            }
            Color anterior = GUI.color;
            GUI.color = Color.white;
            Bloco(l.Painel, new(.032f, .086f, .112f, .95f), 10f);
            GUI.Label(new Rect(l.Painel.x + 15, l.Painel.y + 6, l.Painel.width - 105, 32),
                L("Paper Boat Regatta", "Regata de Papel"), regataTitulo);
            GUI.Label(new Rect(l.Painel.x + 8f, l.Painel.y + 37f, l.Painel.width - 16f, 24f), placarRegata, regataCorpo);
            DesenharCanal(l.Canal);
            if (CostaTouch.Available)
            {
                Botao(l.Sair, L("Leave", "Sair"));
                Botao(l.Esquerda, "◀");
                Botao(l.Direita, "▶");
                string repetir = pistaEspelhada ? L("Retry\nNormal", "Repetir\nNormal") : L("Retry\nMirror", "Repetir\nEspelho");
                Botao(l.Freio, regataDePapel.Terminou ? repetir : L("Brake", "Frear"));
            }
            else
            {
                if (CostaUi.Button(l.Sair, L("Leave", "Sair"), GUI.skin.button)) EncerrarRegata();
                string usar = origemRegata == CostaUi.Origem.Controle ? padBindings.Badge(3) : bindings.Name(3);
                string texto = !regataDePapel.Terminou ? orientacaoRegata : pistaEspelhada
                    ? L($"{usar} · Retry normal track", $"{usar} · Repetir pista normal")
                    : L($"{usar} · Retry mirrored", $"{usar} · Repetir espelhada");
                GUI.Label(new Rect(l.Painel.x, l.Canal.yMax + 5, l.Painel.width, 25), texto, regataCorpo);
            }
            GUI.color = anterior;

            void Botao(Rect r, string t)
            {
                Bloco(r, new(.11f, .29f, .33f, 1f), 5f);
                GUI.Label(r, t, regataControle);
            }

            static GUIStyle CriarRotulo(int tamanho, FontStyle fonte, TextAnchor alinhar) =>
                new(GUI.skin.label) { fontSize = tamanho, fontStyle = fonte, alignment = alinhar, clipping = TextClipping.Clip };
        }

        private void DesenharCanal(Rect canal)
        {
            float meia = canal.width * .45f, posBarco = canal.yMax - 22f;
            Bloco(canal, retornoRegata > 0f && ultimoSinalRegata < 0 ? new(.13f, .26f, .31f, 1f) : new(.08f, .27f, .34f, 1f), 4f);
            float ventoVisual = regataDePapel.Vento;
            for (int i = 0; i < 6; i++)
            {
                float fase = Mathf.Repeat(i / 6f + regataDePapel.Avanco * .25f, 1f);
                float y = Mathf.Lerp(canal.y + 4f, canal.yMax - 4f, fase);
                float onda = canal.center.x + Mathf.Sin(i * 2.3f + ventoVisual * .9f) * meia * .64f;
                float brilho = i % 2 == 0 ? 17f : 10f;
                Bloco(new Rect(onda - brilho, y, brilho * 2f, 2f),
                    i % 2 == 0 ? new(.51f,.85f,.93f,.32f) : new(.46f,.81f,.88f,.22f), 1f);
            }
            for (int i = regataDePapel.Portas; i < Regata.Total; i++)
            {
                float adiante = Regata.AlturaDaPorta(i) - regataDePapel.Avanco;
                if (adiante > Regata.PassoDaVista) break;
                float y = Mathf.Lerp(posBarco, canal.y + 12f, adiante / Regata.PassoDaVista);
                float x = canal.center.x + regataDePapel.CentroDaPorta(i) * meia;
                Color c = i == regataDePapel.Portas ? MentaRegata : new(.48f, .82f, .81f, .72f);
                float raio = regataDePapel.MeiaPortaAtual * meia;
                Bloco(new Rect(x - raio, y - 3f, raio * 2f, 6f), new(.49f, .92f, .79f, .17f), 2f);
                Bloco(new Rect(x - raio - 4f, y - 4f, 8f, 8f), c, 4f);
                Bloco(new Rect(x + raio - 4f, y - 4f, 8f, 8f), c, 4f);
            }
            float bx = canal.center.x + regataDePapel.X * meia;
            Color barco = retornoRegata <= 0 ? new(.98f, .93f, .76f, 1f) : ultimoSinalRegata > 0 ? MentaRegata : CoralRegata;
            for (int i = 0; i < 4; i++)
            {
                float w = 5f + i * 5f;
                Bloco(new Rect(bx - w * .5f, posBarco - 11f + i * 3.5f, w, 4f), barco, 1f);
            }
            if (largadaRegata > 0f || regataDePapel.Terminou)
            {
                Rect faixa = new(canal.x, canal.center.y - 15, canal.width, 30);
                Bloco(faixa, new(.03f, .10f, .14f, .88f), 2f);
                GUI.Label(faixa, largadaRegata > 0f ? L("Get ready · Sail between the buoys", "Prepare-se · Passe entre as boias")
                    : regataDePapel.Treino ? L("Practice complete!", "Treino concluído!")
                    : L("Race complete!", "Regata concluída!"), regataControle);
            }
        }

        private static void Bloco(Rect r, Color c, float raio) =>
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, raio);
    }
}
