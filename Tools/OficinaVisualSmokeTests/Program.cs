using UnityEngine;

// Exercita as classes de produção com doubles de Mesh/Renderer. Não executa
// o Player, avaliações de iluminação ou importação de assets pelo Unity.
namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private readonly Dictionary<Color,Material> neon = new();
        internal Material MaterialNeon(Color c) => neon.TryGetValue(c,out var mat) ? mat : neon[c]=new Material();
        internal enum Finish { Metal }
        private Material SolidMaterial(Color _,Finish __)=>new();
    }
    internal sealed partial class CostaVehicle
    {
        private readonly HarborBlockout workshopArt;
        private readonly Transform shell,Root;
        private readonly Transform[] wheels;
        private readonly Vector3[] wheelRest;
        private readonly MaterialPropertyBlock paintBlock = new();
        private bool IsBike;
        private enum Style { Cruiser,Sedan }
        private Style style;
        private readonly Renderer[] dianteiros,distantes;
        internal readonly Renderer Lataria;
        private static Renderer Render(Transform pai,string nome)
        {
            var go=new GameObject(nome);go.transform.SetParent(pai,false);
            go.AddComponent<MeshFilter>().sharedMesh=new Mesh {
                vertices = new Vector3[] { new(-.12f,-.23f,-.23f),new(.12f,.23f,.23f),new(0,.1f,0) },
                triangles = new[] {0,1,2}
            };
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=new Material();return r;
        }
        internal CostaVehicle(HarborBlockout arte,bool bike)
        {
            workshopArt=arte;IsBike=bike;style=bike?Style.Cruiser:Style.Sedan;
            Root=new GameObject("veículo").transform;shell=new GameObject("casco").transform;shell.SetParent(Root,false);
            Lataria=Render(shell,"lataria");RegistrarPainelVinil(Lataria);
            wheels=new Transform[bike?2:4];wheelRest=new Vector3[wheels.Length];
            dianteiros=new Renderer[wheels.Length];distantes=new Renderer[wheels.Length];
            for(int i=0;i<wheels.Length;i++)
            {
                wheels[i]=new GameObject("pivô").transform;wheels[i].SetParent(shell,false);
                wheelRest[i]=new(bike?0:i<2?-.93f:.93f,.35f,i%2==0?-1.4f:1.4f);
                dianteiros[i]=Render(wheels[i],"Alloy rim");dianteiros[i].forceRenderingOff=i==0;
                RegistrarRodaDaOficina(dianteiros[i],false);
                if(!bike) { distantes[i]=Render(wheels[i],"Aro de liga distante");RegistrarRodaDaOficina(distantes[i],true); }
            }
            if(!bike)
            {
                lodDosPneusDaOficina=shell.gameObject.AddComponent<LODGroup>();
                lodDosPneusDaOficina.SetLODs(new LOD[]{new(){renderers=dianteiros},new(){renderers=distantes}});
            }
        }
        internal bool PodeProjetarVinil(int variante) => AplicarEnvelopamento(variante);

        internal int Provar()
        {
            int antes=Program.Casos;
            int Outro=Shader.PropertyToID("_OutraPintura"), padrao=Shader.PropertyToID("_CostaPadraoVinil");
            paintBlock.SetFloat(Outro,.42f);Lataria.SetPropertyBlock(paintBlock);paintBlock.Clear();
            Material fabrica=Lataria.sharedMaterial;
            var stockPerto=dianteiros.ToArray();var stockLonge=distantes.ToArray();
            var pivots=wheels.ToArray();
            const int ciclos=200;
            for(int i=0;i<ciclos;i++)
            {
                for(int nivel=1;nivel<=3;nivel++)
                {
                    AplicarEnvelopamento(nivel);AplicarNeonDaOficina(nivel);AplicarArosDaOficina(nivel);
                    Program.Checar(Lataria.sharedMaterials.Length==2&&Lataria.sharedMaterial==fabrica,"vinil e pintura original");
                    Lataria.GetPropertyBlock(paintBlock);
                    Program.Checar((float)paintBlock.Props[Outro]==.42f&&(float)paintBlock.Props[padrao]==nivel,"bloco nativo preservado");
                    paintBlock.Clear();
                    Program.Checar(neonDaOficina.gameObject.activeSelf&&tubosDeNeon.sharedMaterial!=null,"neon ligado");
                    if(lodDosPneusDaOficina != null) {
                        var l=lodDosPneusDaOficina.GetLODs();
                        Program.Checar(l[0].renderers.SequenceEqual(rodasDaOficina.Select(r=>r.Renderer)),"LOD perto");
                        Program.Checar(l[1].renderers.SequenceEqual(rodasDaOficina.Select(r=>r.RendererDistante)),"LOD longe");
                    }
                    Program.Checar(stockPerto.All(r=>r.forceRenderingOff)&&stockLonge.All(r=>r==null||r.forceRenderingOff),"sem roda dupla");
                    Program.Checar(rodasDaOficina.All(r=>r.Filtro.gameObject.activeSelf&&r.Filtro.sharedMesh==workshopArt.MalhaDoAroDaOficina(nivel)),"novo aro usa malha compartilhada");
                }
                AplicarNeonDaOficina(0);AplicarEnvelopamento(0);AplicarArosDaOficina(0);
                Program.Checar(Lataria.sharedMaterials.Length==1&&Lataria.sharedMaterial==fabrica,"vinil restaura");
                Program.Checar(!neonDaOficina.gameObject.activeSelf,"neon removido");
                Program.Checar(dianteiros[0].forceRenderingOff&&dianteiros.Skip(1).All(r=>!r.forceRenderingOff),"força de render original");
                Program.Checar(wheels.SequenceEqual(pivots)&&rodasDaOficina.All(r=>!r.Filtro.gameObject.activeSelf),"pivôs originais intactos");
                if(lodDosPneusDaOficina!=null) {
                    var l=lodDosPneusDaOficina.GetLODs();
                    Program.Checar(l[0].renderers.SequenceEqual(stockPerto)&&l[1].renderers.SequenceEqual(stockLonge),"LOD original restaurado");
                }
            }
            return Program.Casos-antes;
        }
    }
    internal static class Program
    {
        internal static int Casos;
        internal static void Checar(bool cond,string msg)
        { if(!cond)throw new Exception(msg); Casos++; }
        private static void Triangulos(Mesh malha,bool halo=false,int caixas=0)
        {
            for(int i=0;i<malha.triangles.Length;i+=3)
            {
                int A=malha.triangles[i],B=malha.triangles[i+1],C=malha.triangles[i+2];
                var a=malha.vertices[A];var b=malha.vertices[B];var c=malha.vertices[C];
                var n=Vector3.Cross(b-a,c-a);Checar(n.sqrMagnitude>1e-12f,"área de triângulo");
                if(halo)Checar(n.y>0,"halo desenha face superior");
                if(caixas>0)
                {
                    int j=A/8;var centro=malha.vertices.Skip(j*8).Take(8).Aggregate(Vector3.zero,(x,y)=>x+y)*.125f;
                    Checar(Vector3.Dot(n,(a+b+c)*(1/3f)-centro)>0,"winding das caixas");
                }
                if(malha.normals!=null)Checar(Vector3.Dot(n,malha.normals[A])>0,"normais e winding");
            }
        }
        public static void Main()
        {
            var a=new HarborBlockout();
            for(int nivel=1;nivel<=3;nivel++)
            {
                var perto=a.MalhaDoAroDaOficina(nivel);var longe=a.MalhaDoAroDaOficina(nivel,true);
                Checar(longe.triangles.Length<perto.triangles.Length,"LOD reduz triângulos");
                Checar(a.MalhaDoAroDaOficina(nivel)==perto,"cache aro");
                Triangulos(perto);Triangulos(longe);
                Console.WriteLine($"Aro {nivel}: {perto.triangles.Length/3} perto, {longe.triangles.Length/3} longe");
            }
            foreach(bool bike in new[]{false,true})
            {
                var tubo=a.MalhaDasBarrasNeon(bike);var halo=a.MalhaDoHaloNeon(bike);
                Checar(a.MalhaDasBarrasNeon(bike)==tubo&&a.MalhaDoHaloNeon(bike)==halo,"cache neon");
                Triangulos(tubo,caixas:bike?2:4);Triangulos(halo,halo:true);
                var carro = new CostaVehicle(a,bike);
                int casos=carro.Provar();int objetos=GameObject.Criados;
                int replay=carro.Provar();
                Checar(casos==replay&&objetos==GameObject.Criados,"menu repetido reutiliza todos os GameObjects");
                Console.WriteLine($"{(bike?"Moto":"Carro")}: {casos+replay} casos da alternância");
            }
            int consultas = Resources.ConsultasDeVinil;
            Resources.SemVinil = true;
            var fallback = new CostaVehicle(new HarborBlockout(), false);
            var original = fallback.Lataria.sharedMaterial;
            Checar(!fallback.PodeProjetarVinil(1) && !fallback.PodeProjetarVinil(3),
                "a oficina recebe o sinal de usar a faixa anterior se o shader faltar");
            Checar(fallback.Lataria.sharedMaterials.Length == 1 && fallback.Lataria.sharedMaterial == original,
                "recurso ausente não apaga a pintura nem instala material inválido");
            Checar(Resources.ConsultasDeVinil == consultas + 1, "falha de recurso é consultada uma vez");
            Console.WriteLine($"{Casos} verificações da geometria/alternância com stubs Unity; sem Player.");
        }
    }
}
