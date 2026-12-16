using System;
using System.Collections.Generic;
using System.Numerics;
using CostaLivre;
using Trilha = CostaLivre.CostaLugares.MiranteDaMare;
using Tipo = CostaLivre.CostaChamados.Tipo;
using Resposta = CostaLivre.CostaChamados.Resposta;

internal static class TrilhaDaMareProvas
{
    private const float FaceTerra = 50f-.225f, FaceMar = 50f+.225f;
    private const float RaioJogador = .36f, DegrauEmPe = .25f;
    private readonly record struct Caixa(Vector3 Centro, Vector3 Tamanho);
    private static Vector3 Vetor(Trilha.Marco m) => new(m.X,m.Y,m.Z);
    private static Trilha.Marco Marco(Vector3 v) => new(v.X,v.Y,v.Z);

    private static IEnumerable<Caixa> SolidosEGuardaOpaco()
    {
        // Peças autoradas de MontarOrlaDeCalado / ApoiosDoDeck e o
        // corrimão VISÍVEL (não o colisor alto) de GuardaCorpo.
        yield return new(new(47.44f,2.83f,282.5f),new(.22f,1.24f,7.6f));
        yield return new(new(50f,Trilha.BarraDoGuardaY,265f),new(.18f,Trilha.BarraDoGuardaAltura,130f));
        yield return new(new(50f,.21f,265f),new(.37f,.46f,130f));
        yield return new(new(59.37f,1.19f,278.2f),new(.14f,.085f,5.12f));
        yield return new(new(Trilha.DeckX,Trilha.DeckY*.5f,Trilha.DeckZ),new(Trilha.DeckL,Trilha.DeckY,Trilha.DeckP));
        yield return new(new(Trilha.CaisX,.13f,Trilha.CaisZ),new(Trilha.CaisL,.35f,Trilha.CaisP));
        for (int i = 0; i < 4; i++)
            yield return new(new(59.37f,.69f,275.75f+i*1.63f),new(.107f,1.13f,.109f));
        foreach (int lado in new[] { -1,1 })
        {
            yield return new(new(47.44f,1.15f,282.5f+lado*3.4f),new(.24f,2.3f,.24f));
            yield return new(new(53.32f+lado*1.415f,1.245f,280.771f),new(.107f,2.1f,.102f));
            for (int i = 0; i < 3; i++)
                yield return new(Vetor(Trilha.Estaca(i,lado)),new(.25f,1.85f,.25f));
        }
        foreach (float z in new[] { 276.48f,279.95f })
            yield return new(new(56.3f,.62f,z),new(1.86f,.108f,.46f));
    }

    private static Caixa Aumentar(Caixa c, Vector3 margem) => new(c.Centro,c.Tamanho+2*margem);
    private static bool Cruza(Vector3 inicio, Vector3 fim, Caixa c)
    {
        Vector3 min = c.Centro-c.Tamanho*.5f, max = c.Centro+c.Tamanho*.5f;
        float a = 0f, b = 1f;
        for (int i = 0; i < 3; i++)
        {
            float d = fim[i]-inicio[i];
            if (Math.Abs(d) < .000001f)
            {
                if (inicio[i] < min[i] || inicio[i] > max[i]) return false;
                continue;
            }
            float c1 = (min[i]-inicio[i])/d, c2 = (max[i]-inicio[i])/d;
            a = Math.Max(a,Math.Min(c1,c2));
            b = Math.Min(b,Math.Max(c1,c2));
            if (a > b) return false;
        }
        return true;
    }

