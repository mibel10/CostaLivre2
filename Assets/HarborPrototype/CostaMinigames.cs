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

        private readonly CostaFilaDePremios filaDePremios=new();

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
        private Action<int, int> finalDaSoltura;
        private int tentativasDaSoltura, fisgadasDaSessao, especiesDaPesca, especiesDelicadas;
        private bool placarDaSoltura, dicaDaSoltura, placarDoSupino;
        private Action<int> finalDoSupino;
        private CostaSupinoDeRitmo supino;
        private string statusText = "";
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle, statusStyle;
        private GUISkin peleMinigames;
        private bool aguardaSoltar;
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
            bool mare=(jogador-CostaCity.QuadraDoMorroDaMare).sqrMagnitude<
                (jogador-new Vector3(60f,0f,108f)).sqrMagnitude;
            tresPosicoes.Iniciar(mare);
            PrepararVisualBasquete(camera, mare);
            cursor = 0.1f;
            targetCenter = 0.52f;
            targetWidth = 0.18f;
            statusText = L("Shoot when the marker hits the green zone.", "Arremesse quando o marcador entrar na faixa verde.");
            if (TreinoTresPosicoes)
            {
                EnquadrarPosicaoDoTreino();
                statusText=NomeDaPosicaoDoBasquete()+L(" · Aim for the green zone."," · Mire na faixa verde.");
            }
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

        private void PrepararVisualBasquete(Camera camera, bool mare)
        {
            CancelarVisualBasquete();
            cameraBasquete = camera;
            if (cameraBasquete == null) return;
            Transform vista = cameraBasquete.transform;
            posicaoCameraBasquete = vista.position;
            rotacaoCameraBasquete = vista.rotation;
            fovCameraBasquete = cameraBasquete.fieldOfView;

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

        private string NomeDaPosicaoDoBasquete() => tresPosicoes.LadoAtual switch
        {
            CostaTresPosicoes.Lado.Esquerda=>L("Left","Esquerda"),
            CostaTresPosicoes.Lado.Direita=>L("Right","Direita"),
            _=>L("Center","Centro")
        };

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
            // A quadra da Maré tem eixo leste/oeste; a câmera fica atrás
            // do arremesso, e não na quadra do Parque Mirante.
            Vector3 pos = bolaOrigem + (tresPosicoes.Mare?new Vector3(-3.12f,1.65f,-.42f):new Vector3(-.42f,1.65f,-3.12f));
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
                string resultado=cestaPendente?L("Basket!","Cesta!"):L("Miss!","Errou!");
                statusText=resultado+(tresPosicoes.Completo?L(" Practice complete."," Treino concluído."):
                    L(" Next: "," Próxima: ")+NomeDaPosicaoDoBasquete());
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
            try { CancelarVisualBasquete(); }
            finally
            {
                Active=Mode.None;
                finalDoTreino=null;
                finalDaSoltura=null;
                finalDoSupino=null;
                onReward=null;
                actionFinger=-1;
                aguardaSoltar=false;
            }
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

        internal void StartFishing(Func<int, string, bool> rewardCallback, Action<int, int> aoSoltar = null)
        {
            BeginUi(Mode.Fishing, aoSoltar == null ? "CostaBest_Fish" : null,
                aoSoltar == null ? 50f : 0f, aoSoltar == null ? rewardCallback : null);
            finalDaSoltura = aoSoltar;
            tentativasDaSoltura = 0;
            fisgadasDaSessao=especiesDaPesca=especiesDelicadas=0;
            fishPhase = 0;
            fishWait = UnityEngine.Random.Range(1.5f, 3.8f);
            avisoTensaoPesca = false;
            statusText = aoSoltar!=null?L("Line cast... Wait for a bite!", "Linha lançada... Aguarde a fisgada!") :
                L("Gentle fishing · Catch 3 species without entering the warning zone.",
                    "Pesca delicada · 3 espécies sem entrar na faixa de aviso.");
        }

        internal void StartArcade(Func<int, string, bool> rewardCallback)
        {
            BeginUi(Mode.Arcade, "CostaBest_Arcade", 35f, rewardCallback);
            cursor = 0.5f;
            targetCenter = UnityEngine.Random.Range(0.2f, 0.8f);
            targetWidth = 0.16f;
            statusText = L("Hit the neon targets fast!", "Acerte os alvos neon rapidamente!");
        }

        internal void StartGym(Func<int, string, bool> rewardCallback, Action<int> aoCompletarTreino = null)
        {
            BeginUi(Mode.Gym, aoCompletarTreino == null ? "CostaBest_Gym" : null,
                aoCompletarTreino == null ? 30f : 0f, aoCompletarTreino == null ? rewardCallback : null);
            finalDoSupino = aoCompletarTreino;
            supino = default;
            if(aoCompletarTreino!=null)supino.IniciarTreinoProgressivo();
            cursor = 0f;
            targetCenter = (float)supino.Centro;
            targetWidth = (float)supino.Largura;
            statusText=aoCompletarTreino!=null?L("Progressive training · 5 reps, starting with a wide window.",
                "Treino progressivo · 5 repetições, começando com faixa larga."):
                L("Press in green to lift.","Aperte no verde para levantar.");
        }

        private void BeginUi(Mode mode, string prefKey, float duration, Func<int, string, bool> rewardCallback)
        {
            if (Active == Mode.Basketball) CancelarVisualBasquete();
            Active = mode;
            finalDoTreino = null;
            finalDaSoltura = null;
            finalDoSupino = null;
            onReward = rewardCallback;
            sessionTimer = duration;
            score = 0;
            bestScore = prefKey == null ? 0 : PlayerPrefs.GetInt(CostaSlots.ChaveProgresso(prefKey), 0);
            cursorDir = 1f;
            actionFinger = -1;
            aguardaSoltar=false;
        }

        internal void AtualizarRecompensas() => TentarRecompensasPendentes();

        private void EntregarRecompensa(int valor,string mensagem)
        {
            var callback=onReward;
            onReward=null;
            filaDePremios.Entregar(callback,valor,mensagem,Time.unscaledTime);
        }

        private void TentarRecompensasPendentes()=>filaDePremios.Atualizar(Time.unscaledTime);

        internal void UpdateUiActivity()
        {
            TentarRecompensasPendentes();
            if (!BlocksWorld)
                return;

            float dt = Time.unscaledDeltaTime;
            if (!Application.isFocused || !float.IsFinite(dt) || dt<0f)
            {
                actionFinger=-1;
                aguardaSoltar=true;
                if (Active==Mode.Gym) supino.InterromperRepeticao();
                return;
            }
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

            if (aguardaSoltar)
            {
                if (!actionHeld && !actionPressed) aguardaSoltar=false;
                return;
            }
            // Uma atualização que ultrapassa o apito final só simula a
            // fração restante. A pescaria de treino não tem relógio.
            if(Active==Mode.Fishing&&finalDaSoltura==null)
                dt=CostaPescaDeLinha.TempoDaJanela(dt,sessionTimer);
            if (finalDaSoltura == null && finalDoSupino == null) sessionTimer -= dt;
            if (Active == Mode.Basketball) AtualizarVisualBasquete(dt);

            if (Active == Mode.Gym)
            {
                if (sessionTimer > 0f || finalDoSupino != null)
                    AtualizarSupino(dt, actionPressed, actionHeld);
            }
            else if (Active is Mode.Basketball or Mode.Arcade)
            {
                float speed = Active == Mode.Arcade ? 1.55f : TreinoTresPosicoes ? tresPosicoes.Ponto.Ritmo : 1.25f;
                cursor += cursorDir * speed * dt;
                if (cursor >= 1f) { cursor = 1f; cursorDir = -1f; }
                if (cursor <= 0f) { cursor = 0f; cursorDir = 1f; }

                if (actionPressed && sessionTimer > 0f && (Active != Mode.Basketball || !arremessoEmVoo))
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
            else if (Active == Mode.Fishing && dt>0f)
                AtualizarPescaria(dt, actionHeld);

            if (finalDaSoltura == null && finalDoSupino == null && sessionTimer <= 0f && (Active != Mode.Basketball || !arremessoEmVoo))
                FinishUi();
        }

        private void AtualizarPescaria(float dt, bool actionHeld)
        {
            if (fishPhase == 0)
            {
                fishWait -= dt;
                if (fishWait <= 0f)
                {
                    fishPhase = 1;
                    linhaDePesca.Fisgar(CostaPescaDeLinha.DaTentativa(fisgadasDaSessao++));
                    avisoTensaoPesca=false;
                    statusText=linhaDePesca.Peixe switch
                    {
                        CostaPescaDeLinha.Especie.Tainha=>L("Mullet · Reel slowly, tension rises gently.","Tainha · Recolha, a tensão sobe devagar."),
                        CostaPescaDeLinha.Especie.Corvina=>L("Croaker · Strong pull, release earlier.","Corvina · Puxa forte, solte mais cedo."),
                        _=>L("Sea bass · Hold to reel.","Robalo · Segure para recolher.")
                    };
                }
            }
            else
            {
                var resultado = linhaDePesca.Avancar(dt, actionHeld);
                if (finalDaSoltura != null && resultado != CostaPescaDeLinha.Resultado.EmCurso)
                {
                    ResolverSoltura(resultado);
                    return;
                }
                if (resultado == CostaPescaDeLinha.Resultado.Pescado)
                {
                    score += 120;
                    RegistrarEspecieDaPesca();
                    fishPhase = 0;
                    fishWait = UnityEngine.Random.Range(1.2f, 3.0f);
                    bool delicada=CostaPescaDeLinha.CapturaDelicada(linhaDePesca.PicoDeTensao);
                    if(delicada)
                        especiesDelicadas=CostaPescaDeLinha.RegistrarEspecie(especiesDelicadas,linhaDePesca.Peixe);
                    statusText=L($"Caught {NomeDoPeixe()}! +120 · {CostaPescaDeLinha.TotalCapturado(especiesDaPesca)}/3 species",
                        $"Pescou {NomeDoPeixe()}! +120 · {CostaPescaDeLinha.TotalCapturado(especiesDaPesca)}/3 espécies");
                    if(delicada)statusText+=L($" · Gentle {CostaPescaDeLinha.TotalCapturado(especiesDelicadas)}/3",
                        $" · Delicada {CostaPescaDeLinha.TotalCapturado(especiesDelicadas)}/3");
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

        private string NomeDoPeixe()=>linhaDePesca.Peixe switch
        {
            CostaPescaDeLinha.Especie.Tainha=>L("mullet","tainha"),
            CostaPescaDeLinha.Especie.Corvina=>L("croaker","corvina"),
            _=>L("sea bass","robalo")
        };
        private void RegistrarEspecieDaPesca() => especiesDaPesca=CostaPescaDeLinha.RegistrarEspecie(especiesDaPesca,linhaDePesca.Peixe);

        private void ResolverSoltura(CostaPescaDeLinha.Resultado resultado)
        {
            bool peixeSolto = resultado == CostaPescaDeLinha.Resultado.Pescado;
            if (peixeSolto) { score++; RegistrarEspecieDaPesca(); }
            if (++tentativasDaSoltura >= 3)
            {
                // O fluxo de treino termina no próprio método. Use um
                // temporizador seguro para a continuação deste Update.
                FinishUi();
                return;
            }
            fishPhase = 0;
            fishWait = 2f;
            statusText = peixeSolto ? L($"Released {NomeDoPeixe()} · Casting again.", $"Devolveu {NomeDoPeixe()} · Lançando de novo.") :
                resultado == CostaPescaDeLinha.Resultado.Rompeu
                    ? L("Line snapped · Release earlier.", "Linha rompida · Solte mais cedo.")
                    : L("Fish slipped away · Reel earlier.", "O peixe escapou · Recolha mais cedo.");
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
                    if (finalDoSupino != null)
                    {
                        if (score >= 10) { FinishUi(); return; }
                        statusText = L("Rep complete · Press in green again.", "Repetição feita · Aperte no verde de novo.");
                    }
                    else statusText = L("+2 · Press in green again.", "+2 · Aperte no verde de novo.");
                    break;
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
            var soltura = finalDaSoltura;
            var treinoSupino = finalDoSupino;
            finalDoTreino = null;
            finalDaSoltura = null;
            finalDoSupino = null;
            if (finished == Mode.Basketball) CancelarVisualBasquete();
            Active = Mode.None;
            if (treinoSupino != null)
            {
                treinoSupino(score / 2);
                return;
            }
            if (soltura != null)
            {
                soltura(score, tentativasDaSoltura);
                return;
            }
            if (resultado != null)
            {
                resultado(tresPosicoes.Cestas, tresPosicoes.Tentadas);
                return;
            }
            if (finished == Mode.Gym && score <= 0) { onReward = null; return; }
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
            string fim= L($"Activity complete · Score {score} (+${cash})",
                $"Atividade concluída · Pontuação {score} (+${cash})");
            if (finished==Mode.Fishing)
            {
                int delicadas=CostaPescaDeLinha.TotalCapturado(especiesDelicadas);
                fim+=L($" · {CostaPescaDeLinha.TotalCapturado(especiesDaPesca)}/3 species · Gentle {delicadas}/3",
                    $" · {CostaPescaDeLinha.TotalCapturado(especiesDaPesca)}/3 espécies · Delicada {delicadas}/3");
                if(delicadas==CostaPescaDeLinha.TotalEspecies)
                    fim+=L(" · Gold"," · Ouro");
            }
            EntregarRecompensa(cash,fim);
        }

        private Rect PanelBounds()
        {
            var fit=SafeAreaFitter.Current;
            Rect segura=fit.Area;
            var painel=CostaControlesHud.PainelDeMinijogo(
                new CostaControlesHud.CaixaGuia(segura.xMin,Screen.height-segura.yMax,segura.width,segura.height),
                fit.Scale,Active==Mode.Basketball,Active==Mode.Fishing);
            return new Rect(painel.X,painel.Y,painel.W,painel.H);
        }

        private static Rect Faixa(Rect p,float x,float y,float w,float h) =>
            new(p.x+p.width*x,p.y+p.height*y,p.width*w,p.height*h);
        private static Rect ActionBounds(Rect panel) => Faixa(panel,.39f,.75f,.56f,.21f);
        private static Rect ExitBounds(Rect panel) => Faixa(panel,.05f,.75f,.28f,.21f);

        private void ReadTouch(out bool action, out bool held, out bool exit)
        {
            action = held = exit = false;
            var touchscreen=CostaTouch.Available ? Touchscreen.current : null;
            if (touchscreen is not {added:true,enabled:true}) { actionFinger=-1; return; }
            if (actionFinger>=0)
            {
                bool donoAtivo=false;
                foreach(var t in touchscreen.touches)
                    if(t.touchId.ReadValue()==actionFinger && t.press.isPressed && !t.press.wasPressedThisFrame)
                    { donoAtivo=true; break; }
                if (!donoAtivo) actionFinger=-1;
            }
            Rect panel = default;
            bool painelCalculado = false;
            foreach (var finger in touchscreen.touches)
            {
                bool ativo = finger.press.isPressed;
                bool iniciou = finger.press.wasPressedThisFrame;
                if (!ativo && !(iniciou && finger.press.wasReleasedThisFrame &&
                    finger.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended)) continue;
                int id=finger.touchId.ReadValue();
                if (id<0) continue;
                if (iniciou)
                {
                    if (!painelCalculado) { panel=PanelBounds(); painelCalculado=true; }
                    Vector2 point=CostaTouch.ScreenPoint(finger.startPosition.ReadValue());
                    exit |= ExitBounds(panel).Contains(point);
                    if (actionFinger<0 && ActionBounds(panel).Contains(point))
                    {
                        action=true;
                        if (ativo) actionFinger=id;
                    }
                }
                held |= ativo && actionFinger == id;
            }
            if (!held) actionFinger=-1;
        }

        internal void DrawUi()
        {
            // Os controles são amostrados em Update, não por GUI.Button.
            if (!BlocksWorld || Event.current.type!=EventType.Repaint) return;
            if (titleStyle==null || peleMinigames!=GUI.skin)
            {
                peleMinigames=GUI.skin;
                titleStyle=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,clipping=TextClipping.Clip};
                bodyStyle=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,clipping=TextClipping.Clip};
                statusStyle=new GUIStyle(bodyStyle){wordWrap=true,alignment=TextAnchor.MiddleLeft};
            }

            Rect box=PanelBounds();
            float escala=Mathf.Min(box.width/360f,box.height/(Active==Mode.Basketball?176f:230f));
            int corpo=Mathf.Max(8,Mathf.RoundToInt(14*escala)), titulo=Mathf.Max(9,Mathf.RoundToInt(18*escala));
            if(bodyStyle.fontSize!=corpo) bodyStyle.fontSize=statusStyle.fontSize=corpo;
            if(titleStyle.fontSize!=titulo) titleStyle.fontSize=titulo;
            Box(box, Panel);
            Box(new Rect(box.x, box.y, box.width, 3f), Accent);

            string heading = Active switch
            {
                Mode.Basketball => TreinoTresPosicoes ? (tresPosicoes.Mare?L("MARÉ · 3 SPOTS","MARÉ · 3 POSIÇÕES"):
                    L("MIRANTE · 3 SPOTS","MIRANTE · 3 POSIÇÕES")) : L("STREET BASKETBALL", "BASQUETE DE RUA"),
                Mode.Fishing => finalDaSoltura != null ? L("CATCH & RELEASE", "PESQUE E SOLTE") : L("QUAY FISHING", "PESCA NO CAIS"),
                Mode.Arcade => L("NEON ARCADE", "ARCADE NEON"),
                _ => finalDoSupino != null ? L("STRENGTH PRACTICE", "TREINO DE FORÇA") : L("IRON & SEA GYM", "ACADEMIA FERRO & MAR")
            };
            Label(Faixa(box,.04f,.04f,.65f,.15f),heading,titleStyle,Paper);
            int segundos = Mathf.Max(0, Mathf.CeilToInt(sessionTimer));
            bool soltando = finalDaSoltura != null, treinoForca = finalDoSupino != null;
            int posicao = soltando ? tentativasDaSoltura + 1 : TreinoTresPosicoes ? tresPosicoes.PosicaoAtual : -1;
            if (placar == null || segundosDoPlacar != segundos || pontosDoPlacar != score ||
                posicaoDoPlacarBasquete != posicao || placarDaSoltura != soltando || placarDoSupino != treinoForca)
            {
                segundosDoPlacar = segundos;
                pontosDoPlacar = score;
                posicaoDoPlacarBasquete = posicao;
                placarDaSoltura = soltando;
                placarDoSupino = treinoForca;
                placar = treinoForca ? $"{score / 2}/5" : soltando ? $"{posicao}/3 · {score}" : posicao < 0 ? $"{segundos}s · {score} pts" : $"{posicao}/3 {score} {segundos}s";
            }
            Label(Faixa(box,.70f,.04f,.27f,.15f),placar,bodyStyle,Accent);
            Label(Faixa(box,.05f,.20f,.90f,.19f),statusText,statusStyle,Mint);

            Rect bar=Active==Mode.Fishing ? Faixa(box,.06f,.49f,.88f,.065f) : Faixa(box,.06f,.49f,.88f,.13f);
            Box(bar, new Color(0.14f, 0.17f, 0.20f));
            if (Active == Mode.Fishing)
            {
                Rect medidorLinha=Faixa(box,.06f,.66f,.88f,.065f);
                Box(medidorLinha, new Color(.14f, .17f, .20f));
                Label(Faixa(box,.06f,.39f,.88f,.095f), L("Reeled in", "Linha recolhida"), bodyStyle, Paper);
                Label(Faixa(box,.06f,.56f,.88f,.095f), L("Line tension", "Tensão da linha"), bodyStyle, Paper);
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
                float marcador=Mathf.Max(2f,8f*escala), margem=Mathf.Min(box.height*.03f,4f*escala);
                float cx=bar.x+cursor*Mathf.Max(0f,bar.width-marcador);
                Box(new Rect(cx,bar.y-margem,marcador,bar.height+2f*margem),Paper);
            }

            if (CostaTouch.Available)
            {
                Rect action = ActionBounds(box), exit = ExitBounds(box);
                Box(action, actionFinger >= 0 ? Accent : new Color(.20f, .40f, .34f));
                Box(exit, new Color(.20f, .27f, .30f));
                Label(Faixa(action,.04f,.04f,.92f,.92f),
                    Active == Mode.Fishing ? L("Hold to reel", "Segure para puxar") :
                    Active == Mode.Gym ? L("Press / release", "Aperte / solte") : L("Action", "Ação"), bodyStyle, Paper);
                Label(Faixa(exit,.04f,.04f,.92f,.92f), L("Exit", "Sair"), bodyStyle, Paper);
            }
            else
            {
                bool controle = CostaUi.DicasDeControle;
                bool pesca = Active == Mode.Fishing;
                bool academia = Active == Mode.Gym;
                if (dica == null || recordeDaDica != bestScore || dicaControle != controle ||
                    dicaPesca != pesca || dicaAcademia != academia || dicaPortugues != Portuguese || dicaDaSoltura != (soltando || treinoForca))
                {
                    recordeDaDica = bestScore;
                    dicaControle = controle;
                    dicaPesca = pesca;
                    dicaDaSoltura = soltando || treinoForca;
                    dicaAcademia = academia;
                    dicaPortugues = Portuguese;
                    string acao = controle ? "A" : L("Space", "Espaço");
                    string sair = controle ? "B" : "Esc";
                    string verbo = pesca ? L("Hold to reel", "Segure para puxar") : academia
                        ? L("Press / release", "Aperte / solte") : L("Action", "Ação");
                    dica = soltando || treinoForca ? L($"{acao}: {verbo} · {sair}: Exit", $"{acao}: {verbo} · {sair}: Sair") : Portuguese
                        ? $"Recorde: {bestScore}  ·  {acao}: {verbo}  ·  {sair}: Sair"
                        : $"Best: {bestScore}  ·  {acao}: {verbo}  ·  {sair}: Exit";
                }
                Label(Faixa(box,.05f,.75f,.90f,.21f), dica, statusStyle, Paper);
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
