using System;

namespace CostaLivre
{
    // Mesmas decisões numéricas no circuito, nas viagens e na bancada sem cena.
    // Distâncias em metros, velocidades em m/s; folga já exclui as carrocerias.
    internal static class CostaFluxoViario
    {
        // Dois bits por eixo (0–15), dois por travessia (16–23) e modo (24).
        internal const int BitPedestre = 16, ModoSolo = 1 << 24;
        private const float Retencao = 9.4f;
        private const float Margem = .04f;

        internal static float Fase(int sinal, double segundos)
        {
            double t = (segundos + sinal * 15d) % 60d;
            return (float)(t < 0d ? 60d + t : t);
        }

        // 1: pode entrar, 2: concluir sem iniciar outra travessia, 0: aguarde.
        internal static int Pedestre(float fase) =>
            CostaVidaDaOrla.IniciarTravessia(fase) ? 1 : fase >= 50f && fase < 60f ? 2 : 0;

        internal static int Mascara(double segundos, int sinais, bool solo)
        {
            int mascara = solo ? ModoSolo : 0;
            for (int i = 0; i < sinais; i++)
            {
                float fase = Fase(i, segundos);
                mascara |= CostaVidaDaOrla.CorSolo(fase, false) << (4 * i);
                mascara |= CostaVidaDaOrla.CorSolo(fase, true) << (4 * i + 2);
                mascara |= Pedestre(fase) << (BitPedestre + 2 * i);
            }
            return mascara;
        }

        // O relógio da simulação permanece idêntico entre subpassos físicos.
        // Comparação bit a bit: não aproxima fases nem desloca a troca da luz.
        internal struct QuadroSemaforo
        {
            private long segundoBits;
            private int sinais,mascara;
            private bool solo,valido;
            internal bool Resolver(double segundos,int total,bool emSolo,out int valor)
            {
                long chave=BitConverter.DoubleToInt64Bits(segundos);
                if(valido&&chave==segundoBits&&sinais==total&&solo==emSolo)
                {valor=mascara;return false;}
                mascara=Mascara(segundos,total,emSolo);
                valido=true;segundoBits=chave;sinais=total;solo=emSolo;valor=mascara;
                return true;
            }
        }

        internal static float LimitarBrilhoFreio(float intensidade, bool conforto) =>
            float.IsFinite(intensidade) ? Math.Clamp(intensidade, 0f, conforto ? .375f : 1f) : 0f;

        internal static float LuzDeFreio(float antes, float agora, float dt, bool retendo)
        {
            if (!float.IsFinite(antes) || !float.IsFinite(agora) || !float.IsFinite(dt) || dt <= 0f ||
                antes < 0f || agora < 0f) return 0f;
            if (agora < .35f && retendo) return .75f;
            return Math.Clamp(((antes - agora) / Math.Max(.025f, dt) - .2f) / 3.5f, 0f, 1f);
        }

        // Em vez de acelerar até o último instante, antecipa a retenção se
        // nem acelerando continuamente o carro alcançaria a linha no verde.
        internal static bool AlcancaVerde(float fase, bool lesteOeste, float ateLinha, float velocidade, float chuva)
        {
            if (CostaVidaDaOrla.CorSolo(fase, lesteOeste) != 2) return false;
            float tempo = (lesteOeste ? 34f : 14f) - fase;
            return ateLinha <= velocidade * tempo + (.5f * (3.2f - .6f * chuva)) * tempo * tempo;
        }

        // Um cruzamento tem vértices de curva em faixas diferentes. A retenção é
        // medida a partir do centro da esquina, não do vértice mais próximo.
        internal static float Linha(float alvoX, float alvoZ, float dirX, float dirZ)
            => Retencao + alvoX * dirX + alvoZ * dirZ;

        internal static bool AntesDaLinha(float restante, float linha)
            => restante >= linha - Margem;

