using System;
using System.Linq;
using CostaLivre;
using UnityEngine;

int verificacoes = 0;
void Verificar(bool aceita, string motivo)
{
    ++verificacoes;
    if (!aceita) throw new Exception(motivo);
}

// Comprimentos reais dos três elos da rodovia. Variações correspondem à
// malha próxima, ao perfil leve e à silhueta reaproveitada à distância.
foreach (var (comprimento, fase) in new[] { (32f, 5f), (100f, 6f), (96f, 7f) })
foreach (int n in new[] { 8, 13, 25 })
{
    var (original, triangulosAntigos)=CostaSerra.Gerar(comprimento,71f,7f,fase,n,true);
    var (janela, triangulos)=CostaSerra.Gerar(comprimento,71f,7f,fase,n,true,true);
    Verificar(triangulos.SequenceEqual(triangulosAntigos),"A forma nova deve preservar topologia e orçamento");
    for (int i=0;i<=n;i++)
    for (int j=0;j<6;j++)
    {
        var a=original[i*6+j]; var b=janela[i*6+j];
        Verificar(float.IsFinite(b.x+b.y+b.z) && a.x==b.x,"Eixo da rodovia alterado");
        if (CostaPanorama.PesoDaAbertura((float)i/n)==0f)
            Verificar(a==b,"A clareira não toca a emenda");
        if (Math.Abs((float)i/n-.5f)<=.19f)
            Verificar(b.y < .5f,"Relevo tapa o mar no trecho aberto");
    }

    // Raio horizontal da altura do olho, antes do talude e acima da
    // travessa visível. Perfil local: x acompanha a estrada, z aponta ao mar.
    bool HorizonteLivre(Vector3[] vertices,float x,float olhar)
    {
        for(int linha=0;linha<n;linha++)
        {
            // Interseção do corte com cada par de cristas. A reta do raio
            // segue em z, logo quaisquer faces vistas com y >= olhar podem
            // ocluir, mesmo que o solo tenha degraus longitudinais.
            float x0=vertices[linha*6].x,x1=vertices[(linha+1)*6].x;
            if (x<x0||x>x1) continue;
            float k=(x-x0)/(x1-x0);
            for(int perfil=0;perfil<6;perfil++)
                if (Mathf.Lerp(vertices[linha*6+perfil].y,vertices[(linha+1)*6+perfil].y,k)>=olhar)
                    return false;
        }
        return true;
    }
    for (int i=-6;i<=6;i++)
        foreach(float olhar in new[] {1.09f,1.36f,1.60f})
            Verificar(HorizonteLivre(janela,comprimento*(.5f+i*.025f),olhar),"Mar bloqueado por uma crista");
    Verificar(!HorizonteLivre(original,comprimento*.5f,1.36f),"Cenário antigo deve reproduzir a vista tapada");
}

Verificar(CostaPanorama.Acrescimo/(CostaPanorama.RampaFim-CostaPanorama.RampaInicio)<.25f,
    "Rampa com inclinação excessiva");
Verificar(CostaPanorama.ZDaRampa-CostaPanorama.LarguraRampa*.5f >= CostaPanorama.DeckSul &&
    CostaPanorama.ZDaRampa+CostaPanorama.LarguraRampa*.5f <= CostaPanorama.DeckNorte,
    "Bordas da rampa não devem ultrapassar o tablado");
Verificar(CostaPanorama.DeckSul - (-56.36f) > 1.98f,"Preservar a circulação entre deck e fachada existente");
Verificar(CostaPanorama.DeckNorte < -51.4f,"Deck não deve invadir a mureta da borda");
Verificar(CostaPanorama.RampaInicio > -117f && CostaPanorama.DeckFim < -77f,
    "Não ocupar as duas vielas de acesso");

for (int i=-1000;i<=2000;i++)
{
    float z=i*.1f;
    float desloc=CostaPanorama.OndaDaCalcada(z);
    Verificar(Math.Abs(desloc)<=.361f,"Ondulação excede a largura");
    Verificar(Math.Abs(desloc-CostaPanorama.OndaDaCalcada(z+3.84f))<.00009f,"Descontinuidade no mosaico");
}
Console.WriteLine($"Panorama: {verificacoes} verificações de geometria, clareira e calçada.");

namespace UnityEngine
{
    internal record struct Vector3(float x,float y,float z);
    internal static class Mathf
    {
        internal const float PI = (float)Math.PI;
        internal static float Sin(float f)=>(float)Math.Sin(f);
        internal static float Abs(float f)=>Math.Abs(f);
        internal static int Min(int a,int b)=>Math.Min(a,b);
        internal static float Max(float a,float b)=>Math.Max(a,b);
        internal static float Clamp01(float f)=>Math.Clamp(f,0f,1f);
        internal static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
    }
}
