using System;
using System.Diagnostics;
using UnityEngine;
using Corte = CostaLivre.CostaCorteDeQuadras<Peca>;

internal static class Streaming
{
    internal static void Verificar(Action<bool, string> exigir)
    {
        static Plane[] Vista(float x) => new Plane[] {
            new(Vector3.right, 14f-x), new(Vector3.left, 14f+x),
            new(Vector3.up, 10f), new(Vector3.down, 10f),
            new(Vector3.forward, 10f), new(Vector3.back, 10f)
        };
        var grade = new Corte((p, ocultar) => p.Oculta = ocultar);
        var p1 = Vista(0f);
        var p2 = Vista(256f);
        var pecas = new Peca[256];
        for (int i = 0; i < pecas.Length; i++)
        {
            var caixa = new Bounds(new Vector3(i * 24f, 0, 0), Vector3.one);
            pecas[i] = new Peca { Caixa = caixa };
            pecas[i].Quadra = grade.Incluir(pecas[i], caixa);
        }

        grade.Atualizar(p1, p2);
        exigir(!pecas[0].Oculta && !pecas[11].Oculta && pecas[21].Oculta, "visibilidade inicial em duas telas");
        grade.Atualizar(p1, p2);
        exigir(grade.TestesDeQuadra == 0, "duas câmeras estáveis não devem revisitar quadras");
        Array.Copy(Vista(504f), p2, 6);
        grade.Atualizar(p1, p2);
        exigir(!pecas[21].Oculta && pecas[11].Oculta, "segunda câmera altera os mesmos seis planos in-place");
        grade.Atualizar(p1);
        exigir(pecas[21].Oculta && !pecas[0].Oculta, "saída da segunda câmera");
        grade.Revelar();
        exigir(grade.Ocultos == 0, "câmera auxiliar não herda o corte");
        grade.Atualizar(p1);
        exigir(grade.Ocultos > 0 && pecas[21].Oculta, "restaurar após a câmera auxiliar");
        grade.Atualizar(p1, new Plane[6]);
        exigir(grade.Ocultos == 0, "planos inválidos não preservam visibilidade anterior");
        grade.Atualizar(p1);
        exigir(pecas[21].Oculta, "restaurar após planos inválidos");
        // A última normal da segunda câmera pode invalidar a atualização
        // quando a cópia da primeira já foi preenchida. A próxima passagem
        // com as mesmas posições deve reavaliar as duas, sem herdar esse corte.
        var fim = p2[5];
        foreach (float invalido in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.MaxValue })
        {
            Array.Copy(Vista(216f), p1, 6);
            p2[5].normal = new Vector3(0f, invalido, -1f);
            grade.Atualizar(p1, p2);
            exigir(grade.Ocultos == 0, "normal inválida em P2 deve revelar até a recuperação");
            p2[5] = fim;
            grade.Atualizar(p1, p2);
            exigir(pecas[0].Oculta && !pecas[9].Oculta && !pecas[21].Oculta, "reavaliar a visibilidade nas duas câmeras");
            p2[5].distance = float.NaN;
            grade.Atualizar(p1, p2);
            exigir(grade.Ocultos == 0, "distância inválida na última face");
            p2[5] = fim;
            Array.Copy(Vista(0f), p1, 6);
            grade.Atualizar(p1, p2);
            exigir(!pecas[0].Oculta && pecas[9].Oculta && !pecas[21].Oculta, "recuperar projeções válidas");
        }
        // Só uma quadra sobrou, mas o setor conserva a caixa maior. Não
        // reutilize o resultado do pai quando o último vizinho é removido.
        var direita = new Peca();
        var esquerda = new Peca();
        direita.Quadra = grade.Incluir(direita, new Bounds(new Vector3(-100, 0, 0), Vector3.one));
        esquerda.Quadra = grade.Incluir(esquerda, new Bounds(new Vector3(-191, 0, 0), Vector3.one));
        grade.Atualizar(Vista(-191f));
        exigir(!esquerda.Oculta && direita.Oculta, "quadras do mesmo setor em lados opostos");
        grade.Retirar(direita, direita.Quadra);
        grade.Atualizar(Vista(-100f));
        exigir(esquerda.Oculta, "a caixa conservadora do setor não representa a última quadra");
        grade.Retirar(esquerda, esquerda.Quadra);
        grade.Atualizar(p1);
        // Uma peça nova pode invalidar o AABB mesmo com as duas câmeras paradas.
        Peca outro = new();
        outro.Quadra = grade.Incluir(outro, pecas[21].Caixa);
        grade.Atualizar(p1);
        exigir(outro.Oculta, "o novo residente precisa ser reavaliado em repouso");
        grade.Retirar(outro, outro.Quadra);
        exigir(!outro.Oculta, "não reciclar renderer oculto");

