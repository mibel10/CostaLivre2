using CostaLivre;
using UnityEngine;

var completo = new CostaCity().Validar(true);
var leve = new CostaCity { RuaLeve=true }.Validar(false);
if (!completo.colisoes.SequenceEqual(leve.colisoes) || !completo.pisos.SequenceEqual(leve.pisos))
    throw new Exception("Perfil visual alterou o mundo físico");
if (!completo.marcas.SequenceEqual(leve.marcas) || completo.marcas.Any(m => m.l <= 0 || m.f <= 0 ||
    !float.IsFinite(m.p.x + m.p.y + m.p.z + m.giro)) ||
    completo.marcas.Count(m => m.tipo == HarborBlockout.Marca.Poca) != 4 ||
    completo.marcas.Count(m => m.tipo == HarborBlockout.Marca.Contato) != 6)
    throw new Exception("Marcas da rodovia ou dos bancos dos parques");
if (completo.modulosUrbanos.Count<=leve.modulosUrbanos.Count || completo.detalhes<=leve.detalhes)
    throw new Exception("Sem redução visual no perfil leve");
var soLeito = new HarborBlockout();
Application.isMobilePlatform = true;
soLeito.LeitoDeAreia(new(0,0,0), new(10,0,0), Vector3.back, new(.7f,.6f,.4f));
Application.isMobilePlatform = false;
CostaHudLayout.Atual = CostaHudLayout.Plataforma.Xbox;
soLeito.LeitoDeAreia(new(0,0,0), new(10,0,0), Vector3.back, new(.7f,.6f,.4f));
CostaHudLayout.Atual = CostaHudLayout.Plataforma.Padrao;
if (soLeito.models.Count!=0 || soLeito.colisoes.Count!=0)
    throw new Exception("Alocação visual de leito no mobile ou Xbox");
var letreiro = new HarborBlockout();
var esmalte = new Color(.23f, .71f, .67f);
letreiro.FrisoDeEsmalteDaOrla(new(47.271f,2.86f,279.51f), esmalte);
letreiro.FrisoDeEsmalteDaOrla(new(47.271f,2.86f,285.49f), esmalte);
var ondas = letreiro.models.Single();
if (letreiro.modulosUrbanos.Count != 2 || letreiro.colisoes.Count != 0 ||
    ondas.vertices.Length != 36 || ondas.triangles.Length != 96 ||
    letreiro.modulosUrbanos.Any(o => o.forma != ondas || o.cor != esmalte || o.mundo.Yaw != 90))
    throw new Exception("O marco deve ter dois frisos no mesmo molde visual de esmalte.");
