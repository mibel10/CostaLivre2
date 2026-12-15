using UnityEngine;

namespace CostaLivre
{
    // The logical player and vehicle are already at the host-approved destinations.
    // Only the rendered body and the decorative door use this intermediate path.
    internal sealed class CostaVehicleMotion
    {
        internal const float Retirada = 1.7f, Quebra = .59f;
        private float retiradaAnterior;
        private bool retirando;
        internal const float EnterTime = 1.10f;
        internal const float ExitTime = 0.58f;
        private const float EntryReach = .30f, EntryGrip = CostaCoreografiaVeicular.Puxar, EntryOpen = CostaCoreografiaVeicular.Abertura, EntryClose = .86f;
        private const float ExitGrip = .09f, ExitOpen = .32f, ExitClose = .64f;

        internal static float HandContact(bool enter, float progress) => enter
            ? Ease(Mathf.InverseLerp(EntryReach, EntryGrip, progress)) *
                (1f - Ease(Mathf.InverseLerp(EntryOpen - .04f, .74f, progress)))
            : Ease(Mathf.InverseLerp(0f, ExitGrip, progress)) *
                (1f - Ease(Mathf.InverseLerp(ExitOpen + .03f, ExitClose, progress)));

        private static float DoorOpening(bool enter, float progress) => enter
            ? Ease(Mathf.InverseLerp(EntryGrip, EntryOpen, progress)) *
                (1f - Ease(Mathf.InverseLerp(EntryClose, .99f, progress)))
            : Ease(Mathf.InverseLerp(ExitGrip, ExitOpen, progress)) *
                (1f - Ease(Mathf.InverseLerp(ExitClose, .98f, progress)));

        private CostaVehicle vehicle;
        private bool entering;
        private int side;
        private int seat, rememberedCar = -1, rememberedPlayer, rememberedSeat;
        private Vector3 exitSeat;
        private Quaternion exitHeading;
        private Vector3 start;
        private Vector3 step;
        private Vector3 center;
        private Quaternion heading;
        private float endsAt;
        private float previousProgress;

        internal bool Active => vehicle != null;
        internal bool Entering => entering;
        internal CostaVehicle Vehicle => vehicle;
        internal float Progress => previousProgress;
        internal Vector3 Start => start;
        internal Vector3 CentroDaPorta => center;
        internal int LadoDaPorta => side;

        internal void Begin(CostaVehicle target, bool enter, int doorSide, Vector3 transitionStart,
            Vector3 stand, Vector3 vehicleCenter, float yaw, float secondsLeft, int banco = 0)
        {
            vehicle = target;
            entering = enter;
            retirando = enter && target?.RetiradoDoFluxo == true && secondsLeft > EnterTime;
            retiradaAnterior = Mathf.Max(0f, Retirada + EnterTime - secondsLeft);
            side = doorSide;
            seat = banco;
            if (!enter && target != null) CaptureExit();
            start = transitionStart;
            step = stand;
            center = vehicleCenter;
            heading = Quaternion.Euler(0, yaw, 0);
            endsAt = Time.realtimeSinceStartup + secondsLeft;
            previousProgress = Mathf.Clamp01(1f - secondsLeft / (entering ? EnterTime : ExitTime));
        }

        // Quando chega a mensagem de saída, a sessão já liberou o lugar.
        // Guardamos apenas o último lugar confirmado, nunca inferimos pelo lado da porta.
        internal void RegistrarBanco(CostaSession.Avatar avatar)
        {
            if (avatar.vehicle < 0 && avatar.doorTime > 0f) return;
            rememberedPlayer = avatar.id;
            rememberedCar = avatar.vehicle;
            rememberedSeat = avatar.seatIndex;
        }

        private Quaternion OrientacaoDoBanco => vehicle.IsBike
            ? vehicle.Root.rotation * Quaternion.Euler(11f, 0f, vehicle.RiderLean)
            : seat >= 2 ? vehicle.Root.rotation : vehicle.RotacaoCabine;

