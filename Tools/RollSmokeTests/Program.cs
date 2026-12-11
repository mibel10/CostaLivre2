using CostaLivre;

int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    checks++;
}

float total = CostaRoll.Duration * (CostaRoll.PeakSpeed + CostaRoll.ExitSpeed) * .5f;
Check(Math.Abs(total - 3.19f) < .002f, "keeps the practical travel distance");
Check(CostaRoll.Duration < .69f && CostaRoll.Cooldown > CostaRoll.Duration + CostaRoll.PacketGrace,
    "shorter roll with bounded recovery");
foreach (bool online in new[] { false, true })
foreach (int hz in new[] { 15, 24, 30, 45, 60, 90, 120, 165 })
{
    float remaining = CostaRoll.Duration, distance = 0f, dt = 1f / hz;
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
    float remaining = CostaRoll.Duration, distance = 0f;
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
    Check(CostaRoll.Speed(a) >= CostaRoll.Speed(b) && CostaRoll.Speed(a, true) >= CostaRoll.Speed(b, true), "progressive braking");
    Check(Math.Abs(CostaRoll.VisualLift(a) - CostaRoll.VisualLift(b)) < .051f, "visual lift is continuous");
}
Console.WriteLine($"Roll: {checks} checks passed; {total:F2} m in {CostaRoll.Duration:F2} s.");
