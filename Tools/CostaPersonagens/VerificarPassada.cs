// Teste de regras e conexões no assembly C# do jogo. Fora de Assets; não entra
// no player. Execute com dotnet 8: <teste> Assembly-CSharp.dll pasta-de-DLLs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Numerics;

static class VerificarPassada
{
    const BindingFlags Flags = BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static void Exigir(bool condicao, string msg) { if (!condicao) throw new Exception(msg); }

    static void Main(string[] args)
    {
        AssemblyLoadContext.Default.Resolving += (ctx, id) =>
        {
            string arquivo = Path.GetFullPath(Path.Combine(args[1], id.Name + ".dll"));
            return File.Exists(arquivo) ? ctx.LoadFromAssemblyPath(arquivo) : null;
        };
        var jogo = Assembly.LoadFrom(Path.GetFullPath(args[0]));
        Type Tipo(string nome) => jogo.GetType("CostaLivre." + nome, true);
        MethodInfo Metodo(string classe, string nome) =>
            Tipo(classe).GetMethod(nome, Flags) ?? throw new Exception(classe + "." + nome);
        Type passo = Tipo("CostaPassada");
        MethodInfo avanco = Metodo("CostaPassada", "Avancar");
        MethodInfo fase = Metodo("CostaPassada", "get_Ciclo");
        MethodInfo metros = Metodo("CostaPassada", "MetrosPorCiclo");
        MethodInfo apoio = Metodo("CostaPassada", "Apoio");
        MethodInfo clipe = Metodo("CostaPassada", "NoClipe");
        int cenarios = 0;
        foreach (int hz in new[] { 15, 24, 30, 45, 60, 90, 120 })
        foreach (float v in new[] { .45f, 1.35f, 1.7f, 2.65f, 3.65f, 4.15f, 4.80f, 7.9f, 9.2f })
        foreach (bool baixo in new[] { false, true })
        {
            bool correr = !baixo && v > 4.5f;
            float tamanho = (float)metros.Invoke(null, new object[] { v, correr, baixo });
            object s = Activator.CreateInstance(passo);
            int contatos = 0;
            int quadros = hz * 9 + 1;
            for (int i = 0; i < quadros; i++)
            {
                if ((bool)avanco.Invoke(s, new object[] { v / hz, v, correr, baixo })) contatos++;
                float ciclo = (float)fase.Invoke(s, null);
                Exigir(ciclo >= 0f && ciclo < 1f, "fase fora de faixa");
                double erro = Math.Abs(ciclo - ((double)(i + 1) * v / hz / tamanho) % 1.0);
                Exigir(Math.Min(erro, 1d - erro) < .0001d, "passada dependente de FPS");
            }
            int passos = (int)(2d * quadros * v / hz / tamanho);
            Exigir(Math.Abs(passos - contatos) <= 1, "contato duplicado ou omitido");
            float antes = (float)fase.Invoke(s, null);
            for (int i=0;i<7;i++)
                Exigir(!(bool)avanco.Invoke(s, new object[] { 0f,v,correr,baixo }), "passo parado");
            Exigir(antes == (float)fase.Invoke(s, null), "deriva sem deslocamento");
            foreach (float invalido in new[] { float.NaN, float.PositiveInfinity, -1f, 5f })
            {
                Exigir(!(bool)avanco.Invoke(s, new object[] { invalido, v, correr, baixo }), "salto de origem");
                Exigir((float)fase.Invoke(s, null) == 0f, "posição anterior retida");
            }
            cenarios++;
        }
        foreach (bool correr in new[] { false, true })
        for (int i = 0; i < 1000; i++)
        {
            float ciclo = i / 1000f;
            float a = (float)apoio.Invoke(null, new object[] { ciclo, correr, 0 });
            float b = (float)apoio.Invoke(null, new object[] { ciclo, correr, 1 });
            float c = (float)clipe.Invoke(null, new object[] { ciclo, correr });
            Exigir(c >= 0f && c < 1f && a >= 0f && b >= 0f && a + b <= 1f, "apoio incoerente");
            float outro = (float)apoio.Invoke(null, new object[] { (ciclo+.5f)%1f, correr, 1 });
            Exigir(Math.Abs(a-outro) < .0001f, "apoio assimétrico");
            if (correr && i==37) Exigir(a>.98f && Math.Abs(c-5f/16f)<.001f,"contato fora do clipe de corrida");
            if (!correr && i==35) Exigir(a>.98f && c>.08f && c<.12f,"contato fora do clipe de caminhada");
            if (correr && i==190) Exigir(a==0f && b==0f,"voo com pé preso");
        }
        Console.WriteLine($"{cenarios} percursos (15 a 120 Hz), parada/teleporte e 2000 amostras de apoio OK.");
        int links = 0;
        void Ligacao(string tipo, string origem, string destino, string metodo)
        {
            byte[] bytes = Metodo(tipo, origem).GetMethodBody().GetILAsByteArray();
            int token = Metodo(destino, metodo).MetadataToken;
            for (int i=0; i+4<bytes.Length; i++)
                if ((bytes[i] == 0x28 || bytes[i] == 0x6f) && BitConverter.ToInt32(bytes,i+1) == token)
                { links++; return; }
            throw new Exception($"Ligação ausente: {tipo}.{origem} -> {destino}.{metodo}");
        }
        const string boneco = "HarborCharacter";
        Ligacao("HarborRun","MovePlayer",boneco,"AnimarPassadaLocal");
        Ligacao("HarborRun","Update","HarborRun","MostrarOcupante");
        Ligacao("CostaRemoteView","Refresh",boneco,"Passageiro");
        Ligacao("CostaRemoteView","Refresh",boneco,"PassoRemoto");
        Ligacao("HarborRun","ApplyWorldHour","CostaTraffic","PresentCrew");
        Ligacao("CostaTraffic","PresentCrew","CostaTraffic","ApresentarCondutores");
        Ligacao("CostaTraffic","ApresentarCondutores","CostaVehicle","ApresentarCondutor");
        Ligacao("CostaVehicle","ApresentarCondutor","CostaVehicle","VerCabineDoTrafego");
        Ligacao("HarborRun","MostrarOcupante",boneco,"PosaAoVolante");
        Ligacao("HarborRun","MostrarOcupante",boneco,"Passageiro");
        Ligacao("CostaLivingWorld","Animate",boneco,"Morador");
        Ligacao("CostaLivingWorld","PresentReplicas",boneco,"Morador");
        Ligacao("CostaLivingWorld","Materialize",boneco,"LimparMorador");
        Ligacao("CostaLivingWorld","ApresentarLote",boneco,"LimparMorador");
        Ligacao("CostaLook","BuildPiece","CostaLook","Punho");
        Ligacao("CostaLook","Punho",boneco,"VestirDobra");
        Ligacao(boneco,"Animate",boneco,"AtualizarDobras");
        Ligacao(boneco,"Speak",boneco,"OlharPara");
        Ligacao(boneco,"Morador",boneco,"Agarrar");
        Ligacao(boneco,"PosaAoVolante",boneco,"BancoDianteiro");
        Ligacao(boneco,"Passageiro",boneco,"BancoDianteiro");
        Ligacao(boneco,"BancoDianteiro",boneco,"AjustarEncosto");
        Ligacao("HarborRun","PositionBikeRider",boneco,"Ride");
        Ligacao("HarborRun","PositionBikeRider",boneco,"PosaAoVolante");
        Ligacao("HarborRun","UpdateChaosControls","HarborRun","PositionBikeRider");
        Ligacao("HarborRun","UpdateChaosControls","HarborRun","MostrarOcupante");
        Ligacao("CostaRemoteView","Refresh",boneco,"PosaAoVolante");
        Ligacao("CostaVehicleMotion","Sample","CostaCoreografiaVeicular","Entrar");
        Ligacao("CostaVehicleMotion","Sample","CostaCoreografiaVeicular","Sair");
        Ligacao("CostaVehicleMotion","Sample",boneco,"CruzarPorta");
        Ligacao("CostaSideJobs","ApresentarNaCena","CostaVehicleMotion","Sample");
        Ligacao(boneco,"CruzarPorta",boneco,"AcompanharDirecao");
        Ligacao(boneco,"PosaAoVolante",boneco,"AcompanharDirecao");
        Ligacao("HarborRun","ApplyVehiclePresentation","CostaVehicleMotion","Sample");
        Ligacao(boneco,"Morador",boneco,"OlharPara");
        Ligacao(boneco,"PosaAoVolante",boneco,"Agarrar");
        Ligacao(boneco,"AnimarPassadaLocal",boneco,"Marchar");
        Ligacao(boneco,"Marchar","CostaPassada","NoClipe");
        Ligacao(boneco,"PlantFoot","CostaPassada","Apoio");
        Ligacao(boneco,"BodyMotion",boneco,"TransferirPeso");
        Ligacao("CostaEffects+Footfalls","Update","CostaPassada","Avancar");
        Console.WriteLine($"{links} chamadas compiladas OK.");
        // Amostra a função de deslocamento visual compilada, inclusive os
        // extremos do arco. Os vetores são da Unity; sem controller ou PhysX.
        MethodInfo trajeto = Metodo("CostaVehicleMotion","Percurso");
        MethodInfo entrar = Metodo("CostaCoreografiaVeicular","Entrar");
        MethodInfo sair = Metodo("CostaCoreografiaVeicular","Sair");
        FieldInfo progressoBanco = Tipo("CostaCoreografiaVeicular").GetField("Banco",Flags);
        Type vetor = trajeto.ReturnType;
        object V(float x, float y, float z) => Activator.CreateInstance(vetor, x, y, z);
        Vector3 Ponto(object v) => new((float)vetor.GetField("x").GetValue(v),
            (float)vetor.GetField("y").GetValue(v), (float)vetor.GetField("z").GetValue(v));
        int amostras = 0;
        foreach (bool entrando in new[] { true, false })
        foreach (int lado in new[] { -1, 1 })
        foreach (bool moto in new[] { true, false })
        foreach (int lugar in new[] { 0,1,2,3 })
        foreach (bool baixo in new[] { false, true })
        {
            if (moto && (lugar > 1 || baixo)) continue;
            object piso = V(18f + (moto ? .91f : 1.64f)*lado,.03f,40f);
            object banco = moto ? V(18f,-.07f,lugar == 0 ? 39.6f : 39.1f) :
                V(18f+(lugar%2 == 0 ? -.43f : .43f), baixo ? .01f : .08f, lugar >= 2 ? 39.08f : 40.1f);
            var a = Ponto(piso);
            var b = Ponto(banco);
            float anterior = 0;
            for (int i = 0; i <= 120; ++i)
            {
                float t = i/120f;
                object pose = entrando ? entrar.Invoke(null,new object[]{t,moto,false})
                                       : sair.Invoke(null,new object[]{t,moto});
                float u = (float)progressoBanco.GetValue(pose);
                Vector3 ponto = Ponto(trajeto.Invoke(null, new object[]{piso,banco,V(18,0,40),
                    V(lado,0,0),u,moto,baixo}));
                if (i == 0 || i == 120)
                    Exigir(Vector3.Distance(ponto,(i == 0)==entrando ? a : b) < 1e-5f,"raiz fora do extremo");
                float curso = (ponto.X-a.X)/(b.X-a.X);
                float avancou = entrando ? curso : 1f-curso;
                Exigir(avancou >= anterior-.00001f && avancou <= 1.00001f && ponto.Y is > -.15f and < .27f,
                    "recuo, deriva ou arco fora da faixa");
                anterior = avancou;
                amostras++;
            }
        }
        Console.WriteLine($"{amostras} amostras da raiz em 40 percursos de embarque/desembarque OK.");
        object[] dados = new object[] {null, null, null};
        Metodo("HarborBlockout","GeometriaDoCondutor").Invoke(null, dados);
        Array vertices = (Array)dados[0];
        var p = new Vector3[vertices.Length];
        for (int i = 0; i < p.Length; i++)
        {
            object ponto = vertices.GetValue(i);
            float Ler(string n) => (float)ponto.GetType().GetField(n).GetValue(ponto);
            p[i] = new Vector3(Ler("x"), Ler("y"), Ler("z"));
            Exigir(Math.Abs(p[i].X)<.31f && p[i].Y > .40f && p[i].Y <= 1.23f && Math.Abs(p[i].Z)<.61f, "ocupante fora do envelope");
        }
        var arestas = new HashSet<(int,int)>();
        int triangulos = 0;
        foreach (int[] indices in new[] { (int[])dados[1], (int[])dados[2] })
        for (int i = 0; i < indices.Length; i += 3)
        {
            int a=indices[i], b=indices[i+1], c=indices[i+2];
            Exigir(Vector3.Cross(p[b]-p[a],p[c]-p[a]).LengthSquared() > 1e-11f, "triângulo degenerado");
            Exigir(arestas.Add((a,b)) && arestas.Add((b,c)) && arestas.Add((c,a)), "aresta repetida");
            triangulos++;
        }
        foreach (var par in arestas) Exigir(arestas.Contains((par.Item2,par.Item1)), "furo na malha");
        Console.WriteLine($"Busto do trânsito: {p.Length} vértices, {triangulos} triângulos, sem furos nem faces degeneradas.");
    }
}
