using CostaLivre;

int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    checks++;
}

Check(CostaRoll.Landing(.4f, -5f, false) == CostaRoll.LandingKind.Stride, "small step keeps stride");
Check(CostaRoll.Landing(1.2f, -6f, false) == CostaRoll.LandingKind.Knee, "medium drop bends knees");
Check(CostaRoll.Landing(.9f, -7.5f, true) == CostaRoll.LandingKind.Roll, "fast landing honors buffered roll");
Check(CostaRoll.Landing(2f, -6f, true) == CostaRoll.LandingKind.Roll, "buffered drop honors roll");
Check(CostaRoll.Landing(3.6f, -8f, false) == CostaRoll.LandingKind.Stumble, "high drop strong recovery");
Check(CostaRoll.Landing(1.6f, -11f, false) == CostaRoll.LandingKind.Stumble, "fast impact strong recovery");
Check(CostaRoll.Landing(.3f, -11f, true) == CostaRoll.LandingKind.Stride, "small steps do not consume buffered roll");
float total = CostaRoll.SoloDuration * (CostaRoll.PeakSpeed + CostaRoll.ExitSpeed) * .5f;
Check(Math.Abs(total - 3.185f) < .002f, "keeps the practical travel distance");
Check(CostaRoll.SoloDuration <= .35f && CostaRoll.Cooldown > CostaRoll.Duration + CostaRoll.PacketGrace,
    "shorter roll with bounded recovery");
foreach (bool online in new[] { false, true })
foreach (int hz in new[] { 15, 24, 30, 45, 60, 90, 120, 165 })
{
    float remaining = CostaRoll.Clock(online), distance = 0f, dt = 1f / hz;
    while (remaining > 0f)
    {
        float next = CostaRoll.Distance(remaining, dt, online);
        Check(next >= 0f && next <= (online ? CostaRoll.NetworkPeakSpeed : CostaRoll.PeakSpeed) * dt + 1e-5f, "bounded frame travel");
        distance += next;
        remaining = Math.Max(0f, remaining - dt);
    }
    Check(Math.Abs(distance - (online ? 3.08528f : total)) < .0001f, "frame-rate-independent distance");
}
var random = new Random(73);
for (int run = 0; run < 128; run++)
{
    float remaining = CostaRoll.SoloDuration, distance = 0f;
    while (remaining > 0f)
    {
        float dt = .004f + (float)random.NextDouble() * .095f;
        distance += CostaRoll.Distance(remaining, dt);
        remaining = Math.Max(0f, remaining - dt);
    }
    Check(Math.Abs(distance - total) < .0001f, "irregular frame pacing");
}
Check(CostaRoll.Distance(.006f, .07f) < .03f, "does not move for the rest of the last frame");
Check(CostaRoll.Distance(0f, .03f) == 0f && CostaRoll.Distance(.11f, 0f) == 0f, "zero frame or expired roll");
Check(CostaRoll.Blocked(true, .12f, .025f) && !CostaRoll.Blocked(false, .12f, .025f), "wall, not an arbitrary slow frame");
Check(!CostaRoll.Blocked(true, .12f, .10f) && !CostaRoll.Blocked(true, .001f, 0f), "allows glancing contact");
Check(CostaRoll.Progress(CostaRoll.Duration) == 0f && CostaRoll.Progress(0f) == 1f, "pose advances with displacement");
Check(CostaRoll.RemoteProgress(-1f, .1f) == -1f && CostaRoll.RemoteProgress(1f, 0f) == -1f, "inactive and ended remote poses");
Check(CostaRoll.RemoteProgress(.55f, CostaRoll.Duration) == -1f, "stale packet cannot freeze a finished roll");
Check(Math.Abs(CostaRoll.RemoteProgress(.5f, CostaRoll.Duration * .25f) - .75f) < .0001f, "remote clock matches local");
Check(CostaRoll.VisualLift(0f) == 0f && CostaRoll.VisualLift(1f) == 0f, "no height jump at endpoints");
Check(CostaRoll.VisualLift(.4f) > .39f && CostaRoll.VisualLift(.65f) < -.15f, "corrects both sinking and floating");
for (int i = 0; i < 100; i++)
{
    float a = i / 100f, b = (i + 1) / 100f;
    Check(CostaRoll.Tuck(a) >= 0f && CostaRoll.Tuck(a) <= 1f && Math.Abs(CostaRoll.Tuck(a) - CostaRoll.Tuck(b)) < .065f, "continuous tucked silhouette");
    Check(CostaRoll.Speed(a) >= CostaRoll.Speed(b) && CostaRoll.Speed(a, true) >= CostaRoll.Speed(b, true), "progressive braking");
    Check(Math.Abs(CostaRoll.VisualLift(a) - CostaRoll.VisualLift(b)) < .051f, "visual lift is continuous");
}
Check(CostaRoll.BlocksFootActions(.12f, false) && CostaRoll.BlocksFootActions(0f, true) &&
    !CostaRoll.BlocksFootActions(0f, false), "roll and slide both lock foot actions");
Check(CostaRoll.AuthorizedWindow(40f, 40.1f) && !CostaRoll.AuthorizedWindow(40.1f, 40.1f) &&
    !CostaRoll.AuthorizedWindow(0f, 0f), "host stops stale roll at its deadline");

var clock = new CostaRemoteRollClock();
clock.Observe(.15f, 10f, true);
for (int f = 1; f <= 28; f++)
{
    float now = 10f + f * .02f;
    clock.Observe(.15f, now, false);
    if (f < 17) Check(clock.Sample(now) > .15f, "unchanged broadcasts do not restart extrapolation");
    if (f > 19) Check(clock.Sample(now) < 0f, "duplicate snapshots cannot hold a finished roll");
}
clock.Observe(.29f, 10.59f, false);
Check(clock.Sample(10.60f) < 0f, "late progress cannot replay a finished roll");
clock.Observe(-1f, 10.71f, false);
clock.Observe(.04f, 11.32f, false);
float before = clock.Sample(11.44f);
clock.Observe(.22f, 11.44f, false);
Check(clock.Sample(11.44f) >= before, "slower progress packet cannot rewind visual pose");
clock.Observe(.11f, 11.46f, false);
Check(clock.Sample(11.46f) >= before, "out-of-order progress cannot rewind visual pose");
clock.Observe(.12f, 11.5f, true);
Check(Math.Abs(clock.Sample(11.5f) - .12f) < 1e-6f, "teleport or reuse anchors a new position");

var door = new CostaDoorRevision();
Check(!door.TryBegin(40, 0f) && door.TryBegin(40, .51f), "first valid door transition");
for (int i = 0; i < 150; i++)
    Check(!door.TryBegin(40, .51f), "same door revision cannot replay when snapshots stall");
Check(door.TryBegin(41, .6f), "new revision starts the next boarding");
Check(!door.TryBegin(40, .7f) && !door.TryBegin(42, float.PositiveInfinity), "out-of-order or invalid door sample");
door = default;
Check(door.TryBegin(int.MaxValue, .51f) && door.TryBegin(int.MinValue, .52f) &&
    !door.TryBegin(int.MaxValue, .50f), "door serial wrap");
door = default;
Check(door.TryBegin(41, .6f), "pooled player can start on the same numeric revision");
Check(CostaRoll.Tuck(0f) == 0f && CostaRoll.Tuck(.5f) == 1f && CostaRoll.Tuck(1f) == 0f, "tuck endpoints");
Console.WriteLine($"Roll: {checks} checks passed; {total:F2} m in {CostaRoll.SoloDuration:F2} s.");
