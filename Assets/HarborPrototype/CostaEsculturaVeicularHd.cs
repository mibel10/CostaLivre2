using System;
using System.Collections.Generic;
using System.Numerics;

namespace CostaLivre
{
    // Geometria procedural original, independente de API nativa e de estado da partida.
    internal static class CostaEsculturaVeicularHd
    {
        internal readonly struct Modelo
        {
            internal readonly string Nome;
            internal readonly int Raios, TipoFarol, Calandra, Layout;
            internal readonly float Frente, LarguraFrente, LarguraGrade, AlturaPainel, LarguraPainel, Capo;
            internal readonly Vector3 Contraste;
            internal Modelo(string nome, int raios, int farol, int calandra, int layout,
                float frente, float face, float grade, float painel, float larguraPainel, float capo, Vector3 contraste)
            {
                Nome=nome; Raios=raios; TipoFarol=farol; Calandra=calandra; Layout=layout; Frente=frente;
                LarguraFrente=face; LarguraGrade=grade; AlturaPainel=painel; LarguraPainel=larguraPainel; Capo=capo; Contraste=contraste;
            }
        }

        internal static bool Obter(string nome, out Modelo modelo)
        {
            modelo = nome switch
            {
                "Brasa" => new("Brasa", 4, 0, 3, 0, .57f, .71f, .48f, .050f, .68f, .858f, new(.33f,.71f,.67f)),
                "Vila" => new("Vila", 8, 1, 5, 1, .52f, .75f, .63f, .056f, .74f, .826f, new(.76f,.47f,.26f)),
                "Serra" => new("Serra", 6, 2, 7, 2, .72f, .79f, .65f, .064f, .76f, 1.072f, new(.66f,.56f,.34f)),
                "Furia" => new("Furia", 5, 3, 2, 3, .42f, .81f, .72f, .043f, .63f, .753f, new(.86f,.21f,.13f)),
                "Corvo" => new("Corvo", 10, 4, 4, 4, .47f, .84f, .78f, .045f, .60f, .745f, new(.46f,.31f,.68f)),
                "Falcao" => new("Falcao", 7, 5, 6, 5, .49f, .80f, .69f, .046f, .66f, .765f, new(.20f,.56f,.82f)),
                _ => default
            };
            return modelo.Nome != null;
        }

        internal sealed class Tecido
        {
            internal readonly List<Vector3> Pontos = new();
            internal readonly List<Vector2> Uv = new();
            internal readonly List<int> Triangulos = new();
            // Invert if the submitted polygon does not face its documented positive direction.
            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 fora)
            {
                int k = Pontos.Count;
                Pontos.Add(a); Pontos.Add(b); Pontos.Add(c); Pontos.Add(d);
                Uv.Add(Vector2.Zero);
                Uv.Add(new(Math.Max(.001f,Vector3.Distance(a,b)),0));
                Uv.Add(new(Math.Max(.001f,Vector3.Distance(a,b)),Math.Max(.001f,Vector3.Distance(b,c))));
                Uv.Add(new(0,Math.Max(.001f,Vector3.Distance(a,d))));
                bool frente = Vector3.Dot(Vector3.Cross(b-a,c-a),fora)>0;
                if (frente) { Adicionar(k,k+1,k+2); Adicionar(k,k+2,k+3); }
                else { Adicionar(k,k+2,k+1); Adicionar(k,k+3,k+2); }
            }
            private void Adicionar(int a, int b, int c)
            {
                if (Vector3.Cross(Pontos[b]-Pontos[a],Pontos[c]-Pontos[a]).LengthSquared() < 1e-16f) return;
                Triangulos.Add(a); Triangulos.Add(b); Triangulos.Add(c);
            }

