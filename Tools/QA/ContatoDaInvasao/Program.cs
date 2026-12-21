using System;
using CostaLivre;
using Sinal = CostaLivre.CostaRaidContact.Sinal;

int testes = 0;
void Conferir(bool ok, string motivo)
{
    if (!ok)
        throw new InvalidOperationException(motivo);
    testes++;
}

var contato = new CostaRaidContact();
Conferir(contato.Tick(0f, false) == Sinal.Nada, "parede antes do encontro");
Conferir(contato.Tick(.25f, true) == Sinal.Aviso, "entrada visível anuncia ataque");
Conferir(contato.Tick(1.24f, true) == Sinal.Nada, "tempo de reação preservado");
Conferir(contato.Tick(1.25f, false) == Sinal.Nada, "a parede no quadro do disparo bloqueia");
Conferir(contato.Tick(1.5f, true) == Sinal.Aviso, "novo aviso depois de sair da cobertura");
Conferir(contato.Tick(2.49f, true) == Sinal.Nada, "cobertura reinicia todo o tempo de reação");
Conferir(contato.Tick(2.5f, true) == Sinal.Disparo, "exposição contínua continua perigosa");
Conferir(contato.Tick(3.84f, true) == Sinal.Nada, "cadência original preservada");
Conferir(contato.Tick(3.85f, true) == Sinal.Disparo, "segundo ataque após cadência");

float proximoImpacto = 0f;
Conferir(!CostaRaidContact.AplicarImpacto(10f, true, true, ref proximoImpacto), "esquiva não toma dano");
Conferir(!CostaRaidContact.AplicarImpacto(10f, false, false, ref proximoImpacto), "erro não toma dano");
Conferir(CostaRaidContact.AplicarImpacto(10f, false, true, ref proximoImpacto), "primeiro acerto mantido");
Conferir(!CostaRaidContact.AplicarImpacto(10f, false, true, ref proximoImpacto), "três invasores não acumulam no mesmo quadro");
Conferir(!CostaRaidContact.AplicarImpacto(10.6f, false, true, ref proximoImpacto), "janela impede rajada cumulativa");
Conferir(CostaRaidContact.AplicarImpacto(10.7f, false, true, ref proximoImpacto), "novo acerto permitido");

for (int fps = 10; fps <= 240; fps++)
{
    contato = default;
    for (int quadro = 0; quadro < 4 * fps; quadro++)
    {
        float agora = quadro / (float)fps;
        bool livre = agora < .9f || agora >= 2f;
        Sinal sinal = contato.Tick(agora, livre);
        if (agora < 3f)
            Conferir(sinal != Sinal.Disparo, "não há ataque antes do aviso seguido de exposição completa");
        else if (agora == 3f)
            Conferir(sinal == Sinal.Disparo, "ataque ocorre após a janela nos FPS testados");
    }
}

Console.WriteLine($"Contato da invasão: {testes:N0} verificações passaram (10–240 FPS simulados).");
