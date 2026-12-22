using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaFootballMatch
    {
        [Flags]
        internal enum Action { None = 0, Shoot = 1, Tap = 2, Tackle = 4 }

        internal const float HalfWidth = 9f;
        internal const float HalfLength = 14f;
        internal const float GoalHalfWidth = 2.35f;
        internal const float BallRadius = .24f;
        private const int TicksPerSecond = 60;
        internal const float Step = 1f / TicksPerSecond;
        private const int DurationTicks = 180 * TicksPerSecond;
        private const int TargetGoals = 3;
        private const float CarryDistance = .67f;

        internal readonly struct Input
        {
            internal readonly Vector2 Move;
            internal readonly bool Sprint;
            internal readonly Action Actions;

            internal Input(Vector2 move, bool sprint, Action actions)
            {
                Move = Vector2.ClampMagnitude(move, 1f);
                Sprint = sprint;
                Actions = actions;
            }
        }

        internal sealed class Runner
        {
            internal Vector2 Position;
            internal Vector2 Facing;
            internal Vector2 Velocity;
            internal float Cooldown;
            internal int Goals;
        }

        [Serializable]
        internal struct RunnerView
        {
            public Vector2 position, facing, velocity;
            public int goals;
            public float cooldown;
            public string name;
        }

        [Serializable]
        internal sealed class View
        {
            public int id, owner, winner, lastScorer, remaining, kickoffSide, lastKick;
            public int liga;
            public float restartIn, pickupDelay, shield;
            internal int Seconds => (remaining + TicksPerSecond - 1) / TicksPerSecond;
            public bool kickoff, goldenGoal;
            public Vector2 ball, velocity;
            public RunnerView[] runners = new RunnerView[2];
        }

        internal void Capture(View view)
        {
            view.owner = Owner;
            view.winner = Winner;
            view.lastScorer = LastScorer;
            view.remaining = remainingTicks;
            view.kickoffSide = kickoff;
            view.lastKick = lastKick;
            view.restartIn = RestartIn;
            view.pickupDelay = pickupDelay;
            view.shield = shield;
            view.kickoff = RestartIn > 0;
            view.goldenGoal = GoldenGoal;
            view.ball = Ball;
            view.velocity = BallVelocity;
            if (view.runners == null || view.runners.Length != Runners.Length)
                view.runners = new CostaFootballMatch.RunnerView[Runners.Length];
            for (int i = 0; i < Runners.Length; i++)
            {
                Runner runner = Runners[i];
                view.runners[i].position = runner.Position;
                view.runners[i].facing = runner.Facing;
                view.runners[i].velocity = runner.Velocity;
                view.runners[i].goals = runner.Goals;
                view.runners[i].cooldown = runner.Cooldown;
            }
        }

        internal readonly Runner[] Runners = { new(), new() };
        internal Vector2 Ball { get; private set; }
        internal Vector2 BallVelocity { get; private set; }
        internal int Owner { get; private set; }
        internal int Winner { get; private set; }
        internal int LastScorer { get; private set; }
        internal float RestartIn { get; private set; }
        internal bool GoldenGoal { get; private set; }
        private int remainingTicks;
        private int kickoff;
        private int lastKick;
        private float pickupDelay;
        private float shield;

        internal readonly bool TreinoDeChutes;
        private bool houveChuteNoTreino;

        internal CostaFootballMatch(bool treinoDeChutes = false)
        {
            TreinoDeChutes = treinoDeChutes;
            Reset();
        }

        internal void Reset()
        {
            remainingTicks = DurationTicks;
            GoldenGoal = false;
            Winner = LastScorer = -1;
            Runners[0].Goals = Runners[1].Goals = 0;
            botDecisionTicks = 0;
            botCachedDir = Vector2.zero;
            botTackleCooldownTicks = 0;
            PlaceKickoff(0);
        }

        internal bool Restore(View state)
        {
            if (state == null || state.runners?.Length != Runners.Length ||
                state.owner is < -1 or > 1 || state.winner is < -1 or > 1 || state.lastScorer is < -1 or > 1 ||
                state.lastKick is < -1 or > 1 || state.kickoffSide is < 0 or > 1 ||
                state.remaining is < 0 or > DurationTicks ||
                !InRange(state.restartIn, 0, 1.15f) || !InRange(state.pickupDelay, 0, .32f) ||
                !InRange(state.shield, 0, .70f) ||
                !InRange(state.ball.x, -HalfWidth, HalfWidth) || !InRange(state.ball.y, -HalfLength - .30f, HalfLength + .30f) ||
                !InRange(state.velocity.sqrMagnitude, 0, 18f * 18f))
                return false;

            foreach (RunnerView runner in state.runners)
                if (runner.goals is < 0 or > TargetGoals || !InRange(runner.cooldown, 0, .56f) ||
                    !InRange(runner.position.x, -HalfWidth, HalfWidth) ||
                    !InRange(runner.position.y, -HalfLength, HalfLength) ||
                    !InRange(runner.facing.sqrMagnitude, .95f, 1.05f) ||
                    !InRange(runner.velocity.sqrMagnitude, 0, 7f * 7f))
                    return false;

            Owner = state.owner;
            Winner = state.winner;
            LastScorer = state.lastScorer;
            Ball = state.ball;
            BallVelocity = state.velocity;
            GoldenGoal = state.goldenGoal;
            RestartIn = state.restartIn;
            remainingTicks = state.remaining;
            kickoff = state.kickoffSide;
            lastKick = state.lastKick;
            pickupDelay = state.pickupDelay;
            shield = state.shield;
            for (int i = 0; i < Runners.Length; i++)
            {
                RunnerView saved = state.runners[i];
                Runner runner = Runners[i];
                runner.Position = saved.position;
                runner.Facing = saved.facing;
                runner.Velocity = saved.velocity;
                runner.Goals = saved.goals;
                runner.Cooldown = saved.cooldown;
            }
            return true;
        }

        private static bool InRange(float value, float min, float max) => value >= min && value <= max;

        internal static Vector2 Forward(int side) => side == 0 ? Vector2.up : Vector2.down;

        internal static Vector2 Goal(int side) => Forward(side) * HalfLength;

        internal void Tick(Input first, Input second)
        {
            if (Winner >= 0)
                return;
            if (RestartIn > 0)
            {
                RestartIn = Mathf.Max(0, RestartIn - Step);
                if (RestartIn <= 0)
                {
                    Owner = kickoff;
                    Ball = Runners[kickoff].Position + (TreinoDeChutes ? Runners[kickoff].Facing : Forward(kickoff)) * CarryDistance;
                }
                if (LastScorer >= 0)
                    AdvanceClock();
                return;
            }

            shield = Mathf.Max(0, shield - Step);
            pickupDelay = Mathf.Max(0, pickupDelay - Step);
            Move(0, first);
            if (!TreinoDeChutes)
            {
                Move(1, second);
                SeparateRunners();
            }
            if (Owner >= 0)
            {
                Runner carrier = Runners[Owner];
                Vector2 nextBall = carrier.Position + carrier.Facing * CarryDistance;
                if (CrossedGoal(Ball, nextBall))
                {
                    AdvanceClock();
                    return;
                }
                Ball = ClampField(nextBall, BallRadius);
            }
            bool firstActsFirst = Owner == 0 || Owner < 0 &&
                (Runners[0].Position - Ball).sqrMagnitude <= (Runners[1].Position - Ball).sqrMagnitude;
            if (TreinoDeChutes) UseAction(0, first.Actions);
            else if (firstActsFirst)
            {
                UseAction(0, first.Actions);
                UseAction(1, second.Actions);
            }
            else
            {
                UseAction(1, second.Actions);
                UseAction(0, first.Actions);
            }
            if (Owner < 0)
                MoveBall();
            AdvanceClock();
        }

        private void AdvanceClock()
        {
            if (TreinoDeChutes || Winner >= 0 || GoldenGoal || --remainingTicks > 0)
                return;
            int scoreDifference = Runners[0].Goals - Runners[1].Goals;
            GoldenGoal = scoreDifference == 0;
            if (!GoldenGoal)
                Winner = scoreDifference > 0 ? 0 : 1;
        }

        private int botDecisionTicks;
        private Vector2 botCachedDir;
        private int botTackleCooldownTicks;

        internal Input BotInput(int side)
        {
            Runner bot = Runners[side];
            Vector2 goal = Goal(side);
            Vector2 toBall = Ball - bot.Position;
            if (botTackleCooldownTicks > 0)
                botTackleCooldownTicks--;

            if (Owner == side)
            {
                float lane = Mathf.Abs(goal.y - bot.Position.y) > 7f
                    ? Mathf.Sign(bot.Position.x + .01f) * 1.6f : 0;
                Vector2 target = goal + Forward(side) * 2f + Vector2.right * lane;
                bool shoot = Vector2.Distance(bot.Position, goal) < 8.5f &&
                    Vector2.Dot(bot.Facing, (goal - Ball).normalized) > .55f;
                return new Input((target - bot.Position).normalized * 0.84f, false, shoot ? Action.Shoot : Action.None);
            }
            if (--botDecisionTicks <= 0)
            {
                botDecisionTicks = 13; // ~0.22s human reaction window
                Vector2 targetBall = Owner < 0 ? ClampField(Ball + BallVelocity * .04f, .45f) : Ball;
                Vector2 raw = targetBall - bot.Position;
                botCachedDir = raw.sqrMagnitude > 0.01f ? raw.normalized * 0.82f : Vector2.zero;
            }
            Action tackle = Owner == 1 - side && shield <= 0 && botTackleCooldownTicks <= 0
                && toBall.sqrMagnitude < 1.35f * 1.35f && ((remainingTicks + side * 7) % 11) < 6
                ? Action.Tackle : Action.None;
            if (tackle == Action.Tackle)
                botTackleCooldownTicks = 108; // ~1.8s cooldown
            return new Input(botCachedDir, toBall.sqrMagnitude > 5.5f * 5.5f, tackle);
        }

        private void Move(int side, Input input)
        {
            Runner runner = Runners[side];
            runner.Cooldown = Mathf.Max(0, runner.Cooldown - Step);
            float speed = input.Sprint ? 6.7f : 4.75f;
            if (Owner == side)
                speed *= .87f;
            Vector2 desired = input.Move * speed;
            runner.Velocity = Vector2.MoveTowards(runner.Velocity, desired,
                (Vector2.Dot(runner.Velocity, desired) <= 0 ? 31f : 24f) * Step);
            if (input.Move.sqrMagnitude > .025f)
                runner.Facing = input.Move.normalized;
            Vector2 next = ClampField(runner.Position + runner.Velocity * Step, .45f);
            runner.Velocity = (next - runner.Position) / Step;
            runner.Position = next;
        }

        private void SeparateRunners()
        {
            Vector2 gap = Runners[1].Position - Runners[0].Position;
            float distance = gap.magnitude;
            if (distance >= .78f)
                return;
            Vector2 offset = (distance > .001f ? gap / distance : Vector2.right) * ((.78f - distance) * .5f);
            Runners[0].Position = ClampField(Runners[0].Position - offset, .45f);
            Runners[1].Position = ClampField(Runners[1].Position + offset, .45f);
        }

        private void UseAction(int side, Action action)
        {
            Runner runner = Runners[side];
            if (runner.Cooldown > 0 || action == Action.None)
                return;
            if (Owner == side && (action & (Action.Shoot | Action.Tap)) != 0)
            {
                bool shot = (action & Action.Shoot) != 0;
                if (TreinoDeChutes) houveChuteNoTreino = shot;
                Vector2 forward = runner.Facing;
                Vector2 target = Goal(side) - Ball;
                if (shot && Vector2.Dot(forward, target.normalized) > -.20f)
                {
                    target.x += forward.x * GoalHalfWidth * .35f;
                    forward = Vector2.Lerp(forward, target.normalized, .35f).normalized;
                }
                if (!shot && Vector2.Dot(forward, Forward(side)) > -.1f)
                    forward = Vector2.Lerp(forward, Forward(side), .28f).normalized;
                BallVelocity = forward * (shot ? 17.5f : 8.1f);
                Owner = -1;
                lastKick = side;
                pickupDelay = shot ? .32f : .16f;
                runner.Cooldown = shot ? .36f : .22f;
            }
            else if ((action & Action.Tackle) != 0 && Owner != side)
            {
                runner.Cooldown = .56f;
                Vector2 toBall = Ball - runner.Position;
                if (shield > 0 || toBall.sqrMagnitude > 1.55f * 1.55f ||
                    Vector2.Dot(toBall.normalized, runner.Facing) < -.15f)
                    return;
                Claim(side);
            }
        }

        private void MoveBall()
        {
            Vector2 next = Ball + BallVelocity * Step;
            if (CrossedGoal(Ball, next))
                return;
            if (Mathf.Abs(next.x) > HalfWidth - BallRadius)
                BallVelocity = new Vector2(-BallVelocity.x * .65f, BallVelocity.y * .90f);
            if (Mathf.Abs(next.y) > HalfLength - BallRadius && Mathf.Abs(next.x) > GoalHalfWidth - BallRadius)
            {
                BallVelocity = new Vector2(BallVelocity.x * .90f, -BallVelocity.y * .64f);
                next.y = Mathf.Clamp(next.y, -HalfLength + BallRadius, HalfLength - BallRadius);
            }
            Ball = new Vector2(Mathf.Clamp(next.x, -HalfWidth + BallRadius, HalfWidth - BallRadius), next.y);
            BallVelocity = Vector2.MoveTowards(BallVelocity, Vector2.zero, 5.1f * Step);

            float reach = BallVelocity.sqrMagnitude > 82f ? .49f : .83f;
            float nearest = reach * reach;
            int claimant = -1;
            int candidatos = TreinoDeChutes ? 1 : Runners.Length;
            for (int i = 0; i < candidatos; i++)
            {
                float distance = (Runners[i].Position - Ball).sqrMagnitude;
                if (distance < nearest && (i != lastKick || pickupDelay <= 0))
                {
                    claimant = i;
                    nearest = distance;
                }
            }
            if (claimant >= 0)
                Claim(claimant);
        }

        private void Claim(int side)
        {
            Owner = side;
            BallVelocity = Vector2.zero;
            Runners[side].Cooldown = Mathf.Max(Runners[side].Cooldown, .10f);
            shield = .42f;
        }

        private bool CrossedGoal(Vector2 from, Vector2 to)
        {
            if (Mathf.Abs(to.y) < HalfLength || Mathf.Abs(from.y) >= HalfLength)
                return false;
            float line = Mathf.Sign(to.y) * HalfLength;
            float crossX = Mathf.Lerp(from.x, to.x, (line - from.y) / (to.y - from.y));
            if (Mathf.Abs(crossX) > GoalHalfWidth - BallRadius)
                return false;
            int scorer = to.y > 0 ? 0 : 1;
            if (TreinoDeChutes && (scorer != 0 || Owner >= 0 || !houveChuteNoTreino))
            {
                PlaceKickoff(0);
                return true;
            }
            Ball = new Vector2(crossX, line);
            LastScorer = scorer;
            Runners[scorer].Goals++;
            if (GoldenGoal || Runners[scorer].Goals >= TargetGoals)
                Winner = scorer;
            else
                PlaceKickoff(TreinoDeChutes ? 0 : 1 - scorer);
            return true;
        }

        private void PlaceKickoff(int side)
        {
            kickoff = side;
            RestartIn = 1.15f;
            for (int i = 0; i < Runners.Length; i++)
            {
                Runner runner = Runners[i];
                runner.Facing = Forward(i);
                runner.Position = -runner.Facing * (i == side ? CarryDistance : 3.6f);
                runner.Velocity = Vector2.zero;
                runner.Cooldown = 0;
            }
            Ball = BallVelocity = Vector2.zero;
            if (TreinoDeChutes)
            {
                var atacante = Runners[0];
                float lado = atacante.Goals == 0 ? 0f : atacante.Goals == 1 ? -3.55f : 3.55f;
                atacante.Position = new Vector2(lado, 6.8f);
                atacante.Facing = (Goal(0) - atacante.Position).normalized;
                Ball = atacante.Position + atacante.Facing * CarryDistance;
            }
            Owner = lastKick = -1;
            houveChuteNoTreino = false;
            pickupDelay = 0;
            shield = .7f;
        }

        private static Vector2 ClampField(Vector2 point, float margin) => new(
            Mathf.Clamp(point.x, -HalfWidth + margin, HalfWidth - margin),
            Mathf.Clamp(point.y, -HalfLength + margin, HalfLength - margin));
    }

    internal sealed class CostaBeachFootball
    {
        private static readonly Vector3 Origin = new(2048f, 0f, -2300f);
        private static readonly Color[] Teams = { new(.08f, .73f, .70f), new(.88f, .36f, .17f) };
        private CostaFootballMatch match;
        private CostaFootballMatch.View view;
        private readonly int side;
        private readonly HarborCharacter[] bodies = new HarborCharacter[2];
        private readonly HarborBlockout art;
        private readonly Camera camera;
        private readonly Scene scene;
        private readonly Transform root;
        private readonly Transform ball;
        private readonly Transform marker;
        private readonly float fieldOfView;
        private float accumulator;
        private CostaFootballMatch.Action queuedActions;
        private GUIStyle scoreStyle, nomeNoPlacar, relogioDoPlacar;
        private GUIStyle messageStyle;
        private string cachedScore, golsLocaisNoPlacar, golsVisitantesNoPlacar;
        private int cachedSide = -1;
        private int cachedScoreS0;
        private int cachedScoreS1;
        private int cachedSeconds;
        private bool cachedGoldenGoal;
        private bool cachedScorePortuguese;
        // Textos comuns aos eventos de IMGUI da partida, sem guardar nomes de jogadores.
        private (int rodada, bool portugues, string estado) chaveLiga;
        private string textoLiga;
        private (string chute, string toque, string desarme, string sair, bool controle, bool portugues) chaveComandos;
        private string textoComandos, textoSair;
        private bool liberada;
        internal bool Networked => match == null;
        internal bool BotContinuation { get; private set; }
        internal bool Finished => view.winner >= 0;
        internal bool TreinoDeChutes => match?.TreinoDeChutes == true;
        internal bool WonSolo => !Networked && !TreinoDeChutes && view.winner == side;
        internal int MatchId => view.id;

        internal CostaBeachFootball(HarborBlockout art, Camera camera, CostaFootballMatch.View initial = null, int side = 0,
            bool treinoDeChutes = false)
        {
            this.art = art;
            this.camera = camera;
            this.side = side;
            match = initial == null ? new CostaFootballMatch(treinoDeChutes && side == 0) : null;
            view = initial ?? new CostaFootballMatch.View();
            fieldOfView = camera.fieldOfView;
            root = new GameObject("Arena de futebol de areia").transform;
            try
            {
                scene = SceneManager.CreateScene($"Futebol de areia {root.GetInstanceID()}");
                SceneManager.MoveGameObjectToScene(root.gameObject, scene);
                MontarArena(out ball, out marker);
                match?.Capture(view);
                Present(0, true);
            }
            catch
            {
                // Uma falha parcial não entrega a instância ao chamador.
                Release();
                throw;
            }
        }

        private void MontarArena(out Transform ball, out Transform marker)
        {
            int rodada = Mathf.Clamp(view.liga - 1, 0, 2);
            root.position = Origin + Vector3.right * (rodada * 60f);
            BuildPitch();
            for (int i = 0; i < bodies.Length; i++)
            {
                if (i == 1 && TreinoDeChutes) continue;
                bodies[i] = art.Person(i == 0 ? "Football player" : "Football opponent", root, root.position, Teams[i]);
                Part(PrimitiveType.Cylinder, "Team marker", default, new(.94f, .025f, .94f), Teams[i],
                    bodies[i].Root);
            }
            var costura = art.ConsultarAtelie("Campo", "BolaDoCais");
            if (costura != null)
            {
                ball = new GameObject("Football").transform;
                ball.SetParent(root, false);
                ball.localScale = Vector3.one * CostaFootballMatch.BallRadius * 2f;
                foreach (var peca in costura) art.InstalarPeca(ball, peca, new Color(.97f, .91f, .76f));
            }
            else
            {
                ball = Part(PrimitiveType.Sphere, "Football", default, Vector3.one * CostaFootballMatch.BallRadius * 2f,
                    new Color(.97f, .91f, .76f));
                for (int i = 0; i < 4; i++)
                {
                    Vector3 panel = Quaternion.Euler(0, i * 90f, 0) * new Vector3(0, .25f, .42f);
                    Part(PrimitiveType.Sphere, "Ball panel", panel, Vector3.one * .23f, new Color(.13f, .19f, .23f), ball);
                }
            }
            marker = Part(PrimitiveType.Cylinder, "Ball indicator", default, new(.80f, .018f, .80f), Teams[0]);
        }

        internal bool ContinueAgainstBot(CostaFootballMatch.View lastState)
        {
            if (!Networked || lastState == null || lastState.id != MatchId)
                return false;
            var resumed = new CostaFootballMatch();
            if (!resumed.Restore(lastState))
                return false;
            match = resumed;
            BotContinuation = true;
            view = new CostaFootballMatch.View();
            match.Capture(view);
            Present(0, true);
            return true;
        }

        internal void Restart()
        {
            if (match != null) match.Reset();
            if (match != null) match.Capture(view);
            accumulator = 0;
            queuedActions = CostaFootballMatch.Action.None;
            Present(0, true);
        }

        internal void Tick(Vector2 move, bool sprint, CostaFootballMatch.Action actions, float delta)
        {
            if (match == null) return;
            queuedActions |= actions;
            accumulator += Mathf.Min(delta, .20f);
            while (accumulator >= CostaFootballMatch.Step)
            {
                accumulator -= CostaFootballMatch.Step;
                var input = new CostaFootballMatch.Input(side == 0 ? move : -move, sprint, queuedActions);
                if (TreinoDeChutes)
                    match.Tick(input, default);
                else if (side == 0)
                    match.Tick(input, match.BotInput(1));
                else
                    match.Tick(match.BotInput(0), input);
                queuedActions = CostaFootballMatch.Action.None;
            }
            if (match != null) match.Capture(view);
            Present(delta, false);
        }

        internal void PresentNetwork(CostaFootballMatch.View state, float delta)
        {
            bool kickoff = state.kickoff && (state.lastScorer != view.lastScorer || !view.kickoff);
            view = state;
            Present(delta, kickoff);
        }

        private void Present(float delta, bool snap)
        {
            float actorBlend = !Networked || snap ? 1 : 1f - Mathf.Exp(-delta * 24f);
            for (int i = 0; i < bodies.Length; i++)
            {
                CostaFootballMatch.RunnerView runner = view.runners[i];
                HarborCharacter body = bodies[i];
                if (body == null) continue;
                body.Root.position = Vector3.Lerp(body.Root.position, root.position + World(runner.position), actorBlend);
                Vector3 facingDir = World(runner.facing);
                Quaternion facing = facingDir.sqrMagnitude > 0.0001f
                    ? Quaternion.LookRotation(facingDir)
                    : body.Root.rotation;
                body.Root.rotation = snap ? facing : Quaternion.RotateTowards(body.Root.rotation, facing, delta * 850f);
                float speed = runner.velocity.magnitude;
                var motion = speed < .20f ? HarborCharacter.Motion.Idle :
                    speed >= 4.8f ? HarborCharacter.Motion.Run : HarborCharacter.Motion.Walk;
                body.Animate(motion, Mathf.Clamp(speed / (motion == HarborCharacter.Motion.Run ? 6.7f : 4.75f), .27f, 1f),
                    snap: snap);
                body.DirectionalGait(World(runner.velocity), 6.7f, 0, 0);
            }
            Vector3 ballPosition = root.position + World(view.ball);
            ball.position = Vector3.Lerp(ball.position, ballPosition + Vector3.up * CostaFootballMatch.BallRadius, actorBlend);
            Vector3 spin = Vector3.Cross(Vector3.up, World(view.velocity));
            if (spin.sqrMagnitude > .01f)
                ball.Rotate(spin.normalized, spin.magnitude / CostaFootballMatch.BallRadius * Mathf.Rad2Deg * delta, Space.World);
            marker.position = new Vector3(ball.position.x, ballPosition.y + .021f, ball.position.z);
            marker.gameObject.SetActive(view.owner < 0);

            Vector2 runnerPosition = view.runners[side].position;
            Vector2 focus = Vector2.Lerp(runnerPosition, view.ball, .43f);
            Vector2 towardGoal = CostaFootballMatch.Goal(side) - focus;
            focus += Vector2.ClampMagnitude(towardGoal * .13f, 1.85f);
            float spread = Vector2.Distance(runnerPosition, view.ball);
            float lift = Mathf.Lerp(7.8f, 15.7f, Mathf.InverseLerp(1.2f, 19f, spread));
            Vector3 aim = root.position + World(focus) + Vector3.up * .35f;
            Vector3 desired = aim + Vector3.up * lift - World(CostaFootballMatch.Forward(side)) * (lift * .83f);
            float blend = snap ? 1f : 1f - Mathf.Exp(-Mathf.Min(delta, .10f) * 8.5f);
            Vector3 position = Vector3.Lerp(camera.transform.position, desired, blend);
            Vector3 lookDir = aim - position;
            Quaternion rotation = lookDir.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(lookDir)
                : camera.transform.rotation;
            camera.transform.SetPositionAndRotation(position, Quaternion.Slerp(camera.transform.rotation, rotation, blend));
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, 65f, blend);
        }

        internal void Draw(bool gamepad, string shoot, string tap, string tackle, string exit,
            System.Action close, System.Action restart)
        {
            scoreStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 23, fontStyle = FontStyle.Bold };
            messageStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13, wordWrap = true };
            Rect safe = Screen.safeArea;
            float width = Mathf.Min(safe.width - 16f, 488f);
            float x = safe.center.x - width * .5f;
            float y = Screen.height - safe.yMax + 12f;
            Rect panel = new(x, y, width, 82f);
            GUI.Box(panel, GUIContent.none);
            int seconds = view.Seconds;
            string opponent = string.IsNullOrEmpty(view.runners[1 - side].name) ? "BOT" : view.runners[1 - side].name;
            bool portuguesNoPlacar = Portuguese;
            bool dirty = cachedScore == null || cachedScorePortuguese != portuguesNoPlacar || cachedSide != side || cachedScoreS0 != view.runners[side].goals || cachedScoreS1 != view.runners[1 - side].goals
                || cachedSeconds != seconds || cachedGoldenGoal != view.goldenGoal;
            if (dirty)
            {
                string clock = TreinoDeChutes ? L("Practice", "Treino") :
                    view.goldenGoal ? L("Golden goal", "Gol de ouro") : $"{seconds / 60}:{seconds % 60:00}";
                cachedScore = clock;
                golsLocaisNoPlacar = TreinoDeChutes ? $"{view.runners[side].goals}/3" : view.runners[side].goals.ToString();
                golsVisitantesNoPlacar = view.runners[1 - side].goals.ToString();
                cachedSide = side; cachedScoreS0 = view.runners[side].goals; cachedScoreS1 = view.runners[1 - side].goals;
                cachedSeconds = seconds; cachedGoldenGoal = view.goldenGoal;
                cachedScorePortuguese = portuguesNoPlacar;
            }
            nomeNoPlacar ??= new GUIStyle(scoreStyle)
            {
                fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter,
                wordWrap = false, clipping = TextClipping.Clip, richText = false, padding = new RectOffset()
            };
            relogioDoPlacar ??= new GUIStyle(nomeNoPlacar) { fontStyle = FontStyle.Bold };
            bool estreito = width < 300f;
            float coluna = width * .32f, centro = width - 2f * coluna;
            scoreStyle.fontSize = estreito ? 17 : 20;
            relogioDoPlacar.fontSize = view.goldenGoal ? estreito ? 12 : 15 : estreito ? 17 : 20;
            nomeNoPlacar.fontSize = estreito ? 10 : 12;
            GUI.Label(new Rect(x + 4f, y, coluna - 8f, 23f), golsLocaisNoPlacar, scoreStyle);
            GUI.Label(new Rect(x + 4f, y + 23f, coluna - 8f, 13f), L("You", "Você"), nomeNoPlacar);
            GUI.Label(new Rect(x + coluna, y, centro, 36f), cachedScore, relogioDoPlacar);
            if (!TreinoDeChutes)
            {
                GUI.Label(new Rect(x + width - coluna + 4f, y, coluna - 8f, 23f), golsVisitantesNoPlacar, scoreStyle);
                GUI.Label(new Rect(x + width - coluna + 4f, y + 23f, coluna - 8f, 13f), opponent, nomeNoPlacar);
            }
            string state = Finished ? view.winner == side ? L("You won", "Você venceu") : L("Opponent won", "O adversário venceu")
                : view.kickoff ? view.lastScorer < 0 ? L("First to 3", "Primeiro a fazer 3")
                    : view.lastScorer == side ? L("Your goal", "Seu gol") : L("Opponent goal", "Gol do adversário")
                : view.owner == side ? L("Ball at your feet", "Bola no seu pé")
                    : view.owner >= 0 ? L("Opponent on the ball", "Bola com o adversário") : L("Loose ball", "Bola livre");
            if (TreinoDeChutes)
                state = Finished ? L("All three angles complete", "Três ângulos concluídos") :
                    L("Shoot at the far goal", "Chute no gol à frente");
            if (view.liga is >= 1 and <= 3)
            {
                int rodada = view.liga - 1;
                var chave = (rodada, Portuguese, state);
                if (chaveLiga != chave)
                {
                    textoLiga = $"{CostaLigaDaOrla.Quadra(rodada)} · {CostaLigaDaOrla.Bairro(CostaLigaDaOrla.Mandante(rodada))} × " +
                        $"{CostaLigaDaOrla.Bairro(CostaLigaDaOrla.Visitante(rodada))} · {state}";
                    chaveLiga = chave;
                }
                state = textoLiga;
            }
            GUI.Label(new Rect(x, y + 36f, width, 20f), state, messageStyle);
            var comandos = (shoot, tap, tackle, exit, gamepad, Portuguese);
            if (textoComandos == null || chaveComandos != comandos)
            {
                textoComandos = Portuguese
                    ? $"{shoot} Chutar  ·  {tap} Toque curto  ·  {tackle} Desarmar"
                    : $"{shoot} Shoot  ·  {tap} Tap  ·  {tackle} Tackle";
                if (TreinoDeChutes)
                    textoComandos = L($"{shoot} Shoot · {tap} Tap", $"{shoot} Chutar · {tap} Toque curto");
                textoSair = gamepad ? L("Exit (", "Sair (") + exit + ")" : L("Exit", "Sair");
                chaveComandos = comandos;
            }
            GUI.Label(new Rect(x + 5f, y + 55f, width - 10f, 26f), textoComandos, messageStyle);
            if (CostaUi.NativeButton(new Rect(x, y + 89f, 124f, 31f), textoSair))
            {
                close();
                return;
            }
            if (Finished && restart != null && CostaUi.NativeButton(new Rect(x + width - 124f, y + 89f, 124f, 31f),
                TreinoDeChutes ? L("Restart", "Recomeçar") : L("Rematch", "Revanche")))
                restart();
        }

        private void BuildPitch()
        {
            const float w = CostaFootballMatch.HalfWidth;
            const float l = CostaFootballMatch.HalfLength;
            const float goal = CostaFootballMatch.GoalHalfWidth;
            Color sand = new(.72f, .53f, .32f);
            Color line = new(.97f, .92f, .76f);
            Part(PrimitiveType.Cube, "Sand", new(0, -.22f, 0), new(w * 2f + 6f, .42f, l * 2f + 8f), sand);
            Part(PrimitiveType.Cube, "Halfway line", new(0, .004f, 0), new(w * 2f, .018f, .075f), line);
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? -1f : 1f;
                Part(PrimitiveType.Cube, "Touchline", new(sign * w, .004f, 0), new(.08f, .018f, l * 2f), line);
                Part(PrimitiveType.Cube, "Goal line", new(0, .004f, sign * l), new(w * 2f, .018f, .08f), line);
                Part(PrimitiveType.Cube, "Sideboard", new(sign * (w + .12f), .14f, 0), new(.16f, .30f, l * 2f), Teams[i]);
                for (int post = -1; post <= 1; post += 2)
                    Part(PrimitiveType.Cube, "Goalpost", new(post * goal, .96f, sign * l), new(.13f, 1.92f, .13f), Teams[i]);
                Part(PrimitiveType.Cube, "Crossbar", new(0, 1.93f, sign * l), new(goal * 2f + .13f, .13f, .13f), Teams[i]);
                var fios = art.ConsultarAtelie("Campo", "RedeDaPraia");
                if (fios != null)
                {
                    foreach (var peca in fios)
                    {
                        var parte = art.InstalarPeca(root, peca, line);
                        parte.localPosition = new Vector3(0, 0, sign * l);
                        parte.localScale = new Vector3(goal, 1, 1);
                        if (sign < 0) parte.localRotation = Quaternion.Euler(0, 180, 0);
                    }
                    continue;
                }
                for (int net = -6; net <= 6; net++)
                    Part(PrimitiveType.Cube, "Net cord", new(goal * net / 6f, .78f, sign * (l + 1.28f)),
                        new(.028f, 1.56f, .028f), line);
                for (int net = 0; net <= 5; net++)
                    Part(PrimitiveType.Cube, "Net cord", new(0, net * .31f, sign * (l + 1.28f)),
                        new(goal * 2f, .028f, .028f), line);
            }
        }

        private Transform Part(PrimitiveType shape, string name, Vector3 position, Vector3 scale, Color color,
            Transform parent = null) => art.Part(parent == null ? root : parent, shape, name, position, scale, color).transform;

        private static Vector3 World(Vector2 point) => new(point.x, 0, point.y);

        internal void Release()
        {
            if (liberada) return;
            liberada = true;
            if (root != null)
                root.gameObject.SetActive(false);
            if (camera != null)
                camera.fieldOfView = fieldOfView;
            foreach (HarborCharacter body in bodies)
                body?.Release();
            // Se a construção falhou antes de mover a raiz, a arena está
            // vazia e o objeto ainda pertence à cidade principal.
            bool movida = root != null && root.gameObject.scene == scene;
            bool descarregando = false;
            try
            {
                if (scene.IsValid() && scene.isLoaded && SceneManager.sceneCount > 1)
                    descarregando = SceneManager.UnloadSceneAsync(scene) != null;
            }
            catch (Exception erro) when (erro is UnityException or ArgumentException or InvalidOperationException)
            {
                Debug.LogException(erro);
            }
            if ((!movida || !descarregando) && root != null)
                UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
