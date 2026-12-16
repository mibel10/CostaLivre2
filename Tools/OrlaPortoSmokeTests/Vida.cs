using CostaLivre;
using static CostaLivre.CostaOrlaPorto;
using static CostaLivre.CostaVidaDaOrla;

internal static partial class Program
{
    private static void TestarVida()
    {
        TestarQuarteto();
        foreach (int hz in new[] { 30, 45, 60, 120 })
        {
            float peso = 0f;
            for (int i = 0; i < hz; i++) peso = AbrirSom(peso, 9, 20f, true, 1f / hz);
            Confere(peso == .42f, "som do balcão: mistura limitada");
            Confere(AbrirSom(peso,9,21f,false,.01f) == 0 && AbrirSom(peso,324,21f,true,.01f) == 0,
                "trilha preservada na pausa, em dupla ou longe da sede");
            for (int i = 0; i < hz; i++) peso = AbrirSom(peso, 9, 2f, true, 1f / hz);
            Confere(peso == 0f, "fechamento gradual");
        }
        foreach (int id in new[] { 2, 8, 11, 14 })
        {
            bool noite = Noturno(id);
            Confere(CostaCitizenRules.ScheduledGoal(id, noite ? 23f : 11f, noite) == CostaCitizenGoal.Work, "turno");
            Confere(CostaCitizenRules.ScheduledGoal(id, noite ? 12f : 3f, noite) == CostaCitizenGoal.Home, "folga");
            Confere(CostaCitizenRules.Goal(id, 12f, noite, .8f, true, true) == CostaCitizenGoal.Escape, "perigo antes da chuva");
            Confere(CostaCitizenRules.Goal(id, 12f, noite, .8f, true, false) == CostaCitizenGoal.Shelter, "procura teto");
            Confere(Destino(id,CostaCitizenGoal.Work,0,0,out var trabalho), "trabalho local");
            Confere(Destino(id,CostaCitizenGoal.Leisure,0,0,out var folga), "lazer local");
            VerificarPercurso(trabalho,folga);
            VerificarPercurso(folga,trabalho);
            foreach (var p in new[] { trabalho, folga })
            {
                Confere(Destino(id,CostaCitizenGoal.Shelter,p.X,p.Z,out var abrigo), "abrigo local");
                Confere(Volumes.Any(v => v.Uso == Peca.Teto && Math.Abs(v.X - abrigo.X) <= v.L * .5f &&
                    Math.Abs(v.Z - abrigo.Z) <= v.P * .5f), "ponto coberto");
                VerificarPercurso(p,abrigo, exigirFaixas:false);
                Passa(.36f,1.81f, new(p.X-.34f,p.Z+.12f),p,new(p.X+.34f,p.Z+.12f));
            }
            Confere(!Destino(id,CostaCitizenGoal.Shelter,-102,137,out _), "não viajar da casa ao cais para fugir da chuva");
            Confere(!Destino(id,CostaCitizenGoal.Home,0,0,out _) && !Destino(id,CostaCitizenGoal.Escape,0,0,out _), "casa e fuga preservadas");
        }
        Confere(!Destino(3,CostaCitizenGoal.Work,0,0,out _), "outros moradores não mudam");
        Confere(!Caminhada.Iniciar(-100,100,-120,130).Ativa, "outra região não usa a linha");

        // Prova geométrica do eixo da carroceria, não da curva varrida pelo para-choque.
        Passa(1.1f,2.1f,Volta[0],Volta[1],Volta[2],Volta[3],Volta[0]);
        float norte = LinhaDeRetencao(15.75f,26.75f,0,-1) + 26.75f;
        float oeste = 15.75f - LinhaDeRetencao(15.75f,31.25f,1,0);
        Confere(norte - 2.4f > FaixaLesteZ + .45f + 1.48f, "frente fora da faixa leste");
        Confere(oeste + 2.4f < FaixaPortoX - .45f - 1.48f, "frente fora da faixa do porto");
        Confere(LinhaDeRetencao(15.75f,31.25f,0,-1) + 31.25f == norte, "curvas com retenção alinhada");
        foreach (int hz in new[] { 30,45,60,120 })
        {
            int pedestres = 0, eixoX = 0, eixoZ = 0;
            for (int i = 0; i < hz*60; i++)
            {
                float fase = (float)i/hz;
                int x = CorSolo(fase,true), z = CorSolo(fase,false);
                if (x > 0 && z > 0) throw new Exception("conflito entre carros");
                if (x == 2) eixoX++;
                if (z == 2) eixoZ++;
                if (!IniciarTravessia(fase)) continue;
                pedestres++;
                if (x != 0 || z != 0 || fase + 10.3f/1.35f >= 60) throw new Exception("travessia sem reserva");
            }
            Confere(pedestres == 11*hz && eixoX == 14*hz && eixoZ == 14*hz, "duração de ciclo");
        }
    }

