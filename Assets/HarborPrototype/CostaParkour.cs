using UnityEngine;

namespace CostaLivre
{
    internal static class CostaParkour
    {
        internal enum Move { None, Mantle, WallRun, WallKick, WallClimb, Dash, Dive, Grapple }
        internal const float ClimbTime = .44f;
        internal const float WallTime = .67f;
        internal const float JanelaDeEsquiva = .14f;
        internal const float WallClimbTime = .60f;
        internal const float WallClimbSpeed = 4.8f;

        internal static bool Impulso(Move move) => move is Move.Dash or Move.Dive or Move.Grapple;
        internal static float Duracao(Move move) => move == Move.Grapple ? 1.25f : move == Move.Dive ? .46f : .22f;
        internal static float Velocidade(Move move) => move == Move.Grapple ? 23f : move == Move.Dive ? 10f : 15f;
        internal static float Custo(Move move) => move == Move.Grapple ? 2.4f : 1.5f;

        internal static bool TryWallClimb(Vector3 feet, Vector3 direction, out Vector3 normal)
        {
            normal = Vector3.zero;
            direction = Planar(direction);
            if (direction == Vector3.zero || !Physics.Raycast(feet + Vector3.up * .90f, direction,
                    out RaycastHit hit, .82f, Layers, Triggers) || Mathf.Abs(hit.normal.y) > .20f ||
                hit.collider.attachedRigidbody != null || Vector3.Dot(hit.normal, direction) > -.72f)
                return false;
            normal = Planar(hit.normal);
            return true;
        }
        internal const float WallSpeed = 6.7f;
        private const float Radius = .29f;
        private const int Layers = Physics.DefaultRaycastLayers;
        private const QueryTriggerInteraction Triggers = QueryTriggerInteraction.Ignore;

        internal readonly struct Ledge
        {
            internal readonly Vector3 Start, Lift, End, Direction;

            internal Ledge(Vector3 start, Vector3 end, Vector3 direction)
            {
                Start = start;
                Lift = new Vector3(start.x, end.y, start.z);
                End = end;
                Direction = direction;
            }

            internal Vector3 Point(float progress)
            {
                return progress < .62f
                    ? Vector3.Lerp(Start, Lift, Mathf.SmoothStep(0, 1, progress / .62f))
                    : Vector3.Lerp(Lift, End, Mathf.SmoothStep(0, 1, (progress - .62f) / .38f));
            }

            internal bool NearPath(Vector3 point)
            {
                return DistanceAlong(Start, Lift, point) <= .34f || DistanceAlong(Lift, End, point) <= .34f;
            }
        }

        internal static bool TryLedge(Vector3 feet, Vector3 direction, bool assisted, out Ledge ledge)
        {
            ledge = default;
            direction = Planar(direction);
            if (direction == Vector3.zero || !Physics.Raycast(feet + Vector3.up * .45f, direction, out RaycastHit face,
                assisted ? .66f : .96f, Layers, Triggers) || Mathf.Abs(face.normal.y) > .22f ||
                Vector3.Dot(face.normal, direction) > -.62f || face.collider.attachedRigidbody != null)
                return false;

            float limit = assisted ? .92f : 2.28f;
            Vector3 inward = -Planar(face.normal);
            Vector3 probe = face.point + inward * .56f;
            probe.y = feet.y + limit + .13f;
            if (!Physics.Raycast(probe, Vector3.down, out RaycastHit top, limit - .18f, Layers, Triggers) ||
                top.normal.y < .82f || top.collider.attachedRigidbody != null ||
                top.point.y - feet.y > limit)
                return false;
            Vector3 end = top.point + Vector3.up * .055f;
            ledge = new Ledge(feet, end, inward);
            return Fits(end) && Sweep(feet, ledge.Lift) && Sweep(ledge.Lift, end);
        }

        internal static bool TryWall(Vector3 feet, Vector3 direction, out Vector3 normal, out Vector3 along)
        {
            normal = along = Vector3.zero;
            direction = Planar(direction);
            if (direction == Vector3.zero)
                return false;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            float nearest = .70f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                if (!Physics.Raycast(feet + Vector3.up * .90f, side * sign, out RaycastHit hit,
                    nearest, Layers, Triggers) || Mathf.Abs(hit.normal.y) > .20f ||
                    hit.collider.attachedRigidbody != null || Mathf.Abs(Vector3.Dot(Planar(hit.normal), direction)) > .42f)
                    continue;
                nearest = hit.distance;
                normal = Planar(hit.normal);
            }
            if (normal == Vector3.zero)
                return false;
            along = Vector3.ProjectOnPlane(direction, normal).normalized;
            return along != Vector3.zero;
        }

        internal static bool ApoioNaBorda(Vector3 feet, Collider proprio)
        {
            return Physics.Raycast(feet + Vector3.up * .15f, Vector3.down, out RaycastHit piso,
                    .30f, Layers, Triggers) && piso.collider != proprio && piso.normal.y >= .82f &&
                piso.collider.attachedRigidbody == null;
        }

        internal static bool Fits(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * .35f,
            feet + Vector3.up * 1.48f, Radius, Layers, Triggers);

        internal static bool Sweep(Vector3 from, Vector3 to)
        {
            Vector3 offset = to - from;
            float length = offset.magnitude;
            return length < .015f || !Physics.CapsuleCast(from + Vector3.up * .35f, from + Vector3.up * 1.48f,
                Radius, offset / length, out RaycastHit hit, length, Layers, Triggers) || hit.distance + .025f >= length;
        }

        internal static Vector3 Planar(Vector3 direction) => new Vector3(direction.x, 0, direction.z).normalized;

        internal static int FallDamage(float height, bool rolled)
        {
            float severity = Mathf.Max(0, height - 3.8f);
            return Mathf.Min(120, Mathf.FloorToInt(severity * (rolled ? 5f : 13f)));
        }

        private static float DistanceAlong(Vector3 start, Vector3 end, Vector3 point)
        {
            Vector3 line = end - start;
            float t = Mathf.Clamp01(Vector3.Dot(point - start, line) / Mathf.Max(.0001f, line.sqrMagnitude));
            return Vector3.Distance(start + line * t, point);
        }
    }
}
