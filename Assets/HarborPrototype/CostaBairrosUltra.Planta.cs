using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // A planta recebe as pegadas já publicadas do Morro e das Torres. A
    // expansão não reposiciona casa, terreno, rota, minijogo ou missão.
    internal static class CostaPlantaBairrosUltra
    {
        internal enum Cor { Marfim, Tijolo, Verde, Azul, Cobre, Sombra, Luz, Aco, Madeira, Azulejo }
        internal enum Perfil { Caixa, Gable, Torre }
        internal readonly struct Parte
        {
            internal readonly Vector3 P, M;
            internal readonly Cor Tinta;
            internal readonly Perfil Forma;
            internal readonly bool Solida, Carva;
            internal Parte(Vector3 p,Vector3 m,Cor cor, Perfil forma,bool solida,bool carva) =>
                (P,M,Tinta,Forma,Solida,Carva)=(p,m,cor,forma,solida,carva);
        }
        internal readonly struct Placa
        {
            internal readonly string Texto;
            internal readonly Vector3 P;
            internal readonly float Escala,Giro;
            internal Placa(string texto, Vector3 p, float escala,float giro) =>
                (Texto,P,Escala,Giro)=(texto,p,escala,giro);
        }
        internal sealed class Lote
        {
            internal readonly string Nome;
            internal readonly Vector3 Centro;
            internal readonly bool Interior;
            internal readonly List<Parte> Partes=new();
            internal readonly List<Placa> Placas=new();
            internal readonly List<Vector3> Luzes=new();
            internal Lote(string nome,Vector3 centro,bool interior=false)=>(Nome,Centro,Interior)=(nome,centro,interior);
            internal void P(Vector3 p,Vector3 m,Cor cor,Perfil forma=Perfil.Caixa,bool solida=false,bool carva=false) =>
                Partes.Add(new(p,m,cor,forma,solida,carva));
            internal void C(float x,float y,float z,float l,float h,float f,Cor cor,bool colisao=false) =>
                P(Centro+new Vector3(x,y,z),new(l,h,f),cor,solida:colisao,carva:colisao && h>.12f && y-h*.5f<1.20f);
        }

        internal static Vector3 LojaDoMorro => new(-122.2f,0,-13.8f);
        internal static Vector3 GaleriaVertice(float z) => new(-3.8f,0,z-50.7f);
        internal static Vector3 GaragemVertice(float z) => new(32f,0,z-50.9f);
        internal static Vector3 PracaVertice(float z)=>new(12f,0,z-53.5f);
        internal static Vector3 EixoMorro => new(-96f,3f,-31f);
        internal static Vector3 EixoVertice(float z)=>new(12f,8f,z-42f);

        internal static void Casa(Lote lote,Vector3 pe,int i)
        {
            float l=5.45f+i%3*.35f,p=3.39f+i%2*.26f,h=2.64f+i%3*.19f;
            bool alta=(i%4) is 1 or 2;
            float w=alta ? l*.66f : l;
            float d=alta ? p*.84f : p;
            Vector3 baseT=pe+(alta ? new Vector3((i%2==0 ? -.17f : .17f)*l,h+2.34f,-.18f) : Vector3.up*(h+.13f));
            Cor teto=(i%4) switch {0=>Cor.Tijolo,1=>Cor.Aco,2=>Cor.Verde,_=>Cor.Cobre};
            float f=d*.48f;
            // O beiral ocupa a metade dianteira, deixando cisternas e varais no recuo.
            lote.P(baseT+new Vector3(0,.28f,d*.26f),new(w+.44f,.56f,f+.48f),teto,Perfil.Gable);
            lote.P(baseT+new Vector3(0,.039f,d*.50f+.23f),new(w+.49f,.091f,.125f),Cor.Sombra);
            for(int k=0;k<5;k++)
                lote.P(baseT+new Vector3(-w*.41f+k*w*.205f,-.09f,d*.50f+.17f),new(.115f,.22f,.22f),Cor.Madeira);
            float cara=pe.z+p*.5f;
            lote.P(new(pe.x,pe.y+h-.278f,cara+.052f),new(l-.17f,.108f,.16f),Cor.Marfim);
            lote.P(new(pe.x-l*.43f,pe.y+1.21f,cara+.065f),new(.132f,2.10f,.14f),teto);
            lote.P(new(pe.x+l*.43f,pe.y+1.21f,cara+.065f),new(.132f,2.10f,.14f),teto);
            if(i%3==1)
            {
                float dx=i%2==0 ? .25f : -.25f;
                lote.P(new(pe.x+l*dx,pe.y+2.39f,cara+.22f),new(1.61f,.075f,.51f),Cor.Azul);
                for(int a=0;a<4;a++)
                    lote.P(new(pe.x+l*dx-.58f+.39f*a,pe.y+2.332f,cara+.433f),new(.19f,.10f,.105f),Cor.Marfim);
            }
        }

        internal static Lote Torres(float z)
        {
            var t=new Lote("Vértice Ultra · coroamentos e fachadas",EixoVertice(z));
            for(int i=0;i<CostaVerticeRemake.Torres.Length;i++)
            {
                var torre=CostaVerticeRemake.Torres[i];
                var c=torre.Centro(z);
                var ultimo=torre.Corpos[torre.Corpos.Length-1];
                Vector3 topo=c+new Vector3(ultimo.X1,ultimo.Y1,ultimo.Z1);
                float largura=ultimo.L1,fundo=ultimo.P1;
                for(int lado=-1;lado<=1;lado+=2)
                {
                    t.P(topo+new Vector3(lado*(largura*.5f-.16f),.40f,0),new(.16f,.78f,fundo-.12f),Cor.Aco);
                    t.P(topo+new Vector3(0,.66f,lado*(fundo*.5f-.17f)),new(largura-.22f,.15f,.18f),Cor.Cobre);
                }
                if(i==0)
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        t.P(topo+new Vector3(s*3.01f,1.54f,1.93f),new(.26f,3.1f,.34f),Cor.Marfim);
                        t.P(topo+new Vector3(s*2.0f,.94f,-fundo*.30f),new(.28f,1.85f,.28f),Cor.Aco);
                    }
                    t.P(topo+new Vector3(0,3.079f,1.93f),new(6.31f,.23f,.38f),Cor.Marfim);
                    t.P(topo+new Vector3(0,2.94f,2.04f),new(5.87f,.051f,.16f),Cor.Luz);
                    t.P(topo+new Vector3(.70f,2.42f,-1.63f),new(.11f,4.64f,.11f),Cor.Aco,Perfil.Torre);
                    t.P(topo+new Vector3(.70f,4.67f,-1.63f),new(.19f,.19f,.19f),Cor.Luz,Perfil.Torre);
                }
                else if(i==1)
                {
                    t.P(topo+new Vector3(-.56f,.74f,-.79f),new(3.75f,1.51f,3.77f),Cor.Sombra,Perfil.Gable);
                    for(int f=0;f<8;f++)
                        t.P(topo+new Vector3(-1.98f+f*.46f,.90f,-2.61f),new(.299f,.93f,.093f),Cor.Aco);
                    t.P(topo+new Vector3(-.46f,1.46f,-.73f),new(4.40f,.14f,4.27f),Cor.Cobre);
                }
                else
                {
                    for(int r=0;r<5;r++)
                        t.P(topo+new Vector3(-2.71f+r*1.35f,1.23f,0),new(.13f,.17f,6.5f),Cor.Marfim);
                    for(int s=-1;s<=1;s+=2)
                    {
                        t.P(topo+new Vector3(2.73f*s,.58f,2.97f),new(.18f,1.21f,.18f),Cor.Aco);
                        t.P(topo+new Vector3(2.73f*s,.58f,-2.97f),new(.18f,1.21f,.18f),Cor.Aco);
                    }
                    t.P(topo+new Vector3(0,.43f,3.62f),new(4.6f,.71f,.8f),Cor.Verde);
                }
                float face=c.z-torre.P*.5f;
                Cor pele=i==0 ? Cor.Marfim : i==1 ? Cor.Cobre : Cor.Aco;
                for(int lado=-1;lado<=1;lado+=2)
                    for(int n=0;n<4;n++)
                        t.P(new(c.x+lado*(torre.L*.5f-.49f-n*.52f),2.24f,face-.116f),new(.10f,2.74f,.211f),pele);
                t.P(new(c.x,3.69f,face-.177f),new(torre.L-.66f,.12f,.37f),pele);
                t.P(new(c.x,3.566f,face-.35f),new(torre.L-1.01f,.049f,.062f),Cor.Luz);
            }
            return t;
        }

        internal static Lote Loja()
        {
            var t=new Lote("Mercearia da Maré",LojaDoMorro,true);
            Sala(t,6.55f,5.65f,2.97f,2.49f,Cor.Verde,frente:1);
            t.Placas.Add(new("MERCEARIA DA MARÉ",t.Centro+new Vector3(0,2.73f,3.024f),.157f,180));
            t.C(0,3.33f,-.22f,6.79f,.62f,5.59f,Cor.Tijolo);
            t.P(t.Centro+new Vector3(0,3.68f,-.60f),new(6.89f,.66f,5.15f),Cor.Cobre,Perfil.Gable);
            t.C(-1.9f,.51f,-1.17f,1.92f,1.02f,.58f,Cor.Madeira,true);
            t.C(-1.9f,1.055f,-1.17f,1.99f,.086f,.67f,Cor.Azulejo);
            for(int lado=-1;lado<=1;lado+=2)
                for(int i=0;i<4;i++)
                {
                    float px=lado*2.69f,z=-2.1f+i*.83f;
                    if(lado<0 && i==1)continue;
                    t.C(px,.66f,z,.49f,1.3f,.69f,Cor.Madeira,true);
                    for(int j=0;j<3;j++)
                        t.C(px,.83f+j*.185f,z+(.09f-j*.083f),.28f,.103f,.21f,(i+j)%2==0 ? Cor.Verde : Cor.Cobre);
                }
            t.C(.64f,.38f,-2.23f,1.16f,.75f,.52f,Cor.Azul,true);
            return t;
        }

        internal static Lote Galeria(float z)
        {
            var t=new Lote("Galeria Pública do Pátio",GaleriaVertice(z),true);
            Sala(t,6.8f,4.15f,3.47f,2.64f,Cor.Azul,frente:-1);
            t.Placas.Add(new("GALERIA DO PÁTIO",t.Centro+new Vector3(0,3.15f,-2.235f),.138f,0));
            t.C(0,3.71f,0,6.99f,.11f,4.36f,Cor.Cobre);
            for(int i=0;i<6;i++)
                t.C(-2.78f+i*1.1f,3.88f,.08f,.15f,.22f,4.02f,Cor.Aco);
            for(int i=0;i<3;i++)
            {
                float x=-2.12f+i*2.12f;
                t.C(x,.461f,1.13f,.91f,.922f,.82f,Cor.Marfim,true);
                t.P(t.Centro+new Vector3(x,1.17f,1.13f),new(.51f,.513f,.62f),
                    i==0 ? Cor.Cobre : i==1 ? Cor.Verde : Cor.Azul,Perfil.Torre);
                t.C(x,1.91f,1.946f,1.64f,.72f,.049f,i==1 ? Cor.Cobre : Cor.Azul);
                t.C(x,1.91f,1.917f,1.45f,.53f,.016f,Cor.Verde);
                t.C(x-.29f,1.989f,1.902f,.60f,.087f,.016f,Cor.Marfim);
            }
            return t;
        }

        internal static Lote Garagem(float z)
        {
            var t=new Lote("Garagem do Eixo · Vértice",GaragemVertice(z),true);
            Sala(t,7.55f,5.27f,3.67f,4.82f,Cor.Sombra,frente:-1);
            t.Placas.Add(new("GARAGEM DO EIXO",t.Centro+new Vector3(0,3.29f,-2.798f),.168f,0));
            t.C(0,3.89f,0,7.80f,.15f,5.49f,Cor.Aco);
            for(int i=0;i<8;i++)
                t.C(-3.16f+i*.91f,4.01f,.04f,.15f,.11f,5.25f,Cor.Cobre);
            for(int lado=-1;lado<=1;lado+=2)
            {
                t.C(lado*2.25f,.045f,0,.061f,.024f,4.53f,Cor.Luz);
                t.C(lado*1.86f,.045f,1.96f,.721f,.024f,.059f,Cor.Cobre);
                t.C(lado*3.26f,.378f,1.01f,.46f,.75f,1.72f,Cor.Aco,true);
                for(int i=0;i<3;i++)
                    t.P(t.Centro+new Vector3(lado*3.21f,.827f+i*.092f,1.40f),new(.41f,.093f,.40f),Cor.Sombra,Perfil.Torre);
            }
            t.C(0,.141f,2.27f,4.48f,.19f,.28f,Cor.Aco,true);
            return t;
        }

        internal static Lote Passagem(float z)
        {
            var t=new Lote("Pátio do Brasil · galeria aberta",PracaVertice(z),true);
            // Só o bordo norte da praça, sem tocar seu marco, vasos existentes
            // ou eixo de chegada que fica em x=4.
            const float x=-.22f, zz=3.05f;
            for(int lado=-1;lado<=1;lado+=2)
            {
                t.C(x+lado*5.18f,1.69f,zz+.81f,.21f,3.38f,.29f,Cor.Aco,true);
                t.C(x+lado*5.18f,1.69f,zz-.81f,.21f,3.38f,.29f,Cor.Aco,true);
            }
            t.C(x,3.34f,zz,10.74f,.16f,2.23f,Cor.Aco,true);
            for(int i=0;i<11;i++)
                t.C(x-4.92f+i*.985f,3.524f,zz,.34f,.085f,2.35f,Cor.Cobre);
            t.C(x,3.236f,zz-1.15f,4.73f,.306f,.101f,Cor.Azul);
            t.Placas.Add(new("PÁTIO DO BRASIL",t.Centro+new Vector3(x,3.23f,zz-1.211f),.147f,0));
            for(int i=0;i<8;i++)
                t.C(x-3.55f+i*.99f,.043f,zz,.41f,.014f,.68f,i%2==0 ? Cor.Cobre : Cor.Aco);
            t.C(x,3.23f,zz,9.1f,.031f,.076f,Cor.Luz);
            t.Luzes.Add(t.Centro+new Vector3(x,3.19f,zz));
            return t;
        }

        private static void Sala(Lote t,float l,float p,float h,float abertura,Cor cor,int frente)
        {
            // Espessuras e soleira não exigem salto. O piso de origem é
            // asfalto plano a y=0; teto e paredes possuem volumes próprios.
            const float esp=.18f;
            float f=frente*p*.5f;
            t.C(0,.010f,0,l,.04f,p,Cor.Marfim,true);
            t.C(0,h+.08f,0,l+.24f,.16f,p+.24f,Cor.Aco,true);
            t.C(0,h*.5f,-f,l,h,esp,cor,true);
            for(int s=-1;s<=1;s+=2)
            {
                t.C(s*(l*.5f-esp*.5f),h*.5f,0,esp,h,p,cor,true);
                t.C(s*(l+abertura)*.25f,h*.5f,f,(l-abertura)*.5f,h,esp,cor,true);
                t.C(s*abertura*.5f-s*.038f,h*.432f,f+frente*.105f,.076f,h*.86f,.163f,Cor.Cobre);
                for(int travessa=0;travessa<2;travessa++)
                    t.C(s*(l*.5f-.31f-travessa*.315f),h*.535f,f+frente*.102f,.078f,h*.52f,.095f,Cor.Aco);
            }
            float vao=t.Nome.StartsWith("Garagem",System.StringComparison.Ordinal) ? 2.92f : 2.43f;
            t.C(0,(h+vao)*.5f,f,abertura,h-vao,esp,cor,true);
            t.C(0,h-.067f,f+frente*.134f,l-.19f,.088f,.095f,Cor.Cobre);
            t.C(0,h-.13f,f+frente*.108f,l-.59f,.051f,.058f,Cor.Luz);
            t.C(0,h-.057f,0,l*.63f,.037f,.096f,Cor.Luz);
            t.Luzes.Add(t.Centro+new Vector3(0,h-.24f,.21f*frente));
        }
    }
}
