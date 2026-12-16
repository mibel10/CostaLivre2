using System;
using CostaLivre;
using static CostaLivre.CostaFluxoViario;

internal static class Program
{
    private static int testes;
    private static float menorFolga = float.MaxValue, maiorDesvio;

    private static void Verificar(bool ok, string caso)
    {
        if (!ok) throw new InvalidOperationException(caso);
        testes++;
    }

    private static void Sinais(int hz, bool solo)
    {
        int total = solo ? 4 : 3;
        int[] tempos = new int[total * 5];
        for (int i = 0; i < hz * 60; i++)
        {
            double t = (i + .5d) / hz;
            int m = Mascara(t, total, solo);
            Verificar(((m & ModoSolo) != 0) == solo, "bit de modo");
            Verificar(m == Mascara(t + 1500, total, solo), "virada do ciclo de iluminação");
            if (!solo) Verificar((m & (15 << 12 | 3 << 22)) == 0, "Linha 02 fora da rede");
            for (int s = 0; s < total; s++)
            {
                int z = (m >> (4 * s)) & 3, x = (m >> (4 * s + 2)) & 3;
                int pedestre = (m >> (BitPedestre + 2 * s)) & 3;
                float fase = Fase(s, t);
                Verificar(z == CostaVidaDaOrla.CorSolo(fase, false) &&
                    x == CostaVidaDaOrla.CorSolo(fase, true), "lentes devem corresponder à decisão");
                Verificar(x == 0 || z == 0, "conflito de eixos");
                Verificar(pedestre == 0 || (x == 0 && z == 0), "carro liberado durante travessia");
                Verificar((pedestre == 1) == CostaVidaDaOrla.IniciarTravessia(fase),
                    "permissão de entrada do pedestre");
                if (z == 2) tempos[5*s]++;
                if (x == 2) tempos[5*s+1]++;
                if (x == 1 || z == 1) tempos[5*s+2]++;
                if (pedestre == 1) tempos[5*s+3]++;
                if (pedestre == 2) tempos[5*s+4]++;
            }
        }
        for (int i = 0; i < total * 5; i++)
            Verificar(tempos[i] == hz * ((i % 5) switch { 0 or 1 => 14, 2 => 6, 3 => 11, _ => 10 }),
                "duração das fases em segundos");
    }

    private static void Cruzamento()
    {
        Verificar(Fase(1, -16d) == 59f && Fase(3, 15d) == 0f, "virada do relógio");
        Verificar(Pedestre(38.99f) == 0 && Pedestre(39f) == 1 && Pedestre(50f) == 2, "troca de fase");
        Verificar(AlcancaVerde(12f, false, 7f, 3f, 1f), "aproximação viável");
        Verificar(!AlcancaVerde(33.65f, true, 5f, 6f, 0f), "antecipar semáforo prestes a fechar");
        Verificar(!AlcancaVerde(14f, false, 1f, 8f, 0f), "não entrar no amarelo");
        Verificar(EsperaNaFila(.99f, .1f, 2f), "espera em fila");
        Verificar(!EsperaNaFila(.1f, .1f, 2f) && !EsperaNaFila(.99f, 0f, 0f),
            "cruzamento ou contato não suspende recuperação");
        foreach (int lado in new[] { -1, 1 })
        foreach (float canto in new[] { -2.25f, 2.25f })
        {
            float linha = Linha(canto, 2.25f, lado, 0);
            Verificar(Math.Abs(canto - lado * linha + lado * 9.4f) < .001f, "alinhar os vértices");
            Verificar(AntesDaLinha(linha, linha) && !AntesDaLinha(linha - .05f, linha), "desocupar ao fechar");
            Verificar(!AntesDaLinha(4.5f, linha), "conector dentro da caixa não para no vermelho");
            Verificar(!OcupaCruzamento(0, canto - lado * linha, 2.25f), "espera não ocupa a caixa");
            Verificar(OcupaCruzamento(1, 2.25f, lado * 9.30f), "veículo entrou");
            Verificar(SaidaFechada(lado * 10f, .25f, lado, 0, 0), "saída obstruída");
            Verificar(!SaidaFechada(lado * 10f, 4.5f, lado, 0, 0), "faixa contrária livre");
            Verificar(!SaidaFechada(lado * 10f, 0, lado, 0, 2), "líder saindo");
            Verificar(!SaidaFechada(-lado * 10f, 0, lado, 0, 0), "carro atrás");
        }
        foreach (var (x,z) in new[] { (1,0), (-1,0), (0,1), (0,-1) })
        {
            float r = CostaVidaDaOrla.LinhaDeRetencao(15.75f, 26.75f, x, z);
            Verificar(!OcupaCruzamento(3, -2.25f - x*r, -2.25f - z*r), "retenção da orla");
            Verificar(OcupaCruzamento(3, -2.25f - x*(r-.1f), -2.25f - z*(r-.1f)), "entrada da orla");
        }
    }