        // Inclui a saída imediata, mas não os veículos aguardando em outra
        // aproximação. Na Linha 02 as faixas pintadas são assimétricas.
        internal static bool OcupaCruzamento(int sinal, float x, float z)
        {
            if (sinal != CostaVidaDaOrla.IndiceSinal)
                return Math.Abs(x) < Retencao - Margem && Math.Abs(z) < Retencao - Margem;

            float oeste = CostaOrlaPorto.FaixaPortoX - CostaVidaDaOrla.CruzX - 4.75f;
            float norte = CostaOrlaPorto.FaixaLesteZ - CostaVidaDaOrla.CruzZ + 4.75f;
            return x > oeste + Margem && x < 8.9f - Margem &&
                z > -8.9f + Margem && z < norte - Margem;
        }

        internal static bool SaidaFechada(float x, float z, float dirX, float dirZ, float velocidade)
        {
            float frente = x * dirX + z * dirZ;
            return velocidade < 1.2f && frente > 0f && frente < 14.5f &&
                Math.Abs(x * dirZ - z * dirX) < 1.75f;
        }

        // Só antecipa a frenagem na rua em que está; não testa obstáculos
        // vários metros além do próximo vértice como se fosse seguir reto.
        internal static float DistanciaDaSonda(float velocidade, float restante, float chuva) =>
            Math.Min(Math.Max(3.3f, restante + .3f), Math.Max(3.3f, 2f + velocidade * (1.22f + .4f * chuva)));

        // Aponta gradualmente para o próximo trecho, em vez de pedir 90°
        // de uma vez. A correção para o centro da faixa permanece ativa.
        internal static float Direcao(float lateral, float restante, float proximoLado)
        {
            float corrigir = Math.Clamp(lateral * .48f, -.55f, .55f);
            float virar = Math.Clamp(1f - restante / 2.65f, 0f, 1f);
            return Math.Clamp(corrigir + virar * proximoLado * 1.2f, -1.1f, 1.1f);
        }

        // Reusa a distância quadrada do mesmo teste de fuga. Fora da
        // rampa 4–17 m, a interpolação já está saturada e dispensa raiz.
        internal static float LimiteDaPerseguicao(float distancia2)
        {
            if (distancia2 <= 16f) return 0f;
            if (distancia2 >= 289f) return 4f;
            return 4f * Math.Clamp((MathF.Sqrt(distancia2) - 4f) / 13f, 0f, 1f);
        }

        internal static float VelocidadeDaCurva(float restante, float chuva)
        {
            float curva = 3.6f - .75f * chuva;
            return MathF.Sqrt(curva * curva + (6.6f - 1.6f * chuva) * Math.Max(0f, restante - 2f));
        }

        internal static float ParaReter(float ateLinha, float chuva) =>
            MathF.Sqrt((7f - 2f * chuva) * Math.Max(0f, ateLinha));

        // Dois veículos atravessados ou já em contato não podem se declarar
        // mutuamente como fila normal e bloquear a recuperação para sempre.
        internal static bool EsperaNaFila(float projecao, float velocidade, float folga)
            => projecao > .72f && velocidade >= 0f && velocidade < .4f && folga > .55f;

        // Não perseguir a velocidade anterior do líder: o erro da distância
        // atua como amortecedor. Um carro transversal conta como parado.
        internal static float Seguir(float alvo, float folga, float lider, float chuva)
        {
            if (float.IsPositiveInfinity(folga)) return alvo;
            if (!float.IsFinite(folga)) return 0f;
            float livre = Math.Max(0f, folga - (1.8f + .4f * chuva));
            if (livre == 0f) return 0f;
            float freada = (7.5f - 2f * chuva) * livre;
            if (lider < 0f) return Math.Min(alvo, MathF.Sqrt(freada));
            float intervalo = .96f + .46f * chuva;
            float acomoda = (livre + .7f * lider) / (intervalo + .7f);
            return Math.Min(alvo, Math.Min(acomoda, MathF.Sqrt(lider * lider + freada)));
        }

        internal static float Aproximar(float velocidade, float alvo, float dt, float chuva)
        {
            if (alvo < velocidade)
                return Math.Max(alvo, velocidade - dt * (8.1f - 1.1f * chuva));
            return Math.Min(alvo, velocidade + dt * (3.2f - .6f * chuva));
        }

        internal static float Avanco(float pretendido, float restante, bool reter, float linha)
            => Math.Min(pretendido, Math.Max(0f, reter ? restante - linha : restante));
    }
}
