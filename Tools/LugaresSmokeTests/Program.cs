using CostaLivre;
using static CostaLivre.CostaOrlaPorto;
using static CostaLivre.CostaLugares;

internal static class Program
{
    static int testes;
    static void Exigir(bool condicao, string mensagem)
    {
        if (!condicao) throw new Exception(mensagem);
        testes++;
    }

    // Varre a planta de produção em células de 10 cm. Raio do jogador
    // (.36) e folga de navegação (.50); não substitui um teste no PhysX.
    static void Acesso(Sala s, Ponto alvo)
    {
        foreach (var b in s.Volumes)
            Exigir(b.L > 0 && b.A > 0 && b.P > 0 &&
                float.IsFinite(b.X+b.Y+b.Z+b.L+b.A+b.P), "volume inválido");
        foreach (float raio in new[] { .36f,.50f })
        {
            bool Livre(float x,float z) => !s.Volumes.Any(b =>
                b.Uso != Peca.Piso && b.Y-b.A*.5f < 1.90f &&
                Math.Abs(b.X-x) < b.L*.5f+raio && Math.Abs(b.Z-z) < b.P*.5f+raio);
            var fila = new Queue<(int X,int Z)>();
            var vistos = new HashSet<(int,int)>();
            void Tentar(int x,int z)
            {
                float px = s.X+x*.1f, pz = s.Z+z*.1f;
                if (Math.Abs(px-s.X) > s.L*.5f-raio || Math.Abs(pz-s.Z) > s.P*.5f+.6f ||
                    !vistos.Add((x,z)) || !Livre(px,pz)) return;
                fila.Enqueue((x,z));
            }
            bool passou = false, chegou = false;
            Tentar((int)Math.Round((s.Sul.X-s.X)*10), -(int)Math.Round(s.P*5)-5);
            while (fila.Count>0)
            {
                var (x,z) = fila.Dequeue();
                float px = s.X+x*.1f, pz = s.Z+z*.1f;
                passou |= pz >= s.Fundo+.42f && Math.Abs(px-s.Norte.X) < .12f;
                chegou |= alvo.Distancia2(px,pz) < .05f;
                Tentar(x+1,z); Tentar(x-1,z); Tentar(x,z+1); Tentar(x,z-1);
            }
            Exigir(passou, $"sem saída em {s.X} {s.Z} raio {raio}");
            Exigir(chegou, $"serviço inacessível em {s.X} {s.Z} raio {raio}");
        }
    }

    static void Main()
    {
        float[] centros = { 265,495,721 };
        for (int i=0;i<centros.Length;i++)
        {
            var p = new Posto(centros[i]);
            Acesso(p.Sala,p.Descanso);
            Exigir(p.Sala.Frente==centros[i]+SulDoLote,"fachada sul");
        }
        var lojas = new[]
        {
            new Comercio("Empório",-42,38,6,23),
            new Comercio("Restaurante",-69,centros[0]-15,7,24),
            new Comercio("Fliperama",14,centros[2]+15.2f,9,24,true)
        };
        foreach (var loja in lojas)
        {
            Acesso(loja.Sala,loja.Atendimento);
            Exigir(loja.Atendimento.Distancia2(loja.Sala.Sul.X,loja.Sala.Sul.Z) < 2.4f*2.4f,"fora do atendimento");
        }
        Exigir(lojas[2].Atendimento.Distancia2(14,centros[2]+10) > 4.5f*4.5f,"ATM e arcade conflitam");
        Exigir(lojas[2].Sala.Volumes.Count(x=>x.Uso==Peca.Estante)==3,"gabinetes de fliperama");
        Console.WriteLine($"Lugares: {testes} verificações de plantas.");
    }
}
