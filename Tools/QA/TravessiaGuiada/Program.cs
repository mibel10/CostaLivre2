using System;
using Travessia = CostaLivre.CostaTravessiaGuiada;

int testes = 0;
void Ok(bool certo, string caso)
{
    testes++;
    if (!certo) throw new Exception(caso);
}

// Os dois berços e a faixa de navegação são os mesmos de CostaArquipelago.
var marina = (x: 89.6f, z: 58f);
var ilha = (x: 132.1f, z: 62f);
foreach (int fps in new[] { 10, 15, 20, 30, 60, 120, 240 })
foreach (bool ida in new[] { false, true })
foreach (float rumo in new[] { -720f, -9f, 0f, 25f, 90f, 165f, 270f, 359f, 721f })
{
    Travessia a = default;
    var p0 = ida ? marina : ilha;
    var p1 = ida ? ilha : marina;
    Ok(a.Iniciar(p0.x,p0.z,p1.x,p1.z,rumo) && a.Ativa, "partida");
    Ok(a.X == p0.x && a.Z == p0.z && a.Rumo is >= 0f and < 360f, "partida exata");
    float prev = a.X;
    int n = 0, atracou = 0;
    while (a.Ativa && n < 20 * fps)
    {
        if (a.Avancar(1f/fps, 0f, 0f) == Travessia.Resultado.Atracou) atracou++;
        Ok(a.X is >= 89f and <= 133f && a.Z is >= 42f and <= 77f, "só água navegável");
        Ok(ida ? a.X >= prev : a.X <= prev, "movimento não reverte direção");
        Ok(a.Rumo is >= 0f and < 360f && a.Velocidade is >= 0f and <= 8f, "rumo e manete válidos");
        float frac = (a.X - p0.x) / (p1.x - p0.x);
        Ok(Math.Abs(a.Z - (p0.z + frac * (p1.z - p0.z))) < .00003f, "não sai do corredor das boias");
        prev = a.X; n++;
    }
    Ok(!a.Ativa && atracou == 1 && a.X == p1.x && a.Z == p1.z && a.Velocidade == 0f, "atracação única e exata");
    Ok(Math.Abs(n / (float)fps - Travessia.Duracao) <= 1.5f / fps, "tempo estável");
    Ok(a.Avancar(1f, 1f, 1f) == Travessia.Resultado.Nenhum, "manual só fora da guia");
}
{
    Travessia a = default;
    Ok(a.Iniciar(marina.x, marina.z, ilha.x, ilha.z, 90f), "começou");
    for (int i=0; i<30; ++i)
        Ok(a.Avancar(1f/60f, 1f, .9f) == Travessia.Resultado.Navegando, "herança do movimento não toma o controle");
    a.Avancar(1f/60f, .1f, .12f);
    Ok(a.Avancar(1f/60f, .32f, 0f) == Travessia.Resultado.Navegando, "zona morta evita ruído");
    float pos = a.X, rumo = a.Rumo, vel = a.Velocidade;
    Ok(a.Avancar(1f/60f, -.55f, 0f) == Travessia.Resultado.Assumiu, "verdadeiro leme toma o controle");
    Ok(!a.Ativa && a.X == pos && a.Rumo == rumo && a.Velocidade == vel, "tomada de leme não teleporta");
    a.Iniciar(ilha.x, ilha.z, marina.x, marina.z, -25f);
    a.Avancar(.05f, 0f, 0f);
    Ok(a.Avancar(.02f, 0f, -.6f) == Travessia.Resultado.Assumiu, "gatilho negativo também assume");
    a.Iniciar(marina.x, marina.z, ilha.x, ilha.z, 0f);
    Ok(a.Avancar(float.NaN, 0f, 0f) == Travessia.Resultado.Nenhum && a.Ativa && a.X == marina.x, "delta inválido");
    Ok(a.Avancar(.0f, 1f, 1f) == Travessia.Resultado.Nenhum && a.Ativa && a.X == marina.x, "pausa não aceita entrada nem tempo");
    Ok(a.Avancar(500f, float.NaN, float.PositiveInfinity) == Travessia.Resultado.Navegando && a.Ativa && a.X == marina.x,
        "hitch limita progresso");
    a.Cancelar();
    Ok(!a.Ativa && a.Avancar(.1f, 0f, 0f) == Travessia.Resultado.Nenhum, "cancelamento idempotente");
    Ok(!a.Iniciar(0f,0f,200f,200f,0f) && !a.Ativa, "proíbe curso fora da escala");
    Ok(!a.Iniciar(float.NaN,0f,1f,1f,0f) && !a.Ativa, "origem inválida");
    Ok(!a.Iniciar(0f,0f,4f,1f,float.NegativeInfinity) && !a.Ativa, "rumo inválido");
}
foreach(int fps in new[]{10,20,30,60,120,240})
foreach(bool ida in new[]{false,true})
{
    var p0=ida?marina:ilha;var p1=ida?ilha:marina;
    Travessia a=default;
    Ok(a.Iniciar(p0.x,p0.z,p1.x,p1.z,90f,true)&&a.Panoramica,"passeio");
    int n=0;float antes=a.Restante;
    while(a.Ativa&&n<20*fps){
        a.Avancar(1f/fps,0,0);n++;
        Ok(a.Restante<=antes&&a.Restante>=0f,"tempo regressivo");
        Ok(a.X>=89.6f&&a.X<=132.1f&&a.Z>=58f&&a.Z<=62f,"mesmo corredor");
        Ok(a.Velocidade>=0f&&a.Velocidade<=5f,"passeio mais lento");
        antes=a.Restante;
    }
    Ok(!a.Ativa&&a.X==p1.x&&a.Z==p1.z&&Math.Abs(n/(float)fps-16.14f)<.15f,"chegada certa");
}
Console.WriteLine($"{testes:N0} verificações da Travessia Guiada passaram.");
