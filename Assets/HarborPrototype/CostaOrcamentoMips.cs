using System;

namespace CostaLivre
{
    // Orçamento de residência (MiB) e limite de leituras simultâneas. Não muda
    // a resolução de importação nem substitui o seletor de mips da câmera.
    internal struct CostaOrcamentoMips
    {
        private int reducao;
        private float subirEm;
        internal bool Recuperando => reducao > 0;

        internal (float memoria, int leituras) Calcular(bool automatico, bool mobile,
            int ram, int vram, float memoriaOriginal, int leiturasOriginais,
            bool pressao, float agora, bool protecaoXbox = false)
        {
            if (!automatico && !(protecaoXbox && (pressao || Recuperando)))
            {
                this = default;
                return (memoriaOriginal, leiturasOriginais);
            }

            // Em GPUs unificadas o valor reportado pode se sobrepor à RAM
            // física. Nunca somar as duas nem inferir VRAM de um valor ausente.
            bool limitado = ram is > 0 and <= 4096 || (!mobile && vram is > 0 and <= 1024);
            bool moderado = mobile || ram <= 0 || vram is > 0 and <= 2048;
            int teto = limitado ? 256 : moderado ? 384 : 768;
            int fila = limitado ? 32 : moderado ? 64 : 128;
            if (pressao)
            {
                reducao = 3;
                subirEm = agora + 3f;
            }
            else if (reducao > 0 && agora >= subirEm)
            {
                // Um degrau por janela, mesmo após pause/retomada. Evita pedir
                // de uma vez as páginas descartadas no aviso de pouca memória.
                reducao--;
                subirEm = agora + 3f;
            }

            float memoria = teto - (teto / 8) * reducao;
            int leituras = fila - (fila / 8) * reducao;
            if (protecaoXbox && !automatico)
            {
                // Quando o jogador fixa a qualidade, só limite temporariamente os mips
                // já elegíveis a streaming; não eleve nenhum teto definido no preset.
                if (reducao == 0) return (memoriaOriginal, leiturasOriginais);
                float parte = reducao / 3f;
                float memoriaSegura = Math.Min(memoriaOriginal, teto - (teto / 8) * 3);
                int leiturasSeguras = Math.Min(leiturasOriginais, fila - (fila / 8) * 3);
                return (memoriaOriginal + (memoriaSegura - memoriaOriginal) * parte,
                    leiturasOriginais - (int)Math.Ceiling((leiturasOriginais - leiturasSeguras) * (reducao / 3d)));
            }
            return (memoria, Math.Min(leiturasOriginais, leituras));
        }
    }
}
