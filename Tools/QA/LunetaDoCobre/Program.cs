using System;
using CostaLivre;
using Luneta = CostaLivre.CostaLunetaDoCobre;

int testes = 0;
void Ok(bool ok, string caso)
{
    testes++;
    if (!ok) throw new Exception(caso);
}

Luneta l = default;
l.Iniciar();
Ok(l.Vista == Luneta.Panorama.Vila && l.Abertura == 48f, "vista inicial");
Ok(!l.Controlar(.9f, 0f, .1f, 0), "não herda movimento de entrada");
Ok(!l.Controlar(.3f, 0f, .1f, 0) && !l.Controlar(.9f, 0f, .1f, 0), "rearme em zona neutra");
l.Controlar(.2f, 0f, .1f, 0);
Ok(l.Controlar(.9f, 0f, .1f, 0) && l.Vista == Luneta.Panorama.Travessia && l.Abertura == 36f, "avanço e zoom inicial");
for (int i=0; i<500; ++i) Ok(!l.Controlar(.8f, 0f, 1f/60f, 0), "não repete enquanto segura");
Ok(l.Controlar(0f, 0f, .1f, 1) && l.Vista == Luneta.Panorama.SantaLuz, "próxima por toque");
Ok(l.Controlar(0f, 0f, .1f, 80) && l.Vista == Luneta.Panorama.Vila, "gira na última, um evento por quadro");
Ok(l.Controlar(0f, 0f, .1f, -80) && l.Vista == Luneta.Panorama.SantaLuz, "giro reverso");
Ok(l.Controlar(.99f, 0f, .1f, 1) && l.Vista == Luneta.Panorama.Vila, "analógico e toque simultâneos não duplicam");
Ok(!l.Controlar(.99f, 0f, .1f, 0), "segurar depois do toque não muda novamente");
foreach (int fps in new[] { 15, 20, 30, 60, 120, 240 })
{
    l.Iniciar();
    for (int i=0; i<fps; ++i) l.Controlar(0f, .5f, 1f/fps, 0);
    Ok(Math.Abs(l.Abertura - 37.5f) < .002f, "zoom tem velocidade consistente entre FPS");
    for (int i=0; i<500; ++i) l.Controlar(0f, 1f, 1f/fps, 0);
    Ok(l.Abertura == Luneta.ZoomMin, "zoom mínimo");
    for (int i=0; i<720; ++i) l.Controlar(0f, -1f, 1f/fps, 0);
    Ok(l.Abertura == Luneta.ZoomMax, "zoom máximo");
}
l.Iniciar();
l.Controlar(0f, 1f, 300, 0);
Ok(l.Abertura is > 46f and < 48f, "travada não dá zoom máximo");
float abertura = l.Abertura;
l.Controlar(float.NaN, float.PositiveInfinity, -.1f, 0);
l.Controlar(0f, 1f, float.PositiveInfinity, 0);
Ok(l.Abertura == abertura, "entradas inválidas ignoradas");

int subiu = 0, baixou = 0, virou = 0;
foreach (float chuva in new[] { 0f, .12f, .5f, 1f })
foreach (int minuto in System.Linq.Enumerable.Range(0, 24*60))
{
    float hora = minuto / 60f;
    var leitura = Luneta.Leitura(hora, chuva);
    Ok(leitura.Cm == (int)MathF.Round(CostaClimaVisual.MareDaOrla(hora, chuva) * 100f), "mesma simulação do nível do mar");
    Ok(leitura.Cm is >= -19 and <= 27, "escala física visual");
    subiu += leitura.Fase == Luneta.Mare.Subindo ? 1 : 0;
    baixou += leitura.Fase == Luneta.Mare.Baixando ? 1 : 0;
    virou += leitura.Fase == Luneta.Mare.Estavel ? 1 : 0;
}
Ok(subiu > 0 && baixou > 0 && virou > 0, "três fases existem");
foreach (float chuva in new[] { 0f, .5f, 1f })
{
    var antes = Luneta.Leitura(23.999f, chuva);
    var depois = Luneta.Leitura(.001f, chuva);
    Ok(antes.Fase == depois.Fase && Math.Abs(antes.Cm - depois.Cm) <= 1, "passagem contínua pela meia-noite");
}
Console.WriteLine($"{testes:N0} verificações da Luneta do Cobre passaram.");
