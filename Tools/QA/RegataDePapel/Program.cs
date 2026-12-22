using System;
using Regata = CostaLivre.CostaRegataDePapel;

int testes = 0;
void Ok(bool esperado, string caso)
{
    testes++;
    if (!esperado) throw new Exception(caso);
}
foreach (int fps in new[] { 10, 20, 30, 60, 120, 240 })
foreach (bool espelho in new[] { false, true })
{
    Regata r = default;
    r.Iniciar(espelho);
    int acertos = 0;
    for (int t = 0; t < fps * 40 && r.Ativa; t++)
    {
        float erro = r.CentroDaPorta(r.Portas) - r.X;
        bool freio = Math.Abs(erro) > .38f && Regata.AlturaDaPorta(r.Portas) - r.Avanco < .62f;
        float leme = Math.Clamp(erro * 3.8f - r.Vento / 2.68f, -1f, 1f);
        if (r.Avancar(1f / fps, leme, freio) > 0) acertos++;
        Ok(r.X is >= -.93f and <= .93f, "margem do canal");
        Ok(r.Pontos <= r.Portas && r.Portas <= Regata.Total, "cruzamento único");
    }
    Ok(r.Terminou && !r.Ativa, "chegada");
    Ok(acertos == r.Pontos && acertos == Regata.Total && r.MelhorSerie == Regata.Total && r.Medalha == 3,
        $"perfaz todas as boias no ouro a {fps} fps / {espelho}: {r.Pontos}");
    Ok(r.Avancar(.1f, 1f, false) == 0 && r.Pontos == Regata.Total, "resultado imutável");
    r.Cancelar();
    Ok(!r.Ativa && !r.Terminou && r.Portas == 0, "cancelamento");
}
{
    Regata a = default, b = default, c = default;
    a.Iniciar(false); b.Iniciar(true); c.Iniciar(false);
    a.Avancar(float.NaN, 1f, false);
    a.Avancar(float.PositiveInfinity, 1f, false);
    a.Avancar(-1f, 1f, false);
    Ok(a.Avanco == 0f, "delta inválido");
    a.Avancar(3600, float.NaN, false);
    Ok(a.Avanco is >= .09f and <= .11f && float.IsFinite(a.X), "travada e eixo inválido");
    a.Iniciar(false);
    for (int i = 0; i < 120; i++)
    {
        a.Avancar(Regata.Ritmo, .8f, false);
        b.Avancar(Regata.Ritmo, -.8f, false);
        c.Avancar(Regata.Ritmo, .8f, true);
        Ok(Math.Abs(a.X+b.X) <= 1e-6f && a.Avanco == b.Avanco, "espelho exato");
    }
    Ok(c.Avanco < a.Avanco * .55f && c.X <= a.X, "freio tem efeito");
    a.Iniciar(false);
    for (int i = 0; i < 400 && a.Ativa; i++) a.Avancar(.1f, 1f, false);
    Ok(a.Portas == Regata.Total && a.Pontos == 0 && a.Medalha == 0, "bater na margem não pontua");
}
foreach(int fps in new[]{10,20,30,60,120,240})
foreach(bool espelho in new[]{false,true})
{
    Regata normal=default, treino=default;
    normal.Iniciar(espelho);
    treino.Iniciar(espelho,true);
    Ok(normal.MeiaPortaAtual==Regata.MeiaPorta && treino.MeiaPortaAtual>.30f,"largura separada");
    int frames=0;
    for(;frames<fps*70&&treino.Ativa;frames++)
    {
        float erro=treino.CentroDaPorta(treino.Portas)-treino.X;
        float leme=Math.Clamp(erro*3.8f-treino.Vento/2.68f,-1f,1f);
        normal.Avancar(1f/fps,leme,false);
        treino.Avancar(1f/fps,leme,false);
        Ok(treino.Pontos<=treino.Portas && treino.Medalha==0,"treino sem medalha");
        if(normal.Ativa) Ok(treino.Avanco<=normal.Avanco+.001f,"ritmo relaxado");
    }
    Ok(treino.Terminou&&treino.Pontos==Regata.Total&&treino.Medalha==0,"treino completo");
    treino.Cancelar();
    treino.Iniciar(false);
    Ok(!treino.Treino&&treino.MeiaPortaAtual==Regata.MeiaPorta,"volta ao desafio original");
}
Console.WriteLine($"{testes:N0} verificações da Regata de Papel passaram.");
