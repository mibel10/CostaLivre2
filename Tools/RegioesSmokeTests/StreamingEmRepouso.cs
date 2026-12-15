using System;
using System.Threading;
using CostaLivre;
using Grade = CostaLivre.CostaRegioesExternas;
using Vista = CostaLivre.CostaRegioesExternas.Vista;
using Janela = CostaLivre.CostaRegioesExternas.Janela;
using Plano = CostaLivre.CostaRegioesExternas.Plano;

internal static class StreamingEmRepouso
{
    internal static void Testar(Action<bool,string> exigir)
    {
        float Avanco(float trecho, float intervalo, bool leve = false, bool memoria = false) =>
            trecho * CostaOrcamentoExterior.FatorDeAntecipacao(trecho * trecho, intervalo, leve, memoria);
        exigir(MathF.Abs(Avanco(4,.2f) - 14.4f) < .001f && MathF.Abs(Avanco(6,.3f) - 14.4f) < .001f,
            "Uma velocidade mantém previsão idêntica em FPS distintos");
        exigir(Avanco(10,.2f) == 23f && Avanco(-10,.2f,true) == -12f, "Limitar sentido e distância por perfil");
        exigir(Avanco(20,.2f) == 0f && Avanco(1,.2f) == 0f && Avanco(8,.6f) == 0f &&
            Avanco(4,.2f,false,true) == 0f, "Sem previsão após salto, caminhada, pausa ou pressão");
        exigir(CostaOrcamentoExterior.FatorDeAntecipacao(float.NaN,.2f,true,false) == 0f &&
            CostaOrcamentoExterior.FatorDeAntecipacao(8,float.NaN,false,false) == 0f, "Não propagar amostras inválidas");
        const int lotes = 4096;
        var grade = new Grade(lotes);
        var plano = new Plano();
        var a = new Vista(0, 0, 0, 0, 80);
        var b = new Vista(0, 420, 0, 420, 80);
        var c = new Vista(0, 820, 0, 820, 80);
        var dupla = new Janela(a,b,true);
        for (int i = 0; i < lotes; i++)
        {
            grade.Adicionar(i % 2, i % 32, i % 2 == 0 ? 0 : 420, 2, 1024);
            grade.Montou(i, 0);
        }
        void Calcular(Janela j, float t)
        {
            plano.Iniciar(grade, j, t, 1024);
            exigir(SpinWait.SpinUntil(() => plano.Pronto, 5000) && plano.Confirmar(grade), "Plano estacionário válido");
        }
        Calcular(dupla, 0f);
        exigir(plano.Reaproveitar(grade, dupla, .1f, 1024, false), "Consulta idêntica não agenda novo worker");
        long antes = GC.GetAllocatedBytesForCurrentThread();
        bool reusou = true;
        for (int i = 1; i <= 1000; i++)
            reusou &= plano.Reaproveitar(grade, dupla, i * .16f, 1024, false);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        exigir(reusou && bytes == 0, "Repouso não deve recriar a fila nem alocar memória");
        Console.WriteLine($"Streaming: {lotes} lotes, 1000 consultas em repouso reaproveitadas: {bytes} B na thread chamadora.");
        exigir(!plano.Reaproveitar(grade, dupla, 159f, 1024, false), "Não aceitar recuo do relógio");
        exigir(!plano.Reaproveitar(grade, dupla, 161f, 1023, false), "Orçamento mudou");
        exigir(!plano.Reaproveitar(grade, dupla, 161f, 1024, true), "Pressão de memória mudou");
        exigir(!plano.Reaproveitar(grade, new Janela(a,b,false), 161f, 1024, false), "Câmera desligada");
        exigir(!plano.Reaproveitar(grade, new Janela(a,c,true), 161f, 1024, false), "P2 mudou de região");
        exigir(!plano.Reaproveitar(grade, new Janela(new Vista(0,0,10,0,80),b,true), 161f, 1024, false), "Previsão mudou");
        exigir(!plano.Reaproveitar(grade, new Janela(new Vista(0,0,0,0,100),b,true), 161f, 1024, false), "Alcance mudou");
        var simples = new Janela(a,default,false);
        Calcular(simples, 160.25f);
        exigir(plano.Saidas == 0, "Não retirar a região de P2 imediatamente depois da pausa longa");
        exigir(plano.Reaproveitar(grade, simples, 162.49f, 1024, false), "Espera de retenção sem replanejar");
        exigir(!plano.Reaproveitar(grade, simples, 162.5f, 1024, false), "A retenção expirou");
        Calcular(simples, 162.5f);
        exigir(plano.Saidas == lotes / 2, "Só o bairro distante é liberado");
        while (plano.Saidas != 0) plano.ProximaSaida();
        exigir(!plano.Reaproveitar(grade, simples, 163f, 1024, false), "Fila consumida sem despejos não vira cache");
        Calcular(dupla, 163f);
        grade.Soltou(7);
        exigir(!plano.Reaproveitar(grade, dupla, 164f, 1024, false), "Perda de residente invalida resultado");
        Calcular(dupla, 164f);
        exigir(plano.Entradas == 1 && plano.ProximaEntrada() == 7, "A peça ausente volta");
        grade.Montou(7,164f);
        Calcular(dupla, 165f);
        plano.Cancelar();
        exigir(!plano.Reaproveitar(grade, dupla, 166f, 1024, false), "Cancelamento impede reuso");
        plano.Iniciar(grade, dupla, 166f, 1024);
        grade.Soltou(22);
        grade.Montou(22, 166.1f);
        exigir(SpinWait.SpinUntil(() => plano.Pronto, 5000) && plano.Confirmar(grade), "Receber fotografia privada");
        exigir(!plano.Reaproveitar(grade, dupla, 167f, 1024, false), "Remontagem durante cálculo não passa pelo saldo idêntico");
    }
}
