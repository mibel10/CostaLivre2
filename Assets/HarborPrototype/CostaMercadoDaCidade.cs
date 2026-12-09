using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaMercadoDaCidade
    {
        private readonly CostaOfertaLocal[,] dados = new CostaOfertaLocal[5, 3];
        private readonly bool[,] lidos = new bool[5, 3];
        private int slot = -1, periodo;
        private float lerRelogioEm = -1f;
        private static readonly string[,] chaves = CriarChaves();
        private static readonly string[,] relogios = CriarChaves(".Periodo");

        private static string[,] CriarChaves(string sufixo = "")
        {
            var nomes = new string[5, 3];
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 3; c++)
                    nomes[r, c] = $"CostaMercadoV1.{r}.{c}{sufixo}";
            return nomes;
        }

        private void Atualizar(int regiao, int categoria)
        {
            if (slot != CostaSlots.Atual)
            {
                slot = CostaSlots.Atual;
                Array.Clear(lidos, 0, lidos.Length);
            }
            if (Time.unscaledTime >= lerRelogioEm)
            {
                periodo = CostaOfertaLocal.Periodo(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                lerRelogioEm = Time.unscaledTime + 1f;
            }
            if (!lidos[regiao, categoria])
            {
                lidos[regiao, categoria] = true;
                dados[regiao, categoria] = CostaOfertaLocal.Ler(
                    CostaPreferencias.GetInt(CostaSlots.ChaveProgresso(chaves[regiao, categoria]), -1),
                    CostaPreferencias.GetInt(CostaSlots.ChaveProgresso(relogios[regiao, categoria]), -1), periodo, categoria);
            }
            else if (dados[regiao, categoria].Repor(periodo, categoria))
                Gravar(regiao, categoria);
        }

        private void Gravar(int regiao, int categoria)
        {
            CostaPreferencias.SetInt(CostaSlots.ChaveProgresso(chaves[regiao, categoria]), dados[regiao, categoria].Valor);
            CostaPreferencias.SetInt(CostaSlots.ChaveProgresso(relogios[regiao, categoria]), dados[regiao, categoria].UltimoPeriodo);
            CostaPreferencias.Save();
        }

        internal float Fator(int regiao, int categoria)
        {
            regiao = Mathf.Clamp(regiao, 0, 4);
            categoria = Mathf.Clamp(categoria, 0, 2);
            Atualizar(regiao, categoria);
            return dados[regiao, categoria].Fator(categoria);
        }

        internal void VendaConfirmada(int regiao, int categoria)
        {
            regiao = Mathf.Clamp(regiao, 0, 4);
            categoria = Mathf.Clamp(categoria, 0, 2);
            Atualizar(regiao, categoria);
            dados[regiao, categoria].Vender(categoria);
            Gravar(regiao, categoria);
        }
    }
}
