using UnityEngine;

namespace CostaLivre
{
    // The logical player and vehicle are already at the host-approved destinations.
    // Only the rendered body and the decorative door use this intermediate path.
    internal sealed class CostaVehicleMotion
    {
        internal const float EnterTime = 1.10f;
        internal const float ExitTime = 0.58f;
        private const float EntryReach = .30f, EntryGrip = .42f, EntryOpen = .63f, EntryClose = .86f;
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

        internal void Begin(CostaVehicle target, bool enter, int doorSide, Vector3 transitionStart,
            Vector3 stand, Vector3 vehicleCenter, float yaw, float secondsLeft)
        {
            vehicle = target;
            entering = enter;
            side = doorSide;
            start = transitionStart;
            step = stand;
            center = vehicleCenter;
            heading = Quaternion.Euler(0, yaw, 0);
            endsAt = Time.realtimeSinceStartup + secondsLeft;
            previousProgress = Mathf.Clamp01(1f - secondsLeft / (entering ? EnterTime : ExitTime));
        }

        internal void Begin(CostaSession.Avatar avatar, CostaVehicle[] cars)
        {
            Clear();
            if (avatar.doorTime > 0 && avatar.doorCar >= 0 && avatar.doorCar < cars.Length
                && (avatar.doorSide == -1 || avatar.doorSide == 1))
                Begin(cars[avatar.doorCar], avatar.vehicle >= 0, avatar.doorSide, avatar.doorStart,
                    avatar.doorStep, avatar.doorCenter, avatar.doorYaw, avatar.doorTime);
        }

        internal bool Sample(HarborCharacter body, CostaEffects effects = null)
        {
            if (!Active)
                return false;
            float remaining = endsAt - Time.realtimeSinceStartup;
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
            Vector3 seat = center + right * 0.46f + heading * Vector3.back * 0.18f;
            float approach = entering ? Ease(progress / .35f) : 1f;
            Vector3 planted = Vector3.Lerp(start, step, approach);
            // O passo final chega levemente por fora da soleira, sem atravessar a porta.
            if (entering && (step - start).sqrMagnitude > .045f)
                planted += right * (.16f * Mathf.Sin(approach * Mathf.PI));
            float slip = entering ? Ease((progress - 0.58f) / 0.35f) : 1f - Ease(progress / 0.72f);
            Vector3 bodyPosition = Vector3.Lerp(planted, seat, slip);
            Quaternion towardDoor = Quaternion.LookRotation(entering ? -right : right);
            Quaternion rotation = Quaternion.Slerp(towardDoor, heading, slip);
            if (entering && approach < 1f && (step - start).sqrMagnitude > 0.03f)
            {
                Vector3 travel = step - start;
                travel.y = 0;
                if (travel.sqrMagnitude > 0.01f)
                    rotation = Quaternion.Slerp(Quaternion.LookRotation(travel), towardDoor, approach);
            }

            body.Root.gameObject.SetActive(true);
            body.Root.SetPositionAndRotation(bodyPosition, rotation);
            float door = DoorOpening(entering, progress);
            vehicle.PoseDoor(side, door);
            body.VehiclePose(entering, progress, slip, side, vehicle.IsBike, vehicle.DoorHandle(side));
            return true;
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
            if (entering && previousProgress < EntryGrip && progress >= EntryGrip)
                effects.PlayAt(CostaEffects.Cue.Lock, emitter, .59f);
            float open = (entering ? EntryGrip : ExitGrip) + .035f;
            if (previousProgress < open && progress >= open)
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
