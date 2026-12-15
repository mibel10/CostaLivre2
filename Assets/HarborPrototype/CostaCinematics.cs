using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaCinematics
    {
        private readonly Camera camera;
        private readonly GameObject stage;
        private readonly PlayableDirector director;
        private readonly CinemachineBrain brain;
        private readonly AudioSource voice;
        private readonly CostaDialogueLevel dialogueLevels = new();
        private int nextDialogueSample;
        private readonly float[] samples = new float[128];
        private CinemachineCamera[] cameras;
        private TimelineClip[] clips;
        private TimelineAsset timeline;
        private CinemachineTrack track;
        private CostaCinematic sequence;
        private HarborCharacter actor, interlocutor;
        private bool narracao;
        private readonly Func<Vector3, Vector3, float, float> medirBraco;
        private readonly Func<bool> reduzirMovimento;
        private Pose anchor, gameplay;
        private float gameplayFov;
        private Action ended;
        private bool previousBrain;
        private CinemachineBrain.UpdateMethods previousBrainUpdate;
        private const float SkipBlendSeconds = .44f;
        private float skipElapsed = -1f;
        private Pose skipFrom;
        private HarborCharacter.SaidaDeFala saidaDoAtor, saidaDaResposta;
        private float skipFromFov;
        private float elapsed, mouth;
        private int activeLine = -1;
        private string subtitle;
        private GUIStyle caption, skip;
        private readonly GUIContent medirLegenda = new();
        private float fimLegenda, larguraMedida, alturaMedida;
        private bool usarCartaoInicial;
        private const float DuracaoDoCartaoInicial = .9f;
        // O Unity trata um ScriptableObject descarregado como null antes do
        // fim da cena. A posse da câmera acaba em Release, não nesse descarte.
        internal bool Active => !ReferenceEquals(sequence, null);
        private bool VinculosValidos => sequence != null && camera != null && actor?.Root != null &&
            (interlocutor == null || interlocutor.Root != null) &&
            stage != null && director != null && timeline != null && track != null && brain != null && voice != null &&
            clips != null && clips[^1] != null;
        internal bool CartaoInicialVisivel => Active && usarCartaoInicial && elapsed < DuracaoDoCartaoInicial;
        internal bool FocusActive => Active && VinculosValidos && !CartaoInicialVisivel && skipElapsed < 0f && elapsed < clips[^1].start;

        internal CostaCinematics(Camera camera, Transform parent, Func<Vector3, Vector3, float, float> medirBraco,
            Func<bool> reduzirMovimento)
        {
            this.camera = camera;
            this.medirBraco = medirBraco;
            this.reduzirMovimento = reduzirMovimento;
            stage = new GameObject("Cutscene Timeline");
            stage.transform.SetParent(parent, false);
            director = stage.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.extrapolationMode = DirectorWrapMode.None;
            brain = camera.GetComponent<CinemachineBrain>();
            if (brain == null)
            {
                brain = camera.gameObject.AddComponent<CinemachineBrain>();
                brain.enabled = false;
            }
            voice = stage.AddComponent<AudioSource>();
            CostaAudioMix.Roteiar(voice, CostaAudioMix.Canal.Dialogo);
            voice.priority = 0;
            voice.playOnAwake = false;
            voice.spatialBlend = 0;
        }

        private static bool PontoDaCena(Vector3 ponto) =>
            ponto.x is >= -100000f and <= 100000f && ponto.y is >= -100000f and <= 100000f &&
            ponto.z is >= -100000f and <= 100000f;

        internal bool Play(CostaCinematic asset, HarborCharacter body, Collider collider, Action finish, bool cartaoInicial = false, HarborCharacter resposta = null, bool narracaoLocal = false)
        {
            if (Active || asset == null || body?.Root == null || collider == null || camera == null ||
                stage == null || director == null || brain == null || voice == null ||
                asset.shots == null || asset.shots.Length == 0 ||
                asset.lines != null && Array.Exists(asset.lines, fala =>
                    !CostaPlanos.FalaValida(fala.start, fala.seconds, fala.expression) || !PontoDaCena(fala.gestureTarget)) ||
                Array.Exists(asset.shots, shot => !float.IsFinite(shot.seconds) || shot.seconds <= 0 || shot.seconds > 86400f ||
                    !float.IsFinite(shot.dissolve) || !float.IsFinite(shot.fieldOfView) ||
                    shot.fieldOfView is < 15f or > 95f || !PontoDaCena(shot.start) ||
                    !PontoDaCena(shot.finish) || !PontoDaCena(shot.lookAt)))
                return false;
            usarCartaoInicial = cartaoInicial;
            actor = body;
            interlocutor = resposta;
            narracao = narracaoLocal;
            anchor = new Pose(body.Root.position, body.Root.rotation);
            gameplay = new Pose(camera.transform.position, camera.transform.rotation);
            gameplayFov = camera.fieldOfView;
            previousBrain = brain.enabled;
            previousBrainUpdate = brain.UpdateMethod;
            ended = finish;
            sequence = asset;
            try
            {
                MontarPlanos(asset);
                return true;
            }
            catch (Exception erro) when (erro is ArgumentException or InvalidOperationException or UnityException)
            {
                // Play não chegou a assumir os controles: o chamador trata false,
                // sem disparar a recompensa nem marcar a introdução como vista.
                Release();
                DevolverCamera();
                Debug.LogWarning($"Costa Livre: não foi possível iniciar a cena: {erro.Message}");
                return false;
            }
        }

        private void MontarPlanos(CostaCinematic asset)
        {
            elapsed = mouth = 0;
            skipElapsed = -1f;
            activeLine = -1;
            nextDialogueSample = 0;
            larguraMedida = -1f;
            fimLegenda = 0f;
            if (asset.lines != null)
                foreach (CostaCinematic.Line line in asset.lines)
                {
                    dialogueLevels.Prepare(line.voice);
                    if (!string.IsNullOrEmpty(L(line.english, line.portuguese)))
                        fimLegenda = Mathf.Max(fimLegenda, line.start + line.seconds);
                }
            subtitle = "";
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            brain.enabled = true;
            timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            if (timeline == null) throw new InvalidOperationException("Timeline indisponível.");
            timeline.name = asset.name;
            track = timeline.CreateTrack<CinemachineTrack>(null, "Cutscene cameras");
            if (track == null) throw new InvalidOperationException("Trilha de câmera indisponível.");
            clips = new TimelineClip[asset.shots.Length + 2];
            cameras = new CinemachineCamera[clips.Length];
            MakeShot(0, 0, .72f, 0);
            double cursor = .72f;
            for (int i = 0; i < asset.shots.Length; i++)
            {
                var shot = asset.shots[i];
                double dissolve = Math.Min(i == 0 ? .52 : .9, Math.Max(0, shot.dissolve));
                dissolve = CostaPlanos.Sobreposicao(clips[i].duration, shot.seconds, dissolve);
                cursor -= dissolve;
                MakeShot(i + 1, cursor, shot.seconds, dissolve);
                cursor += shot.seconds;
            }

            double saida = CostaPlanos.Sobreposicao(clips[^2].duration, 1.02, .65);
            MakeShot(clips.Length - 1, cursor - saida, 1.02, saida);
            Position(0, gameplay.position, gameplay.rotation, gameplayFov);
            Position(clips.Length - 1, gameplay.position, gameplay.rotation, gameplayFov);
            director.playableAsset = timeline;
            director.SetGenericBinding(track, brain);
            director.Play();
            Sample(0);
        }

        private void MakeShot(int index, double start, double duration, double overlap)
        {
            GameObject shotObject = new GameObject($"Shot {index + 1}");
            try
            {
                shotObject.transform.SetParent(stage.transform, false);
                cameras[index] = shotObject.AddComponent<CinemachineCamera>();
                if (cameras[index] == null) throw new InvalidOperationException("Câmera virtual indisponível.");
            }
            finally
            {
                if (cameras[index] == null) UnityEngine.Object.Destroy(shotObject);
            }
            TimelineClip clip = track.CreateClip<CinemachineShot>();
            clips[index] = clip;
            if (clip?.asset is not CinemachineShot plano || plano == null)
                throw new InvalidOperationException("Plano de câmera indisponível.");
            clip.start = Math.Max(0, start);
            clip.duration = duration;
            clip.blendInDuration = overlap;
            if (index > 0)
                clips[index - 1].blendOutDuration = overlap;
            PropertyName key = new($"CostaShot{index}");
            plano.VirtualCamera = new ExposedReference<CinemachineVirtualCameraBase> { exposedName = key };
            director.SetReferenceValue(key, cameras[index]);
        }

        internal Action VotarParaPular;
        internal bool VotoEnviado;

        internal void Sincronizar(float segundos)
        {
            if (!Active || skipElapsed >= 0 || !float.IsFinite(segundos) || segundos <= elapsed + .15f) return;
            elapsed = segundos;
            // O salto pode permanecer dentro da mesma fala. Reposicione também o áudio
            // no próximo Sample, em vez de deixar a voz alguns segundos atrás da legenda.
            if (activeLine >= 0) activeLine = -2;
        }

        internal void Tick(bool pularPeloAtalho = false)
        {
            if (!Active)
                return;
            if (!VinculosValidos)
            {
                Finish();
                return;
            }
            if (!Application.isFocused)
                return;
            if (skipElapsed >= 0f)
            {
                skipElapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(skipElapsed / SkipBlendSeconds));
                float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
                saidaDoAtor.Misturar(actor, blend, dt);
                if (interlocutor != null && interlocutor != actor) saidaDaResposta.Misturar(interlocutor, blend, dt);
                camera.transform.SetPositionAndRotation(Vector3.Lerp(skipFrom.position, gameplay.position, blend),
                    Quaternion.Slerp(skipFrom.rotation, gameplay.rotation, blend));
                camera.fieldOfView = Mathf.Lerp(skipFromFov, gameplayFov, blend);
                if (blend >= 1f)
                    Finish();
                return;
            }
            if (pularPeloAtalho || Keyboard.current?.escapeKey.wasPressedThisFrame == true
                || CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true)
            {
                Skip();
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            // O último plano de saída fecha o tempo autoral. Uma duração
            // infinita/indefinida do Playable não pode reter os comandos.
            if (CostaPlanos.Terminou(elapsed, clips[^1].end))
            {
                // O início/fim do prólogo coletivo pertence ao host, não ao FPS local.
                // Só segure o último quadro por uma folga curta se o snapshot atrasar.
                if (VotarParaPular != null && elapsed < clips[^1].end + .75d) return;
                Finish();
                return;
            }
            Sample(elapsed);
        }

        private void Sample(float time)
        {
            // Only one clip may be scanned per rendered frame, while shots are setting up.
            if (sequence.lines != null && nextDialogueSample < sequence.lines.Length &&
                dialogueLevels.Measure(sequence.lines[nextDialogueSample].voice))
                nextDialogueSample++;

            bool suave = reduzirMovimento();
            for (int i = 0; i < sequence.shots.Length; i++)
            {
                if (i + 1 >= clips.Length || time < clips[i + 1].start || time > clips[i + 1].end)
                    continue;
                var shot = sequence.shots[i];
                float t = shot.seconds > 0 ? Mathf.SmoothStep(0, 1, (time - (float)clips[i + 1].start) / shot.seconds) : 0f;
                Vector3 focus = World(shot.lookAt);
                // Reuse a varredura volumétrica da câmera do jogador: um raio
                // que atingisse o ator primeiro não via a parede atrás dele.
                Vector3 eye = World(Vector3.Lerp(shot.start, shot.finish, suave ? .5f : t));
                Vector3 direction = eye - focus;
                if (direction.sqrMagnitude < .01f) direction = -actor.Root.forward;
                float comprimento = direction.magnitude;
                direction /= comprimento;
                eye = focus + direction * medirBraco(focus, direction, comprimento);
                Vector3 cima = Mathf.Abs(direction.y) > .999f ? actor.Root.forward : Vector3.up;
                Position(i + 1, eye, Quaternion.LookRotation(-direction, cima), shot.fieldOfView);
            }

            interlocutor?.Animate(HarborCharacter.Motion.Idle, tempoAmostrado: Mathf.Min(.1f, Time.unscaledDeltaTime));
            actor.Animate(HarborCharacter.Motion.Idle, tempoAmostrado: Mathf.Min(.1f, Time.unscaledDeltaTime));
            int line = -1;
            if (sequence.lines != null)
                for (int i = 0; i < sequence.lines.Length; i++)
                {
                    var entry = sequence.lines[i];
                    if (time >= entry.start && time < entry.start + entry.seconds)
                    {
                        line = i;
                        break;
                    }
                }
            if (line != activeLine)
            {
                voice.Stop();
                activeLine = line;
                mouth = 0f;
                subtitle = "";
                actor.ClearExpression();
                interlocutor?.ClearExpression();
                if (line >= 0)
                {
                    var entry = sequence.lines[line];
                    subtitle = L(entry.english, entry.portuguese);
                    if (entry.voice != null && time - entry.start < entry.voice.length)
                    {
                        voice.clip = entry.voice;
                        // AudioSource.volume stays at unity or below; gain matching uses a
                        // little pre-attenuation so quieter clips can come up relatively.
                        voice.volume = .61f * dialogueLevels.For(entry.voice);
                        voice.time = Mathf.Min(entry.voice.length, time - entry.start);
                        voice.Play();
                    }
                }
            }
            if (line >= 0)
            {
                var entry = sequence.lines[line];
                float power = 0;
                if (voice.isPlaying)
                {
                    voice.volume = Mathf.Lerp(voice.volume, .61f * dialogueLevels.For(entry.voice),
                        1f - Mathf.Exp(-Time.unscaledDeltaTime * 15f));
                    voice.GetOutputData(samples, 0);
                    for (int i = 0; i < samples.Length; i++)
                        power += samples[i] * samples[i];
                }
                mouth = Mathf.Lerp(mouth, Mathf.Clamp01(Mathf.Sqrt(power / samples.Length) * 7.5f),
                    1 - Mathf.Exp(-Time.unscaledDeltaTime * 33));
                float local = time - entry.start;
                float foco = CostaPlanos.Atencao(local, entry.seconds);
                // A âncora de câmera pode ser o protagonista mesmo quando quem fala
                // está fora do quadro (rádio, guia da galeria) ou na mesa de som.
                var falante = narracao || (line & 1) != 0 && interlocutor != null ? interlocutor : actor;
                falante?.Speak(mouth, entry.expression, local / entry.seconds,
                    narracao ? actor.Root.position + Vector3.up * 1.5f : World(entry.gestureTarget),
                    gesticular: !suave, atencao: foco, emCena: !suave, segundos: local, reduzir: suave);
                // Numa conversa presencial, a outra pessoa escuta: não reutilizar
                // a voz nem fingir que a narração por rádio está em cena.
                if (falante != null && interlocutor != null && actor != interlocutor)
                {
                    var ouvinte = falante == actor ? interlocutor : actor;
                    ouvinte.Speak(0f, entry.expression * .34f, local / entry.seconds,
                        falante.Head.position, gesticular: false, atencao: foco * .68f, segundos: local, reduzir: suave);
                }
            }

            director.time = time;
            director.Evaluate();
            brain.ManualUpdate();
            if (CartaoInicialVisivel)
                CostaTitleBackdrop.EnquadrarCalado(camera);
        }

        private Vector3 World(Vector3 offset) => anchor.position + anchor.rotation * offset;

        private void Position(int index, Vector3 position, Quaternion rotation, float lens)
        {
            if (cameras == null || index < 0 || index >= cameras.Length || cameras[index] == null) return;
            cameras[index].transform.SetPositionAndRotation(position, rotation);
            var settings = cameras[index].Lens;
            settings.FieldOfView = lens;
            settings.NearClipPlane = camera.nearClipPlane;
            settings.FarClipPlane = camera.farClipPlane;
            cameras[index].Lens = settings;
        }

        internal void SetFocused(bool focused)
        {
            if (!Active || voice == null)
                return;
            if (focused)
                voice.UnPause();
            else
                voice.Pause();
        }

        // Uma medição por largura/tamanho de fonte, sem encolher a caixa
        // entre falas nem recortar as segundas/terceiras linhas no celular.
        private float AlturaLegenda(float largura, int fonte)
        {
            if (fimLegenda <= 0f) return 0f;
            caption ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
            if (larguraMedida == largura && caption.fontSize == fonte) return alturaMedida;
            larguraMedida = largura;
            caption.fontSize = fonte;
            alturaMedida = 0f;
            foreach (var fala in sequence.lines)
            {
                medirLegenda.text = L(fala.english, fala.portuguese);
                if (!string.IsNullOrEmpty(medirLegenda.text))
                    alturaMedida = Mathf.Max(alturaMedida, caption.CalcHeight(medirLegenda, largura));
            }
            medirLegenda.text = null;
            return alturaMedida;
        }

        internal void Draw()
        {
            if (!Active || !VinculosValidos)
                return;
            float exitBlend = skipElapsed >= 0f ? Mathf.Clamp01(skipElapsed / SkipBlendSeconds) :
                Mathf.InverseLerp((float)clips[^1].start, (float)clips[^1].end, elapsed);
            float visibility = 1f - Mathf.SmoothStep(0f, 1f, exitBlend);
            Rect safe = SafeAreaFitter.AreaDaTela;
            float scale = Mathf.Min(safe.width / 780f, safe.height / 520f);
            float top = Screen.height - safe.yMax;
            float escalaLegenda = scale * CostaTvSettings.EscalaLegendas;
            float band = 47 * escalaLegenda * visibility;
            float leitura = skipElapsed >= 0f ? visibility :
                CostaPlanos.FaixaInferior(elapsed, clips[^1].start, clips[^1].end, fimLegenda);
            float largura = safe.width * .80f;
            float altura = AlturaLegenda(largura, Mathf.Max(14, Mathf.RoundToInt(escalaLegenda * 20)));
            float inferior = Mathf.Min(safe.height * .46f, Mathf.Max(47 * escalaLegenda, altura / 1.14f)) * leitura;
            Color old = GUI.color;
            GUI.color = new Color(.025f, .038f, .044f, .86f * visibility);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, top + band), Texture2D.whiteTexture);
            GUI.color = new Color(.025f, .038f, .044f, .86f * leitura);
            GUI.DrawTexture(new Rect(0, Screen.height - safe.yMin - inferior * 1.4f, Screen.width, safe.yMin + inferior * 1.4f), Texture2D.whiteTexture);
            GUI.color = old;
            if (skipElapsed >= 0f) return;
            if (!string.IsNullOrEmpty(subtitle))
                GUI.Label(new Rect(safe.x + safe.width * .10f, Screen.height - safe.yMin - inferior * 1.36f,
                    largura, inferior * 1.14f), subtitle, caption);
            if (exitBlend > 0f) return;
            skip ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter };
            skip.fontSize = Mathf.Max(12, Mathf.RoundToInt(scale * 14));
            float larguraPular = Mathf.Min(safe.width * .4f, Mathf.Max(104f, 113f * scale));
            float alturaPular = Mathf.Min(safe.height * .18f, Mathf.Max(44f, 34f * scale));
            if (Application.isFocused && CostaUi.Button(new Rect(safe.xMax - larguraPular - 12f,
                top + 6f, larguraPular, alturaPular), VotarParaPular == null ? L("Skip scene", "Pular cena") :
                VotoEnviado ? L("Voted", "Voto enviado") : L("Vote to skip", "Votar para pular"), skip))
                Skip();
        }

        internal void Skip()
        {
            if (!Active || skipElapsed >= 0f)
                return;
            if (VotarParaPular != null)
            {
                VotarParaPular();
                return;
            }
            if (!VinculosValidos || CartaoInicialVisivel || reduzirMovimento())
            {
                Finish();
                return;
            }

            skipFrom = new Pose(camera.transform.position, camera.transform.rotation);
            skipFromFov = camera.fieldOfView;
            skipElapsed = 0f;
            voice.Stop();
            saidaDoAtor = new HarborCharacter.SaidaDeFala(actor);
            if (interlocutor != null) saidaDaResposta = new HarborCharacter.SaidaDeFala(interlocutor);
            brain.enabled = false;
            director.Stop();
            camera.transform.SetPositionAndRotation(skipFrom.position, skipFrom.rotation);
            camera.fieldOfView = skipFromFov;
        }

        internal void Finish()
        {
            if (!Active)
                return;
            Action complete = ended;
            Release();
            DevolverCamera();
            complete?.Invoke();
        }

        private void DevolverCamera()
        {
            if (camera == null) return;
            camera.transform.SetPositionAndRotation(gameplay.position, gameplay.rotation);
            camera.fieldOfView = gameplayFov;
        }

        internal void Release()
        {
            if (!Active)
                return;
            VotarParaPular = null;
            VotoEnviado = false;
            sequence = null;
            if (actor?.Root != null) actor.ClearExpression();
            actor = null;
            if (interlocutor?.Root != null) interlocutor.ClearExpression();
            interlocutor = null;
            ended = null;
            if (voice != null)
            {
                voice.Stop();
                voice.clip = null;
            }
            if (director != null)
            {
                director.Stop();
                if (track != null) director.ClearGenericBinding(track);
                director.playableAsset = null;
            }
            // O Timeline pode falhar antes da primeira câmera ou a meio dos planos.
            for (int i = 0; clips != null && i < clips.Length; i++)
            {
                if (director != null && clips[i] != null) director.ClearReferenceValue(new PropertyName($"CostaShot{i}"));
                if (cameras != null && cameras[i] != null)
                {
                    cameras[i].gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(cameras[i].gameObject);
                }
                if (clips[i]?.asset != null) UnityEngine.Object.Destroy(clips[i].asset);
            }
            UnityEngine.Object.Destroy(track);
            UnityEngine.Object.Destroy(timeline);
            if (brain != null)
            {
                brain.UpdateMethod = previousBrainUpdate;
                brain.enabled = previousBrain;
            }
            clips = null;
            cameras = null;
            track = null;
            timeline = null;
        }
    }
}
