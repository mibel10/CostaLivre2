// Fora do Player; requer só .NET 8. A partir da raiz do repositório (shell POSIX):
// d=$(mktemp -d); dotnet new console -f net8.0 -o "$d" --no-restore
// cp Tools/CameraSmokeTests/Program.cs Assets/HarborPrototype/CostaCameraViaria.cs "$d/"
// dotnet run -c Release --project "$d"
using System;
using CostaLivre;

int checks = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    checks++;
}
bool Near(float a, float b) => Math.Abs(a - b) < .0002f;
CostaCameraViaria Drive(int hz, float speed, float turn, float drift, float steer, float road, float comfort)
{
    CostaCameraViaria state = default;
    for (int i = 0; i < hz; ++i)
        state.Avancar(1f / hz, speed, turn, drift, steer, road, comfort);
    return state;
}

var reference = Drive(60, 25f, 42f, 5f, 8f, 0f, .65f);
Check(reference.Curva > 0f && reference.Lado > 0f, "the bend must become visible");
foreach (int hz in new[] { 24, 30, 45, 60, 90, 120, 144 })
{
    var car = Drive(hz, 25f, 42f, 5f, 8f, 0f, .65f);
    var left = Drive(hz, 25f, -42f, -5f, -8f, 0f, .65f);
    Check(Near(car.Curva, reference.Curva) && Near(car.Lado, reference.Lado) &&
        Near(car.Lente, reference.Lente) && Near(car.Horizonte, reference.Horizonte) &&
        Near(car.Elevacao, reference.Elevacao), "refresh rate changed the response");
    Check(Near(car.Curva, -left.Curva) && Near(car.Lado, -left.Lado) &&
        Near(car.Horizonte, left.Horizonte) && Near(car.Elevacao, left.Elevacao), "asymmetric corner");
    var road = Drive(hz, 60f, 0f, 0f, 0f, 1f, 1f);
    var city = Drive(hz, 60f, 0f, 0f, 0f, 0f, 1f);
    Check(road.Horizonte > city.Horizonte && road.Lente > city.Lente &&
        road.Lente <= 3f && road.Lado == 0f, "straight road framing");
    Check(Drive(hz, 22f, 0f, -14f, 0f, 0f, 1f).Curva < 0f, "measured path");
    Check(Drive(hz, 22f, 255f, 0f, 0f, 0f, 1f).Curva == 0f, "network yaw jump");
    Check(Drive(hz, -8f, 42f, 5f, 8f, 1f, 1f).Lente == 0f, "reverse");
    Check(Drive(hz, 2f, 42f, 5f, 8f, 1f, 1f).Curva == 0f, "parking");
    car.Avancar(0f, 0f, 0f, 0f, 0f, 0f, 1f);
    Check(Near(car.Lado, reference.Lado), "pause");
    for (int i = 0; i < hz; ++i) car.Avancar(1f / hz, 0f, 0f, 0f, 0f, 0f, 1f);
    Check(Math.Abs(car.Curva) < .04f && Math.Abs(car.Lado) < .002f, "free look did not settle");
    left.Avancar(1f / hz, 40f, -45f, -8f, -12f, 0f, 0f);
    Check(left.Curva == 0f && left.Lado == 0f && left.Lente == 0f && left.Horizonte == 0f &&
        left.Elevacao == 0f, "reduced motion");
    var brake = Drive(hz, 39f, 0f, 0f, 0f, 1f, 1f);
    Check(brake.Frenagem == 0f, "no false brake on cruise");
    for (int i = 1; i <= hz; ++i)
        brake.Avancar(1f / hz, 39f - 10f * i / hz, 0f, 0f, 0f, 1f, 1f);
    Check(Near(brake.Frenagem, .5f * (1f - (float)Math.Exp(-10))), "brake damping per second");
    brake.Avancar(1f / hz, 28f, 0f, 0f, 0f, 1f, 0f);
    Check(brake.Frenagem == 0f, "comfort override");
    brake.Avancar(1f / hz, 44f, 0f, 0f, 0f, 1f, 1f);
    brake.Avancar(1f / hz, 15f, 0f, 0f, 0f, 1f, 1f);
    Check(brake.Frenagem == 0f, "correction is not braking");
    brake.Avancar(.6f, 8f, 0f, 0f, 0f, 1f, 1f);
    Check(brake.Frenagem == 0f, "hitch is not braking");
    float exposure = -.73f;
    for (int i = 0; i < hz; ++i)
    {
        float next = CostaCameraViaria.Adaptar(exposure, .65f, 1f, 1f / hz);
        Check(next >= exposure && next <= .65f, "exposure overshoot");
        exposure = next;
    }
    Check(Near(exposure, (float)(.65 - 1.38 * Math.Exp(-6))), "exposure rate");
    foreach (bool entering in new[] { false, true })
    {
        float duration = entering ? 1.10f : .58f;
        float last = entering ? 0f : 1f, previous = last;
        for (int i = 0; i <= Math.Ceiling(duration * hz); ++i)
        {
            float time = Math.Min(1f, i / (duration * hz));
            float body = CostaCameraViaria.Travessia(entering, time);
            float eye = CostaCameraViaria.Cabine(entering, time);
            Check(entering ? body >= last && eye >= previous : body <= last && eye <= previous, "door direction");
            Check(Math.Abs(eye - previous) * hz < 3f && Math.Abs(body - last) * hz < 2.7f, "door cut");
            if (entering && time <= .40f) Check(eye == 0f, "cancel left camera inside");
            last = body;
            previous = eye;
        }
        Check(last == (entering ? 1f : 0f) && previous == last, "handover not complete");
    }
}

