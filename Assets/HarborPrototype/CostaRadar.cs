using System;

namespace CostaLivre
{
    // Projeção sem dependências de câmera/render scale. A malha, a seta, o
    // cursor de toque e a rota usam exatamente os mesmos eixos e a mesma escala.
    internal static class CostaRadar
    {
        internal readonly struct Planta
        {
            internal readonly float X, Z, Largura, Altura, Escala;

            internal Planta(float x, float z, float largura, float altura, float escala)
            {
                X = x;
                Z = z;
                Largura = largura;
                Altura = altura;
                Escala = escala;
            }

            internal (float X, float Y) Tela(float x, float z) =>
                (Largura * .5f + (x - X) * Escala, Altura * .5f - (z - Z) * Escala);

            internal (float X, float Z) Mundo(float x, float y) =>
                (X + (x - Largura * .5f) / Escala, Z - (y - Altura * .5f) / Escala);
        }

        // Uma lente por jogador. Filtro exponencial no deslocamento medido,
        // não na velocidade teórica: respeita ré, derrapagens e colisões.
        // O marcador é sempre a posição atual projetada, nunca a previsão.
        internal struct Lente
        {
            private bool iniciou;
            private float ultimoX, ultimoZ, vx, vz, abertura;
            private double ultimaHora;

            internal Planta Amostrar(float x, float z, double agora, bool veiculo, bool reduzirMovimento,
                float largura, float altura)
            {
                double dt = agora - ultimaHora;
                float dx = x - ultimoX, dz = z - ultimoZ;
                bool corte = !iniciou || dt < 0 || dt > .35 || dx * dx + dz * dz > (2 + 100 * dt) * (2 + 100 * dt);
                // Abertura e antecipação usam a mesma velocidade filtrada desta amostra.
                float velocidade;
                if (corte || reduzirMovimento)
                {
                    vx = vz = velocidade = 0;
                    abertura = veiculo ? 108f : 72f;
                }
                else if (dt > .00001)
                {
                    float erroX = dx / (float)dt - vx, erroZ = dz / (float)dt - vz;
                    if (erroX == 0f && erroZ == 0f)
                    {
                        vx += erroX;
                        vz += erroZ;
                    }
                    else
                    {
                        float mistura = 1f - (float)Math.Exp(-dt * 5.5);
                        vx += erroX * mistura;
                        vz += erroZ * mistura;
                    }
                    velocidade = vx == 0f && vz == 0f ? 0f : (float)Math.Sqrt(vx * vx + vz * vz);
                    float desejado = veiculo ? 108f + Math.Min(108f, velocidade * 2.6f)
                        : 72f + Math.Min(20f, Math.Max(0f, velocidade - 4f) * 3f);
                    float erroDeAbertura = desejado - abertura;
                    abertura += erroDeAbertura == 0f ? erroDeAbertura
                        : erroDeAbertura * (1f - (float)Math.Exp(-dt * 2.8));
                }
                else
                    velocidade = vx == 0f && vz == 0f ? 0f : (float)Math.Sqrt(vx * vx + vz * vz);
                iniciou = true;
                ultimoX = x;
                ultimoZ = z;
                ultimaHora = agora;
                float lado = Math.Min(largura, altura);
                float escala = lado / abertura;
                // Limite lateral e vertical garante espaço para a seta e os sinais de borda.
                float antecipar = velocidade > .15f ? Math.Min(.95f, Math.Max(0f, Math.Min(lado * .145f, lado * .5f - 33f)) / (escala * velocidade)) : 0;
                return new Planta(x + antecipar * vx, z + antecipar * vz, largura, altura, escala);
            }
        }

        // Interseção do raio que sai DO JOGADOR com o quadro útil. Um clamp
        // por eixo distorceria a direção diagonal de objetivos além do mapa.
        internal static (float X, float Y) Borda(float x, float y, float origemX, float origemY,
            float largura, float altura, float margem)
        {
            float dx = x - origemX, dy = y - origemY;
            float livreX = dx < 0 ? origemX - margem : largura - margem - origemX;
            float livreY = dy < 0 ? origemY - margem : altura - margem - origemY;
            float fator = Math.Max(1f, Math.Max(Math.Abs(dx) / Math.Max(.001f, livreX),
                Math.Abs(dy) / Math.Max(.001f, livreY)));
            return (origemX + dx / fator, origemY + dy / fator);
        }

        // O modo contextual também deve orientar quem explora a pé sem GPS.
        // Acumule deslocamento real, sem sustentar o mapa por trepidação mínima.
        internal struct Exploracao
        {
            private bool iniciou;
            private float x, z;
            private double ate;

            internal bool EmCurso(float atualX, float atualZ, double agora)
            {
                float dx = atualX - x, dz = atualZ - z;
                if (!iniciou || dx * dx + dz * dz > .16f)
                {
                    x = atualX;
                    z = atualZ;
                    iniciou = true;
                    ate = agora + 2.5;
                }
                return agora < ate;
            }
        }

        internal static (int Metros, float Pixels) Regua(float escala, float largura)
        {
            float maximo = largura / escala;
            int metros = maximo >= 100f ? 100 : maximo >= 50f ? 50 : maximo >= 20f ? 20 : maximo >= 10f ? 10 :
                maximo >= 5f ? 5 : maximo >= 2f ? 2 : 1;
            return (metros, metros * escala);
        }

        // O objetivo de uma etapa obrigatória tem precedência sobre o GPS.
        // Em exploração livre, mantenha a missão no radar sem trocar a rota.
        internal static (T? Principal, T? Secundario, bool Gps) Destinos<T>(
            T? obrigatorio, T? marcador, T? missao) where T : struct
        {
            if (obrigatorio.HasValue) return (obrigatorio, marcador, false);
            return marcador.HasValue ? (marcador, missao, true) : (missao, null, false);
        }

        // Durante a espera pela NavMesh, não mostrar a curva/linha da rota
        // anterior quando o destino já mudou ou a origem ficou muito distante.
        internal static bool RotaUtilizavel(int pontos, float origemAoQuadrado, float destinoAoQuadrado) =>
            pontos >= 2 && origemAoQuadrado is >= 0f and <= 625f && destinoAoQuadrado is >= 0f and <= 4f;

        // Saltos verticais de alguns metros numa área pequena não são curvas.
        // Subidas suaves em rua continuam válidas.
        internal static bool MudancaVertical(float subida, float planoAoQuadrado) =>
            Math.Abs(subida) >= 2.25f && planoAoQuadrado < 64f;

        // O GPS de um participante não deve invalidar a rota do outro. Limite
        // inclusive para alvos móveis; recupere se a NavMesh só ficou pronta depois.
        internal static bool Recalcular(double agora, double ultimaBusca, float origemAoQuadrado,
            float destinoAoQuadrado, bool rotaValida)
        {
            double idade = agora - ultimaBusca;
            return ultimaBusca < 0 || idade < 0 || idade >= .55 && (origemAoQuadrado > 25f ||
                destinoAoQuadrado > 4f || !rotaValida && idade >= 2);
        }
    }
}