            internal void Caixa(Vector3 p, Vector3 m, float bisel=.009f, float giro=0, float inclinar=0)
            {
                float x=m.X*.5f, y=m.Y*.5f, z=m.Z*.5f;
                float b=Math.Min(bisel,Math.Min(x,Math.Min(y,z))*.45f);
                // Deliberately discrete horizontal bevel, plus softened cap corners.
                Vector3[] faixa = new Vector3[32];
                for (int linha=0; linha<4; linha++)
                {
                    float encolher = linha is 0 or 3 ? b*.52f : 0f;
                    float xi=x-encolher, zi=z-encolher;
                    float h=linha switch { 0=>-y, 1=>-y+b*.86f, 2=>y-b*.86f, _=>y };
                    Vector3[] borda = { new(-xi+b,h,-zi),new(xi-b,h,-zi),new(xi,h,-zi+b),new(xi,h,zi-b),
                        new(xi-b,h,zi),new(-xi+b,h,zi),new(-xi,h,zi-b),new(-xi,h,-zi+b) };
                    for (int j=0;j<8;j++)
                        faixa[linha*8+j]=Girar(borda[j])+p+Vector3.UnitY*(borda[j].Z*inclinar);
                }
                for (int j=0;j<8;j++)
                {
                    int nx=(j+1)%8;
                    for (int i=0;i<3;i++)
                    {
                        int k=i*8;
                        Vector3 fora=(faixa[k+j]+faixa[k+nx]+faixa[k+8+j]+faixa[k+8+nx])*.25f-p;
                        Quad(faixa[k+j],faixa[k+nx],faixa[k+8+nx],faixa[k+8+j],fora);
                    }
                    foreach (int face in new[] {0,3})
                    {
                        int k=face*8;
                        Vector3 centro=Girar(new(0,face==0?-y:y,0))+p;
                        // Divide os oito setores em triângulos com UV não degenerada.
                        Quad(centro,faixa[k+j],faixa[k+nx],centro,face==0?-Vector3.UnitY:Vector3.UnitY);
                    }
                }
                Vector3 Girar(Vector3 v) => new(v.X*MathF.Cos(giro)+v.Z*MathF.Sin(giro),v.Y,-v.X*MathF.Sin(giro)+v.Z*MathF.Cos(giro));
            }

            internal void AnelX(float x, float profundidade, float dentro, float fora, int lados, float centroY=0, float centroZ=0)
            {
                for(int i=0;i<lados;i++)
                {
                    float a=i*2*MathF.PI/lados,b=(i+1)*2*MathF.PI/lados;
                    float xx=x+profundidade;
                    Vector3 i1=P(x,dentro,a),i2=P(x,dentro,b),o1=P(x,fora,a),o2=P(x,fora,b);
                    Vector3 i3=P(xx,dentro,a),i4=P(xx,dentro,b),o3=P(xx,fora,a),o4=P(xx,fora,b);
                    Quad(i1,i2,o2,o1,new(-MathF.Sign(profundidade),0,0));
                    Quad(i3,i4,o4,o3,new(MathF.Sign(profundidade),0,0));
                    Quad(o1,o2,o4,o3,new(0,o1.Y+o2.Y-2*centroY,o1.Z+o2.Z-2*centroZ));
                    if (dentro>.0001f) Quad(i1,i2,i4,i3,new(0,2*centroY-i1.Y-i2.Y,2*centroZ-i1.Z-i2.Z));
                }
                Vector3 P(float exterior,float raio,float angulo) =>
                    new(exterior,centroY+raio*MathF.Cos(angulo),centroZ+raio*MathF.Sin(angulo));
            }

            internal void DiscoZ(Vector3 p,float raio,float profundidade,int lados)
            {
                var aux=new Tecido();
                aux.AnelX(0,profundidade,raio*.025f,raio,lados);
                int k=Pontos.Count;
                for(int i=0;i<aux.Pontos.Count;i++)
                {
                    Vector3 a=aux.Pontos[i];
                    Pontos.Add(p+new Vector3(-a.Z,a.Y,a.X));
                    Uv.Add(aux.Uv[i]);
                }
                foreach(int t in aux.Triangulos) Triangulos.Add(t+k);
            }

