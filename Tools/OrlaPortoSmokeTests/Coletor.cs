using CostaLivre;
using static CostaLivre.CostaOrlaPorto;
using Leitura = CostaLivre.CostaPercursoOrlaQA;

internal static partial class Program
{
    private static void TestarColetor()
    {
        // Dados fabricados unicamente como entrada do teste do coletor. Não são
        // amostras de tempo de quadro do projeto ou evidência de desempenho.
        Passa(.36f,1.82f,Leitura.Caminhada);
        Passa(.36f,1.82f,Leitura.SaidaClube);
        Passa(.36f,1.82f,Leitura.EntradaPorto);
        Passa(1.04f,2.1f,Leitura.Volta);
        foreach (bool carro in new[] { false,true })
        foreach (int hz in new[] { 30,45,60,120 })
        foreach (string clima in new[] { "dia seco","noite seca","chuva","misto (repetir)" })
        {
            var leitura = new Leitura(carro);
            var pontos = leitura.Pontos;
            int veiculo = carro ? 2 : -1;
            float passo = 1f/hz;
            leitura.Amostrar(passo,pontos[0],.04f,carro ? -1 : 2,0,0);
            Confere(leitura.Fase == Leitura.Estado.Aguardando && leitura.Quadros == 0, "não mede o modo errado");
            leitura.Amostrar(passo,pontos[0],.04f,veiculo,0,0);
            Confere(leitura.Fase == Leitura.Estado.Medindo && leitura.Quadros == 0,"descarta frame de largada");
            for (int i = 1; i < pontos.Length; i++)
            {
                var a = pontos[i-1]; var b = pontos[i];
                int n = (int)Math.Ceiling(Math.Sqrt(a.Distancia2(b.X,b.Z))*hz/(carro ? 7.5 : 3));
                for (int k = 1; k <= n; k++)
                {
                    var pos = new Ponto(a.X+(b.X-a.X)*k/n,a.Z+(b.Z-a.Z)*k/n);
                    float chuva = clima == "chuva" || clima == "misto (repetir)" && i > pontos.Length / 2 ? .6f : 0;
                    leitura.Amostrar(passo,pos,.04f,veiculo,clima == "noite seca" ? 1f : 0f,chuva);
                }
            }
            Confere(leitura.Fase == Leitura.Estado.Concluido && leitura.Clima == clima, "itinerário e classificação");
            Confere(leitura.Quadros > 10*hz && Math.Abs(leitura.Quadros * (double)passo - leitura.Segundos) < .001,
                "acumulador de tempo");
            Confere(Math.Abs(leitura.Percentil(.95f)-passo*1000f) < .001f &&
                Math.Abs(leitura.Percentil(.99f)-passo*1000f) < .001f, "percentis constantes");
            Confere(leitura.AcimaDe33 == 0 && leitura.AcimaDe16 == (hz < 60 ? leitura.Quadros : 0),
                "limiares estritos de tempo");
            int anterior = leitura.Quadros;
            leitura.Amostrar(1f,pontos[0],0,veiculo,1,1);
            Confere(anterior == leitura.Quadros && float.IsNaN(leitura.Percentil(-1)), "fim e fração inválida");
        }

        var incompleto = new Leitura(false);
        incompleto.Amostrar(.1f,Mural,.04f,-1,0,0);
        incompleto.Amostrar(.1f,Feira,.04f,-1,0,0);
        Confere(incompleto.Fase == Leitura.Estado.Interrompido && float.IsNaN(incompleto.Percentil(.5f)),
            "salto não gera percentis");
        var troca = new Leitura(true);
        troca.Amostrar(.1f,Leitura.Volta[0],.04f,2,0,0);
        troca.Amostrar(.1f,Leitura.Volta[0],.04f,3,0,0);
        Confere(troca.Fase == Leitura.Estado.Interrompido && troca.Quadros == 0,"não mistura carros");
        var pausa = new Leitura(false);
        pausa.Amostrar(.1f,Mural,.04f,-1,0,0);
        pausa.Parar("pausa");
        pausa.Amostrar(.1f,Mural,.04f,-1,0,0);
        Confere(pausa.Quadros == 0 && pausa.Clima == "incompleto" && pausa.Motivo == "pausa", "sem números parciais");
        var valorInvalido = new Leitura(false);
        valorInvalido.Amostrar(float.NaN,Mural,.04f,-1,0,0);
        Confere(valorInvalido.Fase == Leitura.Estado.Interrompido,"rejeita tempo não finito");
        var duracao = new Leitura(false);
        for (int i=0;i<302;i++) duracao.Amostrar(1f,Mural,.04f,-1,0,0);
        Confere(duracao.Fase == Leitura.Estado.Interrompido && double.IsNaN(duracao.Percentil(.95f)),
            "limite de duração sem itinerário");
    }
}