        // Atravessa 8 mil setores inéditos com uma só peça transitória.
        // Mede a estrutura de CPU, não a renderização ou a memória nativa do Unity.
        var onda = new Peca();
        void Passar(int setor)
        {
            var volume = new Bounds(new Vector3(-96f * setor, 0, 0), Vector3.one);
            var quadra = grade.Incluir(onda, volume);
            grade.Retirar(onda, quadra);
        }
        for (int i = 1; i <= 256; ++i) Passar(i);
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 257; i < 8449; ++i) Passar(i);
        long alocacao = GC.GetAllocatedBytesForCurrentThread() - inicio;
        Console.WriteLine($"Corte: {alocacao} B em 8.192 trocas de setor após aquecimento, .NET.");
        exigir(alocacao == 0 && grade.Total == 256, "setores vazios não podem acumular listas ou objetos");
        grade.Atualizar(p1, p2);
        int testes = 0;
        long t = Stopwatch.GetTimestamp();
        for (int i = 0; i < 10000; ++i)
        {
            grade.Atualizar(p1, p2);
            testes += grade.TestesDeQuadra;
        }
        double ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        Console.WriteLine($"Corte: {testes} testes de quadra em 10.000 consultas paradas, {ms:F2} ms (.NET).");
        exigir(testes == 0, "consultas repetidas com quadro idêntico não refazem o corte");
        // A câmera não anda, mas uma quadra desaparece e é reciclada do
        // outro lado da avenida; repetir também com uma projeção quase igual.
        for (int i = 0; i < 128; ++i)
        {
            var p = pecas[i];
            grade.Retirar(p, p.Quadra);
            exigir(!p.Oculta, "lote retirado não deve levar a marca para outra rua");
            p.Caixa = new Bounds(new Vector3(-960f - i * 96f, 0, 0), Vector3.one);
            p.Quadra = grade.Incluir(p, p.Caixa);
            grade.Atualizar(p1, p2);
            exigir(p.Oculta, "setor reciclado fora da tela precisa de novo teste");
            grade.Retirar(p, p.Quadra);
            p.Caixa = new Bounds(new Vector3(-20.5f, 0, 0), Vector3.one);
            p.Quadra = grade.Incluir(p, p.Caixa);
            grade.Atualizar(p1, p2);
            exigir(!p.Oculta, "quadra tangente volta visível");
        }
        p1[0].distance = MathF.BitDecrement(14f);
        grade.Atualizar(p1, p2);
        exigir(pecas[0].Oculta, "não arredondar o deslocamento da borda");
        foreach (Peca p in pecas) grade.Retirar(p, p.Quadra);
        exigir(grade.Total == 0 && grade.Ocultos == 0, "descarregar todas as quadras sem reter ocultação");
        grade.Limpar();

        // Duas ruas separadas por um passo de float de cada lado de 24 m.
        // Após remover a segunda, o setor ainda cruza o limite de retenção
        // x=25. A quadra à esquerda não cruza, mesmo que o == da Unity diga
        // que ambas as caixas têm o mesmo tamanho e centro.
        var caixaNaBorda = new Bounds(new Vector3(MathF.BitDecrement(24f), 0, 0), Vector3.one * 2f);
        for (int i = 0; i < Corte.Minimo; ++i)
            grade.Incluir(new Peca(), caixaNaBorda);
        var vizinha = new Peca();
        var outraCaixa = new Bounds(new Vector3(MathF.BitIncrement(24f), 0, 0), Vector3.one * 2f);
        vizinha.Quadra = grade.Incluir(vizinha, outraCaixa);
        grade.Retirar(vizinha, vizinha.Quadra);
        grade.Atualizar(Vista(45f));
        exigir(grade.Ocultos == Corte.Minimo && grade.TestesDeQuadra == 1,
            "a caixa do setor não substitui a quadra a um ULP da retenção");
        grade.Limpar();
    }
}
