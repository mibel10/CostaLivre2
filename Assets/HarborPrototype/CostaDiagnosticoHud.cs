using System;

namespace CostaLivre
{
    // O IMGUI só desenha estas cinco linhas. A formatação ocorre uma vez por
    // janela de desempenho, nunca por evento Layout/Repaint de cada quadro.
    internal sealed class CostaDiagnosticoHud
    {
        internal string Ritmo { get; private set; }
        internal string Custo { get; private set; }
        internal string Imagem { get; private set; }
        internal string Trabalho { get; private set; }
        internal string Contexto { get; private set; }
        internal bool Visivel => Ritmo != null;
        internal int Janela { get; private set; }

        internal static bool DeveColetar(bool ligado, bool emJogo, bool medindo) =>
            ligado && emJogo && !medindo;

        internal void Ocultar() => Ritmo = null;

        internal void Amostrar(int janela, bool portugues, double mediaMs, double p95, double p99,
            double cpu, double gpu, int escala, double miB, int gc, long desenhos,
            bool online, bool anfitriao, float? rtt, int bytesRecebidos)
        {
            if (Visivel && Janela == janela) return;
            if (!double.IsFinite(mediaMs) || mediaMs <= 0)
            {
                Ocultar();
                return;
            }
            Janela = janela;
            string nd = portugues ? "N/D" : "N/A";
            static string Tempo(double valor, string ausente) => !double.IsFinite(valor) || valor <= 0 ? ausente :
                valor < .5 ? "<1" : valor >= 1000 ? "999+" : valor.ToString("0");
            Ritmo = $"{1000d / mediaMs:0} FPS · {mediaMs:0.#} ms";
            Custo = $"CPU {Tempo(cpu, nd)}  GPU {Tempo(gpu, nd)} ms";
            string memoria = double.IsFinite(miB) && miB > 0 ? miB.ToString("0") : nd;
            string resolucao = escala > 0 ? escala + "%" : nd;
            Imagem = $"3D {resolucao} · {memoria} MiB";
            Trabalho = $"DC {(desenhos > 0 ? desenhos.ToString() : nd)} · GC {(gc >= 0 ? gc.ToString() : nd)}";
            if (!online)
                Contexto = $"P95 {Tempo(p95, nd)}  P99 {Tempo(p99, nd)} ms";
            else if (anfitriao)
                Contexto = portugues ? "Anfitrião local" : "Local host";
            else
            {
                string idaEVolta = rtt is float ms && float.IsFinite(ms) && ms >= 0
                    ? ms < .5f ? "<1" : ms.ToString("0") : nd;
                string taxa = bytesRecebidos <= 0 ? nd :
                    bytesRecebidos < 512 ? "<1" : (bytesRecebidos / 1024d).ToString("0");
                Contexto = $"RTT {idaEVolta} ms · {taxa} KiB/s";
            }
        }

        // Em tela dividida usamos apenas o espaço sob o saldo do P1. No
        // celular o limite inferior é o início dos controles, não a tela.
        internal static (float X, float Y, float Largura, float Linha) Posicao(bool dividido,
            bool tv, float largura, float limite, float xMapa, float fimMapa, float larguraMapa)
        {
            float w = dividido ? 166f : larguraMapa;
            float x = dividido ? largura - 12f - w : xMapa;
            float y = dividido ? 45f : fimMapa + 4f;
            float linha = Math.Min(tv ? 21f : 17f, (limite - y) / 5f);
            if (x < 0 || x + w > largura || linha < 14f || w < 125f) return default;
            return (x, y, w, linha);
        }
    }
}