    // A frota próxima e a distante avançam em cadências diferentes; testa
    // tanto o acumulador de 75 ms quanto o crédito limitado a 220 ms.
    private static void SimularFila(int hz, float chuva, bool longe)
    {
        float[] x = { 0, -15, -30, -45, -60, -75 };
        float[] v = { 8.1f, 8.1f, 8.1f, 8.1f, 8.1f, 8.1f };
        const float linha = 9.4f, canto = 50f;
        float tempo = 0, credito = 0;
        bool chegou = false;
        for (int quadro = 0; quadro < hz * 46; quadro++)
        {
            tempo += 1f / hz;
            if (tempo < .075f) continue;
            credito = Math.Min(.22f, credito + tempo);
            tempo = 0;
            if (longe && credito < .2f) continue;
            float dt = credito;
            credito = 0;
            bool fechado = quadro < hz * 21;
            // Sondas veem o quadro anterior, sem antecipar o movimento do líder.
            for (int i = x.Length - 1; i >= 0; i--)
            {
                float restante = canto - x[i];
                bool parado = fechado && AntesDaLinha(restante, linha);
                float alvo = parado ? Math.Min(8.1f, ParaReter(restante - linha, chuva)) : 8.1f;
                float folga = i == 0 ? float.PositiveInfinity : x[i-1] - x[i] - 4.6f;
                if (folga <= DistanciaDaSonda(v[i], 90f, chuva))
                    alvo = Seguir(alvo, folga, v[i-1], chuva);
                v[i] = Aproximar(v[i], alvo, dt, chuva);
                float passo = Avanco(v[i] * dt, 200f - x[i], parado, linha + 200f - canto);
                x[i] += passo;
                if (parado && canto - x[i] <= linha + .001f) v[i] = 0;
                Verificar(float.IsFinite(x[i]) && v[i] >= 0 && v[i] <= 8.1f, "velocidade da fila");
                if (fechado) Verificar(x[i] <= canto - linha + .001f, "invadiu a retenção");
                if (i == 0 && fechado && Math.Abs(x[i] - canto + linha) < .001f) chegou = true;
                if (i != 0)
                {
                    float margem = x[i-1] - x[i] - 4.6f;
                    menorFolga = Math.Min(menorFolga, margem);
                    Verificar(margem > .68f, "fila não preservou folga de varredura");
                }
            }
        }
        Verificar(chegou, "líder precisa alcançar a linha");
        Verificar(x[^1] > canto + 8, "fila precisa voltar a circular");
    }

    private static void Curva(int lado, float dt, float chuva)
    {
        float restante = 18f, lateral = 0, v = 8.1f, ultimaDirecao = 0;
        for (int i = 0; i < 1000 && restante > .38f; i++)
        {
            float alvo = Math.Min(8.1f, VelocidadeDaCurva(restante, chuva));
            v = Aproximar(v, alvo, dt, chuva);
            ultimaDirecao = Direcao(-lateral, restante, lado);
            float passo = Avanco(v * dt, restante, false, 0f);
            float longitudinal = passo / MathF.Sqrt(1f + ultimaDirecao * ultimaDirecao);
            lateral += longitudinal * ultimaDirecao;
            restante -= longitudinal;
            maiorDesvio = Math.Max(maiorDesvio, Math.Abs(lateral));
            Verificar(restante >= -.001f && Math.Abs(lateral) < 1.4f, "curva sai da faixa");
        }
        Verificar(restante <= .38f && ultimaDirecao * lado > .35f, "conversão não antecipada ou interrompida");
        Verificar(v <= 3.61f, "velocidade do vértice");
    }

