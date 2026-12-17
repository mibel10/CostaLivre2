using System;
using UnityEngine;
using Par = CostaLivre.CostaBuildTuning.Part;

namespace CostaLivre
{
    internal static class CostaEncontros
    {
        internal enum Tema { Original, Noite, Personalizado }
        internal const int TotalTemas = 3;
        internal const int NotaMaxima = 100;
        internal static readonly Vector3 Ponto = new(-36.15f, 0f, 48.25f);

        internal readonly struct Avaliacao
        {
            internal readonly int Identidade, Detalhes, Estado;
            internal int Total => Identidade + Detalhes + Estado;
            internal Avaliacao(int identidade, int detalhes, int estado) =>
                (Identidade, Detalhes, Estado) = (identidade, detalhes, estado);
        }

        internal readonly struct Exemplo
        {
            internal readonly string Nome;
            internal readonly int Carro;
            internal readonly long Preparo;
            internal readonly float Avaria;
            internal Exemplo(string nome, int carro, long preparo, float avaria) =>
                (Nome, Carro, Preparo, Avaria) = (nome, carro, preparo, avaria);
        }

        private static long Equipado(int cor, int acabamento, int vinil, int rodas, int neon, int farol)
        {
            long valor = CostaBuildTuning.Change(0, Par.Color, cor);
            valor = CostaBuildTuning.Change(valor, Par.Paint, acabamento);
            valor = CostaBuildTuning.Change(valor, Par.Stripe, vinil);
            valor = CostaBuildTuning.Change(valor, Par.Wheels, rodas);
            valor = CostaBuildTuning.Change(valor, Par.Underglow, neon);
            return CostaBuildTuning.Change(valor, Par.Lights, farol);
        }

        // Carros de referência do júri local. Cada um usa exatamente o mesmo
        // catálogo e as mesmas peças da oficina; não são jogadores de rede.
        internal static readonly Exemplo[] Vitrine =
        {
            new("Nina da Orla", 19, Equipado(0, 2, 0, 1, 0, 1), .12f),
            new("Léo Neon", 24, Equipado(0x167dd8, 3, 2, 3, 2, 2), .48f),
            new("Clara Vértice", 7, Equipado(0xda4538, 1, 3, 2, 0, 1), .14f)
        };

        internal static bool NoPatio(Vector3 pos) =>
            Math.Abs(pos.y - Ponto.y) < 1.15f && (pos - Ponto).sqrMagnitude < 2.8f * 2.8f;

        internal static bool Admite(int id, int posse, float velocidade, bool destruido)
        {
            // O bit de serviço não faz parte do catálogo. Teste o índice antes
            // do deslocamento, senão C# trataria, por exemplo, 32 como 0.
            return !destruido && float.IsFinite(velocidade) && Math.Abs(velocidade) <= .5f &&
                id >= 0 && id < CostaVehicle.GarageSize && (posse & (1 << id)) != 0 &&
                CostaDealership.FindListing(id, out _);
        }

        internal static Avaliacao Julgar(Tema tema, long preparo, float frente, float tras, int pneus = 0, int vidros = 0)
        {
            int cor = CostaBuildTuning.Option(preparo, Par.Color);
            int pintura = CostaBuildTuning.Option(preparo, Par.Paint);
            int vinil = CostaBuildTuning.Option(preparo, Par.Stripe);
            int rodas = CostaBuildTuning.Option(preparo, Par.Wheels);
            int neon = CostaBuildTuning.Option(preparo, Par.Underglow);
            int luz = CostaBuildTuning.Option(preparo, Par.Lights);
            int presenca = cor != 0 ? 1 : 0;
            int identidade = tema switch
            {
                Tema.Original => 14 + (cor == 0 ? 9 : 4) + (vinil == 0 ? 7 : 0) + (neon == 0 ? 6 : 0) +
                    (pintura is 0 or 2 ? 4 : 1),
                Tema.Noite => 8 + (neon > 0 ? 15 : 0) + (luz > 0 ? 5 : 0) + 4 * presenca +
                    (vinil > 0 ? 4 : 0) + (pintura > 0 ? 4 : 0),
                _ => 8 + 8 * presenca + (pintura > 0 ? 6 : 0) + (vinil > 0 ? 8 : 0) +
                    (rodas > 0 ? 6 : 0) + (neon > 0 ? 4 : 0)
            };
            int detalhes = tema switch
            {
                Tema.Original => 10 + (rodas is 0 or 1 ? 8 : 4) + (luz < 2 ? 6 : 2) + (pintura == 2 ? 6 : 0),
                Tema.Noite => 7 + (rodas > 0 ? 5 : 0) + (luz > 0 ? 5 : 0) +
                    (neon > 0 && (vinil > 0 || cor != 0) ? 8 : 0) + (pintura is 1 or 3 ? 5 : 0),
                _ => 8 + (rodas > 0 ? 6 : 0) + (luz > 0 ? 6 : 0) +
                    (cor != 0 && vinil != 0 ? 6 : 0) + (pintura > 0 ? 4 : 0)
            };
            float Dano(float d) => float.IsFinite(d) ? Math.Clamp(d, 0f, 1f) : 1f;
            int conservacao = 30 - (int)Math.Round(18f * Math.Max(Dano(frente), Dano(tras)) +
                8f * Math.Min(Dano(frente), Dano(tras))) - (pneus != 0 ? 5 : 0) - (vidros != 0 ? 3 : 0);
            return new Avaliacao(identidade, detalhes, Math.Max(0, conservacao));
        }

        internal static Avaliacao NotaDaVitrine(Tema tema, int i)
        {
            var rival = Vitrine[i];
            return Julgar(tema, rival.Preparo, rival.Avaria, rival.Avaria * .5f);
        }

        internal static int Classificacao(Tema tema, int nota)
        {
            int posicao = 1;
            for (int i = 0; i < Vitrine.Length; i++)
                if (NotaDaVitrine(tema, i).Total > nota) posicao++;
            return posicao;
        }
    }
}
