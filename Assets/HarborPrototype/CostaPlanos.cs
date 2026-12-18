using System;

namespace CostaLivre
{
    internal static class CostaPlanos
    {
        // Preserve pelo menos 10% de cada plano fora das duas dissoluções.
        // O plano seguinte também pode ser mais curto do que a transição.
        internal static double Sobreposicao(double anterior, double proximo, double pedido)
        {
            if (!double.IsFinite(anterior) || !double.IsFinite(proximo) || !double.IsFinite(pedido) ||
                !(anterior > 0d && proximo > 0d)) return 0d;
            return Math.Clamp(pedido, 0d, Math.Min(anterior, proximo) * .45d);
        }

        internal static bool Terminou(double relogio, double fim) =>
            !double.IsFinite(relogio) || !double.IsFinite(fim) || relogio < 0d || relogio >= fim;

        internal static float PassoDaCena(float delta, bool retomando) =>
            !float.IsFinite(delta) || delta < 0f ? 0f : retomando ? Math.Min(.05f, delta) : delta;

        internal static int AmostraDaFala(float segundos, int frequencia, int quadros)
        {
            if (!float.IsFinite(segundos) || segundos < 0f || frequencia <= 0 || quadros <= 0)
                return -1;
            double quadro = (double)segundos * frequencia;
            return quadro >= quadros ? -1 : (int)quadro;
        }

        // A segunda roda interpola os oito pontos tradicionais sem mudar as
        // âncoras dos demais capítulos. A distância ao interlocutor fica igual.
        internal static float RumoDoContato(int tentativa) =>
            (tentativa % 8) * 45f + (tentativa >= 8 ? 22.5f : 0f);

        internal static bool BriefingAindaPertenceAoCapitulo(string pendente, string atual,
            string emExecucao, int etapasConcluidas, int etapaDoBriefing, bool final) =>
            !string.IsNullOrEmpty(pendente) && string.Equals(pendente, atual, StringComparison.Ordinal) &&
            (final || !string.Equals(pendente, emExecucao, StringComparison.Ordinal) ||
                etapasConcluidas <= etapaDoBriefing);

        internal static bool FalaValida(float inicio, float duracao, float expressao) =>
            inicio is >= 0f and <= 86400f && duracao is > 0f and <= 86400f && float.IsFinite(expressao);

        // Dois cartões em vez de reduzir a fonte nas falas longas. A divisão é
        // tipográfica (não há marcações de fonemas nos WAVs), feita uma vez na
        // entrada. O relógio da legenda continua sendo o do plano, inclusive em rede.
        internal readonly struct Legenda
        {
            internal readonly string Primeira, Segunda;
            internal readonly float Troca;
            private readonly int nome;
            internal string Texto(float local) => Segunda != null && local >= Troca ? Segunda : Primeira;

            // Não transferir a fala ao outro ator só porque o mesmo
            // personagem tem duas linhas seguidas. Sem crédito, manter
            // alternância compatível com as cenas antigas.
            internal bool Resposta(in Legenda inicial, int indice)
            {
                if (nome == 0 || inicial.nome == 0) return (indice & 1) != 0;
                return nome != inicial.nome ||
                    string.CompareOrdinal(Primeira, 0, inicial.Primeira, 0, nome) != 0;
            }

            internal Legenda(string preferido, string alternativo, float duracao,
                bool apresentar = false, bool portugues = false)
            {
                string texto = string.IsNullOrWhiteSpace(preferido) ? alternativo ?? "" : preferido;
                if (apresentar)
                {
                    // Só a identificação muda no primeiro encontro. Preservar
                    // integralmente o que é dito e os tempos do roteiro.
                    if (texto.StartsWith("Duda: ", StringComparison.Ordinal))
                        texto = (portugues ? "Duda · Olheira" : "Duda · Lookout") + texto.Substring(4);
                    else if (texto.StartsWith("Rafa: ", StringComparison.Ordinal))
                        texto = (portugues ? "Rafa · Motorista" : "Rafa · Driver") + texto.Substring(4);
                }
                Primeira = texto;
                Segunda = null;
                Troca = 0f;
                int separador = texto.IndexOf(": ", StringComparison.Ordinal);
                nome = separador is > 0 and <= 22 ? separador : 0;
                if (texto.Length < 49 || !float.IsFinite(duracao) || duracao < 2.8f) return;

                int comeco = nome > 0 ? nome + 2 : 0;
                int letras = texto.Length - comeco;
                int corte = -1, custo = int.MaxValue;
                for (int i = comeco + 12; i < texto.Length - 12; i++)
                {
                    if (texto[i] != ' ' || char.IsWhiteSpace(texto[i-1]) || char.IsWhiteSpace(texto[i+1])) continue;
                    int desvio = Math.Abs(2 * (i - comeco) - letras);
                    if (desvio * 2 > letras) continue;
                    int pena = texto[i-1] switch
                    {
                        '.' or '?' or '!' or '…' => 0,
                        ',' or ';' or ':' => letras / 3,
                        _ => letras < 66 ? int.MaxValue : letras
                    };
                    if (pena == int.MaxValue || pena + desvio >= custo) continue;
                    corte = i;
                    custo = pena + desvio;
                }
                if (corte < 0) return;
                Primeira = texto.Substring(0, corte);
                Segunda = texto.Substring(0, comeco) + texto.Substring(corte + 1);
                Troca = Math.Clamp(duracao * (corte - comeco) / letras, 1.2f, duracao - 1.2f);
            }
        }

