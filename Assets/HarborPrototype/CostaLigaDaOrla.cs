using System;
using System.Collections.Generic;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaLigaDaOrla
    {
        private static readonly int[] Casa = { 0, 1, 2 };
        private static readonly int[] Fora = { 1, 2, 0 };

        [Serializable]
        internal sealed class Tabela
        {
            public int rodada;
            public int[] pontos = new int[3], gols = new int[3], saldo = new int[3];
            public string artilheiro = "";
            public int golsDoArtilheiro;
            public bool emAndamento;
        }

        private readonly Dictionary<string, (string nome, int gols)> artilharia = new();
        internal readonly Tabela Vista = new();
        internal static string Bairro(int time) => time switch { 1 => "Mirante", 2 => "Marina", _ => "Cais" };
        internal static int Mandante(int rodada) => Casa[rodada];
        internal static int Visitante(int rodada) => Fora[rodada];
        internal static string Quadra(int rodada) => rodada switch
        {
            1 => L("Mirante Court", "Quadra do Mirante"),
            2 => L("Marina Court", "Quadra da Marina"),
            _ => L("Quay Court", "Quadra do Cais")
        };

        internal bool Reservar(out int rodada)
        {
            rodada = Vista.rodada;
            if (rodada >= Casa.Length || Vista.emAndamento)
                return false;
            Vista.emAndamento = true;
            return true;
        }

        internal void Cancelar(int rodada)
        {
            if (rodada == Vista.rodada)
                Vista.emAndamento = false;
        }

        internal bool Registrar(int rodada, int vencedor, int golsCasa, int golsFora,
            string chaveA, string nomeA, string chaveB, string nomeB)
        {
            if (!Vista.emAndamento || rodada != Vista.rodada || vencedor is < 0 or > 1 ||
                golsCasa < 0 || golsFora < 0 || string.IsNullOrEmpty(chaveA) || string.IsNullOrEmpty(chaveB) || chaveA == chaveB)
                return false;
            int a = Casa[rodada], b = Fora[rodada];
            Vista.pontos[vencedor == 0 ? a : b] += 3;
            Vista.gols[a] += golsCasa;
            Vista.gols[b] += golsFora;
            Vista.saldo[a] += golsCasa - golsFora;
            Vista.saldo[b] += golsFora - golsCasa;
            SomarGols(chaveA, nomeA, golsCasa);
            SomarGols(chaveB, nomeB, golsFora);
            Vista.rodada++;
            Vista.emAndamento = false;
            return true;
        }

        private void SomarGols(string chave, string nome, int gols)
        {
            int total = (artilharia.TryGetValue(chave, out var anterior) ? anterior.gols : 0) + gols;
            artilharia[chave] = (nome, total);
            if (total > Vista.golsDoArtilheiro)
            {
                Vista.golsDoArtilheiro = total;
                Vista.artilheiro = nome;
            }
        }
    }
}
