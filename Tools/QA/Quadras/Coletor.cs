// Bancada de geometria. Não tenta substituir o NavMesh, PhysX ou o renderizador.
using UnityEngine;

namespace UnityEngine
{
    internal readonly record struct Color(float r, float g, float b);
    internal readonly record struct Vector2(float x, float y);
    internal readonly record struct Vector3(float x, float y, float z)
    {
        public static Vector3 up => new(0,1,0);
        public static Vector3 right => new(1,0,0);
        public static Vector3 back => new(0,0,-1);
        public static Vector3 forward => new(0,0,1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator *(Vector3 a, float n) => new(a.x*n,a.y*n,a.z*n);
    }
    internal readonly record struct Rect(float xMin, float yMin, float width, float height)
    {
        public float xMax => xMin + width;
        public float yMax => yMin + height;
        public Vector2 center => new(xMin+width*.5f,yMin+height*.5f);
    }
    internal readonly record struct Quaternion(float X, float Y, float Z)
    {
        public static Quaternion identity => default;
        public static Quaternion Euler(float x,float y,float z) => new(x,y,z);
    }
    internal static class Matrix4x4
    {
        internal static Vector3 TRS(Vector3 p,Quaternion q,Vector3 size) => size;
    }
    internal static class Mathf
    {
        public const float PI=MathF.PI,Rad2Deg=180f/PI;
        public static float Sqrt(float x) => MathF.Sqrt(x);
        public static float Abs(float x) => MathF.Abs(x);
        public static float Atan2(float a,float b) => MathF.Atan2(a,b);
        public static float Sin(float x)=>MathF.Sin(x);
        public static float Min(float a,float b)=>MathF.Min(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static int CeilToInt(float x)=>(int)MathF.Ceiling(x);
        public static int FloorToInt(float x)=>(int)MathF.Floor(x);
    }
    internal sealed class Mesh
    {
        public string name;
        public Vector3[] vertices;
        public int[] triangles;
        public void RecalculateNormals() {}
        public void RecalculateBounds() {}
    }
}

namespace CostaLivre
{
    internal sealed class CostaNpcReactions {}
    internal static class CostaAcousticScene { internal enum Floor { Stone } }
    internal sealed class CostaWorldBuildSlice { public bool Exhausted => true; public void BeginFrame() {} }
    internal static class CostaMesh
    {
        internal readonly record struct Section(float z, float r, float a, float b);
        internal static Mesh Loft(string nome, params Section[] s)
        {
            for (int i=0;i<s.Length;i++)
                if (s[i].a>=s[i].b || s[i].r<=0 || i>0 && s[i-1].z>=s[i].z)
                    throw new Exception("Seção inválida: "+nome);
            return new Mesh {name=nome};
        }
    }
    internal record Volume(string Nome,Vector3 Centro,Vector3 Tamanho,bool Solido)
    {
        public Volume transform => this;
        public Vector3 position => Centro;
        public Quaternion localRotation;
        internal bool Toca(float x,float z,float dx,float dz) =>
            MathF.Abs(Centro.x-x)<Tamanho.x*.5f+dx-.001f && MathF.Abs(Centro.z-z)<Tamanho.z*.5f+dz-.001f;
        internal bool Obstaculo => Solido && Centro.y-Tamanho.y*.5f<2.14f && Centro.y+Tamanho.y*.5f>.15f;
    }
    internal sealed partial class HarborBlockout
    {
        private enum Finish { Standard }
        private static Color SolidMaterial(Color c, Finish f)=>c;
        public readonly List<Volume> pecas=new();
        public readonly List<(Vector3,Mesh,Vector3,Color)> modulosUrbanos=new();
        public readonly List<Mesh> models=new();
        public readonly List<(Vector3,Quaternion,Vector3)> navegacao=new();
        public int decoracao, abrigos, riscos;
        public Volume Box(string n,Vector3 c,Vector3 t,Color cor,bool s=false,string piso=null,Vector2 uv=default,bool bake=true)
        {
            var v=new Volume(n,c,t,s);
            pecas.Add(v);
            return v;
        }
        public void BancoDaPraca(Vector3 p,Color c)=>Box("Banco",p+Vector3.up*.36f,new(3,.72f,1),c,true);
        internal readonly List<(Vector3 p,Vector3 t)> bordasDeCanteiro = new();
        internal readonly List<(Vector3 p,Vector3 t,Color cor)> adornosDaAurea = new();
        public void BatchDecoration(Vector3 p,Vector3 t,Color c)
        {
            decoracao++;
            if (p.x == 24.45f) bordasDeCanteiro.Add((p,t));
            if (p.z is > 53.6f and < 54f && p.x is > -17 and < 1) adornosDaAurea.Add((p,t,c));
        }
        public void MosaicoUrbano(Vector3 p,float w,float d,Color c,float g=0)=>decoracao++;
        public void FaixaDePedestres(float x,float z,float w,float d,Color c,int ordem)=>riscos++;
        public void PinturaDoPorto(float x,float z,float w,float d,Color c)=>riscos++;
        public void Sign(string l,Vector3 p,float h,Color c) {}
        public void LetrasDoCais(string t,Vector3 p,float h,Color c,bool leve=false) {}
        internal readonly List<(Vector3 p,int i,float giro,Vector3 porte)> rosetas = new();
        public void Restinga(Vector3 p,int i) {}
        public void Restinga(Vector3 p,int i,float giro,Vector3 porte) => rosetas.Add((p,i,giro,porte));
        public void MarkFootFloor(Volume v,CostaAcousticScene.Floor p) {}
        public void AddNavigationBox(Vector3 p,Quaternion q,Vector3 dim)=>navegacao.Add((p,q,dim));
        public void MarcarAbrigo(Vector3 p,float w,float d)=>abrigos++;
    }
    internal sealed partial class CostaCity
    {
        private static Color Stone,Marinho,Terracotta,Argila,Brass,Zinco,Brisa,Pavement,LinenSign,Musgo;
        private static bool RuaLeve;
        private readonly HarborBlockout art=new();
        private static Color PavimentoLocal(float x,float z)=>default;
        private void Lamp(Vector3 p,Vector3 dir) => art.Box("Poste",p+Vector3.up*2.35f,new(.13f,4.7f,.13f),default,true);
        private void Engradado(Vector3 p,Color c) {}
        private static int checagens;
        private static void Exigir(bool passa,string nome)
        {
            if(!passa) throw new Exception(nome);
            checagens++;
        }
        private void Construir(bool leve)
        {
            RuaLeve=leve;
            float anterior=0;
            foreach(float etapa in SistemaViario(new())) Exigir(etapa>=anterior && (anterior=etapa)<=.15f,"ordem rua");
            Travessias();
            anterior=0;
            foreach(float etapa in RenovarSantaLuz()) Exigir(etapa>=anterior && (anterior=etapa)<=1,"ordem praça");
            Exigir(anterior==1 && art.abrigos>=13 && art.riscos>150,"coberturas e sinalização");
            var passeio=art.pecas.Where(p=>p.Nome=="Passeio de Santa Luz").ToArray();
            var pisos=art.pecas.Where(p=>p.Nome.Contains("Pedra lavada")).ToArray();
            Exigir(passeio.Length>50 && pisos.Length>=12,"geometria efetiva");
            foreach(var p in art.pecas)
                Exigir(p.Tamanho.x>0 && p.Tamanho.y>0 && p.Tamanho.z>0 && float.IsFinite(p.Centro.x+p.Centro.y+p.Centro.z),"medidas");
            foreach(var grupo in new[]{passeio,pisos})
            for(int i=0;i<grupo.Length;i++)
            {
                var a=grupo[i];
                Exigir(MathF.Max(a.Tamanho.x,a.Tamanho.z)<=22.001f,"lote grande");
                for(int j=i+1;j<grupo.Length;j++)
                {
                    var b=grupo[j];
                    if (a.Toca(b.Centro.x,b.Centro.z,b.Tamanho.x*.5f,b.Tamanho.z*.5f))
                        throw new Exception($"pisos coplanares sobrepostos: {a.Centro} {b.Centro}");
                }
            }
            var solidos=art.pecas.Where(p=>p.Obstaculo).ToArray();
            void Livre(float x,float z,float dx,float dz)
            {
                var colide=solidos.FirstOrDefault(p=>p.Toca(x,z,dx,dz));
                Exigir(colide==null,$"{x}/{z} bloqueado por {colide?.Nome} {colide?.Centro}");
            }
            // Faixa de rolamento e envelopes dos circuitos existentes.
            foreach(float x in Avenues)
            {
                float fim=FimDaAvenida(x);
                Livre(x,(fim+29)*.5f,4.31f,(fim-29)*.5f);
                Exigir(!passeio.Any(p=>p.Toca(x,(fim+29)*.5f,4.31f,(fim-29)*.5f)),"calçada sobre avenida");
            }
            Exigir(!passeio.Any(p=>p.Toca(0,25.5f,4.4f,3.5f)),"saída do cais");
            int trechos=0;
            foreach(float z in CrossStreets)
            for(int i=0;i<=Avenues.Length;i++)
            {
                if(!TrechoDaTravessa(z,i,out float a,out float b)) continue;
                trechos++;
                Livre((a+b)*.5f,z,(b-a)*.5f,4.25f);
                Exigir(!passeio.Any(p=>p.Toca((a+b)*.5f,z,(b-a)*.5f,4.25f)),"calçada sobre travessa");
            }
            Exigir(trechos==13 && FimDaAvenida(-79)<133.4f && FimDaAvenida(67)<125,"interrupções");
            foreach(var p in new[]{Hotel,Museum,Jeweler,Electronics,Station}.Concat(Estate))
                Livre(p.x,p.z-5,2.0f,3.1f);
            foreach(var p in new[]{(-61,93),(-88,85),(-40,51),(-39,34),(-9,71)})
                Livre(p.Item1,p.Item2,2.42f,1.24f);
            foreach(var p in new[]{(-48,43),(-112,142),(-18,62),(-15,46),(-24,44),(-55,70),(-102,150),(-40,144),(-63,95),(-47,96)})
                Livre(p.Item1,p.Item2,.72f,.72f);
            foreach(var largo in Largos)
            {
                Exigir(pisos.Any(p=>p.Toca(largo.Chegada.x,largo.Chegada.z,0,0)),"piso de evento");
                Exigir(solidos.Any(p=>p.Nome=="Banco" && p.Toca(largo.Banco.x,largo.Banco.z,0,0)),"banco");
                Livre(largo.Chegada.x,largo.Chegada.z,.75f,.75f);
                Livre(largo.Banco.x,largo.Banco.z-1.17f,.36f,.36f);
            }
            var alvos=new HashSet<int>();
            var posicoes=new HashSet<Vector3>();
            for (int i=0;i<16;i++)
            {
                var npc=CostaDailyRoutines.Profiles[i];
                var meta=CostaCitizenRules.ScheduledGoal(npc.Id,12.645f,false);
                var pos=CostaDailyRoutines.ActivitySpot(npc,meta,12.645f,false);
                if(CostaVidaDaOrla.Morador(npc.Id)) Exigir(pos==npc.Leisure,"rotina Linha 02");
                else if (npc.Id%3!=0)
                {
                    Livre(pos.x,pos.z,.45f,.45f);
                    Exigir(posicoes.Add(pos),"dois moradores no mesmo destino");
                    alvos.Add(Array.FindIndex(Largos,l=>Math.Abs(l.Chegada.x-pos.x)<5f && Math.Abs(l.Chegada.z-pos.z)<1.3f));
                }
            }
            Exigir(alvos.SetEquals(new[]{0,1,2}),"destino de moradores");
            foreach(var periodo in new[]{CostaPeriodo.Passeio, CostaPeriodo.Praca})
            {
                posicoes.Clear();
                foreach(var npc in CostaDailyRoutines.Profiles)
                {
                    var turno=new CostaCompromisso(periodo);
                    var pos=CostaDailyRoutines.Endereco(npc,turno,periodo==CostaPeriodo.Passeio?10:15,true);
                    Exigir(float.IsFinite(pos.x+pos.y+pos.z) && posicoes.Add(pos),"destino repetido "+npc.Id);
                    if(npc.Id>16 || CostaVidaDaOrla.Morador(npc.Id)) continue;
                    for(int v=0;v<4;v++)
                    {
                        var p=CostaDailyRoutines.TarefaLocal(npc,turno,v,pos,false);
                        Livre(p.x,p.z,.4f,.4f);
                    }
                }
            }
            var abas=art.pecas.Where(p=>p.Nome.Contains("telha")).ToArray();
            Exigir(abas.Length==6,"três telhados");
            foreach(var telha in abas)
                Exigir(art.navegacao.Contains((telha.Centro,telha.localRotation,telha.Tamanho)) && telha.localRotation.X!=0,"inclinação e navegação");
            Exigir(art.models.Count==3 && art.modulosUrbanos.Count==23,"reuso das malhas");
            var onda=art.models.Single(m=>m.triangles!=null);
            for(int i=0;i<onda.triangles.Length;i+=3)
            {
                Vector3 P(int j)=>onda.vertices[onda.triangles[i+j]];
                float area=(P(1).z-P(0).z)*(P(2).x-P(0).x)-(P(1).x-P(0).x)*(P(2).z-P(0).z);
                Exigir(area>0,"mosaico invertido");
            }
            Console.WriteLine($"leve={leve}: {passeio.Length} passeios, {pisos.Length} lajes, {art.riscos} pinturas, {art.abrigos} abrigos, {art.decoracao} detalhes registrados.");
        }
        private readonly List<Vector3> arvores = new();
        private readonly List<(Vector3 Raiz, float Giro, float Porte, float Inclinacao)> palmas = new();
        private void Tree(Vector3 p) => arvores.Add(p);
        private void Palm(Vector3 p,bool litoral,float giroDaCopa = 0f,float porteDaCopa = 1f,float inclinacaoDaCopa = 0f)
        {
            Exigir(litoral,"o mesmo tronco litorâneo deve permanecer");
            palmas.Add((p,giroDaCopa,porteDaCopa,inclinacaoDaCopa));
        }

        private void TestarCanteirosDaOrla(bool leve)
        {
            RuaLeve = leve;
            PlantarJuntoAoMercado();
            float[] centros = { 38.5f,44f,53f,60.6f,67.1f };
            Exigir(arvores.Count==9 && palmas.Count==5 && art.decoracao==28 && art.pecas.Count==0 &&
                art.bordasDeCanteiro.Count==10 && art.rosetas.Count==(leve?5:10),"custo ou colisão de canteiros");
            Exigir(palmas.DistinctBy(x=>x.Giro).Count()==5 && palmas.DistinctBy(x=>x.Porte).Count()==5 &&
                palmas.All(x=>x.Porte is >= .9f and <=1.12f && MathF.Abs(x.Inclinacao)<=8.5f) &&
                palmas.Sum(x=>x.Porte*x.Porte)<5.02f,"porte ou repetição de copas");
            for (int i = 0; i < centros.Length; i++)
            {
                float z = centros[i];
                var raiz = palmas[i].Raiz;
                Exigir(raiz == new Vector3(24.45f,.10f+.083f,z), "mudou tronco/colisor");
                var (borda,lado) = art.bordasDeCanteiro[i*2];
                var (terra,dims) = art.bordasDeCanteiro[i*2+1];
                Exigir(borda == new Vector3(24.45f,.10f+.037f,z) && lado == new Vector3(.91f,.088f,2.04f) &&
                    terra == new Vector3(24.45f,.10f+.085f,z) && dims == new Vector3(.763f,.025f,1.878f),"alterou a caixa existente");
                for(int j=0;j<(leve?1:2);j++)
                {
                    var (p,semente,rotacao,medidas)=art.rosetas[(leve?i:i*2)+j];
                    Exigir(semente==i+j && (int)MathF.Floor(p.x/24)==(int)MathF.Floor(terra.x/24) &&
                        (int)MathF.Floor(p.z/24)==(int)MathF.Floor(terra.z/24),"mudou material ou célula");
                    Exigir(MathF.Abs(p.y-(terra.y+dims.y*.5f))<.00001f &&
                        MathF.Abs(p.x-terra.x)<dims.x*.5f-.2f && MathF.Abs(p.z-terra.z)<dims.z*.5f-.30f &&
                        MathF.Abs(p.z-terra.z)>.46f,"raiz flutuando, fora da terra ou sobre o tronco");
                    Exigir(medidas.x is > 0 and <=1f && medidas.y is > 0 and <=1.24f &&
                        medidas.z is > 0 and <=1.15f && rotacao is >= 0 and < 360,"porte das rosetas");
                }
            }
            Console.WriteLine($"Orla leve={leve}: 5 troncos intactos, 10 peças dos canteiros, {art.rosetas.Count} rosetas sobre a terra dos canteiros.");
        }

        private void TestarAurea()
        {
            var planta = CostaInteriorPlan.Find(Jeweler);
            Exigir(planta != null && planta.Vertical,"planta da Áurea");
            float frente = planta.Front, asa = (planta.Width-planta.DoorSpan)*.5f;
            Color cor = new(.2f,.3f,.4f);
            for (int s=-1; s<=1; s+=2)
            {
                var vitrine = new Vector3(planta.Entry.x+s*(planta.DoorSpan+asa)*.5f,1.67f,frente-.273f);
                MoldurarVitrineDaAurea(vitrine,asa,cor);
            }
            RelevoDaAurea(planta);
            var peças = art.adornosDaAurea.ToArray();
            Exigir(peças.Length == 14 && art.decoracao==14 && art.pecas.Count==0 &&
                art.navegacao.Count==0 && art.models.Count==0,"o relevo só redistribui 14 peças visuais");
            for (int i=0; i<2; i++)
            {
                var (a,ta,ca)=peças[i*3];
                var (b,tb,cb)=peças[i*3+2];
                var (c,tc,cc)=peças[i*3+1];
                Exigir(ca==cor && cb==cor && cc==cor && ta==tb &&
                    MathF.Abs(tc.x - (b.x-a.x+ta.x)) < .00001f,
                    "travessão desconectado ou material desigual");
                Exigir(c.y-tc.y*.5f>1.97f && b.x-a.x>3.48f &&
                    a.y==b.y && a.z==b.z && b.z==c.z,"campo do mostruário estreito");
            }
            for (int i=0; i<2; i++)
            {
                var (p,t,_)=peças[6+i*4];
                float vergaMin=planta.Y(1)+2.79f-.51f, vergaMax=planta.Y(1)+2.79f+.51f;
                Exigir(p.y-t.y*.5f>=vergaMin && p.y+t.y*.5f<=vergaMax &&
                    p.z+t.z*.5f>=frente && p.x-t.x*.5f>=planta.Left &&
                    p.x+t.x*.5f<=planta.Right,"placa sem apoio na fachada");
                float anterior=float.PositiveInfinity;
                for(int j=1;j<=3;j++)
                {
                    var (fio,dim,_) = peças[6+i*4+j];
                    Exigir(fio.y-dim.y*.5f>=p.y-t.y*.5f && fio.y+dim.y*.5f<=p.y+t.y*.5f &&
                        fio.z+dim.z*.5f>=p.z-t.z*.5f && dim.x<t.x && dim.x<anterior,"friso fora do relevo");
                    anterior=dim.x;
                }
            }
            Console.WriteLine("Áurea: 6 molduras + 8 peças altas, mostruário aberto, chapa e frisos apoiados.");
        }

        public static void Main()
        {
            CostaCity fraco=new(), completo=new();
            fraco.Construir(true);
            completo.Construir(false);
            Exigir(fraco.art.pecas.SequenceEqual(completo.art.pecas),"colisores divergentes");
            Exigir(fraco.art.decoracao<completo.art.decoracao,"sem ajuste de detalhes");
            var canteirosLeves = new CostaCity();
            var canteirosCompletos = new CostaCity();
            canteirosLeves.TestarCanteirosDaOrla(true);
            canteirosCompletos.TestarCanteirosDaOrla(false);
            Exigir(canteirosLeves.palmas.SequenceEqual(canteirosCompletos.palmas),"perfis mudaram as palmeiras");
            Exigir(canteirosLeves.art.rosetas.SequenceEqual(canteirosCompletos.art.rosetas.Where((_,i)=>i%2==0)),
                "perfil leve alterou o pé principal dos canteiros");
            new CostaCity().TestarAurea();
            Console.WriteLine($"Santa Luz: {checagens} verificações de planta. Sem Unity/PhysX.");
        }
    }
}