for (int i = 0; i < ondas.triangles.Length; i += 3)
{
    Vector3 a = ondas.vertices[ondas.triangles[i]];
    Vector3 ab = ondas.vertices[ondas.triangles[i+1]] - a, ac = ondas.vertices[ondas.triangles[i+2]] - a;
    if (ab.x*ac.y - ab.y*ac.x >= 0 || a.z != 0 || ab.z != 0 || ac.z != 0)
        throw new Exception("Onda degenerada, fora da face ou com normal virada para o mar.");
}
Console.WriteLine("Orla de Calado: 2 frisos, 32 triângulos por friso, uma malha partilhada e nenhum colisor.");
Console.WriteLine("Passagens, áreas de destino, pintura viária, faces, orçamento visual e paridade física OK (geometria sem Unity)");

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private static void Verificar(bool ok,string mensagem)
        {
            if(!ok) throw new Exception(mensagem);
        }

        internal HarborBlockout Validar(bool fatias)
        {
            var tempo = new CostaWorldBuildSlice(fatias);
            foreach(var gerador in new[]{ MontarPraias(tempo),MontarPistas(tempo),MontarParqueRegional(1),MontarParqueRegional(2) })
            {
                float anterior = -1;
                foreach (float fase in gerador)
                {
                    Verificar(fase>anterior && fase<=1, "Progresso inválido");
                    anterior=fase;
                }
            }

            // Continuidade da praia até a cidade, sem invadir o convés do frete.
            Verificar(NaPraia(new(42,0,18)) && !NaPraia(new(38.7f,0,13)), "Missão da praia/convés");
            Verificar(art.pisos.Count(p=>p.piso==CostaAcousticScene.Floor.Sand)==Areais.Length,"Atrito de areia");
            for (int i=0;i<Areais.Length;i++)
            {
                var a=Areais[i];
                Verificar(a.yMax==22 && (i==0 || a.xMin==Areais[i-1].xMax),"Lacuna na praia");
                Verificar(art.colisoes.Any(c=>c.nome=="Praia das Velas" && c.p.x==a.center.x &&
                    c.p.z==a.center.y && c.p.y+c.s.y/2==0 && c.s.x==a.width && c.s.z==a.height),"Piso não navegável");
                for (float x=a.xMin+.05f;x<a.xMax;x+=.1f)
                    Verificar(art.colisoes.Any(c=>c.nome=="guarda" && c.p.z==a.yMin && MathF.Abs(c.p.x-x)<=c.s.x/2),
                        "Borda aberta");
            }
            int amostras=0;
            void Livre(float x,float z,float raio=.49f)
            {
                amostras++;
                foreach(var c in art.colisoes)
                    if(c.p.y+c.s.y*.5f>.10f && c.p.y-c.s.y*.5f<1.88f &&
                       MathF.Abs(c.p.x-x)<raio+c.s.x*.5f && MathF.Abs(c.p.z-z)<raio+c.s.z*.5f)
                        throw new Exception($"Bloqueio {c.nome} em ({x}, {z})");
            }
            for(float z=18; z<=24; z+=.1f) Livre(42,z);
            for(float z=10; z<=24; z+=.1f) Livre(67,z);
            for(float x=153; x<=175; x+=.1f) Livre(x,62);
            for(float z=62; z<=VisitaFarol.z; z+=.1f) Livre(VisitaFarol.x,z);
            for(int indice=1;indice<=2;indice++)
            {
                Rect r=ParqueRegional(indice);
                Verificar(r.xMin>34 && r.xMax<49.5f && r.yMin>Districts[indice].Center+9 &&
                    r.yMax<Districts[indice].Area.yMax,"Parque invade avenida, fachada ou muro");
                var visita=VisitaDaAlameda(indice);
                for(float z=r.yMin;z<=r.yMax;z+=.1f)
                {
                    Livre(EntradaDoParque(indice).x,z,.74f);
                    if(z>=r.yMin+4 && z<=r.yMin+44) Livre(47.14f,z,.61f);
                }
                for(float x=visita.x;x<=42.5f;x+=.1f) Livre(x,visita.z);
                for(float x=42.5f;x<=47.14f;x+=.1f) { Livre(x,r.yMin+4); Livre(x,r.yMin+44); }
            }

            // Segmentos duplos coincidem em extensão, sem invadir os três retornos.
            foreach(var faixa in new[]{HighwayX-.135f,HighwayX+.135f,HighwayX-MeiaPista,HighwayX+MeiaPista})
            {
                var linhas = art.tinta.Where(t=>MathF.Abs(t.x-faixa)<.001f).ToList();
                for(float z=HighwayStart+.125f;z<HighwayEnd-.6f;z+=.25f)
                {
                    bool via=Districts.All(b=>MathF.Abs(z-b.Center)>RecuoCruzamento);
                    Verificar(linhas.Count(t=>MathF.Abs(t.z-z)<t.fundo*.5f)==(via?1:0), $"Faixas em {z}");
                    if(!via) Verificar(!PasseioLivre(z),"Vegetação em cruzamento");
                }
            }
            foreach(var t in art.tinta)
                Verificar(t.largura>0 && t.fundo>0 && t.largura<=24 && t.fundo<=24,"Sinalização desmedida");
            for(float z=HighwayStart;z<HighwayEnd;z+=.25f)
                foreach(float x in new[]{HighwayX-2.25f,HighwayX+2.25f,HighwayX+4})
                    Livre(x,z,1.35f);

            // As 4 malhas instanciadas têm tampas e gomos
            // de orientação externa; cada perfil usado gera uma única malha.
            var modelosInstanciados = art.models.Where(m=>m.name!="Leito submerso de areia").ToArray();
            Verificar(modelosInstanciados.Length==4 && modelosInstanciados.DistinctBy(f=>f.name).Count()==4,"Reuso de malhas");
            int faces=0;
            foreach(var m in modelosInstanciados)
            {
                for(int j=0;j<m.triangles.Length;j+=3)
                {
                    Vector3 a=m.vertices[m.triangles[j]];
                    Vector3 ab=m.vertices[m.triangles[j+1]]-a, ac=m.vertices[m.triangles[j+2]]-a;
                    Vector3 normal=new(ab.y*ac.z-ab.z*ac.y,ab.z*ac.x-ab.x*ac.z,ab.x*ac.y-ab.y*ac.x);
                    Verificar(normal.x*a.x+normal.y*(a.y-.5f)+normal.z*a.z>0,"Triângulo degenerado ou invertido");
                    faces++;
                }
            }
            var leitos = art.models.Where(m=>m.name=="Leito submerso de areia").ToArray();
            Verificar(leitos.Length==4,"Cobertura do leito da praia e da ilha");
            foreach(var m in leitos)
            {
                Verificar(m.vertices.Length==78 && m.uv.Length==78 && m.triangles.Length==360,"Orçamento do leito");
                Verificar(m.vertices.All(v=>float.IsFinite(v.magnitude) && v.y<-.7f),"Leito fora da água");
                for(int j=0;j<m.triangles.Length;j+=3)
                {
                    Vector3 a=m.vertices[m.triangles[j]];
                    Vector3 ab=m.vertices[m.triangles[j+1]]-a, ac=m.vertices[m.triangles[j+2]]-a;
                    Verificar(ab.z*ac.x-ab.x*ac.z>0,"Face do leito voltada para baixo");
                }
            }
            foreach(var m in art.modulosUrbanos)
                Verificar(m.forma!=null && float.IsFinite(m.centro.magnitude) && m.mundo.S.x>0 &&
                    m.mundo.S.y>0 && m.mundo.S.z>0,"Transformação inválida");
            Console.WriteLine($"Leve={RuaLeve}, {amostras} amostras de rota, {faces} faces, {art.colisoes.Count} volumes, " +
                $"{art.modulosUrbanos.Count} módulos, {art.detalhes} detalhes (não são draw calls)");
            return art;
        }
    }
}
