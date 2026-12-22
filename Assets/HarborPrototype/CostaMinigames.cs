using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    /// <summary>
    /// Interactive playable minigames: Basketball, Quay Fishing, Neon Arcade, and Gym Training.
    /// </summary>
    internal sealed class CostaMinigames
    {
        internal enum Mode { None, Basketball, Fishing, Arcade, Gym }

        private static readonly Color Panel = new(0.055f, 0.075f, 0.088f, 0.96f);
        private static readonly Color Accent = new(0.92f, 0.66f, 0.39f);
        private static readonly Color Mint = new(0.45f, 0.85f, 0.68f);
        private static readonly Color Paper = new(0.92f, 0.91f, 0.85f);

        internal Mode Active { get; private set; }
        internal bool BlocksWorld => Active is Mode.Basketball or Mode.Fishing or Mode.Arcade or Mode.Gym;

        private Func<int, string, bool> onReward;

        // Prêmios cuja gravação falhou: nova tentativa até o ledger confirmar.
        private struct RecompensaPendente
        {
            internal Func<int, string, bool> Callback;
            internal int Valor;
            internal string Mensagem;
            internal int Tentativas;
        }

        private readonly Queue<RecompensaPendente> recompensasPendentes = new();
        private float proximaTentativaRecompensa;

        // UI minigame state
        private float sessionTimer;
        private float cursor;
        private float cursorDir = 1f;
        private float targetCenter = 0.5f;
        private float targetWidth = 0.22f;
        private int score;
        private int bestScore;
        private int fishPhase; // 0 waiting, 1 biting, 2 reeling
        private float fishWait;
        private CostaPescaDeLinha linhaDePesca;
        private bool avisoTensaoPesca;
        private CostaSupinoDeRitmo supino;
        private string statusText = "";
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private int actionFinger = -1;

        // IMGUI pode repetir o desenho no mesmo quadro. Guarde só a última legenda de cada tipo.
        private string placar, dica;
        private int segundosDoPlacar, pontosDoPlacar, recordeDaDica;
        private int posicaoDoPlacarBasquete = -1;
        private bool dicaAcademia;
        private bool dicaPesca, dicaControle, dicaPortugues;

        private CostaTresPosicoes tresPosicoes;
        private Action<int,int> finalDoTreino;
        private bool TreinoTresPosicoes => Active == Mode.Basketball && finalDoTreino != null;

        internal void StartBasketball(Func<int, string, bool> rewardCallback, Camera camera, Vector3 jogador,
            Action<int,int> resultadoDoTreino = null)
        {
            BeginUi(Mode.Basketball, resultadoDoTreino == null ? "CostaBest_Basket" : null, 40f,
                resultadoDoTreino == null ? rewardCallback : null);
            finalDoTreino = resultadoDoTreino;
            tresPosicoes = default;
            PrepararVisualBasquete(camera, jogador);
            cursor = 0.1f;
            targetCenter = 0.52f;
            targetWidth = 0.18f;
            statusText = L("Shoot when the marker hits the green zone.", "Arremesse quando o marcador entrar na faixa verde.");
            if (TreinoTresPosicoes) EnquadrarPosicaoDoTreino();
        }

        // Visual local: mundo pausado e animação com tempo não escalado.
        private Camera cameraBasquete;
        private Vector3 posicaoCameraBasquete, bolaOrigem, bolaDestino, aroBasquete;
        private Quaternion rotacaoCameraBasquete;
        private float fovCameraBasquete, tempoArremesso, alturaArremesso;
        private GameObject bolaBasquete;
        private Material materialBolaBasquete;
        private bool arremessoEmVoo, cestaPendente;
        private const float DuracaoArremesso = 1.25f;

        private void PrepararVisualBasquete(Camera camera, Vector3 jogador)
        {
            CancelarVisualBasquete();
            cameraBasquete = camera;
            if (cameraBasquete == null) return;
            Transform vista = cameraBasquete.transform;
            posicaoCameraBasquete = vista.position;
            rotacaoCameraBasquete = vista.rotation;
            fovCameraBasquete = cameraBasquete.fieldOfView;
            bool mare = (jogador - CostaCity.QuadraDoMorroDaMare).sqrMagnitude <
                (jogador - new Vector3(60f, 0f, 108f)).sqrMagnitude;
            // Aros correspondem à geometria das quadras existentes.
            aroBasquete = mare ? new Vector3(-81.84f, 3.082f, -22.5f) : new Vector3(60f, 2.85f, 113.95f);
            bolaOrigem = mare ? new Vector3(-87.5f, 1.45f, -22.5f) : new Vector3(60f, 1.45f, 109.6f);
            Vector3 posicaoVista = mare ? new Vector3(-91.5f, 3.8f, -16.8f) : new Vector3(55.8f, 3.8f, 104.2f);
            Vector3 foco = Vector3.Lerp(bolaOrigem, aroBasquete, .62f) + Vector3.up * .5f;
            vista.SetPositionAndRotation(posicaoVista, Quaternion.LookRotation(foco - posicaoVista));
            cameraBasquete.fieldOfView = 54f;
            bolaBasquete = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bolaBasquete.name = "Bola de basquete - desafio local";
            bolaBasquete.transform.position = bolaOrigem;
            bolaBasquete.transform.localScale = Vector3.one * .36f;
            Collider colisao = bolaBasquete.GetComponent<Collider>();
            if (colisao != null) colisao.enabled = false;
            Renderer aparencia = bolaBasquete.GetComponent<Renderer>();
            if (aparencia != null)
            {
                materialBolaBasquete = aparencia.material;
                materialBolaBasquete.color = new Color(.91f, .34f, .075f);
            }
        }

        private void EnquadrarPosicaoDoTreino()
        {
            var p = tresPosicoes.Ponto;
            bolaOrigem = new Vector3(p.X, 1.45f, p.Z);
            targetCenter = p.Centro;
            targetWidth = p.Largura;
            cursor = .10f;
            cursorDir = 1f;
            if (bolaBasquete != null) bolaBasquete.transform.position = bolaOrigem;
            if (cameraBasquete == null) return;
            Vector3 pos = bolaOrigem + new Vector3(-.42f, 1.65f, -3.12f);
            Vector3 foco = Vector3.Lerp(bolaOrigem, aroBasquete, .57f) + Vector3.up * .42f;
            cameraBasquete.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(foco - pos));
        }

        private void IniciarArremessoBasquete(bool cesta)
        {
            cestaPendente = cesta;
            tempoArremesso = 0f;
            arremessoEmVoo = true;
            Vector3 alvo = aroBasquete;
            if (!cesta)
            {
                Vector3 lateral = Vector3.Cross(Vector3.up, (aroBasquete - bolaOrigem).normalized);
                alvo += lateral * (cursor < targetCenter ? -.76f : .76f);
            }
            bolaDestino = bolaOrigem + (alvo - bolaOrigem) / .75f;
            bolaDestino.y = 1.15f;
            alturaArremesso = (aroBasquete.y - Mathf.Lerp(bolaOrigem.y, bolaDestino.y, .75f)) / .75f;
            statusText = L("Ball in the air...", "Bola no ar...");
        }

        private void AtualizarVisualBasquete(float dt)
        {
            if (!arremessoEmVoo) return;
            tempoArremesso += Mathf.Max(0f, dt);
            float t = Mathf.Clamp01(tempoArremesso / DuracaoArremesso);
            if (bolaBasquete != null)
            {
                bolaBasquete.transform.position = Vector3.Lerp(bolaOrigem, bolaDestino, t)
                    + Vector3.up * (4f * alturaArremesso * t * (1f - t));
                bolaBasquete.transform.Rotate(Vector3.right, dt * 420f, Space.Self);
            }
            if (t < 1f) return;
            arremessoEmVoo = false;
            if (TreinoTresPosicoes)
            {
                tresPosicoes.Registrar(cestaPendente);
                score = tresPosicoes.Cestas;
                if (tresPosicoes.Completo)
                    sessionTimer = 0f;
                else
                    EnquadrarPosicaoDoTreino();
                statusText = cestaPendente ? L("Basket! Next spot.", "Cesta! Próxima posição.")
                    : L("Miss! Next spot.", "Errou! Próxima posição.");
                return;
            }
            if (cestaPendente)
            {
                score += 2;
                targetCenter = UnityEngine.Random.Range(.18f, .82f);
                statusText = L("SWISH! +2 pts", "CESTA! +2 pts");
            }
            else statusText = L("Missed timing!", "Errou o tempo!");
            if (bolaBasquete != null) bolaBasquete.transform.position = bolaOrigem;
        }

        internal bool CancelarSessaoVisual()
        {
            if (!BlocksWorld) return false;
            CancelarVisualBasquete();
            Active = Mode.None;
            finalDoTreino = null;
            onReward = null;
            actionFinger = -1;
            return true;
        }

        private void CancelarVisualBasquete()
        {
            arremessoEmVoo = false;
            if (cameraBasquete != null)
            {
                cameraBasquete.transform.SetPositionAndRotation(posicaoCameraBasquete, rotacaoCameraBasquete);
                cameraBasquete.fieldOfView = fovCameraBasquete;
                cameraBasquete = null;
            }
            if (bolaBasquete != null) UnityEngine.Object.Destroy(bolaBasquete);
            if (materialBolaBasquete != null) UnityEngine.Object.Destroy(materialBolaBasquete);
            bolaBasquete = null;
            materialBolaBasquete = null;
        }

        internal void StartFishing(Func<int, string, bool> rewardCallback)
        {
            BeginUi(Mode.Fishing, "CostaBest_Fish", 50f, rewardCallback);
            fishPhase = 0;
            fishWait = UnityEngine.Random.Range(1.5f, 3.8f);
            avisoTensaoPesca = false;
            statusText = L("Line cast... Wait for a bite!", "Linha lançada... Aguarde a fisgada!");
        }

        internal void StartArcade(Func<int, string, bool> rewardCallback)
        {
            BeginUi(Mode.Arcade, "CostaBest_Arcade", 35f, rewardCallback);
            cursor = 0.5f;
            targetCenter = UnityEngine.Random.Range(0.2f, 0.8f);
            targetWidth = 0.16f;
            statusText = L("Hit the neon targets fast!", "Acerte os alvos neon rapidamente!");
        }

        internal void StartGym(Func<int, string, bool> rewardCallback)
        {
            BeginUi(Mode.Gym, "CostaBest_Gym", 30f, rewardCallback);
            supino = default;
            cursor = 0f;
            targetCenter = (float)supino.Centro;
            targetWidth = (float)supino.Largura;
            statusText = L("Press in green to lift.", "Aperte no verde para levantar.");
        }

        private void BeginUi(Mode mode, string prefKey, float duration, Func<int, string, bool> rewardCallback)
        {
            if (Active == Mode.Basketball) CancelarVisualBasquete();
            Active = mode;
            finalDoTreino = null;
            onReward = rewardCallback;
            sessionTimer = duration;
            score = 0;
            bestScore = prefKey == null ? 0 : PlayerPrefs.GetInt(CostaSlots.ChaveProgresso(prefKey), 0);
            cursorDir = 1f;
            actionFinger = -1;
        }

        internal void AtualizarRecompensas() => TentarRecompensasPendentes();

        private void EntregarRecompensa(int valor, string mensagem)
        {
            var callback = onReward;
            if (callback == null)
                return;
            if (callback(valor, mensagem))
            {
                if (ReferenceEquals(onReward, callback))
                    onReward = null;
                return;
            }
            // Gravação não confirmada: mantém o callback e tenta de novo depois.
            recompensasPendentes.Enqueue(new RecompensaPendente
            {
                Callback = callback, Valor = valor, Mensagem = mensagem, Tentativas = 1
            });
            proximaTentativaRecompensa = Time.unscaledTime + 3f;
        }

        private void TentarRecompensasPendentes()
        {
            if (recompensasPendentes.Count == 0 || Time.unscaledTime < proximaTentativaRecompensa)
                return;
            proximaTentativaRecompensa = Time.unscaledTime + 3f;
            RecompensaPendente pendente = recompensasPendentes.Dequeue();
            if (pendente.Callback(pendente.Valor, pendente.Mensagem))
            {
                if (ReferenceEquals(onReward, pendente.Callback))
                    onReward = null;
                return;
            }
            // Falha permanente (disco/limite) não pode repetir para sempre: desiste após ~1 min.
            if (++pendente.Tentativas < 20)
                recompensasPendentes.Enqueue(pendente);
        }

        internal void UpdateUiActivity()
        {
            TentarRecompensasPendentes();
            if (!BlocksWorld)
                return;

            float dt = Time.unscaledDeltaTime;
            sessionTimer -= dt;
            ReadTouch(out bool touchAction, out bool touchHeld, out bool touchExit);
            var pad = CostaUi.MenuPad;
            if (touchExit || Keyboard.current?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            {
                CancelarSessaoVisual();
                return;
            }

            bool actionPressed = touchAction || Keyboard.current?.spaceKey.wasPressedThisFrame == true
                || pad?.buttonSouth.wasPressedThisFrame == true;
            bool actionHeld = touchHeld || Keyboard.current?.spaceKey.isPressed == true
                || pad?.buttonSouth.isPressed == true;

            if (Active == Mode.Basketball) AtualizarVisualBasquete(dt);

            if (Active == Mode.Gym)
            {
                if (sessionTimer > 0f)
                    AtualizarSupino(dt, actionPressed, actionHeld);
            }
            else if (Active is Mode.Basketball or Mode.Arcade)
            {
                float speed = Active == Mode.Arcade ? 1.55f : TreinoTresPosicoes ? tresPosicoes.Ponto.Ritmo : 1.25f;
                cursor += cursorDir * speed * dt;
                if (cursor >= 1f) { cursor = 1f; cursorDir = -1f; }
                if (cursor <= 0f) { cursor = 0f; cursorDir = 1f; }

                if (actionPressed && (Active != Mode.Basketball || !arremessoEmVoo && sessionTimer > 0f))
                {
                    float dist = Mathf.Abs(cursor - targetCenter);
                    if (Active == Mode.Basketball)
                    {
                        IniciarArremessoBasquete(TreinoTresPosicoes ? tresPosicoes.Acertou(cursor) : dist <= targetWidth * 0.5f);
                    }
                    else if (dist <= targetWidth * 0.5f)
                    {
                        score += 150;
                        targetCenter = UnityEngine.Random.Range(0.18f, 0.82f);
                        statusText = L("TARGET HIT! +150", "ALVO ATINGIDO! +150");
                    }
                    else statusText = L("Missed timing!", "Errou o tempo!");
                }
            }
            else if (Active == Mode.Fishing)
            {
                if (fishPhase == 0)
                {
                    fishWait -= dt;
                    if (fishWait <= 0f)
                    {
                        fishPhase = 1;
                        linhaDePesca.Fisgar();
                        avisoTensaoPesca = false;
                        statusText = L("Bite! Hold to reel.", "Fisgou! Segure para recolher.");
                    }
                }
                else
                {
                    var resultado = linhaDePesca.Avancar(dt, actionHeld);
                    if (resultado == CostaPescaDeLinha.Resultado.Pescado)
                    {
                        score += 120;
                        fishPhase = 0;
                        fishWait = UnityEngine.Random.Range(1.2f, 3.0f);
                        statusText = L("Caught a Coastal Bass! +120", "Pescou um Robalo Costeiro! +120");
                    }
                    else if (resultado != CostaPescaDeLinha.Resultado.EmCurso)
                    {
                        fishPhase = 0;
                        fishWait = UnityEngine.Random.Range(1.5f, 3.2f);
                        statusText = resultado == CostaPescaDeLinha.Resultado.Rompeu
                            ? L("Line snapped! Let go sooner.", "A linha rompeu! Solte mais cedo.")
                            : L("Fish escaped! Reel sooner.", "O peixe escapou! Recolha mais cedo.");
                    }
                    else if (avisoTensaoPesca != (linhaDePesca.Tensao >= CostaPescaDeLinha.AvisoTensao))
                    {
                        avisoTensaoPesca = !avisoTensaoPesca;
                        statusText = avisoTensaoPesca
                            ? L("Line tight! Release now.", "Linha tensa! Solte agora.")
                            : L("Line safe. Reel again.", "Linha segura. Recolha de novo.");
                    }
                }
            }

            if (sessionTimer <= 0f && (Active != Mode.Basketball || !arremessoEmVoo))
                FinishUi();
        }

        private void AtualizarSupino(float dt, bool apertou, bool segurando)
        {
            var sinal = supino.Atualizar(dt, apertou, segurando);
            cursor = (float)supino.Cursor;
            targetCenter = (float)supino.Centro;
            targetWidth = (float)supino.Largura;
            switch (sinal)
            {
                case CostaSupinoDeRitmo.Sinal.Sustentar:
                    statusText = L("Hold until green.", "Segure até o verde."); break;
                case CostaSupinoDeRitmo.Sinal.SoltarAgora:
                    statusText = L("GREEN! Release now.", "VERDE! Solte agora."); break;
                case CostaSupinoDeRitmo.Sinal.Repeticao:
                    score += 2;
                    statusText = L("+2 · Press in green again.", "+2 · Aperte no verde de novo."); break;
                case CostaSupinoDeRitmo.Sinal.ForaDoVerde:
                    statusText = L("Press and hold in green.", "Aperte e segure no verde."); break;
                case CostaSupinoDeRitmo.Sinal.SoltouCedo:
                    statusText = L("Too soon · Press in green.", "Cedo demais · Aperte no verde."); break;
                case CostaSupinoDeRitmo.Sinal.SegurouDemais:
                    statusText = L("Too late · Press in green.", "Tarde demais · Aperte no verde."); break;
            }
        }

        private void FinishUi()
        {
            Mode finished = Active;
            if (finished is not (Mode.Basketball or Mode.Fishing or Mode.Arcade or Mode.Gym))
                return;
            var resultado = finalDoTreino;
            finalDoTreino = null;
            if (finished == Mode.Basketball) CancelarVisualBasquete();
            Active = Mode.None;
            if (resultado != null)
            {
                resultado(tresPosicoes.Cestas, tresPosicoes.Tentadas);
                return;
            }
            string prefKey = finished switch
            {
                Mode.Basketball => "CostaBest_Basket",
                Mode.Fishing => "CostaBest_Fish",
                Mode.Arcade => "CostaBest_Arcade",
                _ => "CostaBest_Gym"
            };
            if (score > bestScore)
            {
                PlayerPrefs.SetInt(CostaSlots.ChaveProgresso(prefKey), score);
                PlayerPrefs.Save();
            }
            int cash = finished == Mode.Basketball ? score * 35
                : finished == Mode.Fishing ? score
                : finished == Mode.Arcade ? Mathf.RoundToInt(score * 0.4f)
                : score * 20;
            EntregarRecompensa(cash, L($"Activity complete · Score {score} (+${cash})",
                $"Atividade concluída · Pontuação {score} (+${cash})"));
        }

        private Rect PanelBounds()
        {
            Rect safe = Screen.safeArea;
            float w = Mathf.Min(safe.width * .96f, Mathf.Max(360f, safe.width * .50f));
            float h = Mathf.Min(safe.height * .92f, Mathf.Max(230f, safe.height * .42f));
            if (Active == Mode.Basketball)
            {
                h = Mathf.Min(176f, safe.height * .41f);
                return new Rect(safe.center.x - w * .5f, Screen.height - safe.y - h, w, h);
            }
            return new Rect(safe.center.x - w * .5f, Screen.height - safe.center.y - h * .5f, w, h);
        }

        private static Rect ActionBounds(Rect panel) => new(panel.x + panel.width * .40f, panel.y + panel.height * .74f, panel.width * .55f, panel.height * .20f);
        private static Rect ExitBounds(Rect panel) => new(panel.x + panel.width * .05f, panel.y + panel.height * .74f, panel.width * .28f, panel.height * .20f);

        private void ReadTouch(out bool action, out bool held, out bool exit)
        {
            action = held = exit = false;
            if (!CostaTouch.Available)
                return;
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return;
            Rect panel = default;
            bool painelCalculado = false;
            foreach (var finger in touchscreen.touches)
            {
                bool ativo = finger.press.isPressed;
                bool iniciou = finger.press.wasPressedThisFrame;
                // Um toque rápido pode começar e terminar entre dois quadros.
                if (!ativo && !(iniciou && finger.press.wasReleasedThisFrame &&
                    finger.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended))
                    continue;
                int id = finger.touchId.ReadValue();
                if (iniciou)
                {
                    if (!painelCalculado)
                    {
                        panel = PanelBounds();
                        painelCalculado = true;
                    }
                    Vector2 point = CostaTouch.ScreenPoint(finger.position.ReadValue());
                    exit |= ExitBounds(panel).Contains(point);
                    if (ActionBounds(panel).Contains(point))
                    {
                        action = true;
                        if (ativo) actionFinger = id;
                    }
                }
                held |= ativo && actionFinger == id;
            }
            if (!held)
                actionFinger = -1;
        }

        internal void DrawUi()
        {
            if (!BlocksWorld)
                return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
                bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            }

            Rect box = PanelBounds();
            Box(box, Panel);
            Box(new Rect(box.x, box.y, box.width, 3f), Accent);

            string heading = Active switch
            {
                Mode.Basketball => TreinoTresPosicoes ? L("THREE SPOTS","TRÊS POSIÇÕES") : L("STREET BASKETBALL", "BASQUETE DE RUA"),
                Mode.Fishing => L("QUAY FISHING", "PESCA NO CAIS"),
                Mode.Arcade => L("NEON ARCADE", "ARCADE NEON"),
                _ => L("IRON & SEA GYM", "ACADEMIA FERRO & MAR")
            };
            bool compacto = Active == Mode.Basketball;
            float escalaUI = compacto ? box.height / 176f : 1f;
            Label(new Rect(box.x + 20, box.y + 8 * escalaUI, box.width - 125, 26), heading, titleStyle, Paper);
            int segundos = Mathf.Max(0, Mathf.CeilToInt(sessionTimer));
            int posicao = TreinoTresPosicoes ? tresPosicoes.Tentadas + 1 : -1;
            if (placar == null || segundosDoPlacar != segundos || pontosDoPlacar != score ||
                posicaoDoPlacarBasquete != posicao)
            {
                segundosDoPlacar = segundos;
                pontosDoPlacar = score;
                posicaoDoPlacarBasquete = posicao;
                placar = posicao < 0 ? $"{segundos}s · {score} pts" : $"{posicao}/3 · {score} · {segundos}s";
            }
            Label(new Rect(box.xMax - 105, box.y + 10 * escalaUI, 100, 24), placar, bodyStyle, Accent);
            Label(new Rect(box.x + 20, box.y + 42 * escalaUI, box.width - 40, 24), statusText, bodyStyle, Mint);

            Rect bar = new(box.x + 24, box.y + 86 * escalaUI, box.width - 48, Mathf.Max(6, 24 * escalaUI));
            Box(bar, new Color(0.14f, 0.17f, 0.20f));
            if (Active == Mode.Fishing)
            {
                Rect medidorLinha = new(bar.x, bar.y + bar.height + 24f, bar.width, bar.height);
                Box(medidorLinha, new Color(.14f, .17f, .20f));
                Label(new Rect(bar.x, bar.y - 19f, bar.width, 18f), L("Reeled in", "Linha recolhida"), bodyStyle, Paper);
                Label(new Rect(bar.x, medidorLinha.y - 19f, bar.width, 18f), L("Line tension", "Tensão da linha"), bodyStyle, Paper);
                if (fishPhase == 1)
                {
                    Box(new Rect(bar.x, bar.y, bar.width * (float)linhaDePesca.Recolhido, bar.height), Mint);
                    Box(new Rect(medidorLinha.x, medidorLinha.y, medidorLinha.width * (float)linhaDePesca.Tensao,
                        medidorLinha.height), avisoTensaoPesca ? Accent : Mint);
                    Box(new Rect(medidorLinha.x + medidorLinha.width * (float)CostaPescaDeLinha.AvisoTensao,
                        medidorLinha.y, 2f, medidorLinha.height), Paper);
                }
            }
            else
            {
                float tx = bar.x + (targetCenter - targetWidth * 0.5f) * bar.width;
                Box(new Rect(tx, bar.y, targetWidth * bar.width, bar.height), new Color(0.24f, 0.68f, 0.44f));
                float cx = bar.x + cursor * (bar.width - 8f);
                Box(new Rect(cx, bar.y - 4f, 8f, bar.height + 8f), Paper);
            }

            if (CostaTouch.Available)
            {
                Rect action = ActionBounds(box), exit = ExitBounds(box);
                Box(action, actionFinger >= 0 ? Accent : new Color(.20f, .40f, .34f));
                Box(exit, new Color(.20f, .27f, .30f));
                Label(new Rect(action.x + 12, action.y + 4, action.width - 24, action.height - 8),
                    Active == Mode.Fishing ? L("Hold to reel", "Segure para puxar") :
                    Active == Mode.Gym ? L("Press / release", "Aperte / solte") : L("Action", "Ação"), bodyStyle, Paper);
                Label(new Rect(exit.x + 12, exit.y + 4, exit.width - 24, exit.height - 8), L("Exit", "Sair"), bodyStyle, Paper);
            }
            else
            {
                bool controle = CostaUi.DicasDeControle;
                bool pesca = Active == Mode.Fishing;
                bool academia = Active == Mode.Gym;
                if (dica == null || recordeDaDica != bestScore || dicaControle != controle ||
                    dicaPesca != pesca || dicaAcademia != academia || dicaPortugues != Portuguese)
                {
                    recordeDaDica = bestScore;
                    dicaControle = controle;
                    dicaPesca = pesca;
                    dicaAcademia = academia;
                    dicaPortugues = Portuguese;
                    string acao = controle ? "A" : L("Space", "Espaço");
                    string sair = controle ? "B" : "Esc";
                    string verbo = pesca ? L("Hold to reel", "Segure para puxar") : academia
                        ? L("Press / release", "Aperte / solte") : L("Action", "Ação");
                    dica = Portuguese
                        ? $"Recorde: {bestScore}  ·  {acao}: {verbo}  ·  {sair}: Sair"
                        : $"Best: {bestScore}  ·  {acao}: {verbo}  ·  {sair}: Exit";
                }
                Label(new Rect(box.x + 20, box.y + box.height * .74f, box.width - 40, 24), dica, bodyStyle, Paper);
            }
        }

        private static void Label(Rect r, string text, GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }

        private static void Box(Rect r, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
