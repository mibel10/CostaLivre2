using Moto = CostaLivre.CostaMototaxiDaMare;

int total = 0;
void Check(bool condition, string note)
{
    if (!condition) throw new InvalidOperationException(note);
    total++;
}
bool Ponto(ref Moto m, float speed = 0, bool usar = true, Func<int, bool>? save = null, float dy = 0)
{
    var p = Moto.Ponto(m.Etapa, m.Abrigo, m.Noite);
    return m.Avancar(p.x, p.y + dy, p.z, speed, usar, save);
}
foreach (bool treinoNaChuva in new[] { false, true })
    foreach (bool noite in new[] { false, true })
    {
        Moto m = default;
        m.Iniciar(treinoNaChuva, noite);
        int pago = 0, saves = 0;
        bool Save(int valor) { pago += valor; saves++; return true; }
        Check(m.Estreia && !m.TemPassageiro && m.Etapa == Moto.Passo.RuaLeste, "Primeira rota ensina sem NPC");
        Check(!Ponto(ref m, dy: 2, save: Save), "Ponto em outro nível não avança");
        Check(Ponto(ref m, speed: 3, usar: false, save: Save), "Waypoint passa sem interação");
        Check(Ponto(ref m, speed: 3, usar: false, save: Save), "Subida da rampa");
        if (!treinoNaChuva) Check(Ponto(ref m, save: Save), "Treino seco vai até o alto");
        Check(!Ponto(ref m, speed: .95f, save: Save) && !Ponto(ref m, usar: false, save: Save), "É preciso parar e apertar usar");
        Check(Ponto(ref m, save: Save) && !m.Ativo && saves == 0 && pago == 0, "Final do treino sem prêmio ou save");
        foreach (bool chuva in new[] { false, true })
            for (int i = 0; i < 20; i++)
            {
                m.Iniciar(chuva, noite);
                Check(m.Etapa == Moto.Passo.Embarque && !m.TemPassageiro, "Novo embarque");
                m.Iniciar(!chuva, !noite);
                Check(m.Abrigo == chuva && m.Noite == noite, "Clima fixado durante a corrida");
                Check(!Ponto(ref m, speed: float.NaN, save: Save), "Velocidade inválida não embarca");
                Check(Ponto(ref m, save: Save) && m.TemPassageiro, "Passageiro sobe somente no embarque");
                Check(Ponto(ref m, save: Save) && Ponto(ref m, save: Save), "Viela e rampa sequenciais");
                if (!chuva) Check(Ponto(ref m, save: Save), "Seco usa segundo trecho do atalho");
                Check(m.Etapa == Moto.Passo.Desembarque, "Desembarque correto");
                int antes = pago, guardadas = saves, valor = chuva ? 85 : noite ? 135 : 115;
                if (i % 5 == 0)
                {
                    m.Cancelar();
                    Check(!m.Ativo && !m.TemPassageiro && saves == guardadas, "Cancelamento não paga nem mantém NPC");
                }
                else
                {
                    Check(Ponto(ref m, save: _ => false) && m.Ativo && m.TemPassageiro, "Falha de save permite repetir");
                    var p = Moto.Ponto(Moto.Passo.Desembarque, chuva, noite);
                    Check(Ponto(ref m, save: Save) && !m.Ativo && pago == antes + valor &&
                        !m.Avancar(p.x, p.y, p.z, 0, true, Save) && saves == guardadas + 1, "Recompensa exatamente uma vez");
                }
            }
    }
Console.WriteLine($"Mototáxi da Maré: {total} verificações de treino, embarque, rotas, cancelamento e pagamento.");
