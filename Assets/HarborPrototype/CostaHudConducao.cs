using System;
using System.Globalization;

namespace CostaLivre
{
    // Só guarda o último texto de cada faixa. O chamador continua consultando o
    // atalho atual (inclusive remapeamento e mudança de dispositivo) a cada desenho.
    internal struct CostaHudConducao
    {
        private string tecla, acao, dica;
        private string teclaNitro, aviso;
        private bool usandoNitro, portugues;
        private int cargaNitro;
        private NumberFormatInfo formato;

        internal string Acao(string atalho, string verbo)
        {
            if (dica == null || tecla != atalho || acao != verbo)
            {
                tecla = atalho;
                acao = verbo;
                dica = atalho + " " + verbo;
            }
            return dica;
        }

        internal string Nitro(bool ativo, float carga, string atalho)
        {
            // Manter o P0 da plataforma, sem arredondar à mão. Formatos
            // mutáveis podem mudar o símbolo/espaçamento na mesma instância.
            var atual = NumberFormatInfo.CurrentInfo;
            int bits = BitConverter.SingleToInt32Bits(carga);
            bool pt = CostaText.Portuguese;
            if (ReferenceEquals(formato, atual) && cargaNitro == bits && usandoNitro == ativo &&
                portugues == pt && teclaNitro == atalho)
                return aviso;

            formato = atual.IsReadOnly ? atual : null;
            cargaNitro = bits;
            usandoNitro = ativo;
            portugues = pt;
            teclaNitro = atalho;
            aviso = ativo
                ? pt ? $"NITRO ATIVO · {carga:P0}" : $"NITRO BOOST · {carga:P0}"
                : pt ? $"Nitro pronto ({carga:P0}) · Segure {atalho}" : $"Nitro ready ({carga:P0}) · Hold {atalho}";
            return aviso;
        }
    }
}
