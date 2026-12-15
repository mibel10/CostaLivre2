using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaRemoteView
    {
        private sealed class Rendered
        {
            internal struct Snapshot
            {
                internal Vector3 Pos;
                internal float Yaw;
                internal float Time;
                internal float Salto, Compressao, FaseTravessia;
                internal CostaParkour.Move Travessia;
                internal Vector3 PontoTravessia;

                internal static Snapshot Ler(CostaSession.Avatar ator, float agora) => new()
                {
                    Pos = ator.pos, Yaw = ator.yaw, Time = agora,
                    Salto = ator.jumpPose, Compressao = ator.landingCompression,
                    Travessia = ator.parkour, FaseTravessia = ator.parkourProgress,
                    PontoTravessia = ator.parkourPoint
                };
            }

            internal Vector3 Velocity;
            internal float AimPitch;
            internal HarborCharacter Body;
            internal CostaLook Look;
            internal GameObject Pack;
            internal Mesh[] UniformMeshes;
            internal Transform Mount;
            internal Transform Flash;
            internal Renderer FlashRenderer;
            internal int Weapon = -1;
            internal readonly CostaReloadMotion Reload = new();
            internal float ReloadProgress = -1;
            internal CostaConfirmacaoRecarga ReloadConfirmed;
            internal int LastShot;
            internal float FlashUntil;
            internal float KnifeSwingUntil;
            internal CostaSession.Avatar State;
            internal float SnapshotTime;
            internal CostaRemoteRollClock RollClock;
            internal CostaDoorRevision DoorRevision;
            internal Vector3 BlendPosition;
            internal Quaternion BlendRotation;
            internal float BlendStart;
            internal float BlendDuration;
            internal readonly Snapshot[] Buffer = new Snapshot[24];
            internal int BufferCount;
            internal int BufferStart;
            internal Vector3 LastSnapshotPos;
            internal float LastSnapshotYaw;
            internal float LastSnapshotAt;
            internal Vector3 SnapshotVelocity;
            internal float SnapshotYawVelocity;
            internal bool HasSnapshot;
            internal bool WasVisible;
            internal int VistoNaAtualizacao;
            internal float SlideDustAt;
            internal float SaltoAnterior = -1f;
            internal bool WasTransitioning;
            internal GUIContent Name = new();
            internal bool NameInPortuguese;
            internal float NameWidth;
            internal readonly GameObject[] WeaponModels = new GameObject[3];
            internal readonly int[] WeaponIds = { -1, -1, -1 };
            internal GameObject ActiveWeapon;
            internal readonly CostaVehicleMotion VehicleMotion = new();
            internal CostaEffects.Footfalls Footfalls;
        }

        private readonly Dictionary<int, Rendered> models = new(CostaSession.MaxPlayers);
        private readonly List<int> stale = new(CostaSession.MaxPlayers);
        private readonly Stack<Rendered> parked = new(CostaSession.MaxPlayers);
        private int atualizacao, modelosCriados, modelosReusados, modelosLiberados;
        private readonly int limiteInativo = Application.isMobilePlatform ? 8 : CostaSession.MaxPlayers;
        internal (int ativos, int reservados, int criados, int reusados, int liberados) Pool =>
            (models.Count, parked.Count, modelosCriados, modelosReusados, modelosLiberados);
        private float proximaLiberacao;
        private readonly Plane[] viewPlanes = new Plane[6];
        private float interpolationDelay = .12f;
        private const float MaxExtrapolation = 0.10f;
        private const float MaxBufferedSeconds = 0.65f;
        private readonly HarborBlockout art;
        private readonly CostaEffects effects;
        private readonly Transform root;
        private GUIStyle nameTag;
        private GameObject[] weapons;
        private AudioClip[] shotClips;
        private readonly MaterialPropertyBlock flashColor = new();

        internal CostaRemoteView(HarborBlockout art, Transform root, CostaEffects effects)
        {
            this.art = art;
            this.root = root;
            this.effects = effects;
        }

        internal void Refresh(CostaSession session, CostaVehicle[] cars, Camera camera)
        {
            float now = Time.time;
            atualizacao++;
            interpolationDelay = Mathf.MoveTowards(interpolationDelay, session.AtrasoVisualRemoto, .10f * Time.unscaledDeltaTime);
            GeometryUtility.CalculateFrustumPlanes(camera, viewPlanes);
            foreach (CostaSession.Avatar avatar in session.Players)
            {
                if (avatar.id == session.Local.id || !avatar.playing)
                    continue;
                if (!models.TryGetValue(avatar.id, out Rendered model))
                {
                    if (parked.Count > 0)
                    {
                        model = parked.Pop();
                        modelosReusados++;
                    }
                    else
                    {
                        model = Create(avatar.pos);
                        modelosCriados++;
                    }
                    model.Look.DefinirPerfil(avatar.id - 1);
                    ResetVisualState(model, avatar, now);
                    model.LastShot = avatar.shotNumber;
                    models.Add(avatar.id, model);
                }
                model.VistoNaAtualizacao = atualizacao;
                CostaSession.Avatar previous = model.State;
                bool continuous = previous?.revision == avatar.revision;
                if (!continuous)
                {
                    model.ReloadConfirmed.Sincronizar(avatar.reloadNumber);
                    model.Reload.Interromper();
                    model.ReloadProgress = -1f;
                    SyncVehicleMotion(model, avatar, cars, force: true);
                    model.Footfalls = default;
                    model.Velocity = Vector3.zero;
                    model.AimPitch = avatar.aimPitch;
                }
                else if (avatar.doorTime > 0)
                    SyncVehicleMotion(model, avatar, cars, force: false);
                if (previous != avatar)
                {
                    model.SnapshotTime = now;
                    PushSnapshot(model, avatar, now, continuous);
                    if (previous == null || previous.name != avatar.name || previous.police != avatar.police)
                        model.NameWidth = 0;
                    if (!continuous)
                    {
                        model.BlendPosition = avatar.pos;
                        model.BlendRotation = Quaternion.Euler(0, avatar.yaw, 0);
                        model.BlendStart = now;
                        model.BlendDuration = 0;
                    }
                }
                model.RollClock.Observe(avatar.rollPose, now, !continuous);
                model.State = avatar;
                if (model.ReloadConfirmed.Receber(avatar.reloadNumber))
                {
                    model.ReloadProgress = -1f;
                    model.Reload.Interromper();
                    Vector3 fonte = avatar.pos + Vector3.up * 1.16f;
                    if (avatar.reloadedWeapon == avatar.equipped && avatar.reloadedWeapon >= 0 &&
                        avatar.reloadedWeapon < HarborArsenal.Knife &&
                        (fonte - camera.transform.position).sqrMagnitude < 32f * 32f)
                        effects.PlayAt(CostaEffects.Cue.ReloadDone, fonte, .46f);
                }
                model.Look.Apply(avatar.outfit, avatar.police, avatar.fashion);
                model.Pack.SetActive(avatar.carryingLoot && !avatar.police && (avatar.vehicle < 0 ||
                    avatar.vehicle < cars.Length && cars[avatar.vehicle].IsBike));
                const float doorAudioRange = 31f;
                bool nearbyDoor = (avatar.doorCenter - camera.transform.position).sqrMagnitude < doorAudioRange * doorAudioRange;
                bool transitioning = model.VehicleMotion.Sample(model.Body, nearbyDoor ? effects : null);
                if (model.WasTransitioning && !transitioning)
                {
                    model.BlendPosition = model.Body.Root.position;
                    model.BlendRotation = model.Body.Root.rotation;
                    model.BlendStart = now;
                    model.BlendDuration = .075f;
                }
                model.WasTransitioning = transitioning;
                model.Mount.gameObject.SetActive(!transitioning && avatar.vehicle < 0 && avatar.seat < 0);
                if (transitioning)
                {
                    model.WasVisible = InView(model.Body.Root.position);
                    continue;
                }
                bool veiculoAtivo = avatar.vehicle >= 0 && avatar.vehicle < cars.Length &&
                    cars[avatar.vehicle].Root.gameObject.activeInHierarchy;
                bool bike = veiculoAtivo && cars[avatar.vehicle].IsBike;
                bool openPassenger = veiculoAtivo && !bike && avatar.seatIndex >= 2;
                float alcance = Application.isMobilePlatform ? 18f : 29f;
                if (model.Body.Root.gameObject.activeSelf) alcance += 4f;
                bool cabine = veiculoAtivo && !bike &&
                    avatar.seatIndex is 0 or 1 &&
                    (cars[avatar.vehicle].Root.position - camera.transform.position).sqrMagnitude < alcance * alcance;
                bool mostrar = avatar.vehicle < 0 || bike || openPassenger || cabine;
                if (model.Body.Root.gameObject.activeSelf != mostrar) model.Body.Root.gameObject.SetActive(mostrar);

                if (avatar.vehicle >= 0 && avatar.vehicle < cars.Length)
                {
                    CostaVehicle car = cars[avatar.vehicle];
                    PlayShot(model, avatar, camera.transform.position);
                    if (bike)
                    {
                        Quaternion rotation = car.Root.rotation * Quaternion.Euler(11, 0, car.RiderLean);
                        Vector3 seat = car.Root.TransformPoint(car.GetSeatLocalOffset(avatar.seatIndex));
                        Vector3 target = seat - rotation * Vector3.up * 0.94f;
                        float t = 1f - Mathf.Exp(-Time.deltaTime * 14f);
                        model.Body.Root.SetPositionAndRotation(Vector3.Lerp(model.Body.Root.position, target, t),
                            Quaternion.Slerp(model.Body.Root.rotation, rotation, t));
                        bool inView = InView(model.Body.Root.position);
                        model.WasVisible = inView;
                        if (inView)
                        {
                            if (avatar.seatIndex == 0) model.Body.PosaAoVolante(car); else model.Body.Ride();
                        }
                    }
                    else if (openPassenger)
                    {
                        Vector3 seat = car.Root.TransformPoint(car.GetSeatLocalOffset(avatar.seatIndex));
                        Vector3 target = seat - Vector3.up * 0.94f;
                        Quaternion rot = Quaternion.Euler(0, avatar.yaw, 0);
                        float t = 1f - Mathf.Exp(-Time.deltaTime * 14f);
                        model.Body.Root.SetPositionAndRotation(Vector3.Lerp(model.Body.Root.position, target, t),
                            Quaternion.Slerp(model.Body.Root.rotation, rot, t));
                        bool inView = InView(model.Body.Root.position);
                        model.WasVisible = inView;
                        if (inView)
                        {
                            model.Body.Animate(HarborCharacter.Motion.Idle);
                            DrawWeapon(model, avatar);
                        }
                    }
                    else if (cabine)
                    {
                        Vector3 seat = car.RaizOcupante(avatar.seatIndex);
                        model.Body.Root.SetPositionAndRotation(seat, car.RotacaoCabine);
                        model.WasVisible = InView(seat);
                        if (model.WasVisible)
                        {
                            if (avatar.seatIndex == 0) model.Body.PosaAoVolante(car);
                            else model.Body.Passageiro(car);
                        }
                    }
                    else
                        model.WasVisible = false;
                }
                else if (avatar.vehicle < 0)
                {
                    Transform body = model.Body.Root;
                    Vector3 before = body.position;
                    SampleBuffered(model, now, out Vector3 position, out float yaw, out var amostra);
                    float jumpPose = amostra.Salto;
                    float compressao = CostaTravessia.CompressaoRemota(jumpPose, amostra.Compressao);
                    body.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
                    PlayShot(model, avatar, camera.transform.position);
                    float metros = new Vector2(position.x - before.x, position.z - before.z).magnitude;
                    float velocidade = metros / Mathf.Max(.001f, Time.deltaTime);
                    bool audivel = continuous && (position - camera.transform.position).sqrMagnitude < 17f * 17f;
                    bool onGround = continuous && jumpPose < 0 && model.RollClock.Sample(now) < 0f &&
                        !avatar.sliding && avatar.seat < 0 && amostra.Travessia == CostaParkour.Move.None;
                    model.Footfalls.Update(audivel ? effects : null, body, metros,
                        onGround && avatar.moving, avatar.running, avatar.crouched, velocidade);
                    if (audivel)
                    {
                        Vector3 moved = position - before;
                        if (model.SaltoAnterior is >= 0f and < CostaTravessia.Contato && jumpPose >= CostaTravessia.Contato)
                            effects.PlayAt(CostaEffects.Cue.Land, position + Vector3.up * .20f, .26f);
                        if (previous.rollPose < 0 && avatar.rollPose >= 0)
                            effects.PlayAt(CostaEffects.Cue.Roll, position + Vector3.up * .24f, .28f);
                        if (avatar.sliding && moved.sqrMagnitude > .0001f && now >= model.SlideDustAt)
                        {
                            model.SlideDustAt = now + .09f;
                            effects.SlideDust(position, body.forward, 1f - avatar.slideProgress);
                        }
                    }
                    if (model.SaltoAnterior < 0f && jumpPose >= 0f) model.Body.ClearFootContacts();
                    model.SaltoAnterior = jumpPose;
                    Vector3 frameMovement = position - before;
                    frameMovement.y = 0;
                    float dt = Mathf.Max(0.001f, Time.deltaTime);
                    Vector3 oldVelocity = model.Velocity;
                    float maxMeasured = HarborArsenal.SprintSpeed(avatar.equipped) + 0.75f;
                    Vector3 measured = continuous ? Vector3.ClampMagnitude(frameMovement / dt, maxMeasured) : Vector3.zero;
                    model.Velocity = Vector3.Lerp(oldVelocity, measured, 1 - Mathf.Exp(-dt * 10f));
                    bool inView = InView(position);
                    bool snap = !continuous || !model.WasVisible;
                    model.WasVisible = inView;
                    if (!inView)
                        continue;
                    if (avatar.seat >= 0)
                    {
                        model.Body.Sit();
                        continue;
                    }
                    if (amostra.Travessia is CostaParkour.Move.Mantle or CostaParkour.Move.WallRun &&
                        !avatar.sliding && model.RollClock.Sample(now) < 0f)
                    {
                        model.ActiveWeapon?.SetActive(false);
                        model.Body.PoseParkour(amostra.Travessia, amostra.PontoTravessia, amostra.FaseTravessia, snap);
                        continue;
                    }
                    float poseAdvance = Mathf.Max(0f, now - model.SnapshotTime);
                    if (avatar.sliding)
                    {
                        model.ActiveWeapon?.SetActive(false);
                        float progress = avatar.slideProgress + poseAdvance / CostaSlide.Duration;
                        model.Body.PoseSlide(Mathf.Clamp01(progress));
                        continue;
                    }
                    float rollPose = model.RollClock.Sample(now);
                    if (rollPose >= 0f)
                        model.Body.Animate(HarborCharacter.Motion.Roll, progress: rollPose, snap: snap);
                    else if (jumpPose >= 0f)
                    {
                        model.Body.PoseSalto(jumpPose, model.Velocity.magnitude, snap);
                        if (jumpPose < CostaTravessia.Contato && amostra.Travessia == CostaParkour.Move.WallKick)
                            model.Body.ImpulsoDaParede(amostra.PontoTravessia, amostra.FaseTravessia);
                    }
                    else
                    {
                        float gait = HarborArsenal.GaitSpeed(avatar.equipped, avatar.running, avatar.aiming, avatar.crouched);
                        float maxSpeed = avatar.running
                            ? HarborArsenal.SprintSpeed(avatar.equipped)
                            : HarborArsenal.WalkSpeed(avatar.equipped, avatar.aiming);
                        float pace = Mathf.Clamp(new Vector2(model.Velocity.x, model.Velocity.z).magnitude / Mathf.Max(0.1f, maxSpeed), 0.28f, 1f);
                        model.Body.PassoRemoto(avatar.moving, avatar.running, avatar.crouched,
                            metros, velocidade, gait * pace, snap, model.Footfalls.Ciclo);
                    }
                    bool grounded = jumpPose < 0 || jumpPose >= CostaTravessia.Contato;
                    grounded = grounded && rollPose < 0;
                    if (grounded)
                        model.Body.DirectionalGait(model.Velocity, HarborArsenal.SprintSpeed(avatar.equipped), 0f, 0f);
                    if (rollPose < 0)
                    {
                        model.Body.BodyMotion(model.Velocity, (model.Velocity - oldVelocity) / dt,
                            grounded, avatar.crouched, compressao, 0, reposicionar: snap);
                        model.Body.AplicarPosturaBaixa(grounded);
                    }
                    if (grounded && (position - camera.transform.position).sqrMagnitude < 26f * 26f)
                        model.Body.PlantFeet();
                    DrawWeapon(model, avatar, jumpPose, compressao);
                }
            }

            stale.Clear();
            foreach (var pair in models)
                if (pair.Value.VistoNaAtualizacao != atualizacao)
                    stale.Add(pair.Key);
            foreach (int id in stale)
            {
                Park(models[id]);
                models.Remove(id);
            }
        }

        private Rendered Create(Vector3 position)
        {
            HarborCharacter body = art.Person("Remote player", root, position, Color.white);
            var model = new Rendered { Body = body, Look = new CostaLook(art, body), Pack = art.Pack(body.Root, body.Chest) };
            body.RegisterAttachment(model.Pack.transform, 1f);
            model.Mount = new GameObject("Remote weapon mount").transform;
            model.Mount.SetParent(body.Root, false);
            model.Flash = art.WeaponFlash(model.Mount);
            model.FlashRenderer = model.Flash.GetComponent<Renderer>();
            model.UniformMeshes = body.Root.GetComponentsInChildren<MeshFilter>(true)
                .Where(filter => filter.name == "Front vest" || filter.name == "Back vest")
                .Select(filter => filter.sharedMesh).ToArray();
            return model;
        }

        private bool InView(Vector3 position) =>
            GeometryUtility.TestPlanesAABB(viewPlanes, new Bounds(position + Vector3.up, new Vector3(3, 4, 3)));

        private void PlayShot(Rendered model, CostaSession.Avatar avatar, Vector3 listener)
        {
            if (avatar.shotNumber > model.LastShot)
            {
                model.LastShot = avatar.shotNumber;
                if (avatar.shotWeapon >= 0 && avatar.shotWeapon < HarborArsenal.WeaponNames.Length
                    && (model.Body.Root.position - listener).sqrMagnitude < 93f * 93f)
                {
                    EnsureWeaponTemplates();
                    var resposta = CostaRespostaArma.Para(avatar.shotWeapon);
                    effects.PlayShot(shotClips[avatar.shotWeapon], model.Body.Root.position + Vector3.up * 1.22f, resposta.Volume,
                        avatar.shotWeapon == HarborArsenal.Knife);
                    if (avatar.shotWeapon == HarborArsenal.Knife)
                        model.KnifeSwingUntil = Time.time + HarborArsenal.KnifeSwingTime;
                    else if (avatar.equipped == avatar.shotWeapon)
                    {
                        model.Flash.localPosition = HarborArsenal.PosicaoVisualDoClarao(avatar.shotWeapon);
                        resposta.AplicarClarao(model.Flash, model.FlashRenderer, flashColor);
                        model.FlashUntil = Time.time + resposta.DuracaoClarao;
                    }
                    else
                        model.FlashUntil = 0f;
                }
            }
        }

        private void DrawWeapon(Rendered model, CostaSession.Avatar avatar, float jumpPose = -1f, float compressao = 0f)
        {
            if (model.Weapon != avatar.equipped)
            {
                model.Weapon = avatar.equipped;
                model.Reload.Attach(null);
                model.ReloadProgress = -1;
                if (model.ActiveWeapon != null)
                {
                    model.ActiveWeapon.SetActive(false);
                    model.ActiveWeapon = null;
                }
                if (model.Weapon >= 0 && model.Weapon < HarborArsenal.WeaponNames.Length)
                {
                    EnsureWeaponTemplates();
                    int slot = model.Weapon == HarborArsenal.Knife ? 2 : HarborArsenal.IsHeavy(model.Weapon) ? 1 : 0;
                    if (model.WeaponIds[slot] != model.Weapon)
                    {
                        Object.Destroy(model.WeaponModels[slot]);
                        model.WeaponModels[slot] = Object.Instantiate(weapons[model.Weapon], model.Mount, false);
                        model.WeaponIds[slot] = model.Weapon;
                    }
                    model.ActiveWeapon = model.WeaponModels[slot];
                    model.ActiveWeapon.SetActive(true);
                    model.Reload.Attach(model.ActiveWeapon.transform, model.Weapon);
                }
            }

            bool knife = model.Weapon == HarborArsenal.Knife;
            model.AimPitch = Mathf.Lerp(model.AimPitch, avatar.aimPitch, 1 - Mathf.Exp(-Time.deltaTime * 17f));
            float rollPose = model.RollClock.Sample(Time.time);
            if (model.ActiveWeapon != null && model.ActiveWeapon.activeSelf != (rollPose < 0f))
                model.ActiveWeapon.SetActive(rollPose < 0f);
            if (model.Weapon >= 0 && rollPose < 0)
            {
                if (knife)
                {
                    float swing = Time.time < model.KnifeSwingUntil
                        ? 1 - (model.KnifeSwingUntil - Time.time) / HarborArsenal.KnifeSwingTime : -1;
                    model.Body.HoldKnife(avatar.running && jumpPose < 0, swing);
                }
                else
                    model.Body.HoldWeapon(avatar.aiming, model.AimPitch, HarborArsenal.IsHeavy(avatar.equipped));
            }
            model.Body.BraceLanding(rollPose < 0 ? compressao : 0f, model.Weapon < 0);
            var gesture = (HarborCharacter.Gesture)avatar.gesture;
            if (rollPose < 0 && (gesture == HarborCharacter.Gesture.Impact || !avatar.aiming && jumpPose < 0))
                model.Body.PlayGesture(gesture, avatar.gestureProgress, avatar.gestureTarget, avatar.impactStrength);
            if (avatar.reloadProgress >= 0 && model.Weapon >= 0 && !knife)
                model.ReloadProgress = model.ReloadProgress < 0 ? avatar.reloadProgress : Mathf.Min(
                    avatar.reloadProgress + .075f, Mathf.Max(avatar.reloadProgress, model.ReloadProgress +
                    Time.deltaTime / HarborArsenal.ShotRules(model.Weapon).reload));
            else
                model.ReloadProgress = -1;
            bool poseDeRecarga = rollPose < 0 && !avatar.sliding && model.Mount.gameObject.activeInHierarchy;
            if (!model.Reload.Apply(model.ReloadProgress, model.Body, model.Mount, effects, poseDeRecarga, poseDeRecarga))
                model.Mount.SetPositionAndRotation(model.Body.WeaponHand,
                    model.Body.Root.rotation * Quaternion.Euler(knife ? 20f : model.AimPitch, 0, 0));
            model.Flash.gameObject.SetActive(!CostaTvSettings.ReduzirClaroes && Time.time < model.FlashUntil);
        }

        private void PushSnapshot(Rendered model, CostaSession.Avatar avatar, float now, bool continuous)
        {
            if (!continuous || !model.HasSnapshot || now - model.LastSnapshotAt > MaxBufferedSeconds ||
                now < model.LastSnapshotAt || (avatar.pos - model.LastSnapshotPos).sqrMagnitude > 100f)
            {
                model.BufferCount = 0;
                model.BufferStart = 0;
                model.SnapshotVelocity = Vector3.zero;
                model.SnapshotYawVelocity = 0;
            }
            else if (now == model.LastSnapshotAt && model.BufferCount > 0)
            {
                // Durante pausa ou entrega em lote não inferir velocidade por 1 ms
                // nem conservar dois pontos com o mesmo carimbo.
                model.BufferCount--;
                model.SnapshotVelocity = Vector3.zero;
                model.SnapshotYawVelocity = 0;
            }
            else
            {
                float dt = Mathf.Max(0.001f, now - model.LastSnapshotAt);
                Vector3 vel = (avatar.pos - model.LastSnapshotPos) / dt;
                float maxSpeed = HarborArsenal.SprintSpeed(avatar.equipped) + 3f;
                vel = Vector3.ClampMagnitude(vel, maxSpeed);
                model.SnapshotVelocity = Vector3.Lerp(model.SnapshotVelocity, vel, 0.55f);
                float yawVelocity = Mathf.Clamp(
                    Mathf.DeltaAngle(model.LastSnapshotYaw, avatar.yaw) / dt, -720f, 720f);
                model.SnapshotYawVelocity = Mathf.Clamp(Mathf.Lerp(model.SnapshotYawVelocity,
                    yawVelocity, 0.55f), -720f, 720f);
            }

            if (model.BufferCount == model.Buffer.Length)
            {
                model.BufferStart = (model.BufferStart + 1) % model.Buffer.Length;
                model.BufferCount--;
            }
            int index = (model.BufferStart + model.BufferCount) % model.Buffer.Length;
            model.Buffer[index] = Rendered.Snapshot.Ler(avatar, now);
            model.BufferCount++;
            model.LastSnapshotPos = avatar.pos;
            model.LastSnapshotYaw = avatar.yaw;
            model.LastSnapshotAt = now;
            model.HasSnapshot = true;
            TrimBuffer(model, now);
        }

        private void TrimBuffer(Rendered model, float now)
        {
            while (model.BufferCount > 2 && now - model.Buffer[model.BufferStart].Time > MaxBufferedSeconds)
            {
                model.BufferStart = (model.BufferStart + 1) % model.Buffer.Length;
                model.BufferCount--;
            }
        }

        private void SampleBuffered(Rendered model, float now, out Vector3 position, out float yaw,
            out Rendered.Snapshot amostra)
        {
            if (model.BufferCount == 0)
            {
                amostra = Rendered.Snapshot.Ler(model.State, now);
                position = model.State.pos;
                yaw = model.State.yaw;
                return;
            }

            float renderTime = now - interpolationDelay;
            int newest = (model.BufferStart + model.BufferCount - 1) % model.Buffer.Length;
            Rendered.Snapshot last = model.Buffer[newest];

            if (model.BufferCount == 1 || renderTime <= model.Buffer[model.BufferStart].Time)
            {
                Rendered.Snapshot first = model.Buffer[model.BufferStart];
                amostra = first;
                position = first.Pos;
                yaw = first.Yaw;
                return;
            }

            for (int i = 0; i < model.BufferCount - 1; i++)
            {
                int aIndex = (model.BufferStart + i) % model.Buffer.Length;
                int bIndex = (model.BufferStart + i + 1) % model.Buffer.Length;
                Rendered.Snapshot a = model.Buffer[aIndex];
                Rendered.Snapshot b = model.Buffer[bIndex];
                if (renderTime > b.Time)
                    continue;
                float t = Mathf.InverseLerp(a.Time, b.Time, renderTime);
                amostra = t >= 1f ? b : a;
                amostra.Salto = CostaTravessia.Interpolar(a.Salto, b.Salto, t);
                amostra.Compressao = Mathf.Lerp(a.Compressao, b.Compressao, t);
                if (a.Travessia != CostaParkour.Move.None && a.Travessia == b.Travessia &&
                    a.FaseTravessia <= b.FaseTravessia)
                    amostra.FaseTravessia = Mathf.Lerp(a.FaseTravessia, b.FaseTravessia, t);
                position = Vector3.Lerp(a.Pos, b.Pos, t);
                yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t);
                return;
            }

            amostra = last;
            float extra = Mathf.Clamp(renderTime - last.Time, 0f, MaxExtrapolation);
            Vector3 extrapolated = last.Pos + model.SnapshotVelocity * extra;
            if (model.State != null)
            {
                float maxError = 1.35f + extra * 6f;
                Vector3 error = extrapolated - model.State.pos;
                if (error.sqrMagnitude > maxError * maxError)
                    extrapolated = model.State.pos + error.normalized * maxError;
            }
            position = extrapolated;
            float extrapolatedYaw = Mathf.Repeat(last.Yaw + model.SnapshotYawVelocity * extra, 360f);
            if (model.State != null)
            {
                float maxYawError = 45f + extra * 270f;
                float yawError = Mathf.DeltaAngle(model.State.yaw, extrapolatedYaw);
                if (Mathf.Abs(yawError) > maxYawError)
                    extrapolatedYaw = Mathf.Repeat(
                        model.State.yaw + Mathf.Sign(yawError) * maxYawError, 360f);
            }
            yaw = extrapolatedYaw;
        }

        private static void SyncVehicleMotion(Rendered model, CostaSession.Avatar avatar, CostaVehicle[] cars, bool force)
        {
            model.VehicleMotion.RegistrarBanco(avatar);
            if (avatar.doorTime <= 0 || avatar.doorCar < 0 || avatar.doorCar >= cars.Length)
            {
                if (force)
                    model.VehicleMotion.Clear();
                return;
            }
            // O mesmo snapshot pode ficar visível depois de o cronômetro visual
            // zerar. Uma revisão de porta já consumida não reinicia a animação.
            if ((avatar.doorSide == -1 || avatar.doorSide == 1) && cars[avatar.doorCar] != null &&
                model.DoorRevision.TryBegin(avatar.revision, avatar.doorTime))
                model.VehicleMotion.Begin(avatar, cars);
        }

        private static void ResetVisualState(Rendered model, CostaSession.Avatar avatar, float now)
        {
            model.Velocity = Vector3.zero;
            model.AimPitch = avatar.aimPitch;
            model.SnapshotTime = now;
            model.RollClock = default;
            model.DoorRevision = default;
            model.BlendStart = now;
            model.BlendDuration = 0;
            model.BlendPosition = avatar.pos;
            model.BlendRotation = Quaternion.Euler(0, avatar.yaw, 0);
            model.BufferCount = 0;
            model.BufferStart = 0;
            model.LastSnapshotPos = avatar.pos;
            model.LastSnapshotYaw = avatar.yaw;
            model.LastSnapshotAt = now;
            model.SnapshotVelocity = Vector3.zero;
            model.SnapshotYawVelocity = 0;
            model.HasSnapshot = false;
            model.WasVisible = false;
            model.Footfalls = default;
            model.SlideDustAt = 0;
            model.SaltoAnterior = -1f;
            model.WasTransitioning = false;
            model.NameWidth = 0;
            model.NameInPortuguese = false;
            model.State = null;
            model.Body.Root.SetPositionAndRotation(avatar.pos, Quaternion.Euler(0, avatar.yaw, 0));
        }

        private void EnsureWeaponTemplates()
        {
            if (weapons != null)
                return;
            weapons = new GameObject[HarborArsenal.WeaponNames.Length];
            shotClips = new AudioClip[weapons.Length];
            for (int i = 0; i < weapons.Length; i++)
            {
                GameObject template = new GameObject(HarborArsenal.WeaponNames[i]);
                template.transform.SetParent(root, false);
                template.SetActive(false);
                HarborArsenal.BuildModel(art, template.transform, i);
                weapons[i] = template;
                shotClips[i] = HarborArsenal.MakeShot(template.name, i);
            }
        }

        internal CostaSession.Avatar ArrestCandidate(Vector3 position)
        {
            CostaSession.Avatar closest = null;
            float range = 2.65f;
            foreach (Rendered model in models.Values)
            {
                CostaSession.Avatar other = model.State;
                if (other.police || other.vehicle >= 0 || other.doorTime > 0 || other.held > 0
                    || other.rollPose >= 0 || other.arrestProtected)
                    continue;
                float separation = Vector3.Distance(other.pos, position);
                if (separation >= range
                    || Physics.Linecast(position + Vector3.up * 0.87f, other.pos + Vector3.up * 0.87f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                range = separation;
                closest = other;
            }
            return closest;
        }

        internal void DrawNames(Camera camera)
        {
            if (nameTag == null)
            {
                nameTag = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold,
                    richText = false, clipping = TextClipping.Clip
                };
            }

            foreach (Rendered model in models.Values)
            {
                var state = model.State;
                if (!state.standing || state.crouched || state.vehicle >= 0 || !InView(model.Body.Root.position))
                    continue;
                Vector3 head = model.Body.Head.position;
                if ((head - camera.transform.position).sqrMagnitude > 72 * 72
                    || Physics.Linecast(camera.transform.position, head, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                    continue;
                Vector3 view = camera.WorldToViewportPoint(head + Vector3.up * 0.36f);
                if (view.z <= 0 || view.x < 0.04f || view.x > 0.96f || view.y < 0.06f || view.y > 0.94f)
                    continue;

                bool inPortuguese = Portuguese;
                if (model.NameWidth <= 0 || model.NameInPortuguese != inPortuguese)
                {
                    model.NameInPortuguese = inPortuguese;
                    model.Name.text = state.police ? L("[POLICE] ", "[POLÍCIA] ") + state.name : state.name;
                    model.NameWidth = Mathf.Max(63, nameTag.CalcSize(model.Name).x + 14);
                }
                float width = model.NameWidth;
                Rect rect = new(view.x * Screen.width - width / 2, (1 - view.y) * Screen.height - 12, width, 22);
                Color before = GUI.color;
                GUI.color = new Color(0.055f, 0.075f, 0.083f, 0.86f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = before;
                nameTag.normal.textColor = state.police ? new Color(0.57f, 0.79f, 1f) : Color.white;
                GUI.Label(rect, model.Name, nameTag);
            }
        }

        internal void ReduzirReserva()
        {
            float agora = Time.unscaledTime;
            if (parked.Count <= 2 || agora < proximaLiberacao) return;
            proximaLiberacao = agora + .35f;
            Release(parked.Pop());
        }

        internal void Clear()
        {
            foreach (Rendered model in models.Values)
                Park(model);
            models.Clear();
        }

        internal void Dispose()
        {
            Clear();
            while (parked.Count > 0)
                Release(parked.Pop());
            if (weapons == null)
                return;
            foreach (GameObject weapon in weapons)
                Object.Destroy(weapon);
            foreach (AudioClip shot in shotClips)
                HarborArsenal.ReleaseShot(shot);
        }

        private void Park(Rendered model)
        {
            model.VehicleMotion.Clear();
            model.Reload.Attach(null);
            if (model.ActiveWeapon != null)
                model.ActiveWeapon.SetActive(false);
            model.ActiveWeapon = null;
            model.Weapon = -1;
            model.ReloadProgress = -1;
            model.Flash.gameObject.SetActive(false);
            model.FlashUntil = model.KnifeSwingUntil = 0;
            model.WasTransitioning = false;
            model.Velocity = Vector3.zero;
            model.AimPitch = 0;
            model.SnapshotTime = 0;
            model.RollClock = default;
            model.DoorRevision = default;
            model.BlendStart = 0;
            model.BlendDuration = 0;
            model.BlendPosition = Vector3.zero;
            model.BlendRotation = Quaternion.identity;
            model.BufferCount = 0;
            model.BufferStart = 0;
            model.LastSnapshotPos = Vector3.zero;
            model.LastSnapshotYaw = 0;
            model.LastSnapshotAt = 0;
            model.SnapshotVelocity = Vector3.zero;
            model.SnapshotYawVelocity = 0;
            model.HasSnapshot = false;
            model.WasVisible = false;
            model.SlideDustAt = 0;
            model.SaltoAnterior = -1f;
            model.Footfalls = default;
            model.LastShot = 0;
            model.NameWidth = 0;
            model.NameInPortuguese = false;
            model.Body.Root.gameObject.SetActive(false);
            model.State = null;
            if (parked.Count >= limiteInativo) Release(model);
            else parked.Push(model);
        }

        private void Release(Rendered model)
        {
            modelosLiberados++;
            model.VehicleMotion.Clear();
            model.Body.Release();
            foreach (Mesh mesh in model.UniformMeshes)
                art.ReleaseModel(mesh);
            Object.Destroy(model.Body.Root.gameObject);
        }
    }
}
