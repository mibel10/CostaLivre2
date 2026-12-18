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
                !Fixo(hit.collider) || Vector3.Dot(hit.normal, direction) > -.72f)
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
                const float apoio = CostaPassagemReborn.FimDaSubida;
                return progress < apoio
                    ? Vector3.Lerp(Start, Lift, Mathf.SmoothStep(0, 1, progress / apoio))
                    : Vector3.Lerp(Lift, End, Mathf.SmoothStep(0, 1, (progress - apoio) / (1f - apoio)));
            }

            internal bool NearPath(Vector3 point)
            {
                return DistanceAlong(Start, Lift, point) <= .34f || DistanceAlong(Lift, End, point) <= .34f;
            }
        }

        internal static bool TryLedge(Vector3 feet, Vector3 direction, bool assisted, out Ledge ledge, bool bancoEstreito = false)
        {
            ledge = default;
            direction = Planar(direction);
            if (direction == Vector3.zero) return false;

            float alcance = assisted ? .66f : .96f;
            float limite = assisted ? .92f : 2.28f;
            if (SondarFace(feet, direction, .45f, alcance, out RaycastHit face))
            {
                if (TestarTopo(feet, face, .56f, limite, false, out ledge)) return true;
                // Um topo mais fundo pode existir, mas estar obstruído. Nesse
                // caso ainda vale testar apoio perto da borda, sem encurtar
                // a trajetória nem a checagem de espaço da cápsula.
                if (bancoEstreito && TestarTopo(feet, face, .34f, .92f, false, out ledge)) return true;
            }
            // A sonda de .45 m passa acima de um banco baixo. Só tenta esse
            // caminho no solo local, que já dispõe da travessia assistida.
            // O anfitrião e avatares online conservam a mesma sonda canônica.
            return bancoEstreito && SondarFace(feet, direction, .22f, alcance, out face) &&
                (TestarTopo(feet, face, .56f, .92f, true, out ledge) ||
                 TestarTopo(feet, face, .34f, .92f, true, out ledge));
        }

        private static bool SondarFace(Vector3 feet, Vector3 direction, float altura, float alcance, out RaycastHit face) =>
            Physics.Raycast(feet + Vector3.up * altura, direction, out face, alcance, Layers, Triggers) &&
            Mathf.Abs(face.normal.y) <= .22f && Vector3.Dot(face.normal, direction) <= -.62f && Fixo(face.collider);

        private static bool TestarTopo(Vector3 feet, RaycastHit face, float profundidade, float limite,
            bool baixo, out Ledge ledge)
        {
            ledge = default;
            Vector3 inward = -Planar(face.normal);
            Vector3 probe = face.point + inward * profundidade;
            probe.y = feet.y + limite + .13f;
            if (!SondarTopo(probe, feet, limite, baixo, out RaycastHit top) ||
                (baixo && top.collider != face.collider))
                return false;
            Vector3 end = top.point + Vector3.up * .055f;
            var candidato = new Ledge(feet, end, inward);
            if (!Fits(end) || !Sweep(feet, candidato.Lift) || !Sweep(candidato.Lift, end))
                return false;
            ledge = candidato;
            return true;
        }

        internal static float DistanciaBorda(Vector3 feet, in Ledge ledge) =>
            Vector3.Dot(ledge.End - feet, ledge.Direction);

        private static bool SondarTopo(Vector3 probe, Vector3 feet, float limite, bool baixo, out RaycastHit top) =>
            Physics.Raycast(probe, Vector3.down, out top, limite - (baixo ? .09f : .18f), Layers, Triggers) &&
            top.normal.y >= .82f && top.point.y - feet.y <= limite && Fixo(top.collider);

        // For a low, thin obstacle, verify both the farther standing spot
        // and its descent before replacing the safe default approach.
        internal static bool TryVault(in Ledge ledge, Collider own, out Ledge vault)
        {
            vault = default;
            float height = ledge.End.y - ledge.Start.y;
            if (height < .24f || height > .92f) return false;
            Vector3 beyond = ledge.End + ledge.Direction * .70f;
            if (!Physics.Raycast(beyond + Vector3.up * .12f, Vector3.down, out RaycastHit floor,
                height + .40f, Layers, Triggers) || floor.normal.y < .82f || !Fixo(floor.collider) ||
                floor.point.y > ledge.End.y - .20f || floor.point.y < ledge.Start.y - .20f)
                return false;
            Vector3 landing = floor.point + Vector3.up * .055f;
            if (!Fits(beyond) || !Fits(landing) || !ApoioNaBorda(landing, own) ||
                !Sweep(ledge.Lift, beyond) || !Sweep(beyond, landing)) return false;
            // Use the existing lift and crossing path, then reacquire ground
            // using the player's regular collision/gravity step.
            vault = new Ledge(ledge.Start, beyond, ledge.Direction);
            return true;
        }

        internal static bool ApoioAbaixoDoCofre(Vector3 point, Collider own)
        {
            if (!Physics.Raycast(point + Vector3.up * .10f, Vector3.down, out RaycastHit floor,
                1.40f, Layers, Triggers) || floor.normal.y < .82f || !Fixo(floor.collider))
                return false;
            Vector3 landing = floor.point + Vector3.up * .055f;
            return ApoioNaBorda(landing, own) && Fits(landing) && Sweep(point, landing);
        }

        internal static bool TryWall(Vector3 feet, Vector3 direction, out Vector3 normal, out Vector3 along) =>
            TryWall(feet, direction, out normal, out along, out _);

        internal static bool TryWall(Vector3 feet, Vector3 direction, out Vector3 normal, out Vector3 along,
            out float distancia)
        {
            distancia = 0f;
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
                    !Fixo(hit.collider))
                    continue;
                Vector3 lateral = Planar(hit.normal);
                if (Mathf.Abs(Vector3.Dot(lateral, direction)) > .42f) continue;
                nearest = hit.distance;
                normal = lateral;
            }
            if (normal == Vector3.zero)
                return false;
            distancia = nearest;
            along = Vector3.ProjectOnPlane(direction, normal).normalized;
            return along != Vector3.zero;
        }

        // RaycastHit.collider resolve o ID no motor. Reutilizar a referência
        // apenas no próprio contato, nunca entre sondas ou passos da cápsula.
        private static bool Fixo(Collider alvo) => alvo != null && !(alvo is CharacterController) && alvo.attachedRigidbody == null;

        private static readonly RaycastHit[] contatosDaBorda = new RaycastHit[8];

        internal static bool ApoioNaBorda(Vector3 feet, Collider proprio)
        {
            // Na segunda consulta os pés já podem cobrir a marca. Ignorar a
            // própria cápsula, nunca a superfície mais próxima depois dela.
            int total = Physics.RaycastNonAlloc(feet + Vector3.up * .15f, Vector3.down,
                contatosDaBorda, .30f, Layers, Triggers);
            if (total == contatosDaBorda.Length) return false;
            float distancia = float.PositiveInfinity;
            Collider maisProximo = null;
            float apoioY = 0f;
            for (int i = 0; i < total; i++)
            {
                RaycastHit piso = contatosDaBorda[i];
                if (piso.distance >= distancia) continue;
                Collider alvo = piso.collider;
                if (alvo == proprio) continue;
                distancia = piso.distance;
                maisProximo = alvo;
                apoioY = piso.normal.y;
            }
            return apoioY >= .82f && Fixo(maisProximo);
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
