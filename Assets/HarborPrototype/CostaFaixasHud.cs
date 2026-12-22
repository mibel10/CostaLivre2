using System;

namespace CostaLivre
{
    // Unidades de HUD. A faixa do objetivo nunca invade nem o mapa, nem a
    // coluna de estado, inclusive quando o jogador fixou esses elementos.
    internal static class CostaFaixasHud
    {
        internal readonly struct Canal
        {
            internal readonly float Centro, Largura;
            internal Canal(float larguraTela, float fimDoMapa, float inicioDoEstado)
            {
                float a = Math.Max(0, fimDoMapa + 10f);
                float b = Math.Min(larguraTela, inicioDoEstado - 10f);
                Largura = Math.Max(1f, Math.Min(520f, b - a));
                Centro = Math.Max(a + Largura / 2, Math.Min(larguraTela / 2, b - Largura / 2));
            }
        }

        // Interseção em pixels físicos de cada viewport com a área segura.
        // O entalhe superior não é reaplicado no centro da TV, e a margem
        // inferior nunca é descontada da altura livre da metade superior.
        internal static (float Topo, float Altura, float Escala) Metade(bool segundo,
            float alturaTela, float topoSeguro, float alturaSegura, float larguraSegura, float escala)
        {
            float inicio = segundo ? alturaTela * .5f : 0f;
            float topo = Math.Max(inicio, topoSeguro);
            float fim = Math.Min(inicio + alturaTela * .5f, topoSeguro + alturaSegura);
            float altura = Math.Max(0f, fim - topo);
            return (topo, altura, Math.Min(escala, Math.Min(larguraSegura / 620f, altura / 170f)));
        }

        internal static (float X, float Y, float W, float H) VistaDupla(bool segundo, bool ladoALado) =>
            ladoALado ? (segundo ? .5f : 0f, 0f, .5f, 1f) :
                (0f, segundo ? 0f : .5f, 1f, .5f);

        internal static (float Esquerda, float Topo, float Largura, float Altura, float Escala) RecorteDupla(
            bool segundo, bool ladoALado, float telaW, float telaH,
            float safeX, float safeY, float safeW, float safeH, float escala)
        {
            var v = VistaDupla(segundo, ladoALado);
            float x = Math.Max(safeX, v.X * telaW);
            float y = Math.Max(safeY, (1f - v.Y - v.H) * telaH);
            float w = Math.Max(0f, Math.Min(safeX + safeW, (v.X + v.W) * telaW) - x);
            float h = Math.Max(0f, Math.Min(safeY + safeH, (1f - v.Y) * telaH) - y);
            return (x, y, w, h, Math.Min(escala, Math.Min(w / 620f, h / 170f)));
        }

        // A faixa de status pode usar uma fonte maior sem aumentar o minimapa.
        // 452 é a soma dos cartões (282 + 132), 14 de respiro e 24 de margens.
        internal static float EscalaStatusDupla(float largura, float altura, float autorizada,
            float escalaMapa) =>
            Math.Min(autorizada, Math.Min(largura / 452f, Math.Min(altura / 170f, escalaMapa * 1.26f)));

        internal static float ReservaMapaDupla(float escalaStatus, float escalaMapa, bool procurado)
        {
            // Os cartões terminam em y=42. A barra de procura usa a escala
            // original do mapa. Sem procura, deixe a cidade sob a faixa livre.
            float fim = escalaStatus * 42f / escalaMapa;
            return fim + (procurado ? 27f : 8f);
        }

        internal static float TopoCartaoLocal(float fundo, float alturaVista, float alturaCartao)
        {
            float teto = fundo - alturaVista + 6f;
            float limite = Math.Max(teto, fundo - alturaCartao - 6f);
            return Math.Clamp(fundo - alturaVista * .23f, teto, limite);
        }

        // Se há pouco espaço, a orientação de curva é a primeira a ceder.
        // A mensagem de interação nunca perde o lugar para uma dica de rota.
        internal static bool CabeCurva(float y, float limite, float alturaObjetivo,
            bool acao, bool aviso) => y + 27f + alturaObjetivo +
                (acao ? 42f : 0f) + (aviso ? 35f : 0f) <= limite;

        // Reservar por medida real, não por uma altura fixa que quebra
        // com traduções, teclas longas ou quando o objetivo ocupa duas linhas.
        internal static float TopoDaAcao(float fimObjetivo) => Math.Max(62f, fimObjetivo + 5f);

        internal static float AlturaDaAcao(float topo, float limite, float desejada) =>
            Math.Clamp(limite - topo, 0f, Math.Max(0f, desejada));

        // Um único aviso importante pendente. Entradas transitórias (trânsito,
        // nitro etc.) não acumulam, e repetir o mesmo texto não estende o prazo.
        internal struct Avisos
        {
            private string atual, pendente, ultimaEntrada;
            private double ate, pendenteAte;
            private int prioridadeAtual, prioridadePendente;
            private bool urgente;

            internal string Apresentar(string entrada, int prioridade, double agora, bool imediato = false)
            {
                entrada ??= "";
                // Relógios críticos (incêndio no carro ocupado) não são
                // recados comuns: mostrar a amostra atual em vez de atrasar
                // segundos na fila e não conservar aviso depois de sair.
                if (imediato)
                {
                    this = default;
                    urgente = true;
                    return entrada;
                }
                if (urgente) this = default;
                if (pendente != null && agora >= pendenteAte) pendente = null;
                bool mudou = !string.Equals(ultimaEntrada, entrada, StringComparison.Ordinal);
                ultimaEntrada = entrada;

                if (entrada.Length > 0 && prioridade == 2 && prioridadeAtual < 2)
                {
                    if (pendente == entrada) pendente = null;
                    return Trocar(entrada, prioridade, agora);
                }
                if (agora < ate && !string.IsNullOrEmpty(atual))
                {
                    if (mudou && entrada != atual && entrada != pendente && entrada.Length > 0 && prioridade > 0 &&
                        (pendente == null || prioridade >= prioridadePendente))
                    {
                        pendente = entrada;
                        prioridadePendente = prioridade;
                        pendenteAte = agora + 3.5;
                    }
                    return atual;
                }
                if (pendente != null && prioridadePendente >= prioridade)
                {
                    string proximo = pendente;
                    pendente = null;
                    return proximo == atual ? atual : Trocar(proximo, prioridadePendente, agora);
                }
                if (entrada == atual) return atual;
                return Trocar(entrada, prioridade, agora);
            }

            private string Trocar(string texto, int prioridade, double agora)
            {
                atual = texto;
                prioridadeAtual = prioridade;
                ate = agora + (texto.Length == 0 ? 0d : prioridade == 2 ? 1.8 : 1.25);
                return texto;
            }
        }

        internal static int Segundos(float tempo) => tempo >= 0 && float.IsFinite(tempo)
            ? (int)Math.Min(Math.Ceiling(tempo), int.MaxValue) : -1;
    }
}
