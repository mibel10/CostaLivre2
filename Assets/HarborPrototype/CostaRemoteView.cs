using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaRemoteView
    {
        private sealed class Rendered
        {
            internal readonly CostaTrilhaRemota Trilha = new();
            internal float RoloAnterior = -1f;
            internal Vector3 Velocity;
            internal float AimPitch;
            internal HarborCharacter Body;
            internal CostaLook Look;
            internal GameObject Pack;
            internal Mesh[] UniformMeshes;
            internal Transform Mount;
            internal LineRenderer Cabo;
            internal TrailRenderer Rastro;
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
            internal CostaRemoteRollClock RollClock;
            internal CostaDoorRevision DoorRevision;
            internal Vector3 BlendPosition;
            internal Quaternion BlendRotation;
            internal float BlendStart;
            internal float BlendDuration;
            internal bool WasVisible;
            internal int VistoNaAtualizacao;
            internal float SlideDustAt;
            internal float SaltoAnterior = -1f;
            internal bool WasTransitioning;
            internal GUIContent Name = new();
            internal GUIContent Identity = new();
            internal bool NameInPortuguese;
            internal float NameWidth;
            internal readonly GameObject[] WeaponModels = new GameObject[3];
            internal readonly int[] WeaponIds = { -1, -1, -1 };
            internal GameObject ActiveWeapon;
            internal CostaClimaVisual.ValorVisual<bool> MochilaAtiva, SuporteAtivo, ClaraoAtivo;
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

        internal static CostaVehicle CarroVisual(CostaVehicle[] carros,int indice) =>
            carros!=null && (uint)indice<(uint)carros.Length ? carros[indice] : null;

        internal static bool ClaraoTemPrazo(float agora,float ate,bool reduzir) =>
            !reduzir&&float.IsFinite(agora)&&float.IsFinite(ate)&&agora<ate;

        internal void Refresh(CostaSession session, CostaVehicle[] cars, Camera camera)
        {
            cars ??= System.Array.Empty<CostaVehicle>();
            double instante = Time.unscaledTimeAsDouble;
            float now = (float)instante;
            atualizacao++;
            float delta = Time.unscaledDeltaTime;
            interpolationDelay = Mathf.MoveTowards(interpolationDelay, session.AtrasoVisualRemoto, .10f * delta);
            // A câmera fica estável neste laço, mas pode mudar antes do desenho dos nomes.
            Vector3? posicaoDaCamera = null;
            bool planosProntos = false;
            float dt = Mathf.Max(.001f, delta);
            float? misturaDeVelocidade = null;
            foreach (CostaSession.Avatar avatar in session.Players)
            {
                if (avatar.id == session.Local.id || !avatar.playing)
                    continue;
                if (!planosProntos)
                {
                    GeometryUtility.CalculateFrustumPlanes(camera, viewPlanes);
                    planosProntos = true;
                }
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
                    ResetVisualState(model, avatar, now);
                    model.LastShot = avatar.shotNumber;
                    models.Add(avatar.id, model);
                }
                model.VistoNaAtualizacao = atualizacao;
                CostaSession.Avatar previous = model.State;
                bool continuous = previous == avatar || model.Trilha.Receber(previous, avatar, instante);
                if (!continuous)
                {
                    LimparImpulsos(model);
                    model.FlashUntil=model.KnifeSwingUntil=0f;
                    DefinirClarao(model,false);
                    model.ReloadConfirmed.Sincronizar(avatar.reloadNumber);
                    model.Reload.Interromper();
                    model.ReloadProgress = -1f;
                    SyncVehicleMotion(model, avatar, cars, force: true);
                    model.Footfalls = default;
                    model.SaltoAnterior = model.RoloAnterior = -1f;
                    model.RollClock = default;
                    model.Body.ClearFootContacts();
                    model.Velocity = Vector3.zero;
                    model.AimPitch = avatar.aimPitch;
                }
                else if (avatar.doorTime > 0)
                    SyncVehicleMotion(model, avatar, cars, force: false);
                if (previous != avatar)
                {
                    if (previous == null || previous.name != avatar.name || previous.police != avatar.police || previous.visualSlot != avatar.visualSlot)
                        model.NameWidth = 0;
                    if (!continuous)
                    {
                        model.BlendPosition = avatar.pos;
                        model.BlendRotation = Quaternion.Euler(0, avatar.yaw, 0);
                        model.BlendStart = now;
                        model.BlendDuration = 0;
                    }
                }
                model.State = avatar;
                // Alguns estados não chegam a DrawWeapon (assento, parkour,
                // fora da câmera). O efeito expirado deve terminar mesmo assim.
                if(!ClaraoTemPrazo(Time.time,model.FlashUntil,CostaTvSettings.ReduzirClaroes))
                    DefinirClarao(model,false);
                CostaVehicle carroRemoto=CarroVisual(cars,avatar.vehicle);
                bool carroDisponivel=carroRemoto?.Root!=null;
                Vector3 ouvinte = posicaoDaCamera ??= camera.transform.position;
                if (model.ReloadConfirmed.Receber(avatar.reloadNumber))
                {
                    model.ReloadProgress = -1f;
                    model.Reload.Interromper();
                    Vector3 fonte = avatar.pos + Vector3.up * 1.16f;
                    if (avatar.reloadedWeapon == avatar.equipped && avatar.reloadedWeapon >= 0 &&
                        avatar.reloadedWeapon < HarborArsenal.Knife &&
                        (fonte - ouvinte).sqrMagnitude < 32f * 32f)
                        effects.PlayAt(CostaEffects.Cue.ReloadDone, fonte, .46f);
                }
                model.Look.AplicarOnline(avatar.visualSlot, avatar.id, avatar.outfit, avatar.police, avatar.fashion);
                bool mochila=(avatar.carryingLoot || avatar.bolsaPreenchimento > 0.01f) && !avatar.police && (avatar.vehicle < 0 ||
                    carroDisponivel && carroRemoto.IsBike);
                if(model.MochilaAtiva.Mudou(mochila))model.Pack.SetActive(mochila);
                const float doorAudioRange = 31f;
                bool nearbyDoor = (avatar.doorCenter - ouvinte).sqrMagnitude < doorAudioRange * doorAudioRange;
                bool transitioning = model.VehicleMotion.Sample(model.Body, nearbyDoor ? effects : null);
                if (model.WasTransitioning && !transitioning)
                {
                    model.BlendPosition = model.Body.Root.position;
                    model.BlendRotation = model.Body.Root.rotation;
                    model.BlendStart = now;
                    model.BlendDuration = .075f;
                }
                model.WasTransitioning = transitioning;
                bool suporte=!transitioning && avatar.vehicle < 0 && avatar.seat < 0;
                if(model.SuporteAtivo.Mudou(suporte))model.Mount.gameObject.SetActive(suporte);
                if (transitioning)
                {
                    model.WasVisible = InView(model.Body.Root.position);
                    continue;
                }
                bool veiculoAtivo = carroDisponivel && carroRemoto.Root.gameObject.activeInHierarchy;
                bool bike = veiculoAtivo && carroRemoto.IsBike;
                bool openPassenger = veiculoAtivo && !bike && avatar.seatIndex >= 2;
                GameObject corpo = model.Body.Root.gameObject;
                bool ativo = corpo.activeSelf;
                bool cabine = false;
                if (veiculoAtivo && !bike && avatar.seatIndex is 0 or 1)
                {
                    float alcance = Application.isMobilePlatform ? 18f : 29f;
                    if (ativo) alcance += 4f;
                    cabine = (carroRemoto.Root.position - ouvinte).sqrMagnitude < alcance * alcance;
                }
                bool mostrar = avatar.vehicle < 0 || bike || openPassenger || cabine;
                if (ativo != mostrar) corpo.SetActive(mostrar);
                if(avatar.vehicle>=0&&!carroDisponivel)model.WasVisible=false;

                if (carroDisponivel)
                {
                    CostaVehicle car = carroRemoto;
                    PlayShot(model, avatar, ouvinte);
                    if (bike)
                    {
                        // O veículo já foi interpolado. Um segundo filtro deixava
                        // o piloto para trás em curvas e após retornar à relevância.
                        var poseDaMoto=car.PoseOcupanteDaMoto(avatar.seatIndex);
                        model.Body.Root.SetPositionAndRotation(poseDaMoto.Posicao,poseDaMoto.Rotacao);
                        bool inView = InView(model.Body.Root.position);
                        model.WasVisible = inView;
                        if (inView)
                        {
                            if (avatar.seatIndex == 0) model.Body.PosaAoVolante(car); else model.Body.Ride();
                        }
                    }
                    else if (openPassenger)
                    {
                        Vector3 target = car.RaizOcupante(avatar.seatIndex);
                        Quaternion rot = Quaternion.Euler(0, avatar.yaw, 0);
                        float t = 1f - Mathf.Exp(-Time.deltaTime * 14f);
                        model.Body.Root.SetPositionAndRotation(target,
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
                    var amostra = model.Trilha.Apresentar(instante, interpolationDelay);
                    model.RollClock.Observe(amostra.Rolo, now, !continuous);
                    float? poseDeRolo = null;
                    Vector3 position = amostra.Pos;
                    Quaternion rotation = Quaternion.Euler(0, amostra.Rumo, 0);
                    if (now < model.BlendStart + model.BlendDuration &&
                        (position - model.BlendPosition).sqrMagnitude < 2.25f)
                    {
                        float fase = Mathf.SmoothStep(0f, 1f, (now - model.BlendStart) / model.BlendDuration);
                        position = Vector3.Lerp(model.BlendPosition, position, fase);
                        rotation = Quaternion.Slerp(model.BlendRotation, rotation, fase);
                    }
                    float jumpPose = amostra.Salto;
                    body.SetPositionAndRotation(position, rotation);
                    PlayShot(model, avatar, ouvinte);
                    Vector3 frameMovement = position - before;
                    float metros = continuous ? new Vector2(frameMovement.x, frameMovement.z).magnitude : 0f;
                    float velocidade = metros / dt;
                    float distancia2 = (position - ouvinte).sqrMagnitude;
                    bool audivel = continuous && distancia2 < 17f * 17f;
                    bool onGround = continuous && jumpPose < 0 && (poseDeRolo ??= model.RollClock.Sample(now)) < 0f &&
                        amostra.Deslize < 0f && avatar.seat < 0 && amostra.Travessia == CostaParkour.Move.None;
                    model.Footfalls.Update(audivel ? effects : null, body, metros,
                        onGround && amostra.Andando, amostra.Correndo, amostra.Agachado, velocidade);
                    if (audivel)
                    {
                        if (model.SaltoAnterior is >= 0f and < CostaTravessia.Contato && jumpPose >= CostaTravessia.Contato)
                            effects.PlayAt(CostaEffects.Cue.Land, position + Vector3.up * .20f, .26f);
                        if (model.RoloAnterior < 0 && amostra.Rolo >= 0)
                            effects.PlayAt(CostaEffects.Cue.Roll, position + Vector3.up * .24f, .28f);
                        if (amostra.Deslize >= 0f && frameMovement.sqrMagnitude > .0001f && now >= model.SlideDustAt)
                        {
                            model.SlideDustAt = now + .09f;
                            effects.SlideDust(position, body.forward, 1f - amostra.Deslize);
                        }
                    }
                    if (model.SaltoAnterior < 0f && jumpPose >= 0f) model.Body.ClearFootContacts();
                    model.SaltoAnterior = jumpPose;
                    model.RoloAnterior = amostra.Rolo;
                    frameMovement.y = 0;
                    Vector3 oldVelocity = model.Velocity;
                    float maxMeasured = HarborArsenal.SprintSpeed(avatar.equipped) + 0.75f;
                    Vector3 measured = continuous ? Vector3.ClampMagnitude(frameMovement / dt, maxMeasured) : Vector3.zero;
                    model.Velocity = Vector3.Lerp(oldVelocity, measured, misturaDeVelocidade ??= 1 - Mathf.Exp(-dt * 10f));
                    bool inView = InView(position);
                    bool snap = !continuous || !model.WasVisible;
                    model.WasVisible = inView;
                    if (!inView)
                    {
                        if (model.Cabo != null && model.Cabo.enabled || model.Rastro != null && model.Rastro.emitting)
                            LimparImpulsos(model);
                        continue;
                    }
                    if (avatar.seat >= 0)
                    {
                        model.Body.Sit();
                        continue;
                    }
                    Vector3 mao = model.Body.Root.position + Vector3.up * CostaGrapple.Altura;
                    if (amostra.Travessia == CostaParkour.Move.Grapple)
                        CostaGrapple.MostrarCabo(ref model.Cabo, model.Body.Root, mao, amostra.PontoTravessia);
                    else if (model.Cabo != null) model.Cabo.enabled = false;
                    CostaGrapple.MostrarRastro(ref model.Rastro, model.Body.Root, mao, amostra.Travessia == CostaParkour.Move.Dash);
                    if (amostra.Travessia is CostaParkour.Move.Mantle or CostaParkour.Move.WallRun or CostaParkour.Move.WallClimb &&
                        amostra.Deslize < 0f && (poseDeRolo ??= model.RollClock.Sample(now)) < 0f)
                    {
                        model.ActiveWeapon?.SetActive(false);
                        model.Body.PoseParkour(amostra.Travessia, amostra.PontoTravessia, amostra.FaseTravessia, snap);
                        continue;
                    }
                    if (avatar.ejetado)
                    {
                        model.ActiveWeapon?.SetActive(false);
                        model.Body.Animate(HarborCharacter.Motion.Jump, progress: avatar.jumpPose);
                        model.Body.Root.rotation = Quaternion.Euler(180f * avatar.jumpPose, avatar.yaw, 28f * avatar.jumpPose);
                        continue;
                    }
                    if (CostaParkour.Impulso(amostra.Travessia))
                    {
                        model.ActiveWeapon?.SetActive(amostra.Travessia == CostaParkour.Move.Dive);
                        model.Body.Animate(HarborCharacter.Motion.Jump, progress: amostra.FaseTravessia);
                        if (amostra.Travessia == CostaParkour.Move.Dive)
                            model.Body.HoldWeapon(avatar.aiming, avatar.aimPitch, false);
                        continue;
                    }
                    if (amostra.Deslize >= 0f)
                    {
                        model.ActiveWeapon?.SetActive(false);
                        model.Body.PoseSlide(amostra.Deslize);
                        continue;
                    }
                    float rollPose = poseDeRolo ??= model.RollClock.Sample(now);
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
                        float gait = HarborArsenal.GaitSpeed(avatar.equipped, amostra.Correndo, avatar.aiming, amostra.Agachado);
                        float maxSpeed = amostra.Correndo
                            ? HarborArsenal.SprintSpeed(avatar.equipped)
                            : HarborArsenal.WalkSpeed(avatar.equipped, avatar.aiming);
                        float pace = Mathf.Clamp(new Vector2(model.Velocity.x, model.Velocity.z).magnitude / Mathf.Max(0.1f, maxSpeed), 0.28f, 1f);
                        model.Body.PassoRemoto(amostra.Andando, amostra.Correndo, amostra.Agachado,
                            metros, velocidade, gait * pace, snap, model.Footfalls.Ciclo);
                    }
                    float compressao = CostaTravessia.CompressaoRemota(jumpPose, amostra.Compressao);
                    bool grounded = jumpPose < 0 || jumpPose >= CostaTravessia.Contato;
                    grounded = grounded && rollPose < 0;
                    if (grounded)
                        model.Body.DirectionalGait(model.Velocity, HarborArsenal.SprintSpeed(avatar.equipped), 0f, 0f);
                    if (rollPose < 0)
                    {
                        model.Body.BodyMotion(model.Velocity, (model.Velocity - oldVelocity) / dt,
                            grounded, amostra.Agachado, compressao, 0, reposicionar: snap);
                        model.Body.AplicarPosturaBaixa(grounded);
                    }
                    if (grounded && distancia2 < 26f * 26f)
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
            using var listaDeFiltros = ListPool<MeshFilter>.Get(out var filtros);
            using var listaDeMalhas = ListPool<Mesh>.Get(out var malhas);
            body.Root.GetComponentsInChildren(true, filtros);
            foreach (var filtro in filtros)
                if (filtro.name is "Front vest" or "Back vest")
                    malhas.Add(filtro.sharedMesh);
            model.UniformMeshes = malhas.ToArray();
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
                        model.Body.BatidaDaAcao(avatar.shotWeapon);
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
            float rollPose = model.RollClock.Sample(Time.unscaledTime);
            if (model.ActiveWeapon != null && model.ActiveWeapon.activeSelf != (rollPose < 0f))
                model.ActiveWeapon.SetActive(rollPose < 0f);
            if (rollPose < 0f)
            {
                float swing = knife && Time.time < model.KnifeSwingUntil
                    ? 1f - (model.KnifeSwingUntil - Time.time) / HarborArsenal.KnifeSwingTime : -1f;
                model.Body.PoseDeAcao(model.Weapon, avatar.aiming, model.AimPitch,
                    avatar.running && jumpPose < 0f, swing);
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
            DefinirClarao(model,ClaraoTemPrazo(Time.time,model.FlashUntil,CostaTvSettings.ReduzirClaroes));
        }

        private static void DefinirClarao(Rendered model,bool ativo)
        {
            if(model.ClaraoAtivo.Mudou(ativo))model.Flash.gameObject.SetActive(ativo);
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
            if ((avatar.doorSide == -1 || avatar.doorSide == 1) && cars[avatar.doorCar]?.Root != null &&
                model.DoorRevision.TryBegin(avatar.revision, avatar.doorTime))
                model.VehicleMotion.Begin(avatar, cars);
        }

        private static void ResetVisualState(Rendered model, CostaSession.Avatar avatar, float now)
        {
            model.Velocity = Vector3.zero;
            model.AimPitch = avatar.aimPitch;
            model.RollClock = default;
            model.DoorRevision = default;
            model.BlendStart = now;
            model.BlendDuration = 0;
            model.BlendPosition = avatar.pos;
            model.BlendRotation = Quaternion.Euler(0, avatar.yaw, 0);
            model.Trilha.Limpar();
            model.RoloAnterior = -1f;
            model.WasVisible = false;
            model.Footfalls = default;
            model.SlideDustAt = 0;
            model.SaltoAnterior = -1f;
            model.WasTransitioning = false;
            model.NameWidth = 0;
            model.NameInPortuguese = false;
            model.State = null;
            // O pool pode entregar a hierarquia a outro jogador. Reaplicar
            // o primeiro estado de cada filho à nova identidade.
            model.MochilaAtiva.Invalidar();
            model.SuporteAtivo.Invalidar();
            model.ClaraoAtivo.Invalidar();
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
                if (other==null || other.police || other.vehicle >= 0 || other.doorTime > 0 || other.held > 0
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
            if(camera==null)return;
            if (nameTag == null)
            {
                nameTag = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold,
                    richText = false, clipping = TextClipping.Clip
                };
            }

            Vector3? posicaoDaCamera = null;
            int larguraTela=Screen.width,alturaTela=Screen.height;
            float larguraMaxima=larguraTela*.78f,esquerdaUtil=larguraTela*.04f,direitaUtil=larguraTela*.96f;
            bool inPortuguese=Portuguese;
            foreach (Rendered model in models.Values)
            {
                var state = model.State;
                if (state==null || !state.standing || state.crouched || state.vehicle >= 0 || !InView(model.Body.Root.position))
                    continue;
                Vector3 head = model.Body.Head.position;
                Vector3 origem = posicaoDaCamera ??= camera.transform.position;
                if ((head - origem).sqrMagnitude > 72 * 72)
                    continue;
                Vector3 view = camera.WorldToViewportPoint(head + Vector3.up * 0.36f);
                if (view.z <= 0 || view.x < 0.04f || view.x > 0.96f || view.y < 0.06f || view.y > 0.94f)
                    continue;
                if (Physics.Linecast(origem, head, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;

                if (model.NameWidth <= 0 || model.NameInPortuguese != inPortuguese)
                {
                    model.NameInPortuguese = inPortuguese;
                    model.Name.text = state.police ? L("[POLICE] ", "[POLÍCIA] ") + state.name : state.name;
                    model.Identity.text = state.visualSlot > 0 ? $"#{state.visualSlot:00}" : "";
                    model.NameWidth = Mathf.Max(63, nameTag.CalcSize(model.Name).x + 14);
                }
                float chipWidth = model.Identity.text.Length == 0 ? 0f : 36f;
                float width=Mathf.Min(model.NameWidth+chipWidth,larguraMaxima);
                if(width<60f)continue;
                float left=Mathf.Clamp(view.x*larguraTela-width*.5f,esquerdaUtil,direitaUtil-width);
                Rect rect=new(left,(1-view.y)*alturaTela-12,width,22);
                Color before = GUI.color;
                GUI.color = new Color(0.055f, 0.075f, 0.083f, 0.92f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                if (chipWidth > 0)
                {
                    Rect chip = new(rect.x + 2f, rect.y + 2f, chipWidth - 4f, rect.height - 4f);
                    GUI.color = new Color(.85f, .91f, .94f);
                    GUI.DrawTexture(chip, Texture2D.whiteTexture);
                    GUI.color = before;
                    nameTag.normal.textColor = Color.black;
                    GUI.Label(chip, model.Identity, nameTag);
                }
                GUI.color = before;
                rect.xMin += chipWidth;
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
            interpolationDelay = .12f;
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

        // Os efeitos usam coordenadas de mundo; não podem atravessar uma correção
        // do host, um embarque ou a troca de dono do modelo reaproveitado.
        private static void LimparImpulsos(Rendered model)
        {
            if (model.Cabo != null) model.Cabo.enabled = false;
            if (model.Rastro == null) return;
            model.Rastro.emitting = false;
            model.Rastro.Clear();
        }

        private void Park(Rendered model)
        {
            LimparImpulsos(model);
            model.VehicleMotion.Clear();
            model.Reload.Attach(null);
            if (model.ActiveWeapon != null)
                model.ActiveWeapon.SetActive(false);
            model.ActiveWeapon = null;
            model.Weapon = -1;
            model.ReloadProgress = -1;
            DefinirClarao(model,false);
            model.FlashUntil = model.KnifeSwingUntil = 0;
            model.WasTransitioning = false;
            model.Velocity = Vector3.zero;
            model.AimPitch = 0;
            model.RollClock = default;
            model.DoorRevision = default;
            model.BlendStart = 0;
            model.BlendDuration = 0;
            model.BlendPosition = Vector3.zero;
            model.BlendRotation = Quaternion.identity;
            model.Trilha.Limpar();
            model.RoloAnterior = -1f;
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
