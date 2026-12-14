using CostaLivre;
using static CostaLivre.CostaOrlaPorto;
using static CostaLivre.CostaVidaDaOrla;

internal static partial class Program
{
    private static void TestarVida()
    {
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