    internal static void Validar(Action<bool> check)
    {
        var casca = SolidosEGuardaOpaco();
        Vector3 inicio = Vetor(Trilha.Inicio), anterior = inicio;
        check(Trilha.PasseioY < DegrauEmPe && inicio.Z < Trilha.Estacao(0).Z);
        check(inicio.X+RaioJogador < 49f && inicio.X-RaioJogador > 43f);
        check(inicio.X+RaioJogador < FaceTerra);
        string nome = "Perimeter seawall";
        object outro = new string(nome.ToCharArray()); // mesmo nome, não o mesmo objeto
        check(nome.Equals(outro) && !Trilha.MesmoLimite(nome,outro) && Trilha.MesmoLimite(nome,nome));
        check(!Trilha.MesmoLimite(null,null));
        check(Trilha.AcimaDoGuarda(new(49.05f,1.64f,277f),new(50.6f,1.22f,277f),FaceTerra,FaceMar));
        check(!Trilha.AcimaDoGuarda(new(49.05f,1.64f,277f),new(50.6f,.8f,277f),FaceTerra,FaceMar));
        check(!Trilha.AcimaDoGuarda(new(49.05f,1.8f,308f),new(50.6f,1.8f,308f),FaceTerra,FaceMar));
        check(!Trilha.AcimaDoGuarda(new(50.6f,1.8f,277f),new(49.05f,1.8f,277f),FaceTerra,FaceMar));
        check(!Trilha.AcimaDoGuarda(new(49.05f,1.8f,277f),new(50.6f,float.PositiveInfinity,277f),FaceTerra,FaceMar));

        for (int i = 0; i < 2; i++)
        {
            Vector3 centro = Vetor(Trilha.Estacao(i)), alvo = Vetor(Trilha.Assunto(i));
            check(centro.X == inicio.X && centro.Y == inicio.Y);
            check(centro.Z+.36f < 298f && centro.Z-.36f > 268f);
            // Caminho contínuo no piso, com folga para a cápsula. O muro
            // físico está todo a leste deste trajeto e continua intacto.
            foreach (var obj in casca)
                check(!Cruza(anterior+Vector3.UnitY*1f,centro+Vector3.UnitY*1f,
                    Aumentar(obj,new(RaioJogador,.98f,RaioJogador))));
            anterior = centro;

            var olho = centro+Vector3.UnitY*1.55f;
            check(Trilha.AcimaDoGuarda(Marco(olho),Marco(alvo),FaceTerra,FaceMar));
            foreach (var obj in casca) check(!Cruza(olho,alvo,obj));

            // Geometria da câmera em pé: pivô 1,42 m, braço 3,65 m e
            // ambos os ombros, sem depender de mira, agachar, corrida ou salto.
            Vector3 pivo = centro+1.42f*Vector3.UnitY;
            Vector3 frente = Vector3.Normalize(alvo-pivo);
            Vector3 direita = Vector3.Normalize(Vector3.Cross(Vector3.UnitY,frente));
            Vector3 cima = Vector3.Normalize(Vector3.Cross(frente,direita));
            foreach (float lado in new[] { -.80f,.80f })
            {
                Vector3 camera = pivo-3.65f*frente+.32f*cima+lado*direita;
                check(Trilha.AcimaDoGuarda(Marco(camera),Marco(alvo),FaceTerra,FaceMar));
                check(camera.X < FaceTerra);
                foreach (var obj in casca)
                {
                    check(!Cruza(camera,alvo,obj));
                    check(!Cruza(pivo,camera,Aumentar(obj,new(.17f))));
                }
                float profundidade = Vector3.Dot(alvo-camera,frente);
                float escala = MathF.Tan(33f*MathF.PI/180f)*2f*profundidade;
                foreach (float aspecto in new[] { 4f/3f,16f/9f,21f/9f })
                    check(CostaChamados.Enquadrado(.5f+Vector3.Dot(alvo-camera,direita)/(escala*aspecto),
                        .5f+Vector3.Dot(alvo-camera,cima)/escala,profundidade));
            }
        }

        float minimo = float.PositiveInfinity, maximo = 0f;
        foreach (int hz in new[] { 15,30,45,60,120 })
        {
            // Piso firme, velocidade normal (4,15 m/s) ou ritmo lento
            // deliberado. Aceleração mínima do código, parada em ambos os
            // pontos e 7 s de ajuste de câmera antes de cada observação.
            foreach (float velocidade in new[] { 4.15f,2f })
            {
                var job = new CostaChamados();
                job.Iniciar(Tipo.TrilhaDaMare,14.55f);
                float acumulado = 0f, z = inicio.Z, dt = 1f/hz;
                Resposta r = Resposta.Nenhuma;
                for (int i = 0; i < 2; i++)
                {
                    float alvo = Trilha.Estacao(i).Z, vz = 0f;
                    while (z < alvo && acumulado < 55f)
                    {
                        var passo = CostaLocomocao.Integrar(0,vz,0,velocidade,velocidade,8f,dt,true,false,false);
                        z += passo.Z;
                        vz = passo.Vz;
                        acumulado += dt;
                        r = job.Observar(dt,true,false,false,false);
                    }
                    check(r == Resposta.Nenhuma && z >= alvo);
                    z = alvo;
                    job.Observar(7f,true,true,false,true);
                    acumulado += 7f;
                    do
                    {
                        r = job.Observar(dt,true,true,true,true);
                        acumulado += dt;
                    }
                    while (r == Resposta.Nenhuma && acumulado < 55f);
                    check(r == (i == 0 ? Resposta.MudouEtapa : Resposta.Pagamento));
                }
                check(job.Pagar && acumulado < 30f);
                minimo = Math.Min(minimo,acumulado);
                maximo = Math.Max(maximo,acumulado);
            }
        }
        Console.WriteLine($"Trilha: {anterior.Z-inicio.Z:F2} m sem desnível; {minimo:F2}–{maximo:F2} s em bancada, incluindo 14 s de ajuste e 3,2 s de observação.");
    }
}