        // A tomada de conjunto segue a metade do deslocamento do parceiro.
        // Nos contracampos, reservar espaço à frente do olhar, não atrás.
        internal static (float peso, float respiro, float recuo) Marca(int plano, float desvio)
        {
            if (plano == 1)
                return (.5f, 0f, float.IsFinite(desvio) ? Math.Clamp(desvio * .52f, 0f, 2.4f) : 0f);
            return plano == 2 ? (0f, .16f, 0f) : (1f, -.16f, 0f);
        }

        // Compensação conservadora de lente: quando uma parede encurta o
        // braço, ou a tela é estreita, preservar o espaço para rosto/ombros.
        internal static float Lente(float original, float aspecto, float desejado, float livre)
        {
            if (!float.IsFinite(original) || original <= 0f) return 50f;
            if (!float.IsFinite(aspecto) || aspecto <= 0 || !float.IsFinite(desejado) || desejado <= 0 ||
                !float.IsFinite(livre) || livre < 0f) return original;
            float ajuste = Math.Clamp(1.38f / aspecto, 1f, 1.8f) *
                Math.Clamp(desejado / Math.Max(livre, .02f), 1f, 1.65f);
            if (ajuste == 1f) return original;
            double tangente = Math.Tan(original * (Math.PI / 360d));
            return Math.Clamp((float)(Math.Atan(tangente * ajuste) * (360d / Math.PI)),
                original, Math.Max(original, 75f));
        }

        // Não atravessar o cenário durante uma troca de eixo muito longa.
        // Uma máscara acompanha o corte no centro da janela já reservada em
        // Timeline, sem prolongar o relógio nem o bloqueio dos comandos.
        internal static bool CorteLongo(float distanciaQuadrada, float angulo) =>
            distanciaQuadrada > 16f || angulo > 68f;

        // No limite exato de um corte seco, só a próxima câmera está em cena.
        internal static bool EmQuadro(double tempo, double inicio, double fim) =>
            tempo >= inicio && tempo < fim;

        // A câmera dominante determina o foco. Já o histórico de uma fusão
        // contínua passa ao novo plano desde o primeiro quadro misturado.
        // Se uma atualização do host saltar a janela inteira, não houve fusão.
        internal readonly struct Troca
        {
            private const int Cartao = -2;
            internal readonly int Dominante, Historico;
            internal readonly float Peso;
            internal readonly bool Reiniciar;

            internal Troca(int ultimo, int de, int para, float fase, bool cortar, bool cartao)
            {
                Peso = de < 0 ? 1f : cortar ? (fase < .5f ? 0f : 1f) : fase;
                Dominante = Peso < .5f ? de : para;
                Historico = cartao ? Cartao : cortar ? Dominante : para;
                bool fusao = !cartao && de >= 0 && !cortar && ultimo == de;
                Reiniciar = ultimo != -1 && ultimo != Historico && !fusao;
            }
        }

        internal static float Mascara(float fase)
        {
            if (!float.IsFinite(fase)) return 0f;
            return Entrada(1.15f - 2.3f * Math.Abs(fase - .5f));
        }

        internal static float Entrada(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t*t*(3f-2f*t);
        }

        // A câmera já pode estar voltando ao jogador durante a última fala.
        // Preserve a faixa de leitura até o fim da legenda, sem estender a cena.
        internal static float FaixaInferior(float tempo, double inicioSaida, double fim, float fimLegenda)
        {
            if (Terminou(tempo, fim)) return 0f;
            double inicio = Math.Max(inicioSaida, fimLegenda);
            if (tempo <= inicio) return 1f;
            return 1f - Entrada((float)((tempo - inicio) / (fim - inicio)));
        }

        internal static float Atencao(float segundos, float duracao)
        {
            if (!float.IsFinite(segundos) || !float.IsFinite(duracao) || duracao <= 0f) return 0f;
            float ate = Math.Min(.28f, duracao * .35f);
            return Entrada(segundos / ate) * Entrada((duracao - segundos) / ate);
        }

        internal static float Enfase(float fase, float expressao)
        {
            // Um aceno de confirmação, com retorno menor que o impulso.
            float impulso = Entrada((fase - .13f) * 4.6f) - Entrada((fase - .34f) * 4.6f);
            float retorno = Entrada((fase - .45f) * 5.4f) - Entrada((fase - .67f) * 4.6f);
            return Math.Clamp(expressao, -1f, 1f) * (impulso - retorno * .32f);
        }
    }
}
