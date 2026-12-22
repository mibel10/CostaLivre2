using System;

namespace CostaLivre
{
    // Todas as medidas são de um bairro ficcional. As referências públicas
    // orientam a ocupação da encosta, não endereços ou imóveis particulares.
    internal static class CostaPlantaAltoDaMare
    {
        internal const float Oeste = -141f, Leste = -52f, Norte = -60f, Sul = -75.2f;
        internal const float VielaOeste = -119f, VielaLeste = -75f, MeiaViela = 2f;
        internal const float Subida = 3.45f, MiranteX = -96f, MiranteZ = -70.8f;
        internal const float MiranteY = 7.25f;
        internal const int TotalFaixas = 2;
        private static readonly float[] Eixos =
            { -137.8f, -133.65f, -129.4f, -125.15f, -114.15f, -109.2f, -104.65f, -100.15f, -95.7f,
              -91.25f, -86.85f, -82.55f, -70.55f, -66.35f, -62.2f, -58.05f, -54.1f };
        internal static int CasasPorFaixa => Eixos.Length;

        internal static (float frente, float fundo, float baseY, float topo) Faixa(int i) =>
            i == 0 ? (Norte, -67.5f, 4.20f, 5.55f) : (-67.5f, Sul, 5.55f, MiranteY);

        internal static bool NoAlto(float x, float y, float z) =>
            x >= Oeste && x <= Leste && z >= Sul && z <= Norte && y >= 3.9f && y <= 23f;

        // Paletas pequenas, sem novas texturas ou materiais únicos por casa.
        internal static int Cobertura(int indice,int pavimento) =>
            (indice+pavimento)%6==1 ? 1 : (indice*3+pavimento)%7==0 ? 2 : 0;
        // Concreto caiado, zinco fino e cimento aparente: mesma peça
        // acima do vão, com projeção moderada dentro da faixa da fachada.
        internal static (int tipo,float altura,float fundo) MarquiseDaJanela(int indice,int pavimento) =>
            ((indice + pavimento * 2) % 6) switch
            {
                1 or 4 => (1,.052f,.30f),
                3 => (2,.14f,.23f),
                _ => (0,.12f,.20f)
            };

        internal static int EstiloJanela(int indice,int pavimento) => (indice+2*pavimento+indice/4)%3;

        // A parte antiga do bairro usa as mesmas três serralherias do alto,
        // mas a segunda janela não repete a primeira da mesma fachada.
        internal static int JanelaDaCasaBaixa(int indice,int abertura) =>
            (indice + indice / 4 + Math.Clamp(abertura,0,2)) % 3;
        internal static int PortaDaCasaBaixa(int indice) => (indice*7+indice/3)%5;

        // Três peças em qualquer estilo. Mesmo lote, sem geometria extra.
        internal static (float X,float Y,float Largura,float Altura) GradeDaJanela(int estilo,int peca)
        {
            int k=Math.Clamp(peca,-1,1);
            return estilo switch
            {
                1 => (k*.272f,0f,k==0?.034f:.20f,.66f),
                2 => (0f,k*.19f,.74f,.034f),
                _ => (k*.19f,0f,.034f,.67f)
            };
        }

        internal static bool CaixaEscura(int indice) => indice%6==0;
        internal static int RoupaDoVaral(int indice,int posicao) =>
            (posicao+1+indice/2)%3;

        internal static (float x, float z, float largura, float fundo, int pavimentos) Casa(int faixa, int i)
        {
            float x = Eixos[i];
            if (faixa > 0 && x >= -105f && x <= -87f) return default; // praça e mirante
            float z = Faixa(faixa).frente - (6.07f + i % 3 * .105f);
            return (x, z, 3.25f + (i * 13 % 5) * .12f, 2.10f + (i % 3) * .075f,
                1 + ((i * 31 + faixa * 11) % 10 < 7 ? 1 : 0) + ((i + faixa * 3) % 7 == 0 ? 1 : 0));
        }
    }
}
