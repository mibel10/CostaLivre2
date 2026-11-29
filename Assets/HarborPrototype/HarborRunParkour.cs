using UnityEngine;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaParkour.Move parkourMove;
        private CostaParkour.Ledge parkourLedge;
        private Vector3 parkourStart, parkourDirection, parkourWallNormal;
        private float parkourProgress, nextParkour, wallKickUntil, landingRollUntil;
        private Vector3 parkourCameraLead;
        private bool parkourAssisted;
        private int soloParkourCity = -1, soloParkourGate;
        private float soloParkourStarted;
        private int pendingParkourRewards;

        private bool ParkourActive => parkourMove is CostaParkour.Move.Mantle or CostaParkour.Move.WallRun;

        private int NearbyParkourStart() => !session.Online && car == null && grounded && !ParkourActive && rollClock <= 0
            ? CostaParkourCourses.NearbyStart(player.transform.position) : -1;

        private void StartSoloParkour(int city)
        {
            soloParkourCity = city;
            soloParkourGate = 0;
            soloParkourStarted = Time.time;
            ShowWorldNotice(CostaParkourCourses.All[city].Name);
        }

        private void UpdateSoloParkour()
        {
            if (session.Online)
                return;
            for (int city = 0; pendingParkourRewards != 0 && city < CostaParkourCourses.All.Length; city++)
                if ((pendingParkourRewards & (1 << city)) != 0 &&
                    jobs.Ledger.GrantFashion(jobs.Account, CostaFashion.Source.Parkour, city))
                    pendingParkourRewards &= ~(1 << city);
            if (soloParkourCity < 0)
                return;

            CostaParkourCourses.Course course = CostaParkourCourses.All[soloParkourCity];
            float elapsed = Time.time - soloParkourStarted;
            Vector3 point = player.transform.position;
            if (elapsed >= CostaParkourCourses.Duration || !course.InCourse(point))
            {
                soloParkourCity = -1;
                ShowWorldNotice(L("Route ended · Return to the start to retry", "Percurso encerrado · Volte à largada para tentar de novo"));
                return;
            }
            if (!grounded || !course.Reached(soloParkourGate, point))
                return;
            soloParkourGate++;
            effects.Play(Cue.Reward, .24f);
            if (soloParkourGate < course.Count)
                return;
            int mask = CostaFashion.Rewards(CostaFashion.Source.Parkour, course.City);
            bool newReward = (jobs.Account.fashionOwned & mask) != mask;
            if (newReward && !jobs.Ledger.GrantFashion(jobs.Account, CostaFashion.Source.Parkour, course.City))
                pendingParkourRewards |= 1 << course.City;
            soloParkourCity = -1;
            ShowWorldNotice(newReward && (pendingParkourRewards & (1 << course.City)) == 0
                ? L($"Route finished in {elapsed:0.0}s · Wardrobe reward", $"Percurso em {elapsed:0.0}s · Recompensa no guarda-roupa")
                : L($"Route finished in {elapsed:0.0}s", $"Percurso em {elapsed:0.0}s"));
        }

        private Vector3? SoloParkourCheckpoint => soloParkourCity < 0 ? null :
            CostaParkourCourses.All[soloParkourCity].Checkpoint(soloParkourGate);

        private void CaptureParkour(CostaSession.Avatar pose)
        {
            pose.parkour = ParkourActive ? parkourMove : Time.unscaledTime < wallKickUntil
                ? CostaParkour.Move.WallKick : CostaParkour.Move.None;
            pose.parkourStart = parkourStart;
            pose.parkourDirection = parkourDirection;
            pose.parkourPoint = parkourMove == CostaParkour.Move.Mantle ? parkourLedge.End : parkourWallNormal;
            pose.parkourAssisted = parkourAssisted;
            pose.parkourProgress = parkourProgress;
        }

        private bool TraverseParkour(Vector3 direction, bool sprinting, bool jumpPressed, bool aiming, float step)
        {
            if (step <= 0)
                return ParkourActive;
            if (parkourMove == CostaParkour.Move.Mantle && parkourProgress >= 1f)
            {
                FinishParkour();
                return false;
            }
            Vector3 feet = player.transform.position;
            float now = Time.unscaledTime;
            if (!ParkourActive && !aiming && !crouching && rollClock <= 0 && now >= nextParkour &&
                direction.sqrMagnitude > .10f)
            {
                bool assisted = grounded && sprinting && !jumpPressed;
                if ((assisted || jumpPressed) && CostaParkour.TryLedge(feet, direction, assisted, out var ledge))
                {
                    parkourLedge = ledge;
                    parkourStart = feet;
                    parkourDirection = CostaParkour.Planar(direction);
                    parkourAssisted = assisted;
                    BeginParkour(CostaParkour.Move.Mantle);
                }
                else if (!grounded && sprinting && jumpClock < .64f && Held(jump, TouchControl.Jump) &&
                    CostaParkour.TryWall(feet, direction, out parkourWallNormal, out parkourDirection))
                {
                    parkourStart = feet;
                    BeginParkour(CostaParkour.Move.WallRun);
                }
            }

            if (parkourMove == CostaParkour.Move.Mantle)
            {
                parkourProgress = Mathf.Clamp01(parkourProgress + step / CostaParkour.ClimbTime);
                Vector3 target = parkourLedge.Point(parkourProgress);
                player.Move(target - feet);
                if ((player.transform.position - target).sqrMagnitude > .16f * .16f)
                {
                    FinishParkour();
                    return true;
                }
                playerModel.rotation = Quaternion.LookRotation(parkourLedge.Direction);
                playerBody.PoseParkour(parkourMove, parkourLedge.End, parkourProgress);
                if (parkourProgress >= 1f)
                {
                    // Keep the last traversal pose until the next foot tick, then reacquire the floor.
                    airbornePeak = player.transform.position.y;
                }
                return true;
            }

            if (parkourMove != CostaParkour.Move.WallRun)
                return false;
            if (jumpPressed && parkourProgress > .07f)
            {
                groundVelocity = (parkourDirection + parkourWallNormal * .82f).normalized * CostaParkour.WallSpeed;
                jumpClock = 0;
                FinishParkour();
                verticalSpeed = 5.25f;
                wallKickUntil = now + .25f;
                effects.PlayAt(Cue.Jump, feet + Vector3.up * .38f, .32f);
                return true;
            }
            if (!sprinting || parkourProgress >= 1f ||
                !CostaParkour.TryWall(feet, parkourDirection, out Vector3 contact, out _) ||
                Vector3.Dot(contact, parkourWallNormal) < .85f)
            {
                FinishParkour();
                return true;
            }
            parkourProgress = Mathf.Clamp01(parkourProgress + step / CostaParkour.WallTime);
            Vector3 drift = parkourDirection * CostaParkour.WallSpeed - parkourWallNormal * .48f +
                Vector3.up * Mathf.Lerp(1.35f, -1.90f, parkourProgress);
            CollisionFlags hits = player.Move(drift * step);
            groundVelocity = parkourDirection * CostaParkour.WallSpeed;
            playerModel.rotation = Quaternion.LookRotation(parkourDirection);
            playerBody.PoseParkour(parkourMove, parkourWallNormal, parkourProgress);
            airbornePeak = Mathf.Max(airbornePeak, player.transform.position.y);
            if ((hits & CollisionFlags.Below) != 0)
            {
                FinishParkour();
                grounded = true;
                ResolveParkourLanding(parkourDirection, now);
            }
            else if ((hits & CollisionFlags.Above) != 0)
                FinishParkour();
            return true;
        }

        private void BeginParkour(CostaParkour.Move motion)
        {
            parkourMove = motion;
            parkourProgress = 0;
            grounded = walking = runningPose = false;
            landing = jumpBufferedUntil = 0;
            verticalSpeed = 0;
            if (motion == CostaParkour.Move.Mantle)
                groundVelocity = Vector3.zero;
            airbornePeak = Mathf.Max(airbornePeak, player.transform.position.y);
            arsenal.SetVisible(false);
        }

        private void FinishParkour()
        {
            parkourMove = CostaParkour.Move.None;
            nextParkour = Time.unscaledTime + .22f;
            verticalSpeed = -2.3f;
            if (car == null)
                arsenal.SetVisible(true);
        }

        private void ResolveParkourLanding(Vector3 direction, float now)
        {
            float fall = Mathf.Max(0, airbornePeak - player.transform.position.y);
            bool rolled = fall > 1.35f && now < landingRollUntil && !crouching &&
                rollClock <= 0 && rollCooldown <= 0 && stamina >= .75f;
            landingRollUntil = 0;
            if (rolled)
                BeginFootRoll(direction.sqrMagnitude > .01f ? direction.normalized : playerModel.forward);
            landingSeverity = HarborCharacter.FallSeverity(fall);
            if (rolled)
                landingSeverity *= .40f;
            landingDuration = Mathf.Lerp(.14f, .43f, landingSeverity);
            landing = landingDuration;
            effects.PlayAt(Cue.Land, player.transform.position + Vector3.up * .2f, Mathf.Lerp(.28f, .68f, landingSeverity));
            CameraKick(Mathf.Lerp(.075f, .56f, landingSeverity));
            if (session.Online)
                return;
            int damage = CostaParkour.FallDamage(fall, rolled);
            if (damage == 0)
                return;
            encounter.TakeDamage(damage);
            ShowWorldNotice(L($"Fall damage · {damage}", $"Dano de queda · {damage}"));
            if (encounter.Health <= 0)
                TriggerSoloDeath(fromContract: encounter.Active);
        }

        private void BeginFootRoll(Vector3 direction)
        {
            rollDirection = direction;
            rollClock = RollDuration;
            rollCooldown = RollDuration + .56f;
            stamina -= .75f;
            sprintRecoveryDelay = .75f;
            ResizeController(1.0f);
            effects.PlayAt(Cue.Roll, player.transform.position + Vector3.up * .25f, .45f);
        }

        private Vector3 UpdateParkourCamera(float delta, bool snap)
        {
            Vector3 target = parkourMove switch
            {
                CostaParkour.Move.Mantle => Vector3.ClampMagnitude((parkourLedge.End - player.transform.position) * .54f, .87f),
                CostaParkour.Move.WallRun => parkourDirection * .96f + parkourWallNormal * .35f,
                _ when car == null && !grounded => groundVelocity * .12f + Vector3.up * Mathf.Clamp(verticalSpeed * .04f, -.40f, .20f),
                _ => Vector3.zero
            };
            parkourCameraLead = snap ? target : Vector3.Lerp(parkourCameraLead, target, 1f - Mathf.Exp(-delta * 10f));
            return parkourCameraLead;
        }
    }
}
