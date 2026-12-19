using System;

namespace CostaLivre
{
    internal static class CostaPerfisVisuais
    {
        internal const int PresetCelular = 2;
        internal const int MetaCelular = 60;
        internal const int MenorLadoDaFotoCinematica = 720;
        internal const int PixelsDaFotoCinematica = 2_304_000;

        internal static bool GpuDeSoftware(string nome)
        {
            if (string.IsNullOrWhiteSpace(nome)) return false;
            return Contem("llvmpipe") || Contem("lavapipe") || Contem("softpipe") ||
                Contem("SwiftShader") || Contem("Microsoft Basic Render") || Contem("Microsoft WARP") ||
                Contem("WARP Adapter") || Contem("GDI Generic");

            bool Contem(string texto) => nome.IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static int PerfilInicial(bool movel, int ramMiB, int vramMiB, int shaderLevel)
        {
            if ((ramMiB > 0 && ramMiB <= 4096) || (shaderLevel > 0 && shaderLevel < 35))
                return 0;
            // VRAM do Android pode ser memória compartilhada.
            if (movel) return ramMiB >= 8192 && shaderLevel >= 45 ? 2 : 1;
            if (ramMiB <= 6144 || vramMiB <= 1536 || shaderLevel <= 0) return 1;
            return ramMiB >= 16384 && vramMiB >= 6144 && shaderLevel >= 45 ? 3 : 2;
        }

        internal static int SugerirPerfil(bool movel, bool leve, bool gpuValida, int ramMiB, int vramMiB,
            int shaderLevel, int largura, int altura)
        {
            if (leve || !gpuValida) return 0;
            int nivel = PerfilInicial(movel, ramMiB, vramMiB, shaderLevel);
            // Em janela acima de QHD, manter um degrau extra para o custo por pixel.
            return largura > 0 && altura > 0 && (long)largura * altura > 3_686_400
                ? Math.Max(0, nivel - 1) : nivel;
        }

        internal static int PerfilDaFoto(bool desktopComGpu, bool economico, bool memoria, int pressao,
            int ramMiB, int vramMiB, int shaderLevel, int largura, int altura)
        {
            if (pressao >= 3 || !FotoDisponivel(desktopComGpu, economico, memoria, ramMiB, vramMiB,
                shaderLevel, largura, altura))
                return -1;
            // Foto usa as capacidades medidas, nunca promove hardware moderado a Ultra.
            // Uma placa forte ainda prefere Alto se a última janela tinha carga.
            return pressao == 0 && ramMiB >= 16384 && vramMiB >= 6144 ? 4 : 3;
        }

        // O perfil Muito Baixo mantinha o recorte de 900 m mesmo com detalhes
        // limitados a 85 m. O cenário estático distante não usa a mesma fila.
        internal static float HorizonteDaCamera(float alcance, bool muitoBaixoPadraoDesktop)
        {
            if (!float.IsFinite(alcance) || alcance < 0f) alcance = 0f;
            return Math.Max(alcance, muitoBaixoPadraoDesktop ? 320f : 900f);
        }

        internal static bool FotoDisponivel(bool escritorio, bool economico, bool memoria,
            int ramMiB, int vramMiB, int shaderLevel, int largura, int altura)
        {
            return escritorio && !economico && !memoria && ramMiB >= 6144 && vramMiB >= 1536 &&
                shaderLevel >= 45 && largura > 0 && altura > 0 &&
                Math.Max(largura, altura) >= MenorLadoDaFotoCinematica &&
                (long)largura * altura <= PixelsDaFotoCinematica;
        }

        // Mantém visual costeiro e reflexos do ambiente. Os espelhos que
        // renderizam a cena de novo são desligados só durante esse perfil.
        internal static int OrcamentoDeEspelho(bool costaMovel, int escolhido) =>
            costaMovel ? 1 : escolhido;

        internal static int ParticulasMoveis(bool costaMovel, int nivel) =>
            costaMovel ? Math.Min(4, Math.Max(0, nivel) + 1) : nivel;

        // LODGroup mede a zona de mistura como fração do intervalo da malha
        // em tela, não do objeto. Prolongar a largura só perto da troca.
        internal static float FaixaDeLod(float inicio, float limiar, float proporcao)
        {
            if (!float.IsFinite(inicio) || !float.IsFinite(limiar) || !float.IsFinite(proporcao) ||
                !(limiar > 0f) || !(inicio > limiar)) return 0f;
            return Math.Clamp(limiar * proporcao / (inicio - limiar), 0f, .38f);
        }

        internal static float AlturaDeCasca(float tamanhoNoMundo, float alcance)
        {
            if (!(tamanhoNoMundo > 0f) || !float.IsFinite(tamanhoNoMundo)) return 0f;
            if (!(alcance > 0f) || !float.IsFinite(alcance)) alcance = 175f;
            return Math.Clamp(tamanhoNoMundo * .8660254f / Math.Clamp(alcance, 55f, 175f), .008f, .70f);
        }
    }
}
