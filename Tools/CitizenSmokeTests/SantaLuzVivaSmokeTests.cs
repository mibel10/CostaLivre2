using CostaLivre;
using Agenda = CostaLivre.CostaSantaLuzAgenda;
using Cena = CostaLivre.CostaSantaLuzAgenda.Cena;
using Fase = CostaLivre.CostaSantaLuzAgenda.FaseDeComercio;

internal static class SantaLuzVivaSmokeTests
{
    internal static void Executar(Action<bool, string> check)
    {
        var chuva = new Agenda.TempoDaCosta();
        check(!chuva.Atualizar(.43f, 0d), "a garoa não esvazia a praia");
        check(chuva.Atualizar(.44f, 1d), "a chuva da praia dispara o recolhimento");
        check(chuva.Atualizar(.21f, 2d), "um instante de sol não muda a agenda");
        check(chuva.Atualizar(.29f, 7d), "nova garoa interrompe a janela seca");
        check(chuva.Atualizar(.22f, 9d), "reinicia contagem da janela seca");
        check(chuva.Atualizar(.22f, 14.999d), "continua recolhido até o fim da janela seca");
        check(!chuva.Atualizar(.22f, 15d), "agenda da praia volta depois da janela seca");
        check(chuva.Atualizar(.70f, 16d) && chuva.Atualizar(float.NaN, 24d), "amostra inválida não muda o estado");
        check(!new Agenda.TempoDaCosta().Atualizar(.5f, double.NaN), "tempo inválido não dispara chuva");
        check(Agenda.RitmoDeAbrigo(true) > Agenda.RitmoDeAbrigo(false), "banhista apressa passo em direção ao teto");

        check(Agenda.IrAFeira(5, Cena.Orla, true, false, .21f, false) &&
            !Agenda.IrAFeira(5, Cena.Orla, true, true, .21f, false) &&
            !Agenda.IrAFeira(5, Cena.Orla, true, false, .42f, false) &&
            !Agenda.IrAFeira(5, Cena.Orla, true, false, .21f, true) &&
            !Agenda.IrAFeira(5, Cena.Orla, false, false, .21f, false) &&
            !Agenda.IrAFeira(3, Cena.Orla, true, false, .21f, false) &&
            !Agenda.IrAFeira(5, Cena.Praia, true, false, .21f, false),
            "o convite ambiente não substitui praia, abrigo ou fuga e vale só para visitantes locais");
        int praiaUtil = 0, praiaFimDeSemana = 0, orlaCedo = 0, orlaTarde = 0;
        for (int id = 1; id <= CostaCitizenRules.MaxIdentities; id++)
        {
            int vaga = Agenda.VizinhoCosteiro(id);
            bool preservado = id > 16 || id is 2 or 8 or 11 or 14;
            if (preservado) check(vaga == -1, "Linha 02 e outras cidades não mudam de agenda");
            for (int minuto = 0; minuto < 1440; minuto++)
            {
                float h = minuto / 60f;
                for (int folga = 0; folga < 2; folga++)
                {
                    var baseTurno = CostaCitizenRules.Compromisso(id, h, false, folga == 1);
                    var seco = baseTurno;
                    var umido = baseTurno;
                    Cena agendaSeca = Agenda.Agenda(id, h, folga == 1, false, ref seco);
                    Cena agendaChuva = Agenda.Agenda(id, h, folga == 1, true, ref umido);
                    if (preservado)
                    {
                        check(agendaSeca == Cena.Nenhuma && agendaChuva == Cena.Nenhuma &&
                            seco.Periodo == baseTurno.Periodo && umido.Periodo == baseTurno.Periodo,
                            "todos os turnos protegidos preservam o compromisso em qualquer tempo");
                    }
                    else if (agendaSeca is Cena.Praia or Cena.Orla)
                    {
                        check(agendaChuva == Cena.Recolhimento && seco.Meta == CostaCitizenGoal.Leisure &&
                            umido.Meta == CostaCitizenGoal.Leisure, "não direcionar visitas à praia ou rua durante pancada");
                        check(new CostaReacaoAoTempo().Decidir(umido, 0d, .60f, true, true, 0) == CostaCitizenGoal.Escape,
                            "perigo continua acima do clima e da agenda");
                        if (agendaSeca == Cena.Praia)
                        {
                            if (folga == 0) praiaUtil++;
                            else praiaFimDeSemana++;
                        }
                        else if (h < 2f) orlaTarde++;
                        else if (h >= 18f) orlaCedo++;
                    }
                    else
                        check(agendaSeca == Cena.Nenhuma && agendaChuva == Cena.Nenhuma &&
                            seco.Periodo == baseTurno.Periodo && umido.Periodo == baseTurno.Periodo,
                            "sem agenda especial conserva o expediente/descanso");
                }
            }

            if (vaga < 0) continue;
            for (int passo = 0; passo < 4; passo++)
            {
                float dx = passo == 0 ? 0f : passo == 1 ? .32f : -.32f;
                float dz = passo == 3 ? -.38f : .06f;
                var (x, z) = Agenda.Praia(vaga);
                x += dx; z += dz;
                // Retângulos publicados em CostaCity.Praias; com margem da baliza.
                check(z < 21.65f && ((x > 40.35f && x < 47.65f && z > 12.35f) ||
                    (x > 48.35f && x < 67.65f && z > 6.35f) ||
                    (x > 68.35f && x < 75.65f && z > 9.35f)), "variação permanece no areal");
                check(MathF.Abs(x - 67f) > 1.1f, "praia não ocupa a passadeira principal");
                var (ox, oz) = Agenda.Calcada(vaga);
                check(vaga < 4 ? ox + dx > 25.05f && ox + dx < 60.75f && oz + dz is > 35.72f and < 38.22f
                    : ox + dx is > 59.06f and < 62.20f && oz + dz is > 38.23f and < 69.51f,
                    "destino e caminhada noturna mantêm calçada existente");

                if (vaga is 4 or 5 or 6)
                {
                    var (fx, fz) = Agenda.NaFeira(vaga);
                    check(fx + dx is > 59.06f and < 62.20f && fz + dz is > 62.5f and < 67.2f,
                        "visitante da feira fica no passeio sem ocupar o gatilho da escolta");
                }

                foreach (bool alternativo in new[] { false, true })
                {
                    var (ax, az) = Agenda.Abrigo(vaga, alternativo);
                    ax += dx; az += dz;
                    var teto = CostaOrlaPorto.Parada[0];
                    bool naParada = MathF.Abs(ax - teto.X) < teto.L * .5f && MathF.Abs(az - teto.Z) < teto.P * .5f;
                    bool naSede = CostaOrlaPorto.Clube.Dentro(ax, .04f, az, .20f);
                    check(naParada != naSede, "os pontos de chuva ficam sob um teto físico");
                    if (naParada) check(az < 37.5f, "ponto não ocupa banco da parada");
                }
            }
        }

        check(praiaFimDeSemana > praiaUtil * 2 && praiaUtil > 0, "fim de semana de fato enche mais a praia");
        check(orlaCedo > 0 && orlaTarde > 0, "vida noturna continua após meia-noite na folga");

        foreach (var (abre, fecha) in new[] { (8, 20), (8, 21), (8, 22), (6, 23), (0, 0), (18, 2) })
        {
            for (int minuto = 0; minuto < 1440; minuto++)
            {
                float h = minuto / 60f;
                Fase fase = Agenda.Comercio(h, abre, fecha);
                bool aberto = CostaCitizenRules.InWindow(h, abre, fecha);
                check(aberto == (fase != Fase.Fechado), "placa informa a mesma situação da janela comercial");
                check(Agenda.Comercio(h + 24, abre, fecha) == fase, "virada do relógio não altera a placa");
            }
        }
        check(Agenda.Comercio(7.99f, 8, 21) == Fase.Fechado &&
            Agenda.Comercio(8f, 8, 21) == Fase.Abrindo && Agenda.Comercio(12f, 8, 21) == Fase.Aberto &&
            Agenda.Comercio(20.8f, 8, 21) == Fase.Fechando && Agenda.Comercio(21f, 8, 21) == Fase.Fechado,
            "ciclo inteiro de abertura, atendimento e fechamento");
        check(Agenda.Comercio(0, 0, 0) == Fase.Plantao && Agenda.Comercio(23.9f, 0, 0) == Fase.Plantao,
            "hotel e delegacia continuam 24 horas");
    }
}
