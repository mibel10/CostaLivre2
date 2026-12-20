using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CostaLivre;

CostaCity.TestarInteriores();

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private readonly HarborBlockout art = new();
        private bool RuaLeve;
        private readonly Color Marinho = default, LinenSign = default;
        private void Engradado(Vector3 p, Color cor) =>
            art.BatchDecoration(p + Vector3.up * .14f, new(.91f,.28f,.69f), cor);
        private static int provas;
        internal static readonly (float Center,int _)[] Districts={ (265f,0), (495f,0), (721f,0) };
        internal static readonly Vector3 Hotel=new(-55,0,56), Jeweler=new(-8,0,56), Museum=new(-99,0,98),
            Station=new(-54,0,99), GunShop=new(7,0,57), Electronics=new(-10,0,98);

        private static void Confere(bool ok, string mensagem)
        {
            ++provas;
            if (!ok) throw new Exception(mensagem);
        }

        private void Travessia(float x0, float x1, float z0, float z1, float folga, string local)
        {
            for (int i = 0; i <= 256; i++)
            {
                float t=i/256f, x=x0+(x1-x0)*t, z=z0+(z1-z0)*t;
                Confere(!art.Caixas.Any(c=>c.Solida && c.Centro.Y-c.Tamanho.Y*.5f<1.8f &&
                    Math.Abs(x-c.Centro.X) < c.Tamanho.X*.5f+folga &&
                    Math.Abs(z-c.Centro.Z) < c.Tamanho.Z*.5f+folga),
                    $"Nova peça impede passagem em {local} @ {x},{z}");
            }
        }

        internal static void TestarInteriores()
        {
            foreach (bool leve in new[] { false, true })
            {
                var c = new CostaCity { RuaLeve = leve };
                void Inclui(string nome) => Confere(c.art.Caixas.Any(p=>p.Nome.StartsWith(nome)), "Peça ausente: " + nome);
                void MesaValida() => Confere(c.art.Caixas.All(p=>p.Tamanho.X>0 && p.Tamanho.Y>0 && p.Tamanho.Z>0), "Medida não positiva");

                c.MontarMercadoAutoral(new(-69, 0, 280));
                Inclui("Mercado · balcão");
                Inclui("Mercado · despensa");
                c.Travessia(-69, -69, 270, 287, 1.4f, "mercado");
                c.Travessia(-75, -63, 275, 275, .45f, "frente das gôndolas");
                MesaValida();
                c.art.Caixas.Clear();

                var oficina = new Vector3(-40,0,51);
                c.MontarOficinaAutoral(oficina,default);
                c.ParedeComJanelaAutoral(oficina+new Vector3(-2.5f,0,-4.4f),11.2f,4.6f,.42f,4.1f,1.16f,2.92f,default,default);
                Inclui("Vitrine transparente");
                Inclui("CALIBRAÇÃO");
                c.Travessia(-44,-35,51,51,1.15f,"oficina");
                c.Travessia(-39.4f,-39.4f,50,52,.34f,"âncoras da oficina");
                VerificarParede(c,11.2f,4.6f,.42f);
                MesaValida();
                c.art.Caixas.Clear();

                for(int distrito=0;distrito<3;distrito++)
                {
                    var planta = new CostaLugares.Posto(Districts[distrito].Center);
                    var sala=planta.Sala;
                    c.MontarPostoAutoral(sala,distrito,default);
                    // Exercita a mesma seleção de paredes usada por AbrirEspaco.
                    var alas= sala.Volumes.Where(p=>p.Uso==CostaOrlaPorto.Peca.Parede && p.Z<sala.Z &&
                        p.P<=.201f && p.L>2.6f && Math.Abs(p.A-sala.A)<.01f).ToArray();
                    Confere(alas.Length==2,"Cada posto preserva a porta central entre as duas vitrines");
                    foreach (var ala in alas)
                    {
                        c.ParedeComJanelaAutoral(new(ala.X,0,ala.Z),ala.L,ala.A,ala.P,ala.L-.63f,1.04f,2.70f,default,default);
                        VerificarParede(c,ala.L,ala.A,ala.P);
                    }
                    c.Travessia(sala.X,sala.X,sala.Frente-.50f,sala.Fundo+.50f, .75f, "posto");
                    c.Travessia(planta.Retirada.X,planta.Retirada.X,sala.Fundo,planta.Retirada.Z+4f,.55f,"guichê");
                    MesaValida();
                    c.art.Caixas.Clear();
                }

                var garagem=CostaInteriorPlan.Garage;
                c.MontarGaragemAutoral(garagem);
                Inclui("Garagem do Cais · armário");
                c.Travessia(28,28,garagem.Front,garagem.Front+9.0f,1.2f,"garagem");
                c.Travessia(28,garagem.Right-1.68f,garagem.Back-1.78f,garagem.Back-1.78f,.45f,"cabine da garagem");
                MesaValida();
                c.art.Caixas.Clear();

                var hotel=CostaInteriorPlan.Find(Hotel);
                c.MontarHotelAutoral(hotel);
                Inclui("Grand Hotel · divã");
                Inclui("Grand Hotel · mesa");
                c.Travessia(-55,-55,hotel.Front,hotel.Back,.58f,"hotel");
                c.Travessia(hotel.StairX,hotel.StairX,hotel.Front,hotel.StairEnd,.6f,"escada do hotel");
                c.Travessia(hotel.Right-1.68f,hotel.Right-1.68f,hotel.Front,hotel.Back-1.78f,.6f,"elevador do hotel");
                MesaValida();
            }

            Console.WriteLine($"Interiores: {provas} verificações de planta e folgas em dois perfis.");
        }

        private static void VerificarParede(CostaCity c,float largura,float altura,float espessura)
        {
            var partes=c.art.Caixas.Where(x=>x.Solida &&
                (x.Nome.StartsWith("Vitrine transparente") || x.Nome.StartsWith("Alvenaria"))).TakeLast(5).ToArray();
            Confere(partes.Length==5,"Quatro bordas e um vidro sólido");
            float volume=partes.Sum(p=>p.Tamanho.X*p.Tamanho.Y*p.Tamanho.Z);
            Confere(Math.Abs(volume-largura*altura*espessura)<.001f,"O vidro não deixa um buraco na parede");
            Confere(partes.Count(p=>p.Acabamento==HarborBlockout.Finish.VidroPredio)==1,"Vidro da fachada");
            Confere(c.art.Navegacao.Last()==partes.Last().Tamanho,"A navegação também enxerga a janela");
        }
    }

    internal sealed class HarborBlockout
    {
        internal enum Finish { Standard, Metal, VidroPredio, Rubber, Tecido }
        internal readonly List<(string Nome, Vector3 Centro, Vector3 Tamanho, bool Solida, Finish Acabamento)> Caixas = new();
        internal readonly List<Vector3> Navegacao=new();
        internal readonly CostaAcoustics Acoustics = new();
        internal object Box(string nome, Vector3 p,Vector3 s,Color cor,bool solid=false,string material=null,
            Vector2 uv=default,bool bake=true,Finish finish=default)
        {
            Caixas.Add((nome,p,s,solid,finish));
            return new object();
        }
        internal void BatchDecoration(Vector3 p,Vector3 s,Color cor,Finish finish=default,bool fine=false) =>
            Caixas.Add(("Decoração",p,s,false,finish));
        internal void Sign(string nome,Vector3 p,float escala,Color cor,float giro=0) =>
            Caixas.Add((nome,p,new(escala,escala,escala),false,default));
        internal void AddNavigationBox(Vector3 p,Quaternion giro,Vector3 tamanho) => Navegacao.Add(tamanho);
    }
    internal static class CostaWorldDamage { internal enum Surface { Glass } }
    internal sealed class CostaAcoustics { internal void MarcarMaterialSonoro(object janela,CostaWorldDamage.Surface superficie) {} }

}

namespace UnityEngine
{
    internal readonly record struct Vector3(float X,float Y,float Z)
    {
        public float x=>X; public float y=>Y; public float z=>Z;
        public static Vector3 up=>new(0,1,0);
        public static Vector3 forward=>new(0,0,1);
        public static Vector3 back=>new(0,0,-1);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
        public static Vector3 operator *(Vector3 a,float b)=>new(a.X*b,a.Y*b,a.Z*b);
    }
    internal readonly record struct Vector2(float X,float Y);
    internal readonly record struct Color(float R,float G,float B,float A=1f);
    internal static class Mathf { internal static float Abs(float n)=>Math.Abs(n); internal static float Min(float a,float b)=>Math.Min(a,b); }
    internal readonly struct Quaternion { internal static Quaternion identity=>default; }
}
