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
            public long proximoLanche;
        }

        internal static string Nome(int local) => local switch
        {
            1 => L("Lookout market", "Mercado do Mirante"),
            2 => L("Heron Island stall", "Banca das Garças"),
            _ => L("Waterfront snack bar", "Lanchonete da Orla")
        };

        internal const int Pastel = 3, Suco = 4;
        internal static int PrecoLanche(int acao) => acao == Pastel ? 8 : acao == Suco ? 5 : 0;
        internal static int VidaLanche(int acao) => acao == Pastel ? 15 : acao == Suco ? 8 : 0;
        internal static bool PrecisaLanche(int vida, int limite, float folego, float maximo) =>
            vida > 0 && (vida < limite || folego < maximo - .05f);

        internal static int Nivel(Conta conta, int local) => conta.niveis >> (local * 2) & 3;
        internal static int Custo(Conta conta, int local) => 300 + (Nivel(conta, local) + local) * 180;

        internal static int ValorAtendimento(Conta conta, int dinheiro, int local, long agora)
        {
            if (local < 0 || local >= Pontos.Length || agora < conta.proximoAtendimento || conta.clientes >= 1000000)
                return 0;
            int nivel = Nivel(conta, local);
            int valor = 60 + nivel * 25 + local * 15;
            return nivel > 0 && dinheiro <= CostaLedger.Limit - valor ? valor : 0;
        }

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
                case 2:
                    int valor = ValorAtendimento(conta, dinheiro, local, agora);
                    if (valor <= 0)
                        return false;
                    dinheiro += valor;
                    conta.clientes += nivel;
                    conta.vendas += valor;
                    conta.proximoAtendimento = agora + 18;
                    return true;
                case Pastel or Suco when local == 0 && dinheiro >= PrecoLanche(acao) && agora >= conta.proximoLanche:
                    // Não misturar o intervalo do consumo com o atendimento de clientes.
                    dinheiro -= PrecoLanche(acao);
                    conta.proximoLanche = agora + 5;
                    return true;
                default:
                    return false;
            }
        }

        internal static int Perto(Vector3 ponto)
        {
            // Frente do balcão, sem atingir a cozinha ou atravessar a parede.
            Vector3 delta = ponto - Pontos[0];
            if (Math.Abs(delta.x) <= 1.7f && Math.Abs(delta.y) <= .65f && delta.z >= -2.15f && delta.z <= .87f)
                return 0;
            for (int i = 1; i < Pontos.Length; i++)
                if (CostaSede.Perto(ponto, Pontos[i]))
                    return i;
            return -1;
        }
    }
}
