using System;

namespace CostaLivre
{
    // A resposta só descreve a pose. Posição, vida e o relógio da ação continuam
    // pertencendo ao controlador/host. Todos os ângulos estão em graus.
    internal static class CostaRespostaFisica
    {
        internal static float Suave(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // Uma margem impede alternância de articulações quando o observador
        // oscila em torno da distância de troca. Não muda colisão nem a rede.
        internal static bool DetalharQueda(float distancia2, bool leve, bool mesmaQueda, bool detalhada)
        {
            float limite = leve ? 18f : 35f;
            if (mesmaQueda) limite *= detalhada ? 1.10f : .90f;
            return distancia2 >= 0f && distancia2 <= limite * limite;
        }

        internal static float Abalo(float fase, float intensidade)
        {
            if (!(fase > 0f && fase < 1f) || float.IsNaN(intensidade) || float.IsInfinity(intensidade)) return 0f;
            float ataque = Suave(fase / .18f) * (1f - Suave((fase - .18f) / .43f));
            float volta = Suave((fase - .47f) / .22f) * (1f - Suave((fase - .69f) / .31f));
            return (6f + 16f * Math.Clamp(intensidade, 0f, 1f)) * (ataque - .14f * volta);
        }
    }

    // Pêndulos acoplados pela aceleração do tronco. Em repouso, adormeça
    // junto com ele; não há simulação por osso em NPCs em marcha.
    internal struct CostaJuntas
    {
        private struct Mola
        {
            internal float angulo, velocidade;

            internal void Avancar(float alvo, float k, float amortecimento, float minimo, float maximo, float h)
            {
                velocidade += (k * (alvo - angulo) - amortecimento * velocidade) * h;
                float livre = angulo + velocidade * h;
                angulo = Math.Clamp(livre, minimo, maximo);
                if (angulo != livre) velocidade *= -.12f;
            }

            internal void Retomar(float peso)
            {
                angulo *= peso;
                velocidade *= peso;
            }
        }

        private Mola torax, nuca, ombroE, ombroD, coxaE, coxaD;
        internal float Torax => torax.angulo;
        internal float Nuca => nuca.angulo;
        internal float OmbroE => ombroE.angulo;
        internal float OmbroD => ombroD.angulo;
        internal float CoxaE => coxaE.angulo;
        internal float CoxaD => coxaD.angulo;

        internal void Retomar(float peso)
        {
            torax.Retomar(peso);
            nuca.Retomar(peso);
            ombroE.Retomar(peso);
            ombroD.Retomar(peso);
            coxaE.Retomar(peso);
            coxaD.Retomar(peso);
        }

        internal void Avancar(float h, float inclinacao, float giro, float batida)
        {
            float peso = inclinacao / 87f;
            float arrasto = Math.Clamp(giro / 245f, -.32f, 1f);
            if (batida > 0f)
            {
                // Impulso único ao tocar o batente. Articulações distais
                // continuam em movimento após a desaceleração do corpo.
                torax.velocidade += batida * .30f;
                nuca.velocidade += batida * .45f;
                ombroE.velocidade -= batida * .48f;
                ombroD.velocidade -= batida * .28f;
                coxaE.velocidade += batida * .25f;
                coxaD.velocidade += batida * .34f;
            }
            torax.Avancar(-7f * arrasto - 3f * peso, 225f, 20f, -12f, 11f, h);
            nuca.Avancar(-torax.angulo * .6f - 11f * arrasto, 186f, 17f, -14f, 14f, h);
            ombroE.Avancar(22f * peso + 12f * arrasto, 132f, 13f, -8f, 43f, h);
            ombroD.Avancar(14f * peso + 23f * arrasto, 97f, 12f, -8f, 40f, h);
            coxaE.Avancar(8f * peso + 12f * arrasto, 146f, 16f, 0f, 24f, h);
            coxaD.Avancar(15f * peso + 5f * arrasto, 121f, 14f, 0f, 24f, h);
        }

        // Um observador apenas lê a orientação interpolada já recebida.
        // Não há relógio, velocidade nem nova queda local na réplica.
        internal static CostaJuntas Replicar(float graus)
        {
            float t = Math.Clamp(graus / 87f, 0f, 1f);
            CostaJuntas pose = default;
            pose.torax.angulo = -3f * t;
            pose.nuca.angulo = 1.8f * t;
            pose.ombroE.angulo = 22f * t;
            pose.ombroD.angulo = 14f * t;
            pose.coxaE.angulo = 8f * t;
            pose.coxaD.angulo = 15f * t;
            return pose;
        }
    }

    // Corpo articulado leve: integração semi-implícita, batente unilateral do
    // piso e amortecimento. Não há Rigidbody extra colidindo com o jogador.
    internal struct CostaQueda
    {
        private float angulo, velocidade, descanso;
        internal CostaJuntas Juntas;
        internal bool Ativa { get; private set; }
        internal bool Dormindo => descanso >= .6f;
        internal float Peso { get; private set; }
        internal float Inclinacao => angulo * Peso;

        internal void Iniciar(float forca)
        {
            if (float.IsInfinity(forca) || float.IsNaN(forca)) forca = 0f;
            Juntas.Retomar(Peso);
            angulo = Inclinacao;
            velocidade = 112f + 139f * Math.Clamp(forca, 0f, 1f);
            descanso = 0f;
            Ativa = true;
            Peso = 1f;
        }

        // Tempo negativo = queda sem recuperação (ou ainda em voo).
        internal void Avancar(float dt, bool voo, float restante = -1f)
        {
            if (!Ativa || !(dt > 0f && dt <= float.MaxValue) || float.IsNaN(restante)) return;
            if (restante == 0f) { this = default; return; }
            Peso = restante < 0f ? 1f : CostaRespostaFisica.Suave(restante / .60f);
            if (Dormindo) return;
            float tempo = Math.Min(dt, .1f);
            int n = Math.Max(1, (int)Math.Ceiling(tempo * 120f));
            float h = tempo / n;
            for (int i = 0; i < n; i++)
            {
                // No ar o impulso perde força; ao apoiar, o peso completa a queda.
                if (voo)
                    velocidade += ((74f - angulo) * 43f - velocidade * 11f) * h;
                else
                    velocidade += (275f + 5f * angulo - velocidade * 1.35f) * h;
                angulo += velocidade * h;
                float batida = 0f;
                if (angulo >= 87f)
                {
                    angulo = 87f;
                    if (velocidade > 58f) batida = velocidade;
                    velocidade = -batida * .135f;
                }
                Juntas.Avancar(h, angulo, velocidade, batida);
                if (!voo && angulo == 87f && velocidade == 0f)
                    descanso += h;
                else descanso = 0f;
            }
        }
    }
}
