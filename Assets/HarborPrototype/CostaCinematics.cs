using System;
using System.Collections.Generic;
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
        private readonly Queue<AudioClip> vozesPorNivelar = new();
        private readonly float[] samples = new float[128];
        private CinemachineCamera[] cameras;
        private TimelineClip[] clips;
        private TimelineAsset timeline;
        private CinemachineTrack track;
        private CostaCinematic sequence;
        private HarborCharacter actor, interlocutor;
        private bool narracao;
        private readonly Func<Vector3, Vector3, float, float> medirBraco;
        private readonly Func<bool> reduzirMovimento, acabamentoDaCena;
        private CostaExpressao rostoAnteriorAtor, rostoAnteriorParceiro;
        private float mudouAFalaEm = float.NegativeInfinity;
        private bool fechandoRosto;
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
        private bool retomadaDeFoco;
        private int activeLine = -1;
        private string subtitle;
        private CostaPlanos.Legenda[] legendas;
        private bool vozPendente, respostaDaFala;
        private float mascara;
        private bool puloEmCorte;
        private int janelaDeCorte;
        private bool cortar;
        private int corteFotografico = -1, planoFotografico = -1;
        internal bool CorteFotografico => Active && corteFotografico == Time.frameCount;
        private bool Dupla => !narracao && interlocutor != null && interlocutor != actor;
        internal Vector3 FocoDoPlano { get; private set; }
        private bool temFoco;
        private GUIStyle caption, skip;
        private readonly GUIContent conteudoLegenda = new();
        private float fimLegenda, larguraMedida, alturaMedida;
        private bool usarCartaoInicial;
        private const float DuracaoDoCartaoInicial = .9f;
        // O Unity trata um ScriptableObject descarregado como null antes do
        // fim da cena. A posse da câmera acaba em Release, não nesse descarte.
        internal bool Active => !ReferenceEquals(sequence, null);
        private bool VinculosValidos => sequence != null && camera != null && actor?.Root != null && actor.Head != null &&
            (interlocutor == null || interlocutor.Root != null && interlocutor.Head != null) &&
            stage != null && director != null && timeline != null && track != null && brain != null && voice != null &&
            clips != null && clips[^1] != null && sequence.shots?.Length == clips.Length - 2 &&
            legendas != null && (sequence.lines?.Length ?? 0) == legendas.Length;
        internal bool CartaoInicialVisivel => Active && usarCartaoInicial && elapsed < DuracaoDoCartaoInicial;
        internal bool FocusActive => Active && VinculosValidos && temFoco && !CartaoInicialVisivel && skipElapsed < 0f;

        internal CostaCinematics(Camera camera, Transform parent, Func<Vector3, Vector3, float, float> medirBraco,
            Func<bool> reduzirMovimento, Func<bool> acabamentoDaCena)
        {
            this.camera = camera;
            this.medirBraco = medirBraco;
            this.reduzirMovimento = reduzirMovimento;
            this.acabamentoDaCena = acabamentoDaCena;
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
            if (Active || asset == null || body?.Root == null || body.Head == null || collider == null || camera == null ||
                resposta != null && (resposta.Root == null || resposta.Head == null) ||
                stage == null || director == null || brain == null || voice == null ||
                asset.shots == null || asset.shots.Length == 0 ||
                asset.dialogoSemGravacao && (asset.lines == null || asset.lines.Length == 0 ||
                    Array.Exists(asset.lines, fala => string.IsNullOrWhiteSpace(fala.english) &&
                        string.IsNullOrWhiteSpace(fala.portuguese))) ||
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
            retomadaDeFoco = false;
            skipElapsed = -1f;
            activeLine = -1;
            rostoAnteriorAtor = rostoAnteriorParceiro = default;
            mudouAFalaEm = float.NegativeInfinity;
            fechandoRosto = false;
            vozesPorNivelar.Clear();
            larguraMedida = -1f;
            fimLegenda = 0f;
            temFoco = false;
            mascara = 0f;
            janelaDeCorte = -1;
            planoFotografico = -1;
            corteFotografico = -1;
            vozPendente = false;
            legendas = new CostaPlanos.Legenda[asset.lines?.Length ?? 0];
            bool apresentar = asset.name == "cl2_01";
            for (int i = 0; i < legendas.Length; i++)
            {
                var line = asset.lines[i];
                if (!asset.dialogoSemGravacao && line.voice != null)
                {
                    dialogueLevels.Prepare(line.voice);
                    vozesPorNivelar.Enqueue(line.voice);
                }
                legendas[i] = new CostaPlanos.Legenda(L(line.english, line.portuguese),
                    L(line.portuguese, line.english), line.seconds, apresentar, Portuguese);
                if (!string.IsNullOrWhiteSpace(legendas[i].Primeira))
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
            MarcarDupla(asset.shots);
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
                float antes = skipElapsed;
                skipElapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                if (puloEmCorte && antes < SkipBlendSeconds * .5f && skipElapsed >= SkipBlendSeconds * .5f)
                    corteFotografico = Time.frameCount;
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(skipElapsed / SkipBlendSeconds));
                float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
                saidaDoAtor.Misturar(actor, blend, dt);
                if (interlocutor != null && interlocutor != actor) saidaDaResposta.Misturar(interlocutor, blend, dt);
                float peso = puloEmCorte ? (blend < .5f ? 0f : 1f) : blend;
                mascara = puloEmCorte ? CostaPlanos.Mascara(skipElapsed / SkipBlendSeconds) : 0f;
                camera.transform.SetPositionAndRotation(Vector3.Lerp(skipFrom.position, gameplay.position, peso),
                    Quaternion.Slerp(skipFrom.rotation, gameplay.rotation, peso));
                camera.fieldOfView = Mathf.Lerp(skipFromFov, gameplayFov, peso);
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

            // Alguns Players entregam todo o tempo em segundo plano no
            // primeiro delta. A abertura coletiva já recebe o tempo do host.
            elapsed += CostaPlanos.PassoDaCena(Time.unscaledDeltaTime, retomadaDeFoco);
            retomadaDeFoco = false;
            // O último plano de saída fecha o tempo autoral. Uma duração
            // infinita/indefinida do Playable não pode reter os comandos.
            if (CostaPlanos.Terminou(elapsed, clips[^1].end))
            {
                // O início/fim do prólogo coletivo pertence ao host, não ao FPS local.
                // Só segure o último quadro por uma folga curta se o snapshot atrasar.
                if (VotarParaPular != null && elapsed < clips[^1].end + .75d)
                {
                    // Um salto de sincronização pode cair aqui no meio de um
                    // corte. Não reter a tela preta nem uma fala já encerrada.
                    mascara = 0f;
                    subtitle = "";
                    temFoco = false;
                    if (planoFotografico != clips.Length - 1)
                    {
                        corteFotografico = Time.frameCount;
                        planoFotografico = clips.Length - 1;
                    }
                    if (voice.isPlaying) voice.Stop();
                    DevolverCamera();
                    return;
                }
                Finish();
                return;
            }
            try
            {
                Sample(elapsed);
            }
            catch (Exception erro) when (erro is ArgumentException or InvalidOperationException or UnityException)
            {
                // Por exemplo, um Playable descartado durante troca da cena.
                // Não deixar o Update preso tentando avaliar o mesmo quadro.
                Debug.LogWarning($"Costa Livre: cena interrompida: {erro.Message}");
                Finish();
            }
        }

#if UNITY_EDITOR
        // O validador de Play Mode pode verificar um quadro exato sem
        // depender de um render ter caído na janela de cada fala.
        internal (string legenda, bool voz) ExaminarPlano(float segundos)
        {
            Sincronizar(segundos);
            Sample(elapsed);
            return (subtitle, voice.clip != null || voice.isPlaying);
        }
#endif

        private void Sample(float time)
        {
            // No máximo um candidato à medição por quadro. Um clipe ainda
            // carregando volta ao fim da fila sem bloquear as demais falas.
            if (vozesPorNivelar.Count != 0)
            {
                var candidato = vozesPorNivelar.Dequeue();
                if (!dialogueLevels.Measure(candidato))
                    vozesPorNivelar.Enqueue(candidato);
            }

            bool suave = reduzirMovimento();
            int anterior = -1, atual = -1;
            (Vector3 alvo, bool fechado) origem = default, destino = default;
            temFoco = false;
            for (int i = 0; i < clips.Length; i++)
            {
                if (!CostaPlanos.EmQuadro(time, clips[i].start, clips[i].end)) continue;
                if (cameras[i] == null)
                    throw new InvalidOperationException("Câmera do plano indisponível.");
                anterior = atual;
                atual = i;
                origem = destino;
                destino = default; // Entrada e saída de gameplay não têm foco de cinema.
                if (i == 0 || i == clips.Length - 1) continue;
                var shot = sequence.shots[i - 1];
                float t = suave ? .5f : CostaPlanos.Entrada((time - (float)clips[i].start) / shot.seconds);
                destino = Enquadrar(i, shot, t);
            }

            interlocutor?.Animate(HarborCharacter.Motion.Idle, tempoAmostrado: Mathf.Min(.1f, Time.unscaledDeltaTime));
            actor.Animate(HarborCharacter.Motion.Idle, tempoAmostrado: Mathf.Min(.1f, Time.unscaledDeltaTime));
            int line = -1;
            if (sequence.lines != null)
                for (int i = 0; i < sequence.lines.Length; i++)
                {
                    ref readonly var entry = ref sequence.lines[i];
                    if (time >= entry.start && time < entry.start + entry.seconds)
                    {
                        line = i;
                        break;
                    }
                }
            bool detalhe = !suave && !Application.isMobilePlatform &&
                (actor.PapelDeCena != CostaPapelDeCena.Nenhum || interlocutor is { PapelDeCena: not CostaPapelDeCena.Nenhum }) &&
                acabamentoDaCena?.Invoke() == true;
            if (line != activeLine)
            {
                voice.Stop();
                bool transicao = detalhe && activeLine != -2; // um seek não herda a face de antes do salto
                rostoAnteriorAtor = transicao ? actor.RostoDaFala : default;
                rostoAnteriorParceiro = transicao && interlocutor != null ? interlocutor.RostoDaFala : default;
                mudouAFalaEm = transicao ? time : float.NegativeInfinity;
                fechandoRosto = transicao && line < 0;
                activeLine = line;
                // A dupla e os créditos não mudam entre os cartões da mesma fala.
                respostaDaFala = line >= 0 && Dupla && legendas[line].Resposta(legendas[0], line);
                mouth = 0f;
                subtitle = "";
                if (!transicao)
                {
                    actor.ClearExpression();
                    interlocutor?.ClearExpression();
                }
                voice.clip = null;
                vozPendente = line >= 0 && !sequence.dialogoSemGravacao && sequence.lines[line].voice != null;
                if (vozPendente && sequence.lines[line].voice.loadState == AudioDataLoadState.Unloaded)
                    vozPendente = sequence.lines[line].voice.LoadAudioData();
            }
            float cursoDoRosto = Mathf.Clamp01((time-mudouAFalaEm)/.156f);
            if (line >= 0)
            {
                var entry = sequence.lines[line];
                float local = time - entry.start;
                subtitle = legendas[line].Texto(local);
                if (vozPendente)
                    AtualizarDublagem(entry.voice, local);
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
                float foco = CostaPlanos.Atencao(local, entry.seconds);
                // A âncora de câmera pode ser o protagonista mesmo quando quem fala
                // está fora do quadro (rádio, guia da galeria) ou na mesa de som.
                var falante = narracao || respostaDaFala ? interlocutor : actor;
                Vector3 olhar = narracao ? actor.Root.position + Vector3.up * 1.5f : World(entry.gestureTarget);
                if (triptico)
                {
                    // Nas conversas de rua o interlocutor nem sempre está a
                    // 1,95 m, nem à mesma altura em calçadas inclinadas.
                    var parceiro = falante == actor ? interlocutor : actor;
                    olhar = parceiro.Head.position;
                }
                float fase = local / entry.seconds;
                falante?.Speak(mouth, entry.expression, fase, olhar,
                    gesticular: !suave, atencao: foco, emCena: !suave, segundos: local, reduzir: suave,
                    rostoPreparado: Face(falante, false, foco));
                // Quem escuta tem opinião e reage à fala no tempo do plano,
                // mas nunca herda a boca ou o envelope de áudio do falante.
                if (falante != null && interlocutor != null && actor != interlocutor)
                {
                    var ouvinte = falante == actor ? interlocutor : actor;
                    float escuta = detalhe ? CostaElencoPrincipal.Pulso(ouvinte.PapelDeCena,fase,true) : 0f;
                    ouvinte.Speak(0f, entry.expression * .34f, fase, falante.Head.position,
                        gesticular: false, atencao: foco * .68f, segundos: local, reduzir: suave,
                        rostoPreparado: Face(ouvinte, true, foco * .68f), pulsoDaEscuta: escuta*foco);
                }
                CostaExpressao? Face(HarborCharacter pessoa,bool ouvindo,float intensidade)
                {
                    if (!detalhe || pessoa == null) return null;
                    var novo = CostaExpressao.EmCena(pessoa.PapelDeCena,mouth,entry.expression,fase,intensidade,local,ouvindo);
                    return CostaExpressao.EntreFalas(pessoa == actor ? rostoAnteriorAtor : rostoAnteriorParceiro,
                        novo,cursoDoRosto);
                }
            }
            else if (fechandoRosto && detalhe && cursoDoRosto < 1f)
            {
                actor.DissolverRostoDaCena(CostaExpressao.EntreFalas(rostoAnteriorAtor,default,cursoDoRosto));
                interlocutor?.DissolverRostoDaCena(CostaExpressao.EntreFalas(rostoAnteriorParceiro,default,cursoDoRosto));
            }
            else if (fechandoRosto)
            {
                fechandoRosto = false;
                // No silêncio o último valor tem que chegar exatamente a
                // zero, inclusive se a renderização saltou o último passo.
                actor.DissolverRostoDaCena(default);
                interlocutor?.DissolverRostoDaCena(default);
            }

            director.time = time;
            director.Evaluate();
            brain.ManualUpdate();
            var troca = MontarTransicao(time, anterior, atual, suave);
            if (atual >= 0)
            {
                temFoco = troca.Dominante == anterior ? origem.fechado : destino.fechado;
                if (temFoco)
                    FocoDoPlano = anterior > 0 && atual < clips.Length - 1
                        ? Vector3.Lerp(origem.alvo, destino.alvo, troca.Peso)
                        : troca.Dominante == anterior ? origem.alvo : destino.alvo;
            }
            if (CartaoInicialVisivel)
                CostaTitleBackdrop.EnquadrarCalado(camera);
            if (usarCartaoInicial && !suave)
                mascara = Mathf.Max(mascara, CostaPlanos.Mascara((time - DuracaoDoCartaoInicial) / .34f + .5f));
        }

        // Se o carregamento terminou tarde ou o host avançou a cena, buscar a
        // sílaba atual uma única vez. Em caso de falha, só o texto permanece.
        private void AtualizarDublagem(AudioClip audio, float local)
        {
            if (audio == null || audio.loadState == AudioDataLoadState.Failed || local >= audio.length)
            {
                vozPendente = false;
                return;
            }
            if (audio.loadState != AudioDataLoadState.Loaded) return;
            vozPendente = false;
            voice.clip = audio;
            voice.volume = .61f * dialogueLevels.For(audio);
            // Um seek em segundos pode arredondar para um pacote comprimido
            // inteiro. Buscar o quadro em PCM preserva o ponto da legenda.
            if (audio.loadType == AudioClipLoadType.DecompressOnLoad)
            {
                int amostra = CostaPlanos.AmostraDaFala(local, audio.frequency, audio.samples);
                if (amostra < 0) { voice.clip = null; return; }
                voice.timeSamples = amostra;
            }
            else
                voice.time = local;
            voice.Play();
        }

        // O tríptico de conversa foi desenhado para os pés a 1,95 m. Corrigir
        // os três enquadramentos como um conjunto, preservando o mesmo lado
        // do eixo nas respostas. Não interferir nas tomadas autorais livres.
        private const float MarcaDaResposta = 1.95f;
        private bool triptico;
        private float lado;
        private Vector3 ajusteDeMarca;

        private void MarcarDupla(CostaCinematic.Shot[] planos)
        {
            triptico = Dupla && planos.Length == 3 && Mathf.Abs(planos[1].lookAt.z) < .1f &&
                Mathf.Abs(planos[2].lookAt.z - MarcaDaResposta) < .1f;
            lado = 1f;
            if (!triptico) return;
            ajusteDeMarca = interlocutor.Root.position - World(Vector3.forward * MarcaDaResposta);
            // No máximo seis varreduras por conversa; não trocar ombros a
            // cada quadro quando o ator se encontra ao lado de um muro.
            float espaco = Visibilidade(1f);
            if (espaco < .72f && Visibilidade(-1f) > espaco + .15f) lado = -1f;
            float Visibilidade(float sinal)
            {
                float menor = 1f;
                for (int i = 0; i < planos.Length; i++)
                {
                    Compor(i + 1, planos[i], .5f, sinal, out var alvo, out var olho);
                    Vector3 eixo = olho - alvo;
                    float alcance = eixo.magnitude;
                    if (alcance > .1f)
                        menor = Mathf.Min(menor, medirBraco(alvo, eixo / alcance, alcance) / alcance);
                }
                return menor;
            }
        }

        private void Compor(int plano, CostaCinematic.Shot shot, float fase, float sinal,
            out Vector3 alvo, out Vector3 olho)
        {
            Vector3 local = Vector3.Lerp(shot.start, shot.finish, fase);
            local.x *= sinal;
            olho = World(local);
            alvo = World(shot.lookAt);
            if (!triptico) return;
            var marca = CostaPlanos.Marca(plano, ajusteDeMarca.magnitude);
            Vector3 ajuste = ajusteDeMarca * marca.peso;
            olho += ajuste;
            alvo += ajuste + anchor.rotation * Vector3.forward * marca.respiro;
            if (plano == 1)
                olho += (olho - alvo).normalized * marca.recuo;
        }

        private (Vector3 alvo, bool fechado) Enquadrar(int indice, CostaCinematic.Shot shot, float fase)
        {
            Compor(indice, shot, fase, lado, out var foco, out var olho);
            Vector3 eixo = olho - foco;
            if (eixo.sqrMagnitude < .01f) eixo = -actor.Root.forward;
            float alcance = eixo.magnitude;
            eixo /= alcance;
            float livre = medirBraco(foco, eixo, alcance);
            if (!float.IsFinite(livre)) livre = alcance;
            livre = Mathf.Clamp(livre, .02f, alcance);
            Vector3 cima = Mathf.Abs(eixo.y) > .999f ? actor.Root.forward : Vector3.up;
            Position(indice, foco + eixo * livre, Quaternion.LookRotation(-eixo, cima),
                CostaPlanos.Lente(shot.fieldOfView, camera.aspect, alcance, livre));
            return (foco, alcance <= 12f);
        }

        private float PesoDaTroca(float tempo, int de, int para) =>
            Mathf.InverseLerp((float)clips[para].start, (float)clips[de].end, tempo);

        private bool Travessia(Vector3 origem, Quaternion rotacao, Vector3 destino, Quaternion fim)
        {
            var eixo = destino - origem;
            if (CostaPlanos.CorteLongo(eixo.sqrMagnitude, Quaternion.Angle(rotacao, fim))) return true;
            float distancia = eixo.magnitude;
            return distancia > .15f && medirBraco(origem, eixo / distancia, distancia) < distancia - .05f;
        }

        private bool Corte(int de, int para, bool suave)
        {
            if (suave) return true;
            if (cameras[de] == null || cameras[para] == null) return false;
            if (janelaDeCorte == para) return cortar;
            janelaDeCorte = para;
            var a = cameras[de].transform;
            var b = cameras[para].transform;
            cortar = Travessia(a.position, a.rotation, b.position, b.rotation);
            return cortar;
        }

        // O blend de duas virtuais opostas passa entre os rostos, mesmo
        // quando ambas as posições são livres. Nessas janelas a montagem
        // corta no eixo; na ida/volta à gameplay, corta encoberta. A Timeline
        // continua dirigindo os movimentos curtos e as dissoluções normais.
        private CostaPlanos.Troca MontarTransicao(float tempo, int de, int para, bool suave)
        {
            mascara = 0f;
            if (para < 0) return default;
            bool corte = de >= 0 && Corte(de, para, suave);
            float t = de < 0 ? 1f : PesoDaTroca(tempo, de, para);
            var troca = new CostaPlanos.Troca(planoFotografico, de, para, t, corte, CartaoInicialVisivel);
            if (troca.Reiniciar)
                corteFotografico = Time.frameCount;
            planoFotografico = troca.Historico;
            if (!corte) return troca;
            var plano = cameras[troca.Dominante];
            camera.transform.SetPositionAndRotation(plano.transform.position, plano.transform.rotation);
            camera.fieldOfView = plano.Lens.FieldOfView;
            if (!suave && (de == 0 || para == clips.Length - 1))
                mascara = CostaPlanos.Mascara(t);
            return troca;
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
            if (!Active || voice == null || focused)
                return;

            // Nunca retome um buffer velho no retorno do foco: o host pode
            // ter pulado para outra fala. O próximo Sample reaplica a posição
            // da voz só depois de escolher a legenda do relógio atual.
            voice.Stop();
            voice.clip = null;
            vozPendente = false;
            retomadaDeFoco = true;
            if (activeLine >= 0) activeLine = -2;
            mouth = 0f;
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
            foreach (var fala in legendas)
            {
                Medir(fala.Primeira);
                Medir(fala.Segunda);
            }
            void Medir(string texto)
            {
                if (string.IsNullOrEmpty(texto)) return;
                conteudoLegenda.text = texto;
                alturaMedida = Mathf.Max(alturaMedida, caption.CalcHeight(conteudoLegenda, largura));
            }
            conteudoLegenda.text = null;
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
            int larguraTela = Screen.width, alturaTela = Screen.height;
            float top = alturaTela - safe.yMax;
            float escalaLegenda = scale * CostaTvSettings.EscalaLegendas;
            float band = 47 * escalaLegenda * visibility;
            float leitura = skipElapsed >= 0f ? visibility :
                CostaPlanos.FaixaInferior(elapsed, clips[^1].start, clips[^1].end, fimLegenda);
            float largura = safe.width * .80f;
            float altura = AlturaLegenda(largura, Mathf.Max(14, Mathf.RoundToInt(escalaLegenda * 20)));
            float inferior = Mathf.Min(safe.height * .46f, Mathf.Max(47 * escalaLegenda, altura / 1.14f)) * leitura;
            Color old = GUI.color;
            var branco = Texture2D.whiteTexture;
            if (mascara > 0f)
            {
                GUI.color = new Color(.012f, .019f, .022f, mascara);
                GUI.DrawTexture(new Rect(0, 0, larguraTela, alturaTela), branco);
            }
            GUI.color = new Color(.025f, .038f, .044f, .86f * visibility);
            GUI.DrawTexture(new Rect(0, 0, larguraTela, top + band), branco);
            GUI.color = new Color(.025f, .038f, .044f, .86f * leitura);
            GUI.DrawTexture(new Rect(0, alturaTela - safe.yMin - inferior * 1.4f, larguraTela, safe.yMin + inferior * 1.4f), branco);
            GUI.color = old;
            if (skipElapsed >= 0f) return;
            if (!string.IsNullOrEmpty(subtitle))
            {
                // A sobrecarga de string recria a cópia tipográfica a cada evento IMGUI.
                // Reusar o medidor após o cálculo de altura, inclusive ao mudar a escala.
                conteudoLegenda.text = subtitle;
                GUI.Label(new Rect(safe.x + safe.width * .10f, alturaTela - safe.yMin - inferior * 1.36f,
                    largura, inferior * 1.14f), conteudoLegenda, caption);
            }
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
                if (!VotoEnviado) VotarParaPular();
                return;
            }
            if (!VinculosValidos || CartaoInicialVisivel || reduzirMovimento())
            {
                Finish();
                return;
            }

            skipFrom = new Pose(camera.transform.position, camera.transform.rotation);
            skipFromFov = camera.fieldOfView;
            puloEmCorte = Travessia(skipFrom.position, skipFrom.rotation, gameplay.position, gameplay.rotation);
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
            vozesPorNivelar.Clear();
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
            legendas = null;
            conteudoLegenda.text = null;
            subtitle = "";
            cameras = null;
            track = null;
            timeline = null;
        }
    }
}
