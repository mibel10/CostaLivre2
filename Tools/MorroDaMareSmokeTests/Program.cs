using System;
using System.Collections.Generic;
using System.Linq;
using CostaLivre;
using UnityEngine;

int pontos = 0;
int[] detalhes = new int[2];
for (int modo = 0; modo < 2; modo++)
{
    HarborGraphics.PerfilLeveDoLauncher = modo == 1;
    var teste = new CostaCity();
    float[] progresso = teste.Rodar().ToArray();
    if (teste.Footprints.Count != 30 || progresso[^1] != 1f || !progresso.SequenceEqual(progresso.Order()))
        throw new Exception("30 casas ou progresso monotônico não confirmado");
    if (teste.art.Solidos.Count != teste.art.Navegacao.Count)
        throw new Exception("volume físico sem fonte NavMesh");
    if (teste.art.CasasComTijolo != 10 || teste.art.PuxadinhosComTijolo != 4)
        throw new Exception("Acabamento não chega às 10 casas e quatro extensões em ambos os perfis.");
    detalhes[modo] = teste.art.Detalhes;

    foreach (var p in teste.art.Solidos)
    {
        if (p.P.x - p.T.x*.5f < -141f || p.P.x + p.T.x*.5f > -52 ||
            p.P.z < -60 || p.P.z > 7 || p.T.x <= 0 || p.T.y <= 0 || p.T.z <= 0)
            throw new Exception("interferência fora da área declarada: " + p.Nome);
        if (!teste.art.Navegacao.Any(n => n.P == p.P && n.T == p.T && n.Obj.transform.rotation == p.Obj.transform.rotation))
            throw new Exception("fonte NavMesh divergente de volume físico: "+p.Nome);
    }

    // O avatar de semilargura 0,35 m atravessa portal, passeio e quadra.
    VerificarLigacao(-96f, 7f, -96f, -30f, 0, .032f);
    // Ambas as vielas precisam sair da mesma rua e alcançar os três patamares.
    foreach (float x in new float[]{-119f,-75f})
        VerificarLigacao(x, -7f, x, -58f, 0, 4.2f);
    // Aos 4,7 m de cada entrada, um corredor transversal liga os lados.
    for (int piso = 0; piso < 3; piso++)
    {
        float y = piso == 0 ? 1.2f : 1.2f + piso*1.5f;
        float z = -37.61f - piso*9f;
        VerificarLigacao(-119f, z, -75f, z, y, y);
    }
    Console.WriteLine($"perfil {modo}: {teste.Footprints.Count} casas; {teste.art.Solidos.Count} volumes; {progresso.Length} cedências; {detalhes[modo]} elementos visuais");

    void VerificarLigacao(float x0, float z0, float x1, float z1, float h0,float h1)
    {
        int n = (int)Math.Ceiling(Math.Sqrt(Math.Pow(x1-x0,2)+Math.Pow(z1-z0,2))/.017);
        float anterior=h0;
        for(int i=0;i<=n;i++)
        {
            float x=x0+(x1-x0)*i/n,z=z0+(z1-z0)*i/n;
            foreach(float margem in new[]{-.35f,0,.35f})
            {
                float px=x+(x0==x1?margem:0), pz=z+(z0==z1?margem:0);
                var (topo, bloqueado)=TopoDisponivel(teste.art.Navegacao, px,pz);
                if (bloqueado || Math.Abs(topo-anterior)>.071f)
                    throw new Exception($"rota interrompida ({px:0.00},{pz:0.00}): {topo:0.00}, esperado em torno de {anterior:0.00}");
                pontos++;
            }
            anterior=TopoDisponivel(teste.art.Navegacao,x,z).Item1;
        }
        if(Math.Abs(anterior-h1)>.01f) throw new Exception("altura final errada");
    }
}
if(detalhes[0]<=detalhes[1]) throw new Exception("perfil leve não reduz detalhe");
Console.WriteLine($"{pontos:N0} amostras contínuas de caminhada (bancada geométrica; não é Unity).");

static (float,bool) TopoDisponivel(List<HarborBlockout.Volume> caixas,float x,float z)
{
    // Chão original e eixo XZ em metros. Para o teste, só o plano de cima
    // do BoxCollider importa; todos os volumes bloqueados são ortogonais.
    float livre=0,bloqueado=-100;
    foreach(var v in caixas)
    {
        float a=v.Obj.transform.rotation.Rx, s=MathF.Sin(a), c=MathF.Cos(a);
        float zLocal=(z-v.P.z-s * v.T.y*.5f)/c;
        if(Math.Abs(x-v.P.x)>v.T.x*.5f || Math.Abs(zLocal)>v.T.z*.5f)continue;
        float y=v.P.y+c*v.T.y*.5f-s*zLocal;
        if(v.Area==0)livre=Math.Max(livre,y);else bloqueado=Math.Max(bloqueado,y);
    }
    return(livre,bloqueado>livre+.05f);
}