            internal void RaioX(float x, float r0, float r1, float angulo, float ponta, float w0, float w1)
            {
                Vector3 R(float eixo,float raio,float a,float b) => new(eixo,raio*MathF.Cos(a)+b*MathF.Sin(a),raio*MathF.Sin(a)-b*MathF.Cos(a));
                Vector3 a=R(x,r0,angulo,-w0), b=R(x,r0,angulo,w0), c=R(x,r1,angulo+ponta,w1), d=R(x,r1,angulo+ponta,-w1), v=new(MathF.Sign(x)*.018f,0,0);
                Quad(a+v,b+v,c+v,d+v,v);
                Quad(a,b,c,d,-v);
                Quad(a+v,a,d,d+v,new Vector3(0,a.Y+d.Y,a.Z+d.Z)-new Vector3(0,b.Y+c.Y,b.Z+c.Z));
                Quad(b+v,b,c,c+v,new Vector3(0,b.Y+c.Y,b.Z+c.Z)-new Vector3(0,a.Y+d.Y,a.Z+d.Z));
            }
        }

        internal static void Frente(Modelo m, Tecido escuro, Tecido metal, Tecido carroceria)
        {
            escuro.Caixa(new(0,m.Frente-.132f,2.189f),new(1.76f,.175f,.150f),.048f);
            float grade=m.LarguraGrade;
            metal.Caixa(new(0,m.Frente-.005f,2.209f),new(grade*2,.027f,.045f),.008f);
            metal.Caixa(new(0,m.Frente-.17f,2.235f),new(grade*2,.023f,.045f),.008f);
            if (m.Layout is 0 or 1 or 2)
                for (int i=0;i<m.Calandra;i++)
                    metal.Caixa(new(0,m.Frente-.13f+i*.113f/(m.Calandra-1),2.258f),new(grade*1.74f,.008f,.016f),.002f);
            else
                for (int i=0;i<4*m.Calandra;i++)
                {
                    float x=(i+.5f-2*m.Calandra)*grade/(2*m.Calandra);
                    metal.Caixa(new(x,m.Frente-.088f,2.247f+(1-Math.Abs(x/grade))*.024f),new(.012f,.107f,.023f),.004f,(i%2==0?.14f:-.14f));
                }
            if (m.Layout == 2)
                metal.Caixa(new(0,m.Frente-.27f,2.215f),new(1.52f,.084f,.22f),.03f);
            else if (m.Layout >= 3)
            {
                escuro.Caixa(new(0,m.Frente-.14f,2.22f),new(1.9f,.038f,.29f),.016f);
                metal.Caixa(new(0,m.Frente-.146f,2.36f),new(1.70f,.012f,.035f),.004f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*(m.Layout == 2 ? .53f : .35f + m.Layout*.033f);
                float largo=m.Layout is 2 or 3 ? .16f : .10f;
                carroceria.Caixa(new(x,m.Capo,1.658f),new(largo,.035f,.43f),.014f,side*(m.Layout is 4 or 5 ? -.2f : .13f),m.Layout>=3?-.26f:-.10f);
                if(m.Layout is 2 or 3 or 4 or 5)
                    escuro.Caixa(new(x,m.Capo+.028f,1.57f),new(largo*.73f,.018f,.188f),.006f,side*.12f,m.Layout>=3?-.26f:-.10f);
                if(m.Layout>=3) metal.Caixa(new(side*.73f,m.Frente-.16f,-2.209f),new(.32f,.036f,.19f),.015f);
            }
        }

        internal static void SaiaETraseira(Modelo m,Tecido escuro,Tecido metal)
        {
            float largura=m.Layout switch {0=>1.018f,1=>1.025f,2=>1.064f,3=>1.047f,4=>1.070f,_=>1.044f};
            float soleira=m.Layout>=3?.259f:.294f;
            foreach(int lado in new[] {-1,1})
            {
                escuro.Caixa(new(largura*lado,soleira,-.13f),new(.075f,.078f,1.94f),.031f,-lado*.013f);
                metal.Caixa(new((largura+.021f)*lado,soleira+.018f,-.13f),new(.029f,.017f,1.72f),.006f,-lado*.013f);
                if(m.Layout >= 3)
                    for(int i=0;i<m.Layout;i++)
                        escuro.Caixa(new(largura*lado,soleira+.045f,-.49f+.11f*i),new(.075f,.078f,.073f),.018f,-lado*.17f);
            }
            float cota=m.Layout==2?.377f:m.Layout>=3?.286f:.337f;
            escuro.Caixa(new(0,cota,-2.225f),new(m.Layout>=3?1.73f:1.63f,.149f,.166f),.024f);
            if(m.Layout>=3)
                for(int i=0;i<m.Calandra+2;i++)
                {
                    float x=(i-(m.Calandra+1)*.5f)*(.132f+.009f*m.Layout);
                    metal.Caixa(new(x,cota-.013f,-2.287f),new(.019f,.107f,.164f),.008f,x*.12f);
                }
            else
                metal.Caixa(new(0,cota+.054f,-2.295f),new(m.Layout==2?1.49f:1.26f,.036f,.063f),.016f);
        }

        // Óptica em volume: moldura/bisel, refletor circulado ou cápsula, emitente
        // são peças com profundidade distinta, não um decalque no para-choque.
        internal static void Optica(Modelo m, int lado, bool traseira, Tecido moldura,Tecido refletor,Tecido emissor)
        {
            int f = m.TipoFarol;
            float largura=traseira?.28f:f is 0 or 2?.32f:.34f;
            float altura=traseira?.13f:f is 0 or 2?.18f:.102f;
            float dir=traseira?-1:1;
            moldura.Caixa(new(0,0,dir*.018f),new(largura+.026f,altura+.031f,.086f),.024f,lado*.06f);
            if (traseira)
            {
                int grades = 2 + f%3;
                for (int i=0;i<grades;i++)
                {
                    float y=(i-(grades-1)*.5f)*.031f;
                    refletor.Caixa(new(0,y,-.042f),new(largura-.01f,.027f,.029f),.009f,lado*.04f);
                    emissor.Caixa(new(0,y,-.061f),new(largura-.035f,.017f,.014f),.005f,lado*.04f);
                }
                return;
            }
            if (f is 0 or 2 or 5)
            {
                int lentes=f==0?1:2;
                for(int i=0;i<lentes;i++)
                {
                    float x=(i-(lentes-1)*.5f)*.116f;
                    refletor.DiscoZ(new(x,.007f,.047f),f==0?.068f:.047f,.021f,24);
                    emissor.DiscoZ(new(x,.007f,.068f),f==0?.044f:.03f,.009f,24);
                }
            }
            else
            {
                int segmentos = f==1 ? 3 : f==3 ? 2 : 5;
                for (int i=0;i<segmentos;i++)
                {
                    float x=(i-(segmentos-1)*.5f)*largura/segmentos;
                    float y=(f==4?Math.Abs(x)*.178f:-lado*x*.155f);
                    refletor.Caixa(new(x,y,.05f),new(largura/segmentos-.009f,.059f,.026f),.011f,lado*.20f);
                    emissor.Caixa(new(x,y,.067f),new(largura/segmentos-.022f,.033f,.016f),.007f,lado*.14f);
                }
            }
            emissor.Caixa(new(0,-altura*.40f,.054f),new(largura-.034f,.011f,.029f),.004f,lado*.14f);
        }

        internal static void Roda(Modelo m,int lado,float face,float raio,Tecido liga,Tecido polido,Tecido leito)
        {
            float s=lado;
            liga.AnelX(s*(face-.034f),s*.036f,raio*.87f,raio,56);
            polido.AnelX(s*(face+.002f),s*.009f,raio*.955f,raio,56);
            liga.AnelX(s*(face-.024f),s*.050f,.003f,raio*.265f,32);
            leito.AnelX(s*(face-.052f),s*.015f,.005f,raio*.90f,48);
            for(int i=0;i<m.Raios;i++)
            {
                float giro=2*MathF.PI*i/m.Raios, largura=raio*(m.Raios<6?.114f:.068f);
                float torcao=s*(m.Layout is 0 or 2?.025f:m.Layout==5?.24f:m.Layout==4?-.19f:.12f);
                liga.RaioX(s*(face-.002f),raio*.19f,raio*.91f,giro,torcao,largura,largura*.80f);
                if(m.Layout is 1 or 3 or 5)
                    polido.RaioX(s*(face+.014f),raio*.46f,raio*.90f,giro+.065f,torcao*.72f,largura*.24f,largura*.42f);
            }
            for(int i=0;i<5;i++)
            {
                float a=i*2*MathF.PI/5;
                polido.AnelX(s*(face+.027f),s*.011f,.003f,raio*.058f,8,
                    raio*.174f*MathF.Cos(a),raio*.174f*MathF.Sin(a));
            }
        }

        internal static float CentroDoMostrador(Modelo m) => m.Layout >= 3 ? -.206f : -.34f;

        internal static void Cabine(Modelo m,Tecido moldura,Tecido metal,Tecido luz,Tecido estofado)
        {
            // Origem x central, altura abaixo dos olhos do condutor, z já na coluna;
            // a borda traseira do painel permanece à frente do aro animado original.
            float w=m.LarguraPainel, h=m.AlturaPainel;
            moldura.Caixa(new(0,-.033f,.045f),new(w*2.0f,h+.071f,.18f),.034f);
            metal.Caixa(new(0,-.019f,-.051f),new(w*1.80f,.012f,.027f),.004f);
            float clusterX=CentroDoMostrador(m);
            moldura.Caixa(new(clusterX,h*.45f,-.02f),new(.45f,.118f,.146f),.030f);
            if(m.Layout is 0 or 2 or 4)
            {
                for(int dial=0; dial<2; dial++)
                {
                    float x=clusterX+(dial-.5f)*.16f;
                    metal.Caixa(new(x,h*.44f,-.102f),new(.144f,.093f,.013f),.026f);
                    for(int i=0;i<11;i++)
                    {
                        float a=(-.17f+i*.133f)*MathF.PI;
                        luz.Caixa(new(x+.052f*MathF.Cos(a),h*.44f+.033f*MathF.Sin(a),-.113f),new(.006f,.008f,.009f),.002f);
                    }
                }
            }
            else
            {
                metal.Caixa(new(clusterX,h*.44f,-.102f),new(.37f,.080f,.015f),.015f);
                for(int i=0;i<16;i++)
                    luz.Caixa(new(clusterX+(i-7.5f)*.018f,h*.46f+(m.Layout==3?-.008f+i*.0016f:0),-.113f),
                        new(.010f,.016f+.007f*(i%4),.008f),.002f);
            }
            int teclinhas = 3+m.Layout;
            for(int i=0;i<teclinhas;i++)
                luz.Caixa(new(.025f+.032f*i,-.063f,-.068f),new(.019f,.007f,.011f),.002f);
            for(int i=0;i<4;i++)
                metal.Caixa(new(.41f,-.037f+i*.012f,-.056f),new(.194f,.008f,.012f),.002f);
            moldura.Caixa(new(.022f,-.34f,-.445f),new(.19f,.23f,.68f),.031f);
            metal.Caixa(new(.022f,-.204f,-.42f),new(.125f,.025f,.33f),.009f);
            estofado.Caixa(new(.022f,-.173f,-.68f),new(.165f,.075f,.24f),.027f);
            foreach(int s in new[] {-1,1})
                metal.Caixa(new(s*.51f,-.157f,-.031f),new(.077f,.10f,.017f),.014f);
        }
    }
}
