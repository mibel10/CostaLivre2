using System;
using CostaLivre;
using UnityEngine;

int testes = 0;
void Verificar(bool ok, string motivo)
{
    if (!ok) throw new Exception(motivo);
    testes++;
}
Vector3 Projetar(Vector3 v, Vector3 eixo) => v - eixo * Vector3.Dot(v, eixo);
Vector3 Cotovelo(Vector3 alvo, Vector3 polo)
{
    const float braco = .30444f, antebraco = .25842f;
    Vector3 eixo = alvo.normalized;
    float d = Mathf.Clamp(alvo.magnitude, Mathf.Abs(braco - antebraco) + .005f, braco + antebraco - .005f);
    float a = (d * d + braco * braco - antebraco * antebraco) / (2 * d);
    return eixo * a + polo * Mathf.Sqrt(braco * braco - a * a);
}
foreach (float lado in new[] { -1f, 1f })
{
    Vector3 preferencia = new(.6f * lado, -1f, 0f);
    Vector3 a = new Vector3(.6f * lado, -1f, .011f).normalized * .41f;
    Vector3 b = new Vector3(.6f * lado, -1f, -.011f).normalized * .41f;
    var memoria = new CostaPoloDaMao();
    Vector3 p0 = memoria.Amostrar(a, preferencia, Vector3.forward, 2, 1);
    Vector3 p1 = memoria.Amostrar(b, preferencia, Vector3.forward, 2 + 1d / 60d, 2);
    Vector3 old0 = Projetar(preferencia, a.normalized).normalized;
    Vector3 old1 = Projetar(preferencia, b.normalized).normalized;
    Verificar(Vector3.Distance(Cotovelo(a, old0), Cotovelo(b, old1)) > .35f, "reprodução do salto do cotovelo");
    Verificar(Vector3.Distance(Cotovelo(a, p0), Cotovelo(b, p1)) < .03f, "dobrar sem inverter perto do polo singular");
    Verificar(Vector3.Distance(p1, memoria.Amostrar(b, preferencia, Vector3.back, 2.03, 2)) < .0001f,
        "a mesma amostra não volta a avançar a dobra");
    Verificar(memoria.Amostrar(new(float.NaN, 1, 2), preferencia, p1, 2.04, 3) == Vector3.zero, "alvo inválido");
    Verificar(memoria.Amostrar(new(float.MaxValue, 1, 2), preferencia, p1, 2.04, 3) == Vector3.zero, "alvo excessivo");
    for (int i = 0; i < 240; i++)
    {
        float t = i * Mathf.PI / 120f;
        var alvo = new Vector3(.35f * Mathf.Cos(t), -.2f, .35f * Mathf.Sin(t));
        Vector3 polo = memoria.Amostrar(alvo, preferencia, Vector3.forward, 3 + i / 60d, (uint)i + 4);
        Verificar(CostaPoloDaMao.Finito(polo) && Mathf.Abs(polo.sqrMagnitude - 1f) < .0001f &&
            Mathf.Abs(Vector3.Dot(alvo.normalized, polo)) < .0001f, "trajetória com polo normal e ortogonal");
        Vector3 e = Cotovelo(alvo, polo);
        Verificar(Mathf.Abs(e.magnitude - .30444f) < .0001f &&
            Mathf.Abs((alvo - e).magnitude - .25842f) < .0001f, "ossos não esticam");
    }
}
Console.WriteLine($"{testes} verificações de continuidade e alcance da mão (.NET, sem Unity Player).");
