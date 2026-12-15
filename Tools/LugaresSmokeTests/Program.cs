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
            var r = p.Retirada;
            Exigir(p.NoGuiche(r.X,0,r.Z) && !p.NoGuiche(r.X,3,r.Z) &&
                !p.NoGuiche(float.NaN,0,r.Z) && !p.NoGuiche(r.X,0,r.Z+1.4f),"alcance do guichê");
            Exigir(p.Cobertas.Length==2 && p.Externas.Length==3,"quantidade de vagas");
            foreach (var vaga in p.Cobertas)
            {
                // Mesmo na borda do guichê a porta fica no raio validado pelo servidor.
                Exigir(Math.Sqrt(vaga.Distancia2(r.X,r.Z))+.96f < 4f,"alcance de embarque");
                Exigir(Math.Abs(vaga.X-r.X)-1.29f > .96f+.36f,"corredor para pedestre");
                Exigir(vaga.Z-2.66f > p.Sala.Fundo,"traseira dentro do salão");
                Exigir(!p.Estrutura.Any(b=>b.Y-b.A*.5f <= 2.26f &&
                    Math.Abs(vaga.X-b.X) < b.L*.5f+1.29f && Math.Abs(vaga.Z-b.Z) < b.P*.5f+2.66f),
                    "obstáculo dentro da vaga");
                Exigir(Math.Abs(vaga.X+86)>1.29f+.60f,"saída bloqueada pela árvore");
            }
            foreach (var vaga in p.Externas)
            {
                Exigir(vaga.X-2.9f > -103.7f && vaga.X+2.9f < Eixo-5.5f,"pátio dentro do distrito");
                Exigir(p.Externas.All(v=>v.Z==vaga.Z||Math.Abs(v.Z-vaga.Z)>3.6f),"vagas sobrepostas");
            }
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
        var salas = new[]
        {
            new Recanto(6,-91,centros[0]+53f,"Farol","Beacon"),
            new Recanto(9,28,centros[1]+53f,"Frequência","Frequency"),
            new Recanto(11,-88,centros[2]-53f,"Sessão","Show")
        };
        for (int i=0;i<salas.Length;i++)
        {
            var recanto = salas[i];
            Sala s = recanto.Sala;
            Acesso(s,recanto.Coleta);
            Exigir(recanto.Coleta.Distancia2(s.X,s.Z)+.50f*.50f < 1.7f*1.7f,"peça fora do alcance");
            Exigir(Math.Abs(s.Z-centros[i])+s.P*.5f < 64f,"dentro do distrito");
            Exigir(Math.Abs(s.Z-centros[i])-s.P*.5f > 46.5f+1.1f,"corredor de acesso pelos fundos");
            Exigir(s.Volumes.Where(v=>v.Uso==Peca.Estante).Count()==2,"preserva os quebra-vistas");
        }
        Console.WriteLine($"Lugares: {testes} verificações de plantas.");
    }
}
