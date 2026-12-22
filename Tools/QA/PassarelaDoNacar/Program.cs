using System;
using Ponte = CostaLivre.CostaPassarelaDoNacar;

int testes = 0;
void Ok(bool certo, string caso)
{
    testes++;
    if (!certo) throw new Exception(caso);
}

foreach (int fps in new[] { 10, 20, 30, 60, 120, 240 })
{
    float dt = 1f/fps;
    Ponte p = default;
    Ok(!p.Ativa && !p.Apoio && p.Angulo == -84f, "retraída de início");
    p.Alternar();
    for (int i = 0; i < 3*fps; ++i)
    {
        p.Avancar(dt, true);
        Ok(p.Estado == Ponte.Fase.Baixando && p.Progresso == 0f && !p.Apoio, "não baixa sobre ninguém");
    }
    int segundos = 0;
    while (p.Estado == Ponte.Fase.Baixando && segundos++ < fps*2)
    {
        float antes = p.Angulo;
        p.Avancar(dt, false);
        Ok(p.Angulo >= antes && p.Angulo <= 0f, "descida monotônica");
        Ok(p.Apoio == (p.Estado == Ponte.Fase.Aberta), "colisor só quando assenta");
    }
    Ok(p.Estado == Ponte.Fase.Aberta && p.Apoio && p.Angulo == 0f, "passagem pronta");
    p.Avancar(0f, true);
    p.Avancar(float.NaN, true);
    Ok(p.Estado == Ponte.Fase.Aberta && p.Apoio, "pausa conserva apoio");
    p.Alternar();
    Ok(p.Estado == Ponte.Fase.Esperando && p.Apoio, "pedido de recolher mantém apoio");
    for (int i = 0; i < 10*fps; ++i)
    {
        p.Avancar(dt, true);
        Ok(p.Estado == Ponte.Fase.Esperando && p.Apoio, "ocupação contínua impede recolher");
    }
    for (int i = 0; i < fps; ++i)
    {
        p.Avancar(dt, (i & 1) == 0);
        Ok(p.Apoio, "ocupação intermitente zera janela");
    }
    p.Alternar();
    Ok(p.Apoio && p.Estado == Ponte.Fase.Aberta, "cancelar fechamento reabre o tempo");
    for (int i = 0; i < 25*fps; ++i)
    {
        p.Avancar(dt, true);
        Ok(p.Apoio, "auto-recolhimento adiado com gente");
    }
    Ok(p.Estado == Ponte.Fase.Esperando, "o prazo automático expira");
    int livres = 0;
    while (p.Estado == Ponte.Fase.Esperando && livres++ < fps)
        p.Avancar(dt, false);
    Ok(livres * dt >= Ponte.TempoLivre && p.Estado == Ponte.Fase.Subindo && !p.Apoio, "libera por tempo contínuo");
    float parcial = p.Progresso;
    p.Avancar(dt, true);
    Ok(p.Progresso == parcial && !p.Apoio, "folha móvel não avança se alguém voltar");
    for (int i = 0; i < 3*fps; ++i) p.Avancar(dt, false);
    Ok(!p.Ativa && !p.Apoio && p.Angulo == -84f, "guardada com segurança");
    p.Alternar();
    p.Avancar(3600, false);
    Ok(p.Progresso > 0 && p.Progresso < .10f, "travada limita passo");
    p.PedirRecolher();
    Ok(p.Estado == Ponte.Fase.Subindo && !p.Apoio, "abandono durante descida reverte sem colisão");
    p.Limpar();
    Ok(!p.Ativa && !p.Apoio, "limpeza retorna ao estado fechado");
}

float zSulPiscina = 56f - 7.3f*.5f, zNortePiscina = 56f + 7.3f*.5f;
float zSulDeck = 48.35f, zNorteDeck = 48.35f + 14.05f;
float bordaReal = .76f + .036f;
Ok(Ponte.PivotZRelativo < zSulPiscina && Ponte.PivotZRelativo+Ponte.Comprimento > zNortePiscina,
    "a folha cobre as quatro juntas das muretas externas");
Ok(Ponte.SulSeco > zSulDeck && Ponte.NorteSeco < zNorteDeck, "ambas rampas terminam no piso do Resort");
Ok(Ponte.Topo > bordaReal && Ponte.Topo - bordaReal < .10f, "passa acima do mármore, sem degrau no tabuleiro");
Ok((Ponte.Topo-.045f)/(Ponte.PivotZRelativo+.125f-Ponte.SulSeco) < .45f &&
   (Ponte.Topo-.045f)/(Ponte.NorteSeco-(Ponte.PivotZRelativo+Ponte.Comprimento-.125f)) < .45f,
   "rampas inclinadas abaixo de 24,3 graus");
for (float z=Ponte.SulSeco; z<=Ponte.NorteSeco; z+=.01f)
{
    Ok(Ponte.NaPassarela(Ponte.CentroX, Ponte.Topo, z), "centro da passagem protegido");
    Ok(Ponte.NaPassarela(Ponte.CentroX+Ponte.Largura*.5f+.33f, Ponte.Topo, z), "borda e raio de player protegidos");
}
Ok(!Ponte.NaPassarela(10.56f,.03f,51.01f), "manivela sul não ocupa suporte");
Ok(!Ponte.NaPassarela(10.56f,.03f,61.30f), "manivela norte não ocupa suporte");
Console.WriteLine($"{testes:N0} verificações da Passarela do Nácar passaram.");
