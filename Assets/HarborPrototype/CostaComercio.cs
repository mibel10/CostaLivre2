using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal static class CostaComercio
    {
        internal static readonly Vector3[] Pontos = { new(-15, 0, 46), new(43, 0, 107), new(154, 0, 60) };
        internal static readonly int[] Precos = { 650, 1200, 1800 };

        [Serializable]
        internal struct Conta
        {
            public int lojas, niveis, clientes, vendas;
            public long proximoAtendimento;
        }

        internal static string Nome(int local) => local switch
        {
            1 => L("Lookout market", "Mercado do Mirante"),
            2 => L("Heron Island stall", "Banca das Garças"),
            _ => L("Waterfront snack bar", "Lanchonete da Orla")
        };

        internal static int Nivel(Conta conta, int local) => conta.niveis >> (local * 2) & 3;
        internal static int Custo(Conta conta, int local) => 300 + (Nivel(conta, local) + local) * 180;

        internal static bool Aplicar(ref Conta conta, ref int dinheiro, int local, int acao, long agora)
        {
            if (local < 0 || local >= Pontos.Length)
                return false;
            int nivel = Nivel(conta, local);
            switch (acao)
            {
                case 0 when nivel == 0 && (local == 0 || Nivel(conta, local - 1) >= 2) &&
                    conta.clientes >= local * 5 && dinheiro >= Precos[local]:
                    dinheiro -= Precos[local];
                    conta.lojas |= 1 << local;
                    conta.niveis += 1 << (2 * local);
                    return true;
                case 1 when nivel is > 0 and < 3 && dinheiro >= Custo(conta, local):
                    dinheiro -= Custo(conta, local);
                    conta.niveis += 1 << (2 * local);
                    return true;
                case 2 when nivel > 0 && agora >= conta.proximoAtendimento && conta.clientes < 1000000:
                    int valor = 60 + nivel * 25 + local * 15;
                    if (dinheiro > CostaLedger.Limit - valor)
                        return false;
                    dinheiro += valor;
                    conta.clientes += nivel;
                    conta.vendas += valor;
                    conta.proximoAtendimento = agora + 18;
                    return true;
                default:
                    return false;
            }
        }

        internal static int Perto(Vector3 ponto)
        {
            for (int i = 0; i < Pontos.Length; i++)
                if (CostaSede.Perto(ponto, Pontos[i]))
                    return i;
            return -1;
        }
    }
}
