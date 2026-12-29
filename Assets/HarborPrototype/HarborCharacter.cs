using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        internal enum Motion { Idle, Walk, Run, Jump, Roll }
        internal enum Gesture { None, Reach, PickUp, OpenDoor, Impact }
        internal const float WalkTurnRate = 790f;
        internal const float SprintTurnRate = 620f;
        internal static float FallSeverity(float meters) => Mathf.InverseLerp(0.85f, 4.5f, meters);
        internal static float GestureDuration(Gesture gesture) => gesture switch
        {
            Gesture.OpenDoor => 0.64f, Gesture.PickUp => 0.52f, Gesture.Impact => 0.36f, _ => 0.42f
        };

        internal sealed class Art
        {
            private static readonly string[] ClipNames = { "idle", "walk", "run", "jump", "roll" };
            internal readonly GameObject Model = Resources.Load<GameObject>("Harbor/Walker");
            internal CostaRigReborn.Molde MoldeDoCorpo;
            private GameObject protagonista;
            private bool consultouProtagonista;
            internal GameObject Protagonista
            {
                get
                {
                    if (!consultouProtagonista)
                    {
                        consultouProtagonista = true;
                        protagonista = Resources.Load<GameObject>(CostaProtagonista.Recurso);
                    }
                    return protagonista;
                }
            }

            internal readonly AnimationClip[] Clips = new AnimationClip[ClipNames.Length];
            // Estes clipes são assets importados, sem curvas editadas em runtime.
            // O catálogo é compartilhado por todos os personagens do mapa.
            internal readonly float[] DuracoesDosClipes = new float[ClipNames.Length];
            internal readonly bool Reborn;
            private int quadroDasVistas = -1;
            private bool vista1, vista2;
            private Vector3 olho1, olho2;

            internal void Observar(Camera primeira, Camera segunda)
            {
                quadroDasVistas = Time.frameCount;
                vista1 = primeira != null && primeira.isActiveAndEnabled;
                vista2 = segunda != null && segunda.isActiveAndEnabled;
                if (vista1) olho1 = primeira.transform.position;
                if (vista2) olho2 = segunda.transform.position;
            }

            internal float DistanciaParaPose(Vector3 ponto, float simulacao)
            {
                if (quadroDasVistas != Time.frameCount || !(vista1 || vista2))
                    return 0f; // sem câmera conhecida, não assumir invisibilidade
                return CostaRitmoDaPose.Distancia(simulacao,
                    vista1 ? (olho1 - ponto).sqrMagnitude : float.PositiveInfinity,
                    vista2 ? (olho2 - ponto).sqrMagnitude : float.PositiveInfinity);
            }

            internal Art()
            {
                foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>("Harbor/Walker"))
                {
                    for (int i = 0; i < ClipNames.Length; i++)
                    {
                        if (clip.name.Equals(ClipNames[i], StringComparison.OrdinalIgnoreCase)
                            || clip.name.EndsWith("|" + ClipNames[i], StringComparison.OrdinalIgnoreCase))
                        {
                            Clips[i] = clip;
                        }
                    }
                }
                // Os três canais do mixer básico continuam disponíveis a todos os
                // moradores. O grafo completo só é criado para os jogadores locais.
                AnimationClip repouso = Resources.Load<AnimationClip>("Harbor/RebornRepouso");
                AnimationClip andar = Resources.Load<AnimationClip>("Harbor/RebornAndar");
                AnimationClip correr = Resources.Load<AnimationClip>("Harbor/RebornCorrer");
                Reborn = ClipeReborn(repouso) && ClipeReborn(andar) && ClipeReborn(correr);
                if (Reborn)
                {
                    Clips[(int)Motion.Idle] = repouso;
                    Clips[(int)Motion.Walk] = andar;
                    Clips[(int)Motion.Run] = correr;
                }
                for (int i = 0; i < Clips.Length; i++)
                {
                    if (Clips[i] == null)
                        Debug.LogError($"Harbor character animation missing: {ClipNames[i]}");
                    else
                        DuracoesDosClipes[i] = Clips[i].length;
                }
            }
        }

        internal readonly Transform Root;
        private readonly Art arteDaPose;
        // Referências do rig não mudam ao reaproveitar um corpo no pool.
        // Nada de cache de posição, atividade ou pose; só os donos nativos.
        private readonly GameObject objetoDaRaiz;
        private readonly Transform meshVisual;
        private readonly int idDaPose;
        internal readonly CostaRigReborn Rig;
        private readonly SkinnedMeshRenderer[] skinRenderers;
        private readonly SkinnedMeshRenderer protagonista;
        private float pesoDaPassadaNova;
        private float caladoBob;
        private readonly AnimationClip[] clips;
        private readonly float[] duracoesDosClipes;
        private readonly AnimationClipPlayable[] tracks;
        private readonly PlayableGraph graph;
        private readonly AnimationMixerPlayable mixer;
        private AnimationMixerPlayable rollMixer;
        private AnimationClipPlayable rollAfterBadKey;
        private AnimationMixerPlayable locomotionOutput;
        private AnimatorControllerPlayable locomotion;
        private static readonly int Lateral = Animator.StringToHash("Lateral");
        private static readonly int Forward = Animator.StringToHash("Forward");
        private static readonly int Stride = Animator.StringToHash("Stride");
        private static readonly int Marcha = Animator.StringToHash("Marcha");
        private readonly bool passadasReborn;
        private bool arvoreReborn;
        private float marchaVisual, velocidadeVisual;
        private CostaPassada.AmostraDeApoio apoioAmostrado;
        private float directionalBlend, gaitStride;
        private readonly Transform rightShoulder;
        private readonly Transform rightElbow;
        private readonly Transform rightHand;
        private readonly Transform leftShoulder;
        private readonly Transform leftElbow;
        private readonly Transform leftHand;
        private readonly Transform rightThigh;
        private readonly Transform rightCalf;
        private readonly Transform rightFoot;
        private readonly Transform leftThigh;
        private readonly Transform leftCalf;
        private readonly Transform leftFoot;
        private readonly float[] phases;
        private readonly float[] blendFrom;
        private Motion activeMotion;
        private float blend = 1;
        private bool pesosPublicados, misturandoPassadasLivres;
        private float blendDuration;
        private float gaitSpeed = 1;
        private float turnLean;
        private Vector2 travelBlend;
        private CostaPassada.DirecaoVisual direcaoDaPassada;
        private float pivotTime, pivotAngle, pivotLength;
        private int peDePivo;
        private struct ContatoVisualDoPe
        {
            internal Collider Piso;
            internal Vector3 PontoLocal;
            internal CostaContatoDoPe Contato;
        }
        private readonly ContatoVisualDoPe[] apoios = new ContatoVisualDoPe[2];
        private uint amostraDosPes;
        private int quadroDosPes;
        private bool temAmostraDosPes;
        private Vector3 aceleracaoDaPose;
        private float brakingPose;
        private float aimBlend => acao.Foco;
        private float pitchLean;
        private float lateralLean;
        private float crouchDrop;
        private readonly float breathOffset;
        private readonly RaycastHit[] footHits = new RaycastHit[8];
        private readonly System.Collections.Generic.List<(Transform Anchor, Quaternion Neutral, float Response)> attachments = new();
        private float accessoryPitch;
        private float accessoryRoll;
        private float accessPitchVelocity;
        private float accessRollVelocity;
        private float previousYaw;
        private float previousYawAt;
        private bool hasHeading;
        private float Clock => phases[(int)activeMotion];

        internal Vector3 WeaponHand => rightHand.position;
        internal Transform Head { get; }
        private readonly Transform jaw, leftEye, rightEye;
        private readonly Quaternion jawRest, leftEyeRest, rightEyeRest;
        internal Transform Chest { get; }
        internal Transform LeftForearm => leftElbow;
        internal Transform LeftHand => leftHand;
        internal Transform LeftFoot => leftFoot;
        internal Transform RightFoot => rightFoot;
        internal Transform LeftThigh => leftThigh;
        internal Transform RightThigh => rightThigh;

        internal HarborCharacter(Art art, string name, Transform parent, Vector3 position, Material material, bool usarProtagonista = false)
        {
            arteDaPose = art;
            objetoDaRaiz = new GameObject(name);
            Root = objetoDaRaiz.transform;
            Root.SetParent(parent, false);
            Root.position = position;
            idDaPose = Root.GetInstanceID();
            breathOffset = (idDaPose & 255) * 0.03f;
            GameObject mesh = UnityEngine.Object.Instantiate(art.Model, Root);
            meshVisual = mesh.transform;
            mesh.name = "Walker rig";
            skinRenderers = mesh.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
            // Validar antes de alocar PlayableGraph: nenhuma instância parcial
            // ou grafo nativo órfão se um FBX for reimportado incorretamente.
            try { Rig = new CostaRigReborn(meshVisual, Root, ref art.MoldeDoCorpo); }
            catch
            {
                UnityEngine.Object.Destroy(objetoDaRaiz);
                throw;
            }
            Animator animator = mesh.GetComponent<Animator>();
            if (animator == null)
                animator = mesh.AddComponent<Animator>();
            animator.applyRootMotion = false;
            // Este grafo só avança na avaliação manual. Uma vez autorizada a
            // amostra, também precisamos da transformação dos ossos fora do
            // enquadramento (IK, banco e gestos não podem somar na pose velha).
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            clips = art.Clips;
            duracoesDosClipes = art.DuracoesDosClipes;
            passadasReborn = art.Reborn;
            graph = PlayableGraph.Create(name + " animation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Character pose", animator);
            output.SetSourcePlayable(mixer);
            tracks = new AnimationClipPlayable[clips.Length];
            phases = new float[clips.Length];
            phases[(int)Motion.Idle] = Mathf.Repeat(breathOffset * .2f, 1f);
            blendFrom = new float[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null)
                    continue;
                AnimationClipPlayable track = AnimationClipPlayable.Create(graph, clips[i]);
                track.SetApplyFootIK(false);
                track.SetSpeed(0);
                graph.Connect(track, 0, mixer, i);
                tracks[i] = track;
            }
            mixer.SetInputWeight(0, 1);
            graph.Play();
            foreach (Renderer renderer in mesh.GetComponentsInChildren<Renderer>(includeInactive: true))
            {
                Material[] materials = renderer.sharedMaterials;
                Array.Fill(materials, material);
                renderer.sharedMaterials = materials;
            }

            Head = Rig["head"];
            jaw = Rig["jaw"];
            leftEye = Rig["eye_L"];
            rightEye = Rig["eye_R"];
            jawRest = jaw != null ? jaw.localRotation : Quaternion.identity;
            leftEyeRest = leftEye != null ? leftEye.localRotation : Quaternion.identity;
            rightEyeRest = rightEye != null ? rightEye.localRotation : Quaternion.identity;
            Chest = Rig["chest"];
            rightShoulder = Rig["upperarm_R"];
            rightElbow = Rig["forearm_R"];
            rightHand = Rig["hand_R"];
            leftShoulder = Rig["upperarm_L"];
            leftElbow = Rig["forearm_L"];
            leftHand = Rig["hand_L"];
            rightThigh = Rig["thigh_R"];
            rightCalf = Rig["calf_R"];
            rightFoot = Rig["foot_R"];
            leftThigh = Rig["thigh_L"];
            leftCalf = Rig["calf_L"];
            leftFoot = Rig["foot_L"];
            baseDoPeEsquerdo = Quaternion.Inverse(Root.rotation) * leftFoot.rotation;
            baseDoPeDireito = Quaternion.Inverse(Root.rotation) * rightFoot.rotation;
            maoEsquerda = new Palma(Rig, leftHand, true);
            maoDireita = new Palma(Rig, rightHand, false);
            coluna = Rig["spine"];
            escalaOriginal = meshVisual.localScale;
            if (usarProtagonista)
                protagonista = CostaProtagonista.Montar(art.Protagonista, meshVisual, Rig);
            rostoBase = new CanaisFaciais(skinRenderers.Length == 1 ? skinRenderers[0] : null);
            rostoAlternativo = new CanaisFaciais(protagonista);
        }

        // Só avança quando há uma nova base para a camada procedural.
        // Não usar Time.frameCount: uma transição pode avaliar mais de uma vez.
        internal uint AmostraVisual { get; private set; }
        private CostaRitmoDaPose ritmoDaPose;

        private bool PeleEnquadrada()
        {
            // A Unity já agrega TODAS as câmeras, inclusive P2 e sombras. Nunca
            // alocar Camera.allCameras, procurar componentes ou lançar raios aqui.
            if (protagonista != null && protagonista.enabled && protagonista.isVisible) return true;
            foreach (var pele in skinRenderers)
                if (pele != null && pele.enabled && pele.isVisible) return true;
            return skinRenderers.Length == 0 && protagonista == null;
        }

        private bool DeveAmostrar(Motion motion, float distancia2, out float dt, bool essencial = false)
        {
            dt = 0f;
            if (!objetoDaRaiz.activeInHierarchy) return false;
            float d = arteDaPose.DistanciaParaPose(Root.position, distancia2);
            bool troca = motion != activeMotion || blend < 1f;
            essencial |= motion >= Motion.Jump;
            bool visivel = essencial || troca || d <= CostaRitmoDaPose.PrimeiroPlano2 || PeleEnquadrada();
            return ritmoDaPose.Avancar(Time.frameCount, idDaPose, Time.timeAsDouble, Time.deltaTime,
                d, troca, Application.isMobilePlatform, out dt, visivel, essencial);
        }

        // Apenas atores de apresentação passam por aqui. A sessão, os agentes de
        // navegação, o relógio de missão e o estado físico não dependem do retorno.
        internal bool AnimateDistance(Motion motion, float distanceSqr, float cycleSpeed = 1f,
            float progress = -1f, bool essencial = false)
        {
            if (!DeveAmostrar(motion, distanceSqr, out float delta, essencial)) return false;
            uint anterior = AmostraVisual;
            Animate(motion, cycleSpeed, progress, tempoAmostrado: delta);
            return anterior != AmostraVisual;
        }

        internal bool PassoDeCorrida(float velocidade, bool correndo) =>
            correndo && velocidade > (activeMotion == Motion.Run ? 3.15f : 3.65f);

        internal void AnimarPassadaLocal(float velocidadeReal, float velocidadeDaPostura,
            float cadencia, bool runStride, float ciclo)
        {
            float idleThreshold = IsGait(activeMotion) ? .18f : .37f;
            Motion motion = velocidadeReal < idleThreshold ? Motion.Idle : runStride ? Motion.Run : Motion.Walk;
            float reference = runStride ? velocidadeDaPostura : Mathf.Min(4.15f, velocidadeDaPostura);
            float speedFraction = Mathf.Clamp01(velocidadeReal / Mathf.Max(.01f, reference));
            velocidadeVisual = velocidadeReal;
            Marchar(motion, cadencia * speedFraction, ciclo, false);
        }

        internal void Animate(Motion motion, float cycleSpeed = 1f, float progress = -1f, bool snap = false,
            float tempoAmostrado = -1f)
        {
            RetirarQueda();
            RetirarAbalo();
            if (escalaNoCarro)
            {
                meshVisual.localScale = escalaOriginal;
                escalaNoCarro = false;
            }
            if (palmasFechadas != 0) AbrirPalmas();
            int requested = (int)motion;
            if (!tracks[requested].IsValid())
                return;

            if (motion == Motion.Roll && !rollMixer.IsValid())
                PrepareRollTrack();

            bool novaMistura = motion != activeMotion || snap;
            bool atualizarPesos = !pesosPublicados || novaMistura || blend < 1f;
            if (novaMistura)
            {
                for (int i = 0; i < tracks.Length; i++)
                    blendFrom[i] = mixer.GetInputWeight(i);
                // Sem relógio externo, herdar o apoio da marcha que ainda
                // aparece. Passar brevemente por idle não zera o pé na tela.
                Motion origem = activeMotion;
                bool retomar = !snap && !marchando && progress < 0f && IsGait(motion);
                if (retomar && origem == Motion.Idle)
                {
                    int anterior = blendFrom[requested] > 0f ? requested
                        : (int)(motion == Motion.Run ? Motion.Walk : Motion.Run);
                    if (blendFrom[anterior] > 0f) origem = (Motion)anterior;
                }
                phases[requested] = retomar && IsGait(origem)
                    ? origem == motion ? phases[requested] :
                        CostaPassada.NoClipe(CostaPassada.FaseReborn(phases[(int)origem], origem == Motion.Run), motion == Motion.Run)
                    : passadasReborn && motion == Motion.Idle && progress < 0f
                        ? Mathf.Repeat(breathOffset * .2f, 1f) : 0f;
                blendDuration = motion == Motion.Roll ? .029f : motion == Motion.Jump ? .085f :
                    activeMotion >= Motion.Jump ? .16f : activeMotion == Motion.Run && motion == Motion.Idle ? .24f : .19f;
                activeMotion = motion;
                blend = snap ? 1 : 0;
            }

            float dt = tempoAmostrado >= 0f ? tempoAmostrado : Mathf.Min(Time.deltaTime, 0.10f);
            acao.NovaAmostra(dt, snap);
            if (snap)
            {
                crouchDrop = lateralLean = pitchLean = 0;
                directionalBlend = gaitStride = marchaVisual = velocidadeVisual = 0f;
                turnLean = 0;
                accessoryPitch = accessoryRoll = accessPitchVelocity = accessRollVelocity = 0;
                ClearFootContacts();
            }
            blend = Mathf.MoveTowards(blend, 1, dt / Mathf.Max(blendDuration, 0.01f));
            float eased = atualizarPesos ? Mathf.SmoothStep(0, 1, blend) : 1f;
            gaitSpeed = snap ? cycleSpeed : Mathf.MoveTowards(gaitSpeed, cycleSpeed, dt * 6f);
            // Os clipes têm durações diferentes. Enquanto os dois ainda têm
            // peso, amostrar no mesmo apoio. Se idle interromper a mistura,
            // os clipes residuais já alinhados mantêm o relógio que predomina.
            float faseDaMistura = -1f;
            Motion relogioDaMistura = motion;
            if (blend < 1f && !marchando && progress < 0f)
            {
                if (motion == Motion.Idle && misturandoPassadasLivres)
                    relogioDaMistura = blendFrom[(int)Motion.Run] > blendFrom[(int)Motion.Walk]
                        ? Motion.Run : Motion.Walk;
                if (IsGait(relogioDaMistura) &&
                    blendFrom[(int)(relogioDaMistura == Motion.Run ? Motion.Walk : Motion.Run)] > 0f)
                {
                    int relogio = (int)relogioDaMistura;
                    faseDaMistura = Mathf.Repeat(phases[relogio] + dt * gaitSpeed /
                        Mathf.Max(duracoesDosClipes[relogio], .02f), 1f);
                }
            }
            misturandoPassadasLivres = faseDaMistura >= 0f;

            // Depois que a mistura termina, só a trilha ativa tem peso. A
            // avaliação do grafo, o relógio do clipe e a pose não são pulados.
            // A primeira publicação é completa. Nas transições, um canal que
            // começou em zero e não é o destino permanece em zero; não há
            // tolerância aqui, pois até um peso residual precisa chegar ao fim.
            int fim = atualizarPesos ? tracks.Length : requested + 1;
            for (int i = atualizarPesos ? 0 : requested; i < fim; i++)
            {
                bool selected = i == requested;
                // Em regime estável só entra a trilha já validada na chamada.
                // Na troca (incluindo a montagem do rolamento), revalidar.
                if (atualizarPesos)
                {
                    if (!selected && blendFrom[i] == 0f && pesosPublicados) continue;
                    if (!tracks[i].IsValid()) continue;
                    float weight = Mathf.Lerp(blendFrom[i], selected ? 1 : 0, eased);
                    mixer.SetInputWeight(i, weight);
                    if (!selected && weight <= 0)
                        continue;
                }

                float duration = Mathf.Max(duracoesDosClipes[i], 0.02f);
                if (selected && progress >= 0)
                    phases[i] = Mathf.Clamp01(progress);
                else if (marchando && IsGait((Motion)i))
                    phases[i] = CostaPassada.NoClipe(cicloDeApoio, i == (int)Motion.Run);
                else if (misturandoPassadasLivres && IsGait((Motion)i))
                    phases[i] = i == (int)relogioDaMistura ? faseDaMistura :
                        CostaPassada.NoClipe(CostaPassada.FaseReborn(faseDaMistura, relogioDaMistura == Motion.Run), i == (int)Motion.Run);
                else if (i <= (int)Motion.Run)
                    phases[i] = Mathf.Repeat(phases[i] + dt * (i == (int)Motion.Idle ? 1 : gaitSpeed) / duration, 1);

                // A interface de animação conserva a fase do Walker para os
                // chamadores antigos. As curvas novas começam no apoio esquerdo.
                float phase = passadasReborn && IsGait((Motion)i)
                    ? CostaPassada.FaseReborn(phases[i], i == (int)Motion.Run) : phases[i];
                if (i == (int)Motion.Roll && rollMixer.IsValid())
                {
                    bool bridge = phase > CostaRoll.BadPoseBegin && phase < CostaRoll.BadPoseEnd;
                    float afterWeight = bridge ? Mathf.InverseLerp(CostaRoll.BadPoseBegin, CostaRoll.BadPoseEnd, phase) : 0f;
                    tracks[i].SetTime((bridge ? CostaRoll.BadPoseBegin : phase) * duration);
                    if (bridge)
                        rollAfterBadKey.SetTime(CostaRoll.BadPoseEnd * duration);
                    rollMixer.SetInputWeight(0, 1f - afterWeight);
                    rollMixer.SetInputWeight(1, afterWeight);
                }
                else
                    tracks[i].SetTime(phase * duration);
            }
            pesosPublicados = true;

            bool emPassada = IsGait(activeMotion);
            Vector2 sentidoDaPose = Vector2.zero;
            if (locomotion.IsValid())
            {
                bool gait = emPassada;
                directionalBlend = Mathf.MoveTowards(directionalBlend, gait ? 1 : 0, dt * 9);
                locomotionOutput.SetInputWeight(0, 1 - directionalBlend);
                locomotionOutput.SetInputWeight(1, directionalBlend);
                if (gait || directionalBlend > 0)
                {
                    Vector2 sentido = travelBlend;
                    if (arvoreReborn)
                    {
                        if (gait)
                        {
                            bool corre = activeMotion == Motion.Run;
                            // Mesmo instante de apoio nos sete filhos. Mudar de direção
                            // ou acelerar nunca desloca o pé em 21% do ciclo.
                            gaitStride = marchando ? cicloDeApoio : CostaPassada.FaseReborn(Clock, corre);
                            float alvo = CostaPassada.MarchaReborn(velocidadeVisual, corre);
                            marchaVisual = snap || directionalBlend <= dt * 9f ? alvo :
                                Mathf.MoveTowards(marchaVisual, alvo, dt * 9f);
                        }
                        // Durante o fade para a pose parada, preserve a última
                        // direção em vez de misturar um passo para frente no fim.
                        if (gait) direcaoDaPassada.Avancar(sentido.x, sentido.y, dt);
                        var (lateral, frente) = direcaoDaPassada.Eixo;
                        sentido = new Vector2(lateral, frente);
                        locomotion.SetFloat(Marcha, marchaVisual);
                    }
                    else
                        gaitStride = gait && marchando
                            ? CostaPassada.FaseDirecional(cicloDeApoio, travelBlend.x, travelBlend.y)
                            : gait && progress >= 0f ? phases[requested] :
                            Mathf.Repeat(gaitStride + dt * gaitSpeed / Mathf.Max(duracoesDosClipes[requested], .12f), 1);
                    sentidoDaPose = sentido;
                    locomotion.SetFloat(Lateral, sentido.x);
                    locomotion.SetFloat(Forward, sentido.y);
                    locomotion.SetFloat(Stride, gaitStride);
                }
            }
            if (emPassada)
            {
                // BodyMotion/DirectionalGait podem atualizar a velocidade depois de
                // Animate. A IK lê o apoio da pose avaliada, não o próximo input.
                apoioAmostrado = CostaPassada.AmostrarApoio(Clock, marchando ? cicloDeApoio : -1f,
                    activeMotion == Motion.Run, passadasReborn, locomotion.IsValid() ? directionalBlend : 0f,
                    arvoreReborn, gaitStride, marchaVisual, sentidoDaPose.x, sentidoDaPose.y);
            }
            graph.Evaluate(0);
            AmostraVisual = unchecked(AmostraVisual + 1u);
            if (dobras != null) AtualizarDobras();
            float rollWeight = mixer.GetInputWeight((int)Motion.Roll);
            float faseDaCambalhota = phases[(int)Motion.Roll];
            float recolher = CostaRoll.Tuck(faseDaCambalhota) * rollWeight;
            meshVisual.localPosition = Vector3.up * (CostaRoll.VisualLift(faseDaCambalhota) * rollWeight - .035f * recolher);
            if (recolher > .001f)
            {
                // A cambalhota continua vindo do clipe; compacta a silhueta no apoio do ombro.
                // Não rotacione o modelo/cápsula novamente e não altere o ponto de saída.
                Chest.rotation = Quaternion.AngleAxis(12f * recolher, Chest.right) * Chest.rotation;
                Head.rotation = Quaternion.AngleAxis(20f * recolher, Head.right) * Head.rotation;
            }
            caladoBob = 0;
            UpdateTurnLean(snap, dt);
            AplicarPassadaCalado(snap, dt);
            if (activeMotion < Motion.Jump)
            {
                float time = Time.unscaledTime + breathOffset;
                float breath = Mathf.Sin(time * 3.0f) * (activeMotion == Motion.Idle ? 0.7f : 0.37f);
                Chest.rotation = Quaternion.AngleAxis(breath, Root.right) * Chest.rotation;
                if (activeMotion == Motion.Idle)
                {
                    float glance = Mathf.Pow(Mathf.Max(0, Mathf.Sin(time * 0.47f)), 7) * Mathf.Sin(time * 1.1f);
                    Head.rotation = Quaternion.AngleAxis(glance * 4f * (1 - aimBlend), Root.up) * Head.rotation;
                }
            }
        }

        private void PrepareRollTrack()
        {
            // A pose de 45% endireita o tronco no meio da cambalhota.
            // Interpola as duas poses válidas em volta dela, apenas para quem rolar.
            int slot = (int)Motion.Roll;
            float weight = mixer.GetInputWeight(slot);
            rollMixer = AnimationMixerPlayable.Create(graph, 2);
            rollAfterBadKey = AnimationClipPlayable.Create(graph, clips[slot]);
            rollAfterBadKey.SetSpeed(0);
            rollAfterBadKey.SetApplyFootIK(false);
            graph.Disconnect(mixer, slot);
            graph.Connect(tracks[slot], 0, rollMixer, 0);
            graph.Connect(rollAfterBadKey, 0, rollMixer, 1);
            rollMixer.SetInputWeight(0, 1f);
            graph.Connect(rollMixer, 0, mixer, slot);
            mixer.SetInputWeight(slot, weight);
        }

        internal bool VisualCalado(bool usar)
        {
            if (protagonista == null)
                return false;
            if (casacoInicial != null) casacoInicial.enabled = usar;
            if (protagonista.enabled != usar)
            {
                Rosto.Aplicar(ultimaExpressao, default);
                protagonista.enabled = usar;
                Rosto.Aplicar(default, ultimaExpressao);
                foreach (SkinnedMeshRenderer renderer in skinRenderers)
                    if (renderer != null)
                        renderer.enabled = !usar;
            }
            return usar;
        }

        private void AplicarPassadaCalado(bool snap, float dt)
        {
            if (protagonista == null || !protagonista.enabled || activeMotion >= Motion.Jump)
            {
                pesoDaPassadaNova = 0;
                return;
            }
            float alvo = (activeMotion == Motion.Idle ? .65f :
                Mathf.Clamp01(travelBlend.y * 4f) * (1 - Mathf.Clamp01(Mathf.Abs(travelBlend.x) * 3f))) * (1 - aimBlend);
            pesoDaPassadaNova = snap ? alvo : Mathf.MoveTowards(pesoDaPassadaNova, alvo, dt * 5);
            if (pesoDaPassadaNova <= .001f)
                return;

            // O relógio e a velocidade ficam no grafo original; a camada não
            // move a raiz do jogador e é aplicada antes de mira e apoio dos pés.
            CostaProtagonista.Amostrar(activeMotion, Clock, out float coxa, out float joelhoE,
                out float joelhoD, out float braco, out float peito, out float cabeca, out float quadril);
            float peso = pesoDaPassadaNova;
            Chest.rotation = Quaternion.AngleAxis(peito * .32f * peso, Root.up) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(cabeca * .32f * peso, Root.up) * Head.rotation;
            leftShoulder.rotation = Quaternion.AngleAxis(-braco * .23f * peso, Root.right) * leftShoulder.rotation;
            rightShoulder.rotation = Quaternion.AngleAxis(braco * .23f * peso, Root.right) * rightShoulder.rotation;
            // As pernas Reborn já contêm a compensação de quadril e tornozelo.
            // Não aplique o antigo balanço de joelho sobre o contato resolvido.
            if (!passadasReborn && IsGait(activeMotion))
            {
                leftThigh.rotation = Quaternion.AngleAxis(coxa * .12f * peso, Root.right) * leftThigh.rotation;
                rightThigh.rotation = Quaternion.AngleAxis(-coxa * .12f * peso, Root.right) * rightThigh.rotation;
                leftCalf.rotation = Quaternion.AngleAxis(joelhoE * .088f * peso, Root.right) * leftCalf.rotation;
                rightCalf.rotation = Quaternion.AngleAxis(joelhoD * .088f * peso, Root.right) * rightCalf.rotation;
                caladoBob = quadril * .18f * peso;
                meshVisual.localPosition += Vector3.up * caladoBob;
            }
        }

        internal void AmostraDoConvidado(Motion movimento, float progresso)
        {
            directionalBlend = 0f;
            Animate(movimento, progress: progresso, snap: true);
        }

        internal void PosaParaConvidado(int pose)
        {
            AmostraDoConvidado(pose == 1 ? Motion.Roll : Motion.Idle, pose == 1 ? .18f : 0f);
            var (esquerda, direita, giro) = pose switch
            {
                0 => (new Vector3(-.43f, 1.64f, .13f), new Vector3(.12f, 1.38f, .29f), -12f),
                1 => (new Vector3(-.29f, .79f, .31f), new Vector3(.34f, .88f, .20f), 10f),
                _ => (new Vector3(-.58f, 1.19f, .10f), new Vector3(.28f, 1.40f, .25f), 19f)
            };
            Chest.rotation = Quaternion.AngleAxis(giro, Root.up) * Chest.rotation;
            AlignArm(leftShoulder, leftElbow, leftHand, Root.TransformPoint(esquerda), -Root.right);
            AlignArm(rightShoulder, rightElbow, rightHand, Root.TransformPoint(direita), Root.right);
        }

        internal void Speak(float mouth, float expression, float progress, Vector3 target, bool gesticular = true,
            float atencao = 1f, bool emCena = false, float segundos = 0f, bool reduzir = false,
            CostaExpressao? rostoPreparado = null, float pulsoDaEscuta = 0f)
        {
            if (amostraDaFala == AmostraVisual) return;
            amostraDaFala = AmostraVisual;
            CostaExpressao rosto = rostoPreparado ?? CostaExpressao.Ler(mouth, expression, progress, atencao, segundos,
                reduzir || Application.isMobilePlatform);
            AtualizarRosto(rosto);
            mouth = rosto.Boca;
            atencao = rosto.Peso;
            if (atencao <= 0f)
            {
                ClearExpression();
                return;
            }
            expression = Mathf.Clamp(expression, -1f, 1f);
            // Os três FBX originais não pintam pesos na mandíbula. A forma é a
            // primeira opção; reservar a junta para uma pele sem esse canal.
            if (!Rosto.TemFala && jaw != null && jaw.parent != null)
                jaw.rotation = Quaternion.AngleAxis(mouth * 20, Root.right) * jaw.parent.rotation * jawRest;
            float emphasis = Mathf.Sin(progress * Mathf.PI) * atencao;
            float balanco = (expression * emphasis * 7 + mouth * 1.75f) * (reduzir ? .32f : 1f);
            Head.rotation = Quaternion.AngleAxis(balanco, Root.right) * Head.rotation;
            if (emCena)
            {
                float aceno = CostaPlanos.Enfase(progress, expression) * atencao;
                Chest.rotation = Quaternion.AngleAxis(aceno * 2.2f, Root.right) * Chest.rotation;
                Head.rotation = Quaternion.AngleAxis(aceno * 4.2f, Root.right) * Head.rotation;
            }
            if (!reduzir && pulsoDaEscuta > .001f)
            {
                float lado = PapelDeCena is CostaPapelDeCena.Lia or CostaPapelDeCena.Rafa ? -1f : 1f;
                Head.rotation = Quaternion.AngleAxis(2.9f * pulsoDaEscuta, Root.right) *
                    Quaternion.AngleAxis(2.2f * lado * pulsoDaEscuta, Root.forward) * Head.rotation;
            }
            OlharPara(target, target == Root.position ? 0f : reduzir ? .44f : .88f, atencao);
            if (gesticular && progress is > .08f and < .88f && target != Root.position)
                PlayGesture(Gesture.Reach, (progress - .08f) / .8f, target, .4f + .2f * Mathf.Max(0f, expression));
        }

        internal void PausaDePedestre(int variation, float elapsed, float duration)
        {
            if (variation == 0 || elapsed < .25f || duration < .9f)
                return;
            float t = Mathf.Clamp01((elapsed - .25f) / Mathf.Min(1.45f, duration - .25f));
            float weight = Mathf.Sin(t * Mathf.PI);
            float glance = variation == 2 ? -28f : variation == 1 ? 24f : 7f;
            Head.rotation = Quaternion.AngleAxis(glance * weight, Root.up) * Head.rotation;
            if (variation == 3)
                PlayGesture(Gesture.Reach, t, Root.TransformPoint(new Vector3(.32f, .95f, .23f)), .24f);
            if (variation == 4)
            {
                Chest.rotation = Quaternion.AngleAxis(weight * 4f, Root.forward) * Chest.rotation;
                Head.rotation = Quaternion.AngleAxis(weight * 9f, Root.right) * Head.rotation;
            }
        }

        internal void ClearExpression()
        {
            AtualizarRosto(default);
            anguloDoOlhar = Vector2.zero;
            if (jaw != null) jaw.localRotation = jawRest;
            if (leftEye != null) leftEye.localRotation = leftEyeRest;
            if (rightEye != null) rightEye.localRotation = rightEyeRest;
        }

        private static bool ClipeReborn(AnimationClip clip) =>
            clip != null && clip.length > 0f && !clip.empty && !clip.legacy && !clip.hasRootCurves;

        private static bool CurvasDaArvore(RuntimeAnimatorController controller)
        {
            if (controller == null) return false;
            AnimationClip[] ciclos = controller.animationClips;
            if (ciclos.Length != 7) return false;
            for (int i = 0; i < ciclos.Length; i++)
                if (!ClipeReborn(ciclos[i])) return false;
            return true;
        }

        private static bool ParametrosDaArvore(AnimatorControllerPlayable controle, bool nova)
        {
            if (!controle.IsValid()) return false;
            int mascara = 0;
            for (int i = 0; i < controle.GetParameterCount(); i++)
            {
                AnimatorControllerParameter p = controle.GetParameter(i);
                if (p.type != AnimatorControllerParameterType.Float) continue;
                int id = p.nameHash;
                mascara |= id == Lateral ? 1 : id == Forward ? 2 : id == Stride ? 4 : id == Marcha ? 8 : 0;
            }
            return nova ? mascara == 15 : (mascara & 7) == 7;
        }

        internal void EnableDirectionalBlendTree()
        {
            if (locomotion.IsValid() || !graph.IsValid())
                return;
            RuntimeAnimatorController controller = passadasReborn
                ? Resources.Load<RuntimeAnimatorController>("Harbor/PassadaReborn") : null;
            // RuntimeAnimatorController só expõe os parâmetros pelo playable.
            // Valide antes de conectá-lo à saída, mantendo o mixer independente.
            if (CurvasDaArvore(controller))
            {
                locomotion = AnimatorControllerPlayable.Create(graph, controller);
                arvoreReborn = ParametrosDaArvore(locomotion, true);
                if (!arvoreReborn && locomotion.IsValid()) graph.DestroyPlayable(locomotion);
            }
            if (!arvoreReborn)
            {
                controller = Resources.Load<RuntimeAnimatorController>("Harbor/DirectionalGait");
                if (controller == null) return;
                locomotion = AnimatorControllerPlayable.Create(graph, controller);
                if (!ParametrosDaArvore(locomotion, false))
                {
                    if (locomotion.IsValid()) graph.DestroyPlayable(locomotion);
                    return;
                }
            }
            locomotionOutput = AnimationMixerPlayable.Create(graph, 2);
            graph.Connect(mixer, 0, locomotionOutput, 0);
            graph.Connect(locomotion, 0, locomotionOutput, 1);
            locomotionOutput.SetInputWeight(0, 1);
            var output = (AnimationPlayableOutput)graph.GetOutput(0);
            output.SetSourcePlayable(locomotionOutput);
        }

        internal void DirectionalGait(Vector3 velocity, float maximumSpeed, float turn, float braking)
        {
            float dt = Mathf.Min(Time.deltaTime, .08f);
            Vector3 local = Root.InverseTransformDirection(velocity);
            velocidadeVisual = Mathf.Sqrt(local.x * local.x + local.z * local.z);
            float speed = Mathf.Max(maximumSpeed, .01f);
            Vector2 input = Vector2.ClampMagnitude(new Vector2(local.x, local.z) / speed, 1);
            float resposta = input.sqrMagnitude < travelBlend.sqrMagnitude ? 14f : 21f;
            travelBlend = Vector2.Lerp(travelBlend, input, 1f - Mathf.Exp(-dt * resposta));
            brakingPose = Mathf.Lerp(brakingPose, braking, 1 - Mathf.Exp(-dt * (braking > brakingPose ? 25 : 12)));

            if (Mathf.Abs(turn) >= 55f && pivotTime <= 0f && velocidadeVisual >= 2.15f && braking >= .22f)
            {
                float angle = Mathf.Abs(turn);
                pivotAngle = Mathf.Sign(turn) * (angle < 68 ? 45 : angle < 135 ? 90 : 180);
                pivotLength = Mathf.Lerp(.19f, .33f, Mathf.Abs(pivotAngle) / 180);
                pivotTime = pivotLength;
                peDePivo = ApoioVisual(0) >= ApoioVisual(1) ? 0 : 1;
            }

            // Os eixos pertencem à raiz; girar coxa/peito não gira a raiz.
            Vector3 frenteDaRaiz = Root.forward, direitaDaRaiz = Root.right;
            bool aplicarPassada = IsGait(activeMotion) && !locomotion.IsValid();
            Vector3 cimaDaRaiz = aplicarPassada || pivotTime > 0f ? Root.up : default;
            if (aplicarPassada)
            {
                float contactPhase = 2 * Mathf.PI * Clock;
                float stride = Mathf.Sin(contactPhase);
                float sideways = Mathf.Clamp(travelBlend.x * 2.5f, -1, 1);
                float forward = Mathf.Clamp(travelBlend.y * 2.5f, -1, 1);
                float strideYaw = Mathf.Atan2(sideways, .1f + Mathf.Abs(forward)) * Mathf.Rad2Deg * .40f;
                float reverse = Mathf.Max(0, -forward) * 2;
                leftThigh.rotation = Quaternion.AngleAxis(strideYaw, cimaDaRaiz) *
                    Quaternion.AngleAxis(stride * (sideways * 11 + reverse * 15), frenteDaRaiz) * leftThigh.rotation;
                rightThigh.rotation = Quaternion.AngleAxis(strideYaw, cimaDaRaiz) *
                    Quaternion.AngleAxis(-stride * (sideways * 11 - reverse * 15), frenteDaRaiz) * rightThigh.rotation;
            }

            float apoioLateral = Mathf.Clamp(travelBlend.x, -1f, 1f);
            Chest.rotation = Quaternion.AngleAxis(-brakingPose * 12f, direitaDaRaiz) *
                Quaternion.AngleAxis(-apoioLateral * 6.5f, frenteDaRaiz) * Chest.rotation;
            if (pivotTime <= 0)
                return;
            pivotTime = Mathf.Max(0, pivotTime - dt);
            float pose = Mathf.Sin(Mathf.PI * (1 - pivotTime / pivotLength));
            Transform lead = peDePivo == 0 ? rightThigh : leftThigh;
            lead.rotation = Quaternion.AngleAxis(pivotAngle * pose * .19f, cimaDaRaiz) *
                Quaternion.AngleAxis(-pose * 12, direitaDaRaiz) * lead.rotation;
            Chest.rotation = Quaternion.AngleAxis(-pivotAngle * pose * .14f, cimaDaRaiz) * Chest.rotation;
            meshVisual.localPosition += Vector3.down * (pose * .036f);
        }

        private readonly (Vector3 Ponto, Vector3 Normal, int Quadro)[] sombrasDosPes =
            new (Vector3, Vector3, int)[2];

        internal bool LerContatoDeSombra(int indice, out Vector3 ponto, out Vector3 normal,
            out float folga)
        {
            ponto = normal = default;
            folga = 0f;
            if ((uint)indice >= 2 || Root == null || !objetoDaRaiz.activeInHierarchy || !temAmostraDosPes)
                return false;
            var contato = sombrasDosPes[indice];
            if (contato.Normal.y < .65f || unchecked((uint)(Time.frameCount - contato.Quadro)) > 1u)
                return false;
            Vector3 pe = (indice == 0 ? leftFoot : rightFoot).position;
            Vector3 pos = pe - contato.Ponto;
            if (pos.sqrMagnitude > .16f) return false;
            normal = contato.Normal;
            float vertical = Vector3.Dot(pos, normal);
            if (vertical < -.08f) return false;
            ponto = pe - vertical * normal;
            folga = Mathf.Max(0f, vertical - .032f);
            return true;
        }

        internal void ClearFootContacts()
        {
            poloEsquerdo = poloDireito = default;
            temAmostraDosPes = false;
            apoios[0] = apoios[1] = default;
            inclinacaoDoPiso = Vector2.zero;
            pesoDaPostura = velocidadeDaPostura = Vector2.zero;
            pivotTime = brakingPose = 0;
            proximaAmostraDeSetor = setorEsq = setorDir = setorTeto = 0f;
            poseDeSetor = default;
            travelBlend = Vector2.zero;
            direcaoDaPassada = default;
            velocidadeVisual = marchaVisual = 0f;
            apoioAmostrado = default;
            aceleracaoDaPose = Vector3.zero;
            passadaDoAtor = default;
            temOrigem = false;
            balancoDeApoio = Vector2.zero;
            posturaBaixa = default;
            crouchDrop = 0f;
        }

        private static bool IsGait(Motion motion) => motion is Motion.Walk or Motion.Run;

        private float ApoioVisual(int index) => apoioAmostrado.Peso(index);

        private void UpdateTurnLean(bool snap, float dt)
        {
            float yaw = Root.eulerAngles.y;
            float now = Time.unscaledTime;
            float sampleInterval = now - previousYawAt;
            float target = 0;
            if (hasHeading && !snap && IsGait(activeMotion) && sampleInterval is > 0 and <= .18f)
            {
                float rate = Mathf.DeltaAngle(previousYaw, yaw) / sampleInterval;
                bool running = activeMotion == Motion.Run;
                target = -Mathf.Clamp(rate / (running ? SprintTurnRate : WalkTurnRate), -1f, 1f) * (running ? 8f : 4f);
            }

            previousYaw = yaw;
            previousYawAt = now;
            hasHeading = true;
            turnLean = snap || sampleInterval > .18f ? 0 : Mathf.Lerp(turnLean, target, 1 - Mathf.Exp(-dt * 11f));
            if (activeMotion < Motion.Jump && Mathf.Abs(turnLean) > 0.05f)
                Chest.rotation = Quaternion.AngleAxis(turnLean, Root.forward) * Chest.rotation;
        }

        internal void Release()
        {
            if (graph.IsValid())
                graph.Destroy();
        }

        private Vector2 pesoDaPostura;
        private Vector2 velocidadeDaPostura;

        internal void BodyMotion(Vector3 velocity, Vector3 acceleration, bool grounded, bool crouched,
            float landing, float impact, bool pesoLocal = false, bool reposicionar = false)
        {
            float dt = Mathf.Min(0.10f, Time.deltaTime);
            Vector3 localVelocity = Root.InverseTransformDirection(velocity);
            Vector3 localAccel;
            if (pesoLocal)
            {
                aceleracaoDaPose = Vector3.Lerp(aceleracaoDaPose, Vector3.ClampMagnitude(acceleration, 34f),
                    1f - Mathf.Exp(-dt * 15f));
                localAccel = Root.InverseTransformDirection(aceleracaoDaPose);
            }
            else localAccel = Root.InverseTransformDirection(acceleration);
            if (pesoLocal)
            {
                // Visual inertia only; never buffer or change the actual movement input.
                float forward = Vector3.Dot(localAccel, Vector3.forward);
                Vector2 weight = grounded ? new Vector2(Mathf.Clamp(forward * .21f, -5.4f, 5.4f),
                    Mathf.Clamp(Mathf.Abs(forward) * .0017f, 0f, .032f)) : Vector2.zero;
                if (dt > .0001f)
                    pesoDaPostura = Vector2.SmoothDamp(pesoDaPostura, weight, ref velocidadeDaPostura, .084f, 150f, dt);
            }
            float damping = 1 - Mathf.Exp(-dt * 12f);
            float twist = Mathf.Clamp(-localAccel.x * 0.28f, -9f, 9f);
            float drive = Mathf.Clamp(localVelocity.z * 0.88f + localAccel.z * 0.13f, -5, 10);
            lateralLean = Mathf.Lerp(lateralLean, grounded ? twist : twist * 0.42f, damping);
            pitchLean = Mathf.Lerp(pitchLean, drive, damping);
            posturaBaixa.Avancar(crouched && grounded, dt, reposicionar);
            if (posturaBaixa.Ativa)
            {
                bool andarBaixo = grounded && activeMotion == Motion.Walk;
                posturaBaixa.Deslocar(andarBaixo ? localVelocity.x : 0f, andarBaixo ? localVelocity.z : 0f,
                    cicloDeApoio, dt, reposicionar);
            }
            crouchDrop = posturaBaixa.Queda;
            float apoio = pesoLocal && grounded ? Mathf.InverseLerp(4f, 29f, localAccel.magnitude) * .048f : 0f;
            float compressaoDeMovimento = pesoLocal ? pesoDaPostura.y : 0f;
            if (grounded && activeMotion == Motion.Run)
            {
                float impulso = ApoioVisual(0) + ApoioVisual(1);
                compressaoDeMovimento += .033f * impulso * mixer.GetInputWeight((int)Motion.Run);
            }
            // A curva de pouso já flexiona quadril e tornozelo. Não somar a
            // compressão completa a uma postura que já está em agachamento.
            float compressao = (landing * .135f + apoio + compressaoDeMovimento) * (1f - .86f * posturaBaixa.Peso);
            meshVisual.localPosition = Vector3.down * (crouchDrop + compressao) + Vector3.up * caladoBob;
            float corpoImpulso = pesoLocal ? pesoDaPostura.x : 0f;
            Quaternion rotacaoDaRaiz = Root.rotation;
            Quaternion inclinacao = rotacaoDaRaiz * Quaternion.Euler(
                pitchLean + corpoImpulso + landing * 19f - impact * 15f, 0, lateralLean) * Quaternion.Inverse(rotacaoDaRaiz);
            if (pesoLocal) Rig.Inclinar(inclinacao);
            else Chest.rotation = inclinacao * Chest.rotation;

            if (pesoLocal)
                TransferirPeso(localAccel, dt, grounded && activeMotion < Motion.Jump);

            // Small secondary motion on rigid attachments, with a soft stop as the body settles.
            accessoryPitch = Mathf.SmoothDamp(accessoryPitch, Mathf.Clamp(-localAccel.z * 0.27f + landing * 10f, -12, 13),
                ref accessPitchVelocity, 0.115f, 150, dt);
            accessoryRoll = Mathf.SmoothDamp(accessoryRoll, lateralLean * -0.82f,
                ref accessRollVelocity, 0.14f, 130, dt);
            for (int i = 0; i < attachments.Count; i++)
            {
                var item = attachments[i];
                if (item.Anchor != null)
                    item.Anchor.localRotation = item.Neutral * Quaternion.Euler(
                        accessoryPitch * item.Response, 0, accessoryRoll * item.Response);
            }
        }

        private float proximaAmostraDeSetor, setorEsq, setorDir, setorTeto;
        private Vector3 pontoEsq, pontoDir;
        private Vector3 poseDeSetor;

        internal void PoseDeSetor(CharacterController own, Vector3 velocity, bool eligible, bool freeHands)
        {
            float dt = Mathf.Min(Time.deltaTime, .08f);
            if (!(dt > 0f)) return;
            bool andando = eligible && velocity.sqrMagnitude is > .12f and < 18f;
            if (!andando)
            {
                proximaAmostraDeSetor = setorEsq = setorDir = setorTeto = 0f;
            }
            else if (Time.unscaledTime >= proximaAmostraDeSetor)
            {
                proximaAmostraDeSetor = Time.unscaledTime + (Application.isMobilePlatform ? .11f : .067f);
                Vector3 frente = velocity.normalized;
                Vector3 p = own.transform.position + Vector3.up * Mathf.Min(1.10f, own.height * .75f) + frente * .10f;
                setorEsq = ProximidadeDoSetor(own, p, -Root.right, .57f, out pontoEsq);
                setorDir = ProximidadeDoSetor(own, p, Root.right, .57f, out pontoDir);
                // Use a altura real da cápsula como referência, sem tocar no collider.
                setorTeto = ProximidadeDoSetor(own, p + frente * .27f, Vector3.up, .85f, out _);
            }

            float compressao = Mathf.Min(setorEsq, setorDir);
            float lado = (setorEsq - setorDir) * (1f - .60f * compressao);
            poseDeSetor = Vector3.Lerp(poseDeSetor, new Vector3(lado, setorTeto, compressao), 1f - Mathf.Exp(-dt * 14f));
            if (!eligible) return;
            float curva = poseDeSetor.y * 19f + poseDeSetor.z * 5f;
            Chest.rotation = Quaternion.AngleAxis(poseDeSetor.z * 24f, Root.up) * Quaternion.AngleAxis(curva, Root.right) *
                Quaternion.AngleAxis(poseDeSetor.x * 9f, Root.forward) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-poseDeSetor.z * 17f, Root.up) *
                Quaternion.AngleAxis(curva * .46f, Root.right) * Head.rotation;
            if (!andando || !freeHands || setorTeto > .25f || velocity.sqrMagnitude > 6.25f) return;
            if (poseDeSetor.z > .20f)
            {
                float recolher = poseDeSetor.z * .085f;
                AlignArm(leftShoulder, leftElbow, leftHand, leftHand.position + Root.right * recolher, -Root.right);
                AlignArm(rightShoulder, rightElbow, rightHand, rightHand.position - Root.right * recolher, Root.right);
            }
            else if (setorEsq > .16f && poseDeSetor.x > .10f)
                AlignArm(leftShoulder, leftElbow, leftHand, Vector3.Lerp(leftHand.position, pontoEsq + Root.right * .07f, poseDeSetor.x * .72f), -Root.right);
            else if (setorDir > .16f && poseDeSetor.x < -.10f)
                AlignArm(rightShoulder, rightElbow, rightHand, Vector3.Lerp(rightHand.position, pontoDir - Root.right * .07f, -poseDeSetor.x * .72f), Root.right);
        }

        private float ProximidadeDoSetor(CharacterController own, Vector3 p, Vector3 dir, float length, out Vector3 contato)
        {
            contato = default;
            int n = Physics.RaycastNonAlloc(p, dir, footHits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (n >= footHits.Length) return 0f;
            float nearest = length;
            for (int i = 0; i < n; i++)
            {
                var hit = footHits[i];
                if (hit.collider == null || hit.collider == own || !(hit.distance >= 0f && hit.distance < nearest)) continue;
                nearest = hit.distance;
                contato = hit.point;
            }
            return 1f - Mathf.InverseLerp(.18f, length, nearest);
        }

        internal void RegisterAttachment(Transform anchor, float response) =>
            attachments.Add((anchor, anchor.localRotation, response));

        private Vector2 inclinacaoDoPiso;

        internal void PlantFeet(Collider ownCollider = null)
        {
            // Duas câmeras podem ver a mesma pose. Resolver uma vez por
            // amostra do grafo; esquecer âncoras ao voltar de um corte ou voo.
            if (temAmostraDosPes && amostraDosPes == AmostraVisual) return;
            int quadro = Time.frameCount;
            if (temAmostraDosPes && (unchecked((uint)(quadro - quadroDosPes)) > 1u ||
                unchecked(AmostraVisual - amostraDosPes) > 1u))
            {
                apoios[0] = apoios[1] = default;
                inclinacaoDoPiso = Vector2.zero;
            }
            temAmostraDosPes = true;
            amostraDosPes = AmostraVisual;
            quadroDosPes = quadro;
            float resposta = 1f - Mathf.Exp(-24f * Time.deltaTime);
            PlantFoot(0, leftThigh, leftCalf, leftFoot, ownCollider, resposta);
            PlantFoot(1, rightThigh, rightCalf, rightFoot, ownCollider, resposta);
            if (ownCollider == null)
                return;
            // Deriva a postura dos dois pontos de contato existentes, sem nova consulta de física.
            ref var esquerdo = ref apoios[0].Contato;
            ref var direito = ref apoios[1].Contato;
            float peso = esquerdo.Peso + direito.Peso;
            Vector3 perpendicular = peso > .30f
                ? (esquerdo.Normal * esquerdo.Peso + direito.Normal * direito.Peso) / peso
                : Vector3.up;
            Vector3 local = Root.InverseTransformDirection(perpendicular);
            float degrau = 0f;
            if (esquerdo.Peso > .15f && direito.Peso > .15f && sombrasDosPes[0].Quadro == quadro &&
                sombrasDosPes[1].Quadro == quadro && sombrasDosPes[0].Normal.y >= .67f && sombrasDosPes[1].Normal.y >= .67f)
            {
                Vector3 trecho = sombrasDosPes[1].Ponto - sombrasDosPes[0].Ponto;
                // Desconte a contribuição de uma rampa contínua.
                float descontinuidade = Vector3.Dot(trecho, perpendicular);
                if (Mathf.Abs(descontinuidade) <= .28f) degrau = Mathf.Clamp(descontinuidade * 19f, -4f, 4f);
            }
            var corrente = new Vector2(
                Mathf.Clamp(local.z * 14f, -6.5f, 6.5f), Mathf.Clamp(-local.x * 14f + degrau, -6.5f, 6.5f));
            inclinacaoDoPiso = Vector2.Lerp(inclinacaoDoPiso, corrente, 1f - Mathf.Exp(-8f * Time.deltaTime));
            if (inclinacaoDoPiso.sqrMagnitude < .003f || aimBlend >= .94f)
                return;
            Vector2 postura = inclinacaoDoPiso * (1f - aimBlend);
            Quaternion giro = Quaternion.AngleAxis(postura.x, Root.right) * Quaternion.AngleAxis(postura.y, Root.forward);
            Chest.rotation = giro * Chest.rotation;
            if (!Application.isMobilePlatform)
                Head.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(giro), .52f) * Head.rotation;
        }

        private void PlantFoot(int index, Transform thigh, Transform calf, Transform foot, Collider ownCollider, float resposta)
        {
            ref var estado = ref apoios[index];
            Vector3 animated = foot.position;
            float best = float.PositiveInfinity;
            RaycastHit selected = default;
            Collider piso = null;
            sombrasDosPes[index] = default;
            int count = Physics.RaycastNonAlloc(animated + Vector3.up * 0.37f, Vector3.down,
                footHits, 0.72f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            // NonAlloc não garante ordem nem os N mais próximos quando lota.
            // Uma face íngreme na frente do piso deve bloquear, não atravessar.
            if (count < footHits.Length)
            {
                for (int i = 0; i < count; i++)
                {
                    RaycastHit hit = footHits[i];
                    if (!(hit.distance >= 0f && hit.distance < best)) continue;
                    Collider superficie = hit.collider;
                    if (superficie == null || superficie == ownCollider) continue;
                    selected = hit;
                    piso = superficie;
                    best = hit.distance;
                }
            }
            if (piso == null || !CostaContatoDoPe.PisoValido(selected.normal))
            {
                estado = default;
                return;
            }

            Vector3 normal = selected.normal;
            sombrasDosPes[index] = (selected.point, normal, Time.frameCount);
            float gap = CostaContatoDoPe.Folga(animated.y - selected.point.y, normal.y);
            float apoio = 1f;
            bool fixar = false, pouso = false;
            if (activeMotion < Motion.Jump)
            {
                if (IsGait(activeMotion))
                {
                    apoio = ApoioVisual(index);
                    if (posturaBaixa.Ativa)
                        apoio = posturaBaixa.MisturarApoio(apoio,
                            CostaPassada.Apoio(cicloDeApoio, activeMotion == Motion.Run, index));
                }
                fixar = apoio > 0f && !(posturaBaixa.Ativa && activeMotion == Motion.Idle) && (pivotTime <= 0f || (index == peDePivo && gap < .12f));
            }
            else if (activeMotion == Motion.Jump && gap <= .12f)
            {
                // PlantFeet só é chamado após contato real. Resolva a
                // flexão no primeiro quadro, sem prender o pé em XZ.
                pouso = true;
            }
            bool mesmo = fixar && estado.Piso == piso;
            Vector3 delta = mesmo ? piso.transform.TransformPoint(estado.PontoLocal) - selected.point : default;
            ref var contato = ref estado.Contato;
            Vector3 ajuste = contato.Resolver(gap, normal, apoio, activeMotion == Motion.Run,
                fixar, pouso, resposta, mesmo, delta, out bool capturar);
            if (capturar)
            {
                estado.Piso = piso;
                estado.PontoLocal = piso.transform.InverseTransformPoint(selected.point);
            }
            else if (!contato.Ancorado) estado.Piso = null;
            if (contato.Peso <= .025f && ajuste.sqrMagnitude < .000001f) return;

            // Girar a cadeia não deve adulterar a rotação animada da ponta
            // do pé livre, inclusive ao corrigir apenas uma penetração.
            Quaternion orientacao = foot.rotation;
            AlignLimb(thigh, calf, foot, animated + ajuste, PoloDoJoelho(index == 0));
            if (contato.Pressao > .001f)
            {
                Quaternion sola = Root.rotation * (index == 0 ? baseDoPeEsquerdo : baseDoPeDireito);
                orientacao = Quaternion.Slerp(orientacao, sola, contato.Pressao);
            }
            foot.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(Vector3.up, contato.Normal), contato.Peso) * orientacao;
        }

        private static readonly int BaseColorMap = Shader.PropertyToID("_BaseColorMap");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private MaterialPropertyBlock skinProperties;

        internal void WearTexture(Texture2D texture)
        {
            if (texture == null)
                return;

            skinProperties ??= new MaterialPropertyBlock();
            foreach (SkinnedMeshRenderer renderer in skinRenderers)
            {
                Material[] materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    Material material = materials[slot];
                    if (material == null || (!material.HasProperty(BaseColorMap) && !material.HasProperty(BaseMap) && !material.HasProperty(MainTex)))
                        continue;

                    renderer.GetPropertyBlock(skinProperties, slot);
                    if (material.HasProperty(BaseColorMap))
                        skinProperties.SetTexture(BaseColorMap, texture);
                    if (material.HasProperty(BaseMap))
                        skinProperties.SetTexture(BaseMap, texture);
                    if (material.HasProperty(MainTex))
                        skinProperties.SetTexture(MainTex, texture);
                    renderer.SetPropertyBlock(skinProperties, slot);
                }
            }
        }

        internal void PoseSlide(float progress)
        {
            if (activeMotion != Motion.Idle)
                Animate(Motion.Idle, progress: 0f);
            else
                Animate(Motion.Idle);
            float settle = CostaPosturaBaixa.FimDoDeslize(progress);
            posturaBaixa.Avancar(true, 0f, imediato: true);
            crouchDrop = posturaBaixa.Queda;
            meshVisual.localPosition = Vector3.down * Mathf.Lerp(.55f, crouchDrop, settle);
            Chest.rotation = Quaternion.AngleAxis(-25f * (1f - settle), Root.right) * Chest.rotation;
            if (settle > 0f) AplicarPosturaBaixa(false, settle);
            RecolherPernaDoDeslize(false, rightThigh, rightCalf, rightFoot, settle);
            RecolherPernaDoDeslize(true, leftThigh, leftCalf, leftFoot, settle);
            SoltarMaoDoDeslize(rightShoulder, rightElbow, rightHand, new(.30f, .57f, .23f), Root.right, settle);
            SoltarMaoDoDeslize(leftShoulder, leftElbow, leftHand, new(-.34f, .38f, -.15f), -Root.right, settle);
        }

        private void Sentar()
        {
            if (activeMotion != Motion.Idle || blend < 1f)
                Animate(Motion.Idle, progress: 0, snap: true);
            else
                Animate(Motion.Idle);
            meshVisual.localPosition = Vector3.down * .53f;
        }

        internal void Sit()
        {
            Sentar();
            AlignLimb(rightThigh, rightCalf, rightFoot, Root.TransformPoint(new(.19f,.06f,.43f)), Root.forward);
            AlignLimb(leftThigh, leftCalf, leftFoot, Root.TransformPoint(new(-.19f,.06f,.43f)), Root.forward);
            AlignArm(rightShoulder, rightElbow, rightHand, Root.TransformPoint(new(.21f,.59f,.24f)), Root.right);
            AlignArm(leftShoulder, leftElbow, leftHand, Root.TransformPoint(new(-.21f,.59f,.24f)), -Root.right);
        }

        internal void Ride(bool piloto = false)
        {
            if (activeMotion != Motion.Idle || blend < 1f)
                Animate(Motion.Idle, progress: 0, snap: true);
            else
                Animate(Motion.Idle);
            ApoiarPesNaCabine(true, 0f);
            if (piloto) return; // A manopla será resolvida após a flexão do tronco.
            AlignArm(rightShoulder, rightElbow, rightHand, Root.TransformPoint(DescansoDaMao(true, 1)), Root.right);
            AlignArm(leftShoulder, leftElbow, leftHand, Root.TransformPoint(DescansoDaMao(true, -1)), -Root.right);
            if (dobras != null) AtualizarDobras();
        }

        internal void PosaAoVolante(CostaVehicle veiculo)
        {
            if (!veiculo.TryGetSteeringHands(out Vector3 left, out Vector3 right))
            {
                if (veiculo.IsBike) Ride(); else Passageiro(veiculo);
                return;
            }
            var piloto = veiculo.PosturaDoPiloto;
            if (veiculo.IsBike) Ride(piloto: true); else BancoDianteiro(veiculo, piloto.Pedal);
            AcompanharDirecao(piloto, veiculo.IsBike, 1f);
            Vector3 eixo = (right - left).normalized;
            Vector3 dedos = veiculo.IsBike ? (Root.forward - Root.up * .34f).normalized : Root.forward;
            Vector3 polegar = veiculo.IsBike ? eixo : Vector3.Cross(Root.forward, eixo).normalized;
            Agarrar(false, left, dedos, polegar, piloto.Pressao);
            Agarrar(true, right, dedos, veiculo.IsBike ? -polegar : polegar, piloto.Pressao);
            if (dobras != null) AtualizarDobras();
        }

        private static float Ease(float value) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(value));

        private void PoseDaEscalada(Vector3 point, float progress, bool snap)
        {
            point = Root.position - point * .35f + Vector3.up * 1.48f;
            float apoio = CostaPassada.ApoioDeTravessia(progress, true);
            Animate(Motion.Jump, progress: Mathf.Lerp(.26f, .77f, progress), snap: snap);
            if (apoio <= .001f) return;
            float puxada = apoio * Mathf.Sin(Mathf.PI * progress);
            Chest.rotation = Quaternion.AngleAxis(puxada * 13f, Root.right) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-puxada * 8f, Root.right) * Head.rotation;
            Vector3 grip = Vector3.Lerp(Root.TransformPoint(new Vector3(0, 1.27f, .42f)), point, .63f);
            grip.y = Mathf.Clamp(grip.y, Root.position.y + .75f, Root.position.y + 1.64f);
            AlignArm(rightShoulder, rightElbow, rightHand,
                Vector3.Lerp(rightHand.position, grip + Root.right * .16f, apoio), Root.right);
            AlignArm(leftShoulder, leftElbow, leftHand,
                Vector3.Lerp(leftHand.position, grip - Root.right * .16f, apoio), -Root.right);
        }

        private CostaPoloDaMao poloEsquerdo, poloDireito;

        private void AlignArm(Transform shoulder, Transform elbow, Transform hand, Vector3 target, Vector3 outward)
        {
            if (shoulder == null || elbow == null || hand == null || !CostaPoloDaMao.Finito(target)) return;
            shoulder.GetPositionAndRotation(out Vector3 origem, out Quaternion orientacao);
            if (!CostaPoloDaMao.Finito(origem)) return;
            Vector3 meio = elbow.position;
            if (!CostaPoloDaMao.Finito(meio)) return;
            Vector3 ponta = hand.position;
            if (!CostaPoloDaMao.Finito(ponta)) return;

            ref var memoria = ref (hand == rightHand ? ref poloDireito : ref poloEsquerdo);
            var eixo = Root.InverseTransformDirection(target - origem);
            var fora = Root.InverseTransformDirection(outward) * .6f - Vector3.up;
            var antes = Root.InverseTransformDirection(meio - origem);
            Vector3 dobra = memoria.Amostrar(eixo, fora, antes, Time.timeAsDouble, AmostraVisual);
            if (dobra.sqrMagnitude > .5f)
                ResolverMembro(shoulder, elbow, hand, target, Root.TransformDirection(dobra), origem, orientacao, meio, ponta);
        }

        private bool poseProneAplicada;

        internal void AplicarIkProcedural(float inclinacaoTroncoGraus, float olharYawGraus, float olharPitchGraus, float pesoProne)
        {
            if (Chest != null && Mathf.Abs(inclinacaoTroncoGraus) > 0.05f)
                Chest.rotation = Quaternion.AngleAxis(Mathf.Clamp(inclinacaoTroncoGraus * 0.45f, -10f, 10f), Root.forward) * Chest.rotation;
            if (Head != null && (Mathf.Abs(olharYawGraus) > 0.05f || Mathf.Abs(olharPitchGraus) > 0.05f))
            {
                Head.rotation = Quaternion.AngleAxis(Mathf.Clamp(olharYawGraus * 0.55f, -36f, 36f), Root.up) *
                    Quaternion.AngleAxis(Mathf.Clamp(olharPitchGraus * 0.45f, -20f, 20f), Root.right) * Head.rotation;
            }
            if (meshVisual != null)
            {
                float p = Mathf.Clamp01(pesoProne);
                if (p > 0.01f)
                {
                    poseProneAplicada = true;
                    meshVisual.localPosition = new Vector3(0f, Mathf.Lerp(meshVisual.localPosition.y, -0.52f, p), 0f);
                    meshVisual.localRotation = Quaternion.Euler(78f * p, 0f, 0f);
                }
                else if (poseProneAplicada)
                {
                    poseProneAplicada = false;
                    meshVisual.localRotation = Quaternion.identity;
                }
            }
        }

        private static void AlignLimb(Transform shoulder, Transform elbow, Transform hand, Vector3 target, Vector3 bendDirection)
        {
            shoulder.GetPositionAndRotation(out Vector3 origem, out Quaternion orientacao);
            ResolverMembro(shoulder, elbow, hand, target, bendDirection, origem, orientacao, elbow.position, hand.position);
        }

        // A leitura vale só até a primeira rotação desta cadeia. Não reutilizar
        // a pose entre chamadas: dois gestos podem acontecer na mesma amostra.
        private static void ResolverMembro(Transform shoulder, Transform elbow, Transform hand,
            Vector3 target, Vector3 bendDirection, Vector3 origem, Quaternion orientacao, Vector3 meio, Vector3 ponta)
        {
            Vector3 shoulderToTarget = target - origem;
            float upper = Vector3.Distance(origem, meio);
            float lower = Vector3.Distance(meio, ponta);
            if (upper < 0.015f || lower < 0.015f || shoulderToTarget.sqrMagnitude < 0.00001f)
                return;
            float distance = Mathf.Clamp(shoulderToTarget.magnitude, Mathf.Abs(upper - lower) + 0.005f, upper + lower - 0.005f);
            Vector3 axis = shoulderToTarget.normalized;
            Vector3 flex = Vector3.ProjectOnPlane(bendDirection, axis);
            if (flex.sqrMagnitude < 0.0001f)
                flex = Vector3.ProjectOnPlane(meio - origem, axis);
            if (flex.sqrMagnitude > 0f) flex.Normalize();
            float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
            float bend = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            Vector3 elbowPosition = origem + axis * along + flex * bend;
            shoulder.rotation = Quaternion.FromToRotation(meio - origem, elbowPosition - origem) * orientacao;

            // Reler os descendentes: girar o ombro/coxa já moveu cotovelo e mão (ou joelho e pé).
            Vector3 extendedHand = shoulder.position + axis * distance;
            elbow.GetPositionAndRotation(out Vector3 articulacao, out Quaternion giro);
            elbow.rotation = Quaternion.FromToRotation(hand.position - articulacao, extendedHand - articulacao) * giro;
        }
    }
}
