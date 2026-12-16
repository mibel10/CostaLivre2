using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal static class CostaEntregaOrla
    {
        internal enum Fase { Convite, Coleta, Transporte, Concluida }
        internal enum Acao { Aceitar, Recolher, Entregar }

        internal const float Raio = 2.8f;
        internal static readonly Color CorDaColeta = new(.18f, .78f, .70f);
        internal static readonly Vector3 Coleta = new(57.7f, 0, 46.7f);
        internal static readonly Vector3 Destino = new(57.5f, 0, 70);
        internal static readonly Vector3 Marquise = new(57.5f, 2.32f, 47.22f);
        internal static readonly Vector3 TamanhoMarquise = new(4.20f, .14f, 2.60f);
        internal static readonly Bounds AbrigoDaColeta = new(Marquise - Vector3.up * 1.19f,
            new Vector3(TamanhoMarquise.x, 2.4f, TamanhoMarquise.z));
        internal static readonly Vector3[] PontosSeguros =
        {
            Coleta,
            new(60.9f, 0, 48),
            new(55, 0.84f, 51),
            new(55, 1.60f, 55.8f),
            new(55, 2.16f, 61.5f),
            new(55, 1.16f, 65.9f),
            new(60.9f, 0, 68.4f)
        };

        internal static readonly Vector3[] PontosEscolta = { PontosSeguros[1], PontosSeguros[6] };

        internal static string Nome => L("Waterfront delivery", "Entrega na orla");

        internal static bool Perto(Vector3 posicao, Vector3 marca, float raio = Raio) =>
            Mathf.Abs(posicao.y - marca.y) <= .75f && CostaJobs.Near(posicao, marca, raio);

        internal static void MontarRota(HarborBlockout arte, Transform pai)
        {
            var rota = new GameObject("Atalho da entrega na orla").transform;
            rota.SetParent(pai, false);
            Color destaque = CorDaColeta;
            Color reboco = new(.57f, .62f, .60f);
            for (int i = 2; i <= 5; i++)
            {
                Vector3 telhado = PontosSeguros[i];
                float altura = telhado.y;
                Vector3 centro = new(telhado.x, altura * .5f, telhado.z);
                arte.Part(rota, PrimitiveType.Cube, "Quiosque da orla", centro,
                    new Vector3(7, altura, 4.2f), reboco, solid: true);
                arte.Part(rota, PrimitiveType.Cube, "Borda do telhado", telhado + new Vector3(0, .012f, -1.96f),
                    new Vector3(6.8f, .024f, .20f), destaque);
            }
            arte.Sign("COLETA", Coleta + new Vector3(0, 1.45f, .6f), .12f, destaque);
            arte.Part(rota, PrimitiveType.Cube, "Marquise da coleta", Marquise, TamanhoMarquise, destaque,
                finish: HarborBlockout.Finish.Metal);
            for (int lado = -1; lado <= 1; lado += 2)
                arte.Part(rota, PrimitiveType.Cube, "Coluna da marquise", Marquise + new Vector3(lado * 2f, -1.18f, .95f),
                    new Vector3(.12f, 2.25f, .13f), reboco, solid: true);
            arte.Sign("TELHADOS", new Vector3(52.75f, 1.35f, 48.75f), .12f, destaque);
            arte.Sign("ENTREGAS", Destino + new Vector3(0, 1.5f, .8f), .13f, destaque);
            arte.Part(rota, PrimitiveType.Cube, "Área de entrega", Destino + Vector3.up * .021f,
                new Vector3(2, .03f, 1.4f), destaque);
        }
    }
}