    private static void TestarQuarteto()
    {
        foreach (bool folga in new[] { true, false })
        foreach (int id in new[] { 2, 8, 11, 14 })
        foreach (float hora in new[] { 8f, 13f, 17.25f, 20f, 23.75f })
        {
            var turno = CostaCitizenRules.Compromisso(id, hora, Noturno(id), folga);
            var cena = Agenda(id, hora, ref turno);
            bool diurno = id == 2 || id == 11;
            Cena esperado = hora == 8f && diurno ? id == 2 ? Cena.Pesca : Cena.Cooper :
                hora == 17.25f ? Cena.Quiosques : hora == 20f && diurno ? Cena.Boteco : Cena.Rotina;
            Confere(cena == esperado, $"agenda de {id} às {hora}h");
            if (cena == Cena.Rotina) continue;
            var tempo = new CostaReacaoAoTempo();
            Confere(tempo.Decidir(turno,0,.9f,true,true,0) == CostaCitizenGoal.Escape &&
                tempo.Decidir(turno,1,.9f,true,false,0) == CostaCitizenGoal.Shelter, "susto/chuva vencem o passeio");
            Confere(Destino(cena,id,turno.Meta,0,0,out var chegada), "endereço de turno");
            Confere(!Destino(cena,id,CostaCitizenGoal.Escape,0,0,out _), "fuga não sequestrada");
            Passa(.36f,1.81f, new(chegada.X-.34f,chegada.Z+.12f),chegada,new(chegada.X+.34f,chegada.Z+.12f));
            if (cena == Cena.Quiosques)
            {
                VerificarPercurso(Pesqueiro,chegada);
                VerificarPercurso(chegada,Pesqueiro);
                Confere(chegada.X >= 58.5f + .36f + .34f, "passagem junto à banca");
            }
        }
        Confere(NoCooper(Cena.Cooper,CostaCitizenGoal.Leisure,45,PasseioZ) &&
            !NoCooper(Cena.Cooper,CostaCitizenGoal.Shelter,45,PasseioZ) &&
            !NoCooper(Cena.Cooper,CostaCitizenGoal.Leisure,45,26), "cooper só no passeio");
        Passa(.36f,1.81f,RetornoCooper(0),RetornoCooper(1),RetornoCooper(2));
        foreach (var estado in Enum.GetValues<CostaCitizenActivity>())
            Confere(Pescando(2,Cena.Pesca,estado,Pesqueiro.X,Pesqueiro.Z) ==
                (estado == CostaCitizenActivity.Leisure), "sem pose durante outras atividades");
        // Plano de alcance ao longo das três posições do pescador e
        // da elevação mais curta. Não avalia os ossos do rig no Player.
        foreach (float lado in new[] { -.34f, 0f, .34f })
        foreach (float rumo in new[] { RumoDaPesca - 1f, RumoDaPesca, RumoDaPesca + 1f })
        {
            double a = rumo * Math.PI / 180;
            double d = .36 + ComprimentoDaVara * Math.Cos(40 * Math.PI / 180);
            double x = Pesqueiro.X + lado + d * Math.Sin(a) + .18 * Math.Cos(a);
            double z = Pesqueiro.Z + d * Math.Cos(a) - .18 * Math.Sin(a);
            Confere(x > 24.875 && z > 20.5 && z < 22, "ponta sobre a água, fora do píer e da orla");
        }
        Confere(!Pescando(2,Cena.Boteco,CostaCitizenActivity.Leisure,Pesqueiro.X,Pesqueiro.Z) &&
            !Pescando(2,Cena.Pesca,CostaCitizenActivity.Leisure,23,16) &&
            !Pescando(8,Cena.Pesca,CostaCitizenActivity.Leisure,Pesqueiro.X,Pesqueiro.Z), "não vazar gesto ao mudar turno, local ou dono");
        Confere(!SaidaDoTrabalho(16.34f) && SaidaDoTrabalho(16.35f) && !SaidaDoTrabalho(18.8f), "fim do pico");
    }

    private static void VerificarPercurso(Ponto a, Ponto b, bool exigirFaixas = true)
    {
        var trajeto = Caminhada.Iniciar(a.X,a.Z,b.X,b.Z);
        var pontos = new List<Ponto> { a };
        while (trajeto.Ativa)
        {
            if (pontos.Count > 12) throw new Exception("percurso não termina");
            pontos.Add(trajeto.Proximo);
            trajeto.Avancar();
        }
        pontos.Add(b);
        Passa(.36f,1.81f,pontos.ToArray());
        if (!exigirFaixas) return;
        int portas = 0;
        for (int i = 1; i < pontos.Count; i++)
        {
            Ponto antes = pontos[i-1], depois = pontos[i];
            float x = antes.X - CruzX, z = antes.Z - CruzZ;
            int n = (int)Math.Ceiling(Math.Sqrt(antes.Distancia2(depois.X,depois.Z))/.18);
            for (int passo = 1; passo <= n; passo++)
            {
                float fx = antes.X + (depois.X-antes.X)*passo/n - CruzX;
                float fz = antes.Z + (depois.Z-antes.Z)*passo/n - CruzZ;
                if (EntrandoNaFaixa(x,fx,z) || EntrandoNaFaixa(z,fz,x)) portas++;
                x = fx; z = fz;
            }
        }
        Confere(portas == 2, $"trabalho ↔ lazer deve passar por duas faixas, recebeu {portas}");
    }
}
