using CostaLivre;
using UnityEngine;
using System.Text;

if (args.Length != 1) throw new ArgumentException("Indique a pasta Resources/Harbor.");
int testes=0, estilos=0, vaos=0, farois=0, maiorAba=0, maiorLente=0;
void Prova(bool ok,string rotulo)
{
    if (!ok) throw new InvalidOperationException(rotulo);
    testes++;
}

foreach (string arquivo in Directory.GetFiles(args[0],"Orla*.bytes"))
{
    if (Path.GetFileNameWithoutExtension(arquivo).EndsWith("Lite",StringComparison.Ordinal)) continue;
    using var f = new BinaryReader(File.OpenRead(arquivo));
    if (Encoding.ASCII.GetString(f.ReadBytes(4)) != "CLV1") continue;
    estilos++;
    int np=f.ReadUInt16();
    int xz=0, feixes=0;
    for(int i=0;i<np;i++)
    {
        byte k=f.ReadByte(), pai=f.ReadByte();
        var pivo=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
        int nv=f.ReadUInt16(), nt=f.ReadInt32();
        if(k is not (1 or 4 or 5))
        {
            f.BaseStream.Seek(12L*nv+2L*nt,SeekOrigin.Current); continue;
        }
        var p = new Vector3[nv];var n = new Vector3[nv];var uv=new Vector2[nv];
        for(int j=0;j<nv;j++)
        {
            p[j]=new Vector3(f.ReadInt16(),f.ReadInt16(),f.ReadInt16())*.001f;
            n[j]=new Vector3(f.ReadInt16(),f.ReadInt16(),f.ReadInt16())/32767f;
            uv[j]=new(p[j].x + .61f*p[j].z,p[j].y + .37f*p[j].z);
        }
        var tr=new ushort[nt];
        for(int j=0;j<nt;j++) tr[j]=f.ReadUInt16();
        var m=k==1?CostaOrlaModels.Vao(p,n,Array.ConvertAll(tr,Convert.ToInt32)):
            CostaOrlaModels.Refletor(p,n,uv,tr,k==5);
        Prova(pai==0,"Pivô fixo na carroceria.");
        if (m == null) continue;
        Prova(m.P.Count==m.N.Count && m.P.Count==m.U.Count && m.T.Count%3==0,arquivo);
        if(k==1)
        {
            xz++; vaos++;
            maiorAba=Math.Max(m.P.Count,maiorAba);
            Prova(m.P.Count<=3072 && m.T.Count*2==m.P.Count*4, "Limite de vértices da aba.");
            // Aba visual contínua e muito próxima das bordas reais do vidro.
            foreach(var q in m.P)
                Prova(p.Any(v => Vector3.Distance(q,v) <= .01801f), "Friso máximo de 18 mm.");
        }
        else
        {
            farois++;
            if(k==4) feixes++;
            maiorLente=Math.Max(m.P.Count-nv,maiorLente);
            Prova(m.P.Count>nv && m.P.Count-nv<=576, "Só até 192 prismas por farol.");
            for(int j=0;j<nv;j++)
                Prova(m.P[j]==p[j] && m.N[j]==n[j], "Nenhum vértice base/pivô movido.");
        }
        for(int j=0;j<m.T.Count;j+=3)
        {
            int a=m.T[j], b=m.T[j+1], c=m.T[j+2];
            Prova(a>=0&&b>=0&&c>=0&&a<m.P.Count&&b<m.P.Count&&c<m.P.Count,"Índice inválido.");
            var area=Vector3.Cross(m.P[b]-m.P[a],m.P[c]-m.P[a]);
            Prova(area.sqrMagnitude>1e-15f,"Face degenerada: "+Path.GetFileName(arquivo));
        }
        foreach(var q in m.N)
            Prova(float.IsFinite(q.sqrMagnitude) && MathF.Abs(q.sqrMagnitude-1)<.0021f,"Normal inválida.");
    }
    Prova(f.BaseStream.Position==f.BaseStream.Length,"Leitura integral.");
    Prova(xz==1&&feixes>=1,"Faltam vidro/farol: "+Path.GetFileName(arquivo));
}
Prova(estilos>=18,"Coleção incompleta.");
Console.WriteLine($"{estilos} carrocerias CLV1: {vaos} vãos (máx. {maiorAba} vértices), {farois} faróis/lanternas (máx. {maiorLente} vértices novos), {testes} verificações.");

namespace CostaLivre
{
    internal sealed partial class CostaOrlaModels
    {
        internal static Mesh Vao(Vector3[] p,Vector3[] n,int[] tri) => Guarnicao(p,n,tri);
        internal static Mesh Refletor(Vector3[] p,Vector3[] n,Vector2[] uv,ushort[] tri,bool tras) => Lapidar(p,n,uv,tri,tras);
    }
}