        private void CaptureExit()
        {
            // Depois do desembarque o carro pode seguir viagem. Não arrastar
            // quem saiu atrás dele nem mover a posição aprovada pelo host.
            exitSeat = vehicle.RaizOcupante(seat);
            exitHeading = OrientacaoDoBanco;
        }

        internal void Begin(CostaSession.Avatar avatar, CostaVehicle[] cars)
        {
            Clear();
            RegistrarBanco(avatar);
            if (avatar.doorTime > 0 && avatar.doorCar >= 0 && avatar.doorCar < cars.Length
                && (avatar.doorSide == -1 || avatar.doorSide == 1))
            {
                Begin(cars[avatar.doorCar], avatar.vehicle >= 0, avatar.doorSide, avatar.doorStart,
                    avatar.doorStep, avatar.doorCenter, avatar.doorYaw, avatar.doorTime);
                if (!Active) return;
                int place = entering ? avatar.seatIndex : rememberedPlayer == avatar.id &&
                    rememberedCar == avatar.doorCar ? rememberedSeat : 0;
                seat = Mathf.Clamp(place, 0, vehicle.SeatCount - 1);
                if (!entering) CaptureExit();
            }
        }

        internal bool Sample(HarborCharacter body, CostaEffects effects = null, bool exibirCorpo = true, float? tempoRestante = null)
        {
            if (!Active)
                return false;
            float remaining = tempoRestante ?? (endsAt - Time.realtimeSinceStartup);
            if (retirando)
            {
                float decorrido = Retirada + EnterTime - remaining;
                if (effects != null && retiradaAnterior < .9f && decorrido >= .9f)
                    effects.PlayAt(CostaEffects.Cue.DoorOpen, step, .55f);
                if (effects != null && retiradaAnterior < Retirada && decorrido >= Retirada)
                    effects.PlayAt(CostaEffects.Cue.Land, step, .4f);
                retiradaAnterior = decorrido;
            }
            if (retirando && remaining > EnterTime)
            {
                float t = Retirada + EnterTime - remaining;
                var raiz = vehicle.Root;
                if (exibirCorpo) body.Root.gameObject.SetActive(true);
                body.Root.SetPositionAndRotation(Vector3.Lerp(start, step, Mathf.Clamp01(t / .4f)),
                    Quaternion.LookRotation(raiz.right));
                body.Animate(t < .4f ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
                Vector3 janela = raiz.TransformPoint(-.93f, 1.13f, 0);
                if (t < .82f) body.PlayGesture(HarborCharacter.Gesture.Reach, Mathf.InverseLerp(.35f, .82f, t), janela);
                else body.PlayGesture(HarborCharacter.Gesture.OpenDoor, Mathf.InverseLerp(.82f, 1.65f, t),
                    vehicle.DoorHandle(side) ?? janela);
                vehicle.PoseDoor(side, Mathf.InverseLerp(.87f, 1.21f, t));
                return true;
            }
            float progress = Mathf.Clamp01(1f - remaining / (entering ? EnterTime : ExitTime));
            if (effects != null)
                PlayCues(effects, progress);
            previousProgress = progress;
            if (remaining <= 0)
            {
                Clear();
                return false;
            }

            Vector3 right = heading * Vector3.right * side;
            Vector3 target = entering ? vehicle.RaizOcupante(seat) : exitSeat;
            Quaternion seatedRotation = entering ? OrientacaoDoBanco : exitHeading;
            float approach = entering ? Ease(progress / .35f) : 1f;
            // A aproximação permanece sobre o segmento que TryBoard já validou.
            Vector3 planted = retirando ? step : Vector3.Lerp(start, step, approach);
            // Espere a abertura antes de atravessar a soleira, inclusive na saída.
            var pose = CostaCoreografiaVeicular.Entrar(progress, vehicle.IsBike, retirando);
            float slip = entering ? pose.Banco : 1f - Ease(Mathf.InverseLerp(.12f, .82f, progress));
            Vector3 bodyPosition = Percurso(planted, target, center, right, slip, vehicle.IsBike, vehicle.CabineBaixa);
            Quaternion towardDoor = Quaternion.LookRotation(entering ? -right : right);
            Quaternion rotation = Quaternion.Slerp(towardDoor, seatedRotation, entering ? pose.Giro : slip);
            if (!retirando && entering && approach < 1f && (step - start).sqrMagnitude > 0.03f)
            {
                Vector3 travel = step - start;
                travel.y = 0;
                if (travel.sqrMagnitude > 0.01f)
                    rotation = Quaternion.Slerp(Quaternion.LookRotation(travel), towardDoor, approach);
            }

            bool encaixado = entering ? progress >= .95f : slip >= .999f;
            if (exibirCorpo) body.Root.gameObject.SetActive(true);
            if (encaixado) bodyPosition = target;
            body.Root.SetPositionAndRotation(bodyPosition, rotation);
            float door = entering ? pose.Porta : DoorOpening(false, progress);
            vehicle.PoseDoor(side, door);
            if (entering && !encaixado)
                body.CruzarPorta(progress, side, seat, vehicle, pose, step, towardDoor, target,
                    seatedRotation, retirando ? 0f : Vector3.Distance(start, step));
            else if (!encaixado)
                body.VehiclePose(entering, progress, slip, side, vehicle.IsBike, vehicle.DoorHandle(side),
                    vehicle.CabineBaixa, entering ? Vector3.Distance(start, step) : 0f);
            else if (seat == 0) body.PosaAoVolante(vehicle);
            else if (vehicle.IsBike) body.Ride();
            else if (seat == 1) body.Passageiro(vehicle);
            else body.Animate(HarborCharacter.Motion.Idle);
            return true;
        }

        private static Vector3 Percurso(Vector3 planted, Vector3 target, Vector3 center,
            Vector3 right, float slip, bool moto, bool baixo)
        {
            Vector3 bodyPosition = planted;
            if (slip > 0f)
            {
                // O arco pelo vão da porta, em vez da diagonal até o banco, evita
                // atravessar a lateral da Kombi ou a coluna do banco oposto.
                Vector3 sill = center + right * .82f;
                sill.y = Mathf.Lerp(planted.y, target.y, .36f);
                float fold = 4f * slip * (1f - slip);
                if (moto)
                    bodyPosition = Vector3.Lerp(planted, target, slip) + Vector3.up * (.22f * fold);
                else
                {
                    bodyPosition = Vector3.Lerp(Vector3.Lerp(planted, sill, slip),
                        Vector3.Lerp(sill, target, slip), slip);
                    bodyPosition.y -= fold * (baixo ? .09f : .055f);
                }
            }
            return bodyPosition;
        }

        private void PlayCues(CostaEffects effects, float progress)
        {
            if (vehicle.IsBike)
            {
                if (previousProgress < 0.32f && progress >= 0.32f)
                    effects.PlayAt(CostaEffects.Cue.Mount, center + Vector3.up * .65f, .33f);
                return;
            }

            Vector3 emitter = vehicle.DoorHandle(side) ?? step + Vector3.up * .95f;
            if (entering && !retirando && previousProgress < EntryGrip && progress >= EntryGrip)
                effects.PlayAt(CostaEffects.Cue.Lock, emitter, .59f);
            float open = (entering ? EntryGrip : ExitGrip) + .035f;
            if (!retirando && previousProgress < open && progress >= open)
                effects.PlayAt(CostaEffects.Cue.DoorOpen, emitter, .41f);
            if (previousProgress < 0.98f && progress >= 0.98f)
                effects.PlayAt(CostaEffects.Cue.DoorShut, emitter, .53f);
        }

        internal void Clear()
        {
            vehicle?.PoseDoor(side, 0);
            vehicle = null;
        }

        private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));
    }
}