float carWind = 0f, bikeWind = 0f, window = 0f, seat = 0f;
for (int i = 0; i <= 1000; ++i)
{
    float speed = i * .08f;
    float a = CostaCameraViaria.Vento(speed, false);
    float b = CostaCameraViaria.Vento(speed, true);
    Check(a >= carWind && b >= bikeWind && a <= b && b <= 1f, "wind envelope");
    if (speed < 4.5f) Check(a == 0 && b == 0, "low-speed wind");
    carWind = a; bikeWind = b;
    var (w, s) = CostaCameraViaria.Arco(i * .001f);
    Check(w >= window && s >= seat && s <= w && w <= 1f, "window and seat path");
    Check(w - window < .0021f && s - seat < .003f, "arc jerk");
    window = w; seat = s;
}
Check(window == 1f && seat == 1f && carWind == .7f && bikeWind == 1f, "endpoints");
Check(CostaCameraViaria.Vento(float.NaN, true) == 0f, "invalid speed");
Check(CostaCameraViaria.Adaptar(-.28f, -.28f, 1f, .016f) == -.28f, "false exposure pulse");
Check(CostaCameraViaria.Adaptar(.12f, -.2f, 0f, 0f) == -.2f, "reference when idle");
Check(CostaCameraViaria.Adaptar(float.NaN, .3f, 1f, .033f) == .3f, "invalid exposure");
reference.Avancar(.02f, float.NaN, 1f, 1f, 1f, 0f, 1f);
Check(reference.Curva == 0f && reference.Lente == 0f, "invalid trajectory");

var jitter = new Random(8724);
for (int i = 0; i < 25000; ++i)
{
    float Value() => (float)(jitter.NextDouble() * 2 - 1);
    reference.Avancar(Math.Abs(Value()) * .4f, Value() * 80f, Value() * 240f, Value() * 180f,
        Value() * 13f, Value() * 2f, Value() * 1.8f);
    Check(Math.Abs(reference.Curva) <= 15f && Math.Abs(reference.Lado) <= .46f &&
        reference.Lente is >= 0f and <= 3f && reference.Horizonte is >= -1.14f and <= 3.55f &&
        reference.Elevacao is >= 0f and <= .38f, "trajectory exceeded visual budget");
}
Console.WriteLine($"{checks} camera, exposure and wind checks OK (pure C#, no rendering).");
