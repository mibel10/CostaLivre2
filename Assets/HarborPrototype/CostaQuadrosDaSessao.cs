namespace CostaLivre
{
    internal sealed class CostaQuadrosDaSessao
    {
        private long ultimo;
        private float ultimaChegada;
        internal float VariacaoMs { get; private set; }
        internal bool TemDados { get; private set; }
        // Atraso extra por lacuna é transitório. Frames substituídos no transporte
        // também abrem lacunas; não os contabilize como perda de rede medida.
        private float reservaPorLacuna;
        internal float AtrasoVisual => .12f + System.Math.Min(.12f, VariacaoMs * .002f + reservaPorLacuna);

        internal static bool VeiculoNaFatia(bool[] presentes, int indice) =>
            indice == -1 || (presentes != null && (uint)indice < (uint)presentes.Length && presentes[indice]);

        // Muito além do arquipélago e de todos os veículos, inclusive no Caos.
        // Somente IsFinite não exclui estouro ao calcular direção e distância.
        internal static bool PontoRepresentavel(float x, float y, float z) =>
            x is >= -100000f and <= 100000f && y is >= -100000f and <= 100000f &&
            z is >= -100000f and <= 100000f;

        internal static bool MovimentoRepresentavel(float rumo, float velocidade) =>
            rumo is >= -360000f and <= 360000f && velocidade is >= -1000f and <= 1000f;

        internal static float NormalizarRumo(float valor)
        {
            float graus = valor % 360f;
            if (graus < 0f) graus += 360f;
            // Uma fração negativa muito pequena arredonda para 360 em float.
            return graus >= 360f ? 0f : graus;
        }

        internal static bool BancoValido(int banco, int lugares) =>
            lugares > 0 && (uint)banco < (uint)lugares;

        internal static bool OcupacaoConflita(int carro, int banco, int outroCarro, int outroBanco) =>
            carro >= 0 && carro == outroCarro && banco == outroBanco;

        internal static bool PoseValida(float salto, float rolo, float corridaNaParede, float deslize,
            float gesto, float aterrissagem) =>
            salto is >= -1f and <= 1f && rolo is >= -1f and <= 1f &&
            corridaNaParede is >= 0f and <= 1f && deslize is >= 0f and <= 1f &&
            gesto is >= 0f and <= 1f && aterrissagem is >= 0f and <= 1f;

        internal static bool EstadoVisualValido(float inclinacao, float dianteira, float traseira, float nitro) =>
            inclinacao is >= -90f and <= 90f && dianteira is >= 0f and <= 1f &&
            traseira is >= 0f and <= 1f && nitro is >= 0f and <= 1f;

        internal bool Aceitar(long quadro, float agora)
        {
            // 0 é reservado ao formato antigo. A contagem é de uma conexão,
            // não de uma sala (nova conexão começa com uma linha de base).
            if (!float.IsFinite(agora)) return false;
            if (quadro == 0)
                return ultimo == 0;
            if (quadro <= ultimo)
                return false;
            if (ultimo != 0)
            {
                if (agora < ultimaChegada) return false;
                if (quadro - ultimo > 1)
                    reservaPorLacuna = System.Math.Min(.08f, reservaPorLacuna +
                        (quadro - ultimo > 2 ? .04f : .022f));
                else if (agora > ultimaChegada)
                    reservaPorLacuna = System.Math.Max(0f, reservaPorLacuna - .004f);
            }
            if (ultimo != 0 && quadro == ultimo + 1 && agora > ultimaChegada)
            {
                float desvio = System.Math.Abs((agora - ultimaChegada) * 1000f - 83f);
                VariacaoMs += (System.Math.Min(120f, desvio) - VariacaoMs) * .125f;
                TemDados = true;
            }
            ultimo = quadro;
            ultimaChegada = agora;
            return true;
        }

        internal void Limpar()
        {
            ultimo = 0;
            TemDados = false;
            ultimaChegada = VariacaoMs = reservaPorLacuna = 0;
        }
    }
}
