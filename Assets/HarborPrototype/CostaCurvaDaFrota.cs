using System;

namespace CostaLivre
{
    // Janela limitada para veículos remotos. Nunca prediz além do último
    // quadro aceito e nunca fornece pose para as regras do anfitrião.
    internal struct CostaCurvaDaFrota
    {
        internal readonly struct Amostra
        {
            internal readonly float X, Y, Z, Rumo, Velocidade, Inclinacao;
            internal readonly int Condutor;
            internal readonly double Hora;

            internal Amostra(double hora, int condutor, float x, float y, float z,
                float rumo, float velocidade, float inclinacao)
            {
                Hora = hora;
                Condutor = condutor;
                X = x; Y = y; Z = z;
                Rumo = rumo; Velocidade = velocidade; Inclinacao = inclinacao;
            }
        }

        // As duas reservas evitam perder o início da curva se uma rajada de
        // pacotes consecutivos chegar dentro da janela de 150 ms. Sem heap.
        private Amostra reserva2, reserva1, anterior, meio, atual;
        private bool reposicaoPendente;
        private int quantidade;
        private double ultimoInstante;

        internal void Receber(in Amostra entrada)
        {
            if (!double.IsFinite(entrada.Hora) || !float.IsFinite(entrada.X) ||
                !float.IsFinite(entrada.Y) || !float.IsFinite(entrada.Z) ||
                !float.IsFinite(entrada.Rumo) || !float.IsFinite(entrada.Velocidade) ||
                !float.IsFinite(entrada.Inclinacao)) return;
            double dt = entrada.Hora - atual.Hora;
            if (quantidade > 0 && dt < 0d) return;

            float dx = entrada.X - atual.X, dy = entrada.Y - atual.Y, dz = entrada.Z - atual.Z;
            float alcance = 3f + Math.Max(Math.Abs(atual.Velocidade), Math.Abs(entrada.Velocidade)) *
                Math.Clamp((float)dt + .08f, .08f, .3f);
            if (quantidade == 0 || dt > .45d || entrada.Condutor != atual.Condutor ||
                dx*dx + dy*dy + dz*dz > alcance*alcance)
            {
                quantidade = 1;
                reposicaoPendente = true;
                ultimoInstante = entrada.Hora;
            }
            else if (dt > 0d)
            {
                reserva2 = reserva1;
                reserva1 = anterior;
                anterior = meio;
                meio = atual;
                if (quantidade < 5) ++quantidade;
            }
            // Vários pacotes drenados no mesmo Update ocupam uma única amostra.
            atual = entrada;
        }

        // Após uma longa lacuna ou reset de prova, não atravesse paredes
        // suavizando o carro da última posição conhecida até uma nova rua.
        internal static bool CortarReposicao(float distanciaQuadrada, float velocidade)
        {
            float tolerancia = 10f + Math.Min(Math.Abs(velocidade), 100f) * .23f;
            return distanciaQuadrada > tolerancia * tolerancia;
        }

        // A primeira apresentação após uma troca de condutor, teleporte ou
        // perda de interesse precisa consumir o corte uma vez. Sem esse sinal,
        // o fallback da cena interpola a partir da rua ou do piloto anterior.
        internal bool Apresentar(double agora, float atrasoRemoto, out Amostra pose, out bool cortar)
        {
            cortar = false;
            pose = atual;
            if (quantidade == 0 || !double.IsFinite(agora) || !float.IsFinite(atrasoRemoto) || agora < atual.Hora)
                return false;
            if (reposicaoPendente)
            {
                // Se vários pacotes chegaram após o reset, já apresente o
                // mais recente e não percorra a curva anterior na próxima imagem.
                ultimoInstante = atual.Hora;
                reposicaoPendente = false;
                cortar = true;
            }
            if (CostaContinuidadeVisual.MovimentoObsoleto(agora - atual.Hora))
            {
                // Posição confirmada permanece, mas não mantenha a velocidade
                // visual de um carro que está sem atualização.
                pose = new Amostra(atual.Hora, atual.Condutor, atual.X, atual.Y, atual.Z, atual.Rumo, 0f, atual.Inclinacao);
                ultimoInstante = atual.Hora;
                return true;
            }
            return cortar || Ler(agora, atrasoRemoto, out pose);
        }

        internal bool Ler(double agora, float atrasoRemoto, out Amostra pose)
        {
            pose = atual;
            if (quantidade < 2 || !double.IsFinite(agora) || !float.IsFinite(atrasoRemoto) ||
                agora < atual.Hora || agora - atual.Hora > .45d) return false;

            // Velocidade alta exige menor atraso que a pé. Não deixe a janela
            // andar para trás quando a variação aumentar no meio de uma curva.
            float limite = .15f - .065f * Math.Clamp(Math.Abs(atual.Velocidade) / 45f, 0f, 1f);
            double alvo = Math.Min(atual.Hora, Math.Max(ultimoInstante, agora - Math.Clamp(atrasoRemoto * .72f, .07f, limite)));
            ultimoInstante = alvo;
            if (alvo >= atual.Hora) return true;
            Amostra a = meio, b = atual;
            if (quantidade >= 3 && alvo < meio.Hora) { a = anterior; b = meio; }
            if (quantidade >= 4 && alvo < anterior.Hora) { a = reserva1; b = anterior; }
            if (quantidade >= 5 && alvo < reserva1.Hora) { a = reserva2; b = reserva1; }
            float t = (float)Math.Clamp((alvo - a.Hora) / (b.Hora - a.Hora), 0d, 1d);
            float volta = (b.Rumo % 360f - a.Rumo % 360f) % 360f;
            if (volta > 180f) volta -= 360f;
            if (volta < -180f) volta += 360f;
            pose = new Amostra(alvo, atual.Condutor, a.X+(b.X-a.X)*t, a.Y+(b.Y-a.Y)*t,
                a.Z+(b.Z-a.Z)*t, a.Rumo % 360f + volta*t,
                a.Velocidade+(b.Velocidade-a.Velocidade)*t,
                a.Inclinacao+(b.Inclinacao-a.Inclinacao)*t);
            return true;
        }
    }
}
