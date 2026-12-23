using UnityEngine;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;
using Regras = CostaLivre.CostaCopaDaMareRegras;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaCopaDaMare copaDaMare;
        private bool copaAguardandoControle;
        private float escalaAntesDaCopa;
        private bool jogadorVisivelAntesDaCopa, segundoVisivelAntesDaCopa;
        private const float CopaRaio = 2.15f;
        internal static Vector3 EntradaDaCopa => CostaCity.QuadraDoMorroDaMare + Vector3.forward * 6.25f;
        private bool PertoDaCopaDaMare(Vector3 p) => (p - EntradaDaCopa).sqrMagnitude < CopaRaio * CopaRaio;
        private bool PodeCopaDaMare => worldReady && enteredRun && !inMenu && overlay == FieldOverlay.None &&
            !session.Online && !session.Hosting && !session.Connecting && car == null && carroP2 == null &&
            CampanhaPrincipalPausada && !CenaLocalIsolada && !vehicleMotion.Active && !pursuit && wantedLevel == 0 &&
            !OutroTrabalhoSantaLuzAtivo && LazerExclusivoDisponivel() && !BecoAtivo && !EventoSantaLuzAtivo && !EstouNaLancha && !Mergulhando &&
            CurrentSeat < 0 && CurrentLift < 0 && !photoActive && !deathScreen.BlocksGameplay && !pausedForFocus;
        private string DicaCopaDaMare(Vector3 p, string usar) => PertoDaCopaDaMare(p) && PodeCopaDaMare
            ? textoConducao.Acao(usar, L("Play Maré Cup · 2v2", "Jogar Copa da Maré · 2x2")) : "";

        private bool EntrarNaCopaDaMare()
        {
            if (copaDaMare != null || !PodeCopaDaMare || !grounded || !PertoDaCopaDaMare(player.transform.position)) return false;
            bool dupla = secondPlayer != null;
            if (dupla && (secondPad?.added != true || secondCamera == null ||
                (secondPlayer.transform.position - player.transform.position).sqrMagnitude > 14f * 14f))
            {
                ShowWorldNotice(L("Bring P2 to the court first.", "Traga o P2 até a quadra primeiro."));
                return true;
            }
            escalaAntesDaCopa = Time.timeScale;
            jogadorVisivelAntesDaCopa = playerModel.gameObject.activeSelf;
            segundoVisivelAntesDaCopa = secondBody?.Root?.gameObject.activeSelf == true;
            copaDaMare = new CostaCopaDaMare(transform, harbor, followCamera, dupla ? secondCamera : null, BecoAceso);
            playerModel.gameObject.SetActive(false);
            if (dupla) secondBody.Root.gameObject.SetActive(false);
            touch.ContextoDaCopa = true;
            touch.ResetInput();
            Time.timeScale = 0f;
            SetCursor(false);
            return true;
        }

        private void EncerrarCopaDaMare()
        {
            if (copaDaMare == null) return;
            copaDaMare.Liberar();
            copaDaMare = null;
            copaAguardandoControle=false;
            touch.ContextoDaCopa = false;
            touch.ResetInput();
            Time.timeScale = escalaAntesDaCopa;
            if (playerModel != null) playerModel.gameObject.SetActive(jogadorVisivelAntesDaCopa);
            if (secondBody?.Root != null) secondBody.Root.gameObject.SetActive(segundoVisivelAntesDaCopa);
            if (isActiveAndEnabled) SetCursor(Application.isFocused && !inMenu && !pausedForFocus && !aplicativoSuspenso);
        }

        private bool AtualizarCopaDaMare()
        {
            var copa = copaDaMare;
            if (copa == null) return false;
            if (pausedForFocus || aplicativoSuspenso || !Application.isFocused) return true;
            // O retorno antecipado da Copa no Update normal não passa pelo
            // vínculo de controles. Atualize-o também aqui, antes de ler input.
            if(copa.Dupla)AtualizarControlesLocais();
            AtualizarOrigemDosAtalhos();
            touch.ZonaAPe = menu.ZonaToqueAPe;
            touch.Update(!entradaP1Suspensa, false, false, armaGuardada: true, recargaNecessaria: false);
            CostaUi.Update(false, confirmTouchOnRelease: true, scope: 763);
            bool p2Pronto=copa.Dupla&&!entradaP2Suspensa&&CostaUi.PadValido(secondPad);
            if((copa.Dupla&&secondPlayer==null)||session.Online||
                Pressed(openMenu,TouchControl.Menu)||(p2Pronto&&secondPad.buttonEast.wasPressedThisFrame))
            {
                EncerrarCopaDaMare();
                return true;
            }
            copaAguardandoControle=Regras.PausaPorControle(copa.Dupla,entradaP1Suspensa,!p2Pronto);
            // Nenhum relógio, posse, IA ou arremesso avança enquanto um dos
            // jogadores reconecta e solta os botões. O placar não é perdido.
            if(copaAguardandoControle)return true;
            var p1 = new CostaCopaDaMare.Jogada(MovementInput(), Pressed(jump, TouchControl.Jump),
                Pressed(interact, TouchControl.Use), Pressed(roll, TouchControl.Roll));
            CostaCopaDaMare.Jogada p2 = copa.Dupla ? new(secondPad.leftStick.ReadValue(),
                secondPad.buttonSouth.wasPressedThisFrame, secondPad.buttonWest.wasPressedThisFrame,
                secondPad.buttonNorth.wasPressedThisFrame) : default;
            if (copa.Passo(Time.unscaledDeltaTime, p1, p2)) effects?.Play(CostaEffects.Cue.Reward, .34f);
            return true;
        }

        private void DesenharCopaDaMare()
        {
            copaDaMare.Desenhar(CostaTouch.Available);
            if(CostaTouch.Available)touch.Draw(false,false);
            if(copaAguardandoControle)
            {
                if(entradaP1Suspensa)MostrarReconexaoControles(false);
                if(entradaP2Suspensa||!CostaUi.PadValido(secondPad))MostrarReconexaoControles(true);
            }
            float x = SafeAreaFitter.AreaDaTela.xMin + 12f;
            float y = Screen.height - SafeAreaFitter.AreaDaTela.yMax + 12f;
            if (CostaUi.Button(new Rect(x, y, 94f, 39f), L("Leave", "Sair"), GUI.skin.button)) EncerrarCopaDaMare();
        }
    }

    // Usa o piso e os dois aros existentes. O mundo não corre durante a Copa.
    internal sealed class CostaCopaDaMare
    {
        internal readonly struct Jogada
        {
            internal readonly Vector2 Movimento;
            internal readonly bool Chute, Passe, Roubo;
            internal Jogada(Vector2 movimento, bool chute, bool passe, bool roubo) =>
                (Movimento, Chute, Passe, Roubo) = (movimento, chute, passe, roubo);
        }
        private readonly Transform raiz, bola, indicador;
        private readonly HarborCharacter[] equipe = new HarborCharacter[4];
        private readonly HarborCharacter[] torcida = new HarborCharacter[8];
        private readonly float[] passos = new float[4];
        private Texture2D peleDaBola;
        private Material materialDaBola;
        private readonly Vector2[] pos = new Vector2[4];
        private readonly Camera[] cameras;
        private readonly Vector3[] cameraPos;
        private readonly Quaternion[] cameraRot;
        private readonly float[] cameraFov;
        private readonly Vector3 centro = CostaCity.QuadraDoMorroDaMare + Vector3.up * .015f;
        private int etapa, azul, laranja, posse, destino = -1, lancador = -1, tentativasIa;
        private bool etapaTerminou, acertou;
        private float tempo, relogio, voo, duracao, aiEm, protecao, comemora;
        private Vector3 origem, alvo;
        private string aviso = "";
        private GUIStyle placa, letra, placaDeAtleta;
        private (int Azul,int Laranja,int Segundos,bool Pt) chaveDoPlacar;
        private string textoDoPlacar;
        internal bool Dupla => cameras.Length == 2;

        internal CostaCopaDaMare(Transform pai, HarborBlockout arte, Camera p1, Camera p2, bool conheceFeira)
        {
            raiz = new GameObject("Copa da Quadra da Maré").transform;
            raiz.SetParent(pai, true);
            cameras = p2 == null ? new[] { p1 } : new[] { p1, p2 };
            cameraPos = new Vector3[cameras.Length]; cameraRot = new Quaternion[cameras.Length]; cameraFov = new float[cameras.Length];
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera c = cameras[i];
                cameraPos[i] = c.transform.position; cameraRot[i] = c.transform.rotation; cameraFov[i] = c.fieldOfView;
                float altura = Regras.AlturaDaCamera(c.aspect);
                Vector3 v = centro + new Vector3(0f, altura, -10f);
                c.transform.SetPositionAndRotation(v, Quaternion.LookRotation(centro - v));
                c.fieldOfView = 64f;
            }
            Color turquesa = new(.09f, .77f, .68f), coral = new(.94f, .35f, .19f);
            for (int i = 0; i < equipe.Length; i++)
                equipe[i] = arte.Person(i switch { 0 => "P1 · Copa", 1 when Dupla => "P2 · Copa", 1 => "Iuri · Copa", 2 => "Léo · Copa", _ => "Breno · Copa" },
                    raiz, centro, i < 2 ? turquesa : coral);
            for (int i = 0; i < torcida.Length; i++)
            {
                string nome = conheceFeira && i < 2 ? i == 0 ? "Nara · Torcida" : "Bia · Torcida" : "Vizinho · Torcida " + i;
                torcida[i] = arte.Person(nome, raiz, PontoDaTorcida(i), Color.Lerp(coral, turquesa, i / 7f));
                if (conheceFeira && i < 2)
                    arte.VestirCena(torcida[i], i == 0 ? "Arquivo" : "Faroleiro", i == 0 ? turquesa : coral);
                torcida[i].Root.rotation = Quaternion.Euler(0, 180f, 0);
                torcida[i].Root.gameObject.SetActive(false);
            }
            bola = arte.Part(raiz, PrimitiveType.Sphere, "Bola da Copa", centro, Vector3.one * .40f, new(.97f, .44f, .10f)).transform;
            PintarBola();
            indicador = arte.Part(raiz, PrimitiveType.Cylinder, "Posse da bola", centro, new(1.05f, .008f, 1.05f), turquesa).transform;
            IniciarEtapa(0);
        }

        private void PintarBola()
        {
            var render=bola.GetComponent<Renderer>();
            if(render?.sharedMaterial==null)return;
            var origem=render.sharedMaterial;
            string mapa=origem.HasProperty("_BaseColorMap")?"_BaseColorMap":origem.HasProperty("_BaseMap")?"_BaseMap":origem.HasProperty("_MainTex")?"_MainTex":null;
            if(mapa==null)return;
            const int w=128,h=64;
            peleDaBola=new Texture2D(w,h,TextureFormat.RGBA32,true)
            {name="Maré · costuras da bola",wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp,
                filterMode=FilterMode.Bilinear};
            var pixels=peleDaBola.GetRawTextureData<Color32>();
            Color32 laranja=new(247,112,26,255),costura=new(58,30,19,255);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                pixels[y*w+x]=Color32.Lerp(laranja,costura,Regras.CosturaDaBola((x+.5f)/w,(y+.5f)/h));
            peleDaBola.Apply(true,true);
            materialDaBola=new Material(origem){name="Maré · material da bola"};
            materialDaBola.SetTexture(mapa,peleDaBola);
            if(materialDaBola.HasProperty("_BaseColor"))materialDaBola.SetColor("_BaseColor",Color.white);
            if(materialDaBola.HasProperty("_Color"))materialDaBola.SetColor("_Color",Color.white);
            render.sharedMaterial=materialDaBola;
        }

        private Vector3 PontoDaTorcida(int i) => centro + new Vector3((i - 3.5f) * 1.6f, 0, 8.05f);
        private Vector3 Ponto(Vector2 p) => centro + new Vector3(p.x, 0, p.y);
        private static int TimeDe(int i) => Regras.Time(i);
        private static int Companheiro(int i) => Regras.Dupla(i);
        private static int Direcao(int time) => time == 0 ? 1 : -1;
        private static Vector2 Cesta(int time) => new(Direcao(time) * 14.16f, 0f);
        private bool Humano(int i) => i == 0 || i == 1 && Dupla;

        private void Dispor(int primeiro)
        {
            posse = primeiro; lancador = destino = -1; voo = 0f; protecao = .65f;
            pos[0] = new(-4f, -2.1f); pos[1] = new(-4f, 2.1f); pos[2] = new(4f, -2.1f); pos[3] = new(4f, 2.1f);
            aiEm = 1.25f;
        }

        private void IniciarEtapa(int fase)
        {
            etapa = fase; azul = laranja = tentativasIa = 0; etapaTerminou = false; comemora = 0f;
            relogio = fase == 0 ? 70f : 85f;
            aviso = fase == 0 ? L("Semifinal · Attack the right hoop!", "Semifinal · Ataque a cesta da direita!") :
                L("Final · The neighbors are here!", "Final · A torcida do bairro chegou!");
            for (int i = 0; i < torcida.Length; i++) torcida[i].Root.gameObject.SetActive(fase == 1);
            Dispor(0);
            Apresentar();
        }

        private void EncerrarSePronto()
        {
            if (Regras.ModoNoCronometro(azul, laranja, relogio)) return;
            etapaTerminou = true;
            aviso = azul > laranja ? etapa == 0 ? L("On to the final!", "Classificados pra final!") :
                L("Maré Cup champions!", "Campeões da Copa da Maré!") : L("The orange team wins.", "O time laranja venceu.");
            comemora = azul > laranja ? 2.8f : .4f;
        }

        internal bool Passo(float dt, Jogada p1, Jogada p2)
        {
            dt = Mathf.Clamp(dt, 0f, .06f); tempo += dt; comemora = Mathf.Max(0f, comemora - dt);
            if (etapaTerminou)
            {
                if (p1.Chute || p2.Chute) IniciarEtapa(Regras.ProximaEtapa(etapa, azul, laranja));
                Apresentar();
                return false;
            }
            relogio = Mathf.Max(0f, relogio - dt); protecao -= dt; aiEm -= dt;
            for (int i = 0; i < pos.Length; i++)
            {
                bool humano = Humano(i);
                Vector2 mov = humano ? (i == 0 ? p1.Movimento : p2.Movimento) : DirecaoIA(i);
                var anterior = pos[i];
                var previsto = anterior + Vector2.ClampMagnitude(mov, 1f) * (humano ? 6.1f : 4.85f) * dt;
                pos[i] = new(Mathf.Clamp(previsto.x, -12.65f, 12.65f), Mathf.Clamp(previsto.y, -6.72f, 6.72f));
                var delta = pos[i] - anterior;
                passos[i] += delta.magnitude * .8f;
                var corpo = equipe[i];
                if (delta.sqrMagnitude > .000001f) corpo.Root.rotation = Quaternion.LookRotation(new Vector3(delta.x, 0, delta.y));
                corpo.Animate(delta.sqrMagnitude > .000001f ? HarborCharacter.Motion.Run : HarborCharacter.Motion.Idle,
                    progress: Mathf.Repeat(passos[i], 1f), tempoAmostrado: dt);
            }
            if (lancador >= 0)
            {
                voo += dt;
                if (voo >= duracao)
                {
                    int i = lancador, recepcao = destino; bool foiCesta = acertou;
                    lancador = destino = -1;
                    if (recepcao >= 0) { posse = recepcao; protecao = .42f; aiEm = .66f; }
                    else
                    {
                        if (foiCesta)
                        {
                            if (TimeDe(i) == 0) azul += 2; else laranja += 2;
                            comemora = 1.05f;
                            aviso = TimeDe(i) == 0 ? L("Basket! Blue +2", "Cesta! Azul +2") : L("Basket! Orange +2", "Cesta! Laranja +2");
                        }
                        else aviso = L("Off target. Ball changes hands.", "Errou. A posse mudou.");
                        Dispor(TimeDe(i) == 0 ? 2 : 0);
                        EncerrarSePronto();
                    }
                    Apresentar();
                    return foiCesta;
                }
            }
            else
            {
                // Não deixe um arremesso novo sair após o fim do tempo.
                // A bola que já estava no ar continua no ramo acima.
                EncerrarSePronto();
                if (etapaTerminou)
                {
                    Apresentar();
                    return false;
                }
                Agir(0, p1); if (Dupla && lancador < 0) Agir(1, p2);
                if (lancador < 0 && aiEm <= 0f)
                {
                    for (int i = Dupla ? 2 : 1; i < 4 && lancador < 0; i++)
                    {
                        if (posse == i && Vector2.Distance(pos[i], Cesta(TimeDe(i))) < (etapa == 0 ? 5.35f : 6.2f))
                            Agir(i, new(default, true, false, false));
                        else if (posse == i && (pos[Companheiro(i)] - Cesta(TimeDe(i))).sqrMagnitude + 9f <
                            (pos[i] - Cesta(TimeDe(i))).sqrMagnitude)
                            Agir(i, new(default, false, true, false));
                        else if (TimeDe(i) != TimeDe(posse) && Mathf.Repeat(tempo + i * .27f, 2.3f) < .48f)
                            Agir(i, new(default, false, false, true));
                    }
                }
            }
            Apresentar();
            return false;
        }

        private Vector2 DirecaoIA(int i)
        {
            int time = TimeDe(i), lado = Direcao(time);
            Vector2 p = TimeDe(posse) == time ? (posse == i ? new Vector2(lado * 10.4f, Mathf.Sign(pos[i].y) * .45f)
                : new Vector2(lado * 6.4f, i % 2 == 0 ? -4.1f : 4.1f))
                : i % 2 == posse % 2 ? pos[posse] + new Vector2(lado * -.62f, .16f) :
                    pos[Companheiro(posse)] + new Vector2(lado * -1.35f, -.22f);
            return Vector2.ClampMagnitude(p - pos[i], 1f);
        }

        private void Agir(int i, Jogada j)
        {
            if (posse != i)
            {
                if (j.Roubo && Regras.PodeTomarPosse(i, posse, (pos[i] - pos[posse]).sqrMagnitude, protecao))
                {
                    posse = i; protecao = .85f; aiEm = .66f;
                    aviso = L("Steal!", "Roubo de bola!");
                }
                return;
            }
            if (!j.Chute && !j.Passe) return;
            int time = TimeDe(i); Vector2 aro = Cesta(time);
            float distancia = Vector2.Distance(pos[i], aro);
            if (j.Chute && !Regras.PodeSoltarArremesso(distancia)) { aviso = L("Get closer to the hoop!", "Chegue mais perto da cesta!"); return; }
            origem = Ponto(pos[i]) + Vector3.up * 1.32f; lancador = i; voo = 0f; acertou = false;
            if (!j.Chute)
            {
                destino = Companheiro(i); alvo = Ponto(pos[destino]) + Vector3.up * 1.24f; duracao = .42f;
                aviso = L("Pass!", "Passe!");
                return;
            }
            duracao = .89f; destino = -1;
            float pressao = Mathf.Min((pos[(time ^ 1) * 2] - pos[i]).sqrMagnitude, (pos[(time ^ 1) * 2 + 1] - pos[i]).sqrMagnitude);
            bool humano = Humano(i);
            acertou = Regras.Acertou(distancia, pressao, humano, ref tentativasIa);
            alvo = Ponto(aro) + Vector3.up * 3.05f + (acertou ? Vector3.zero : Vector3.forward * .87f);
            aviso = L("Shot in the air!", "Arremesso no ar!");
        }

        private void Apresentar()
        {
            for (int i = 0; i < equipe.Length; i++) equipe[i].Root.position = Ponto(pos[i]);
            float a = lancador < 0 ? 0f : Mathf.Clamp01(voo / duracao);
            if (lancador < 0)
                bola.position = Ponto(pos[posse]) + equipe[posse].Root.right * .53f + Vector3.up * (.41f + .66f * Mathf.Abs(Mathf.Sin(tempo * 8f)));
            else
            {
                Vector3 fim = destino >= 0 ? Ponto(pos[destino]) + Vector3.up * 1.24f : alvo;
                float t = destino < 0 ? a / .80f : a;
                bola.position = Vector3.LerpUnclamped(origem, fim, t) + Vector3.up * ((destino < 0 ? 5.9f : 1.9f) * t * (1f - t));
            }
            indicador.position = Ponto(pos[posse]) + Vector3.up * .017f;
            if (Dupla)
                for (int i = 0; i < cameras.Length; i++)
                {
                    var c = cameras[i];
                    if (c == null) continue;
                    Vector3 foco = centro + new Vector3(pos[i].x, 0f, pos[i].y) * .15f;
                    float altura=Regras.AlturaDaCamera(c.aspect);
                    c.transform.SetPositionAndRotation(foco+new Vector3(0f,altura,-10f),
                        Quaternion.LookRotation(new Vector3(0f,-altura,10f)));
                }
            if (etapa == 1)
                for (int i = 0; i < torcida.Length; i++)
                {
                    var p = PontoDaTorcida(i);
                    if (comemora > 0f) p.y += .32f * Mathf.Abs(Mathf.Sin(tempo * 9f + i * .6f));
                    torcida[i].Root.position = p;
                }
        }

        internal void Desenhar(bool toque)
        {
            var safe = SafeAreaFitter.AreaDaTela;
            float w = Mathf.Min(safe.width - 110f, 510f), x = safe.center.x - w * .5f, y = Screen.height - safe.yMax + 12f;
            if (w < 130f) return;
            placa ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperCenter };
            letra ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 15, fontStyle = FontStyle.Bold };
            GUI.Box(new Rect(x, y, w, 105f), "", placa);
            var chave=(azul,laranja,Mathf.CeilToInt(Mathf.Max(0f,relogio)),Portuguese);
            if(textoDoPlacar==null||chave!=chaveDoPlacar)
            {
                chaveDoPlacar=chave;
                textoDoPlacar=$"{L("MARÉ CUP","COPA DA MARÉ")}   {azul} × {laranja}   "+
                    (chave.Item3>0?chave.Item3+"s":L("next basket","próxima cesta"));
            }
            GUI.Label(new Rect(x,y,w,36),textoDoPlacar,letra);
            GUI.Label(new Rect(x + 5, y + 34f, w - 10f, 35f), aviso, letra);
            string controles = etapaTerminou ? (etapa == 0 && azul > laranja ? L("Shoot to play the final", "Arremesse pra jogar a final") :
                L("Shoot for a rematch", "Arremesse pra revanche")) :
                toque ? L("Jump: shoot · Use: pass · Roll: steal", "Pular: arremesso · Usar: passe · Rolar: roubo") :
                Dupla ? L("P1 Jump / Use / Roll · P2 A / X / Y", "P1 Pular / Usar / Rolar · P2 A / X / Y") :
                    L("Jump: shoot · Use: pass · Roll: steal", "Pular: arremesso · Usar: passe · Rolar: roubo");
            GUI.Label(new Rect(x + 5, y + 65f, w - 10f, 40f), controles, letra);
            if (Event.current.type != EventType.Repaint) return;
            placaDeAtleta ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter,
                fontSize = 13, fontStyle = FontStyle.Bold, padding = new RectOffset() };
            foreach (var camera in cameras)
            for (int i = 0; camera != null && i < (Dupla ? 2 : 1); i++)
            {
                Vector3 tela = camera.WorldToScreenPoint(Ponto(pos[i]) + Vector3.up * 2.3f);
                if (!(tela.z > 0f) || !camera.pixelRect.Contains(new Vector2(tela.x, tela.y))) continue;
                GUI.Box(new Rect(tela.x - 17f, Screen.height - tela.y - 18f, 34f, 20f), i == 0 ? "P1" : "P2", placaDeAtleta);
            }
        }

        internal void Liberar()
        {
            for (int i = 0; i < cameras.Length; i++)
                if (cameras[i] != null)
                {
                    cameras[i].transform.SetPositionAndRotation(cameraPos[i], cameraRot[i]);
                    cameras[i].fieldOfView = cameraFov[i];
                }
            foreach (var p in equipe) p?.Release();
            foreach (var p in torcida) p?.Release();
            if(materialDaBola!=null)Object.Destroy(materialDaBola);
            if(peleDaBola!=null)Object.Destroy(peleDaBola);
            if (raiz != null) Object.Destroy(raiz.gameObject);
        }
    }
}