    // Quatro acessos ao mesmo cruzamento, duas chegadas simultâneas por eixo.
    // As posições da frota são consultadas na ordem do passo autoritativo.
    private static void Cruzar(float dt, float chuva)
    {
        float[] p = { -23f, -23f, -23f, -23f }, v = { 5f, 5f, 5f, 5f };
        const float linha = 9.4f;
        for (float t = 0f; t < 38f; t += dt)
        {
            bool Dentro(int i) => OcupaCruzamento(0, i < 2 ? p[i] : 2.25f, i < 2 ? 2.25f : p[i]);
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] >= 16f) continue;
                bool ocupado = false;
                for (int outro = 0; outro < p.Length; outro++) ocupado |= outro != i && Dentro(outro);
                bool antes = AntesDaLinha(-p[i], linha);
                bool reter = antes && (ocupado || !AlcancaVerde(Fase(0, t), i < 2, -p[i] - linha, v[i], chuva));
                float alvo = reter ? Math.Min(5f, ParaReter(-p[i] - linha, chuva)) : 5f;
                v[i] = Aproximar(v[i], alvo, dt, chuva);
                p[i] += Avanco(v[i] * dt, 30f - p[i], reter, 30f + linha);
                if (reter && p[i] >= -linha - .001f) v[i] = 0;
                Verificar(!(Dentro(i) && ocupado), "conflito na caixa do sinal");
                if (antes && Dentro(i))
                    Verificar(!reter && CostaVidaDaOrla.CorSolo(t, i < 2) == 2, "entrou fora do verde");
            }
        }
        foreach (float posicao in p) Verificar(posicao >= 16f, "esquina não liberou todos os acessos");
    }

    private static void OcorrenciaDaOrla()
    {
        foreach (float dt in new[] { .075f, .10f, .15f, .2f })
        foreach (float lado in new[] { -1f, 1f })
        foreach (float metade in new[] { .82f, 1f, 1.17f })
        {
            CostaVidaDaOrla.Incidente caso = default;
            float centro = CostaVidaDaOrla.Volta[0].Z;
            Verificar(!caso.Registrar(45,5,centro,1) && !caso.Registrar(-80,0,centro,1) &&
                !caso.Registrar(float.NaN,0,31,1), "fora da rua");
            Verificar(caso.Registrar(45,0,centro+1.72f*lado,1), "aviso local");
            Verificar(!caso.Registrar(51,0,centro,1.4), "não reiniciar com contatos repetidos");
            Verificar(!caso.Contornou(40,40,centro - lado,1.5d,out _) &&
                !caso.Contornou(44,46,centro,1.5d,out _), "parado ou em linha reta não registra desvio");
            Verificar(!caso.Proximo(44,31.25f,2.5d), "não interferir na mão contrária");
            float x = 29f, z = centro;
            int cruzou = 0;
            for (double tempo = 1d; tempo < 12d; tempo += dt)
            {
                bool mudou = caso.Manobra(x,z,metade,tempo,out float correcao);
                float anterior = x;
                float direcao = Direcao(z - centro + correcao,69.25f - x,0f);
                x += 3.3f * dt / MathF.Sqrt(1f + direcao * direcao);
                z -= direcao * (x-anterior);
                if (mudou && caso.Contornou(anterior,x,z,tempo,out var ponto))
                {
                    Verificar(ponto.X == 45f && (centro - z) * lado > .65f, "contorno no lado livre");
                    cruzou++;
                }
                Verificar(MathF.Abs(z-centro) + metade < 2.25f, "preservar guia e faixa oposta");
            }
            Verificar(cruzou == 1 && MathF.Abs(z-centro) < .015f, "retornar à faixa após o desvio");
            Verificar(!caso.Proximo(44,centro,12d) && caso.Registrar(44,1,centro,12d), "nova ocorrência após expiração");
        }
        foreach (float z in new[] { 24f, 27f, 31f, 34f, 36f })
        {
            var esquerda = CostaVidaDaOrla.Recuo(43,z,45);
            var direita = CostaVidaDaOrla.Recuo(47,z,45);
            Verificar(esquerda.X < 43 && direita.X > 47 && esquerda.Z == direita.Z &&
                (z < 29 ? esquerda.Z < 24.5f : esquerda.Z > 33.5f), "recuo para a calçada do próprio lado");
        }
    }

    private static float Amostrar(int n)
    {
        float v = 0f;
        for (int i = 0; i < n; i++)
        {
            int m = Mascara(i * .1d, 4, true);
            float alvo = Seguir(7f, 2f + (m & 7), 5f, .7f);
            v = Aproximar(v, alvo, .1f, .7f);
        }
        return v;
    }

    private static void Main()
    {
        Cruzamento();
        OcorrenciaDaOrla();
        foreach (int hz in new[] { 10, 15, 30, 45, 60, 90, 120 })
        {
            Sinais(hz, true);
            Sinais(hz, false);
            foreach (float chuva in new[] { 0f, .5f, 1f })
            {
                SimularFila(hz, chuva, false);
                SimularFila(hz, chuva, true);
            }
        }
        foreach (float dt in new[] { .075f, .10f, .15f, .2f, .22f })
        foreach (float chuva in new[] { 0f, 1f })
        {
            Curva(-1, dt, chuva);
            Curva(1, dt, chuva);
            Cruzar(dt, chuva);
        }
        Amostrar(1000);
        long baseGc = GC.GetAllocatedBytesForCurrentThread();
        float final = Amostrar(100000);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - baseGc;
        Verificar(float.IsFinite(final) && bytes == 0, "alocação no cálculo de semáforos e distância");
        Verificar(Seguir(8, 6, 3, 1) < Seguir(8, 6, 3, 0), "maior intervalo na chuva");
        Verificar(Seguir(8, float.NaN, 2, 1) == 0 && Seguir(8, 0, 2, 1) == 0, "folga inválida");
        Verificar(Avanco(1.87f, 4.5f, false, 7.1f) > 0, "sair do cruzamento");
        Verificar(DistanciaDaSonda(8, 4, 1) <= 4.31f, "não sondar a rua seguinte");
        Console.WriteLine($"{testes} verificações de fila, curvas e semáforos; folga mínima {menorFolga:F3} m, desvio máximo {maiorDesvio:F3} m. {bytes} B no laço de 100 mil cálculos (.NET, sem PhysX).");
    }
}
