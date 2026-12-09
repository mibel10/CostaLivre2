using CostaLivre;

var checks = 0;
void Check(bool valid, string label)
{
    if (!valid) throw new InvalidOperationException(label);
    ++checks;
}
bool Near(float a, float b) => MathF.Abs(a - b) < .00001f;
float First(bool walking, bool sprint, bool crouched)
{
    var state = new CostaPulsoDisparo();
    return state.Disparar(0, 0f, .01f, walking, sprint, crouched);
}

var stand = First(false, false, false);
Check(Near(stand, .01f), "first stationary shot retains base spread");
Check(First(true, false, false) > stand, "walking raises spread");
Check(First(true, true, false) > First(true, false, false), "sprinting adds further spread");
Check(First(false, false, true) < stand, "stationary crouch stabilizes");
var pulse = new CostaPulsoDisparo();
var first = pulse.Disparar(3, 1f, .01f, false, false, false);
Check(Near(first, .01f), "first rifle shot");
var firedAgain = pulse.Disparar(3, 1.06f, .01f, false, false, false);
Check(firedAgain > first, "short rifle burst blooms");
for (int i = 0; i < 240; ++i)
{
    var cone = pulse.Disparar(3, 1.1f + .04f * i, .01f, false, false, false);
    Check(cone <= .017801f && cone >= .01f, "rapid shots remain bounded");
}
Check(Near(pulse.Disparar(3, 20f, .01f, false, false, false), stand), "bloom recovers after cease fire");
Check(Near(pulse.Disparar(2, 20.01f, .01f, false, false, false), stand), "changing weapons discards previous bloom");
Check(Near(pulse.Disparar(2, 1f, .01f, false, false, false), stand), "restart/clock reversal clears bloom");
Console.WriteLine($"{checks} verificações de dispersão passaram.");
