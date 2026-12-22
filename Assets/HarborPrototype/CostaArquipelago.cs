using System;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaArquipelago
    {
        internal const float SulDaMarina = 55.6f, NorteDaMarina = 60.4f;
        internal static readonly Vector3 Porto = new(85.5f, .08f, 58f);
        internal static readonly Vector3 Atracadouro = new(136.1f, .08f, 62f);
        internal static readonly Vector3 Vila = new(155f, 0f, 62f);
        internal static readonly Rect Ilha = new(143f, 49f, 36f, 31f);
        internal static readonly Rect Passarela = new(134.7f, 59.6f, 9.3f, 4.8f);
        internal static readonly Rect PierDaMarina = new(77f, 55.6f, 10f, 4.8f);
        internal static readonly Vector3 AmarraDaMarina = new(89.6f, -.25f, 58f);
        internal static readonly Vector3 AmarraDaIlha = new(132.1f, -.25f, 62f);
        private static readonly Rect AguaNavegavel = Rect.MinMaxRect(89f, 42f, 133f, 77f);
        internal static readonly Color Azul = new(.27f, .83f, .91f);

        [Serializable]
        internal sealed class Barco
        {
            public Vector3 pos = AmarraDaMarina;
            public float rumo = 90f, velocidade;
            public int piloto, passageiro;
            public bool destinoIlha = true;

            internal bool ABordo(int id) => id > 0 && (piloto == id || passageiro == id);

            internal Vector3 Assento(int id) => pos + Vector3.up * .52f +
                Quaternion.Euler(0, rumo, 0) * new Vector3(0, 0, piloto == id ? .55f : -.78f);
        }

        internal static bool Terra(Vector3 pos)
        {
            var plano = new Vector2(pos.x, pos.z);
            return Ilha.Contains(plano) || Passarela.Contains(plano) || PierDaMarina.Contains(plano);
        }

        internal static Vector3 CaisMaisProximo(Vector3 ponto) =>
            (ponto - AmarraDaMarina).sqrMagnitude <= (ponto - AmarraDaIlha).sqrMagnitude ? Porto : Atracadouro;

        private static Vector3 Amarra(Vector3 cais) => cais == Porto ? AmarraDaMarina : AmarraDaIlha;

        internal enum EstadoDaAtracacao { Longe, Reduzir, Atracado }

        internal static EstadoDaAtracacao EstadoNoCais(Barco barco, out Vector3 cais)
        {
            cais = CaisMaisProximo(barco.pos);
            if (!CostaJobs.Near(barco.pos, Amarra(cais), 2.2f))
                return EstadoDaAtracacao.Longe;
            return Mathf.Abs(barco.velocidade) <= 1.15f
                ? EstadoDaAtracacao.Atracado : EstadoDaAtracacao.Reduzir;
        }

        internal static bool Atracado(Barco barco, out Vector3 cais)
        {
            cais = CaisMaisProximo(barco.pos);
            return Mathf.Abs(barco.velocidade) <= 1.15f && CostaJobs.Near(barco.pos, Amarra(cais), 2.2f);
        }

        internal static bool Embarcar(Barco barco, int id, Vector3 pe)
        {
            Vector3 cais = CaisMaisProximo(pe);
            if (id <= 0 || barco.ABordo(id) || barco.piloto != 0 && barco.passageiro != 0 ||
                Mathf.Abs(pe.y - cais.y) > .8f || !CostaJobs.Near(pe, cais, 2.45f) ||
                barco.piloto != 0 && (!Atracado(barco, out Vector3 amarrado) || amarrado != cais))
                return false;
            barco.pos = Amarra(cais);
            barco.velocidade = 0;
            if (barco.piloto == 0)
            {
                barco.piloto = id;
                barco.destinoIlha = cais == Porto;
            }
            else
                barco.passageiro = id;
            return true;
        }

        internal static void Liberar(Barco barco, int id)
        {
            if (id == barco.piloto)
            {
                barco.piloto = barco.passageiro;
                barco.passageiro = 0;
            }
            else if (id == barco.passageiro)
                barco.passageiro = 0;
            if (barco.piloto == 0)
            {
                Vector3 cais = CaisMaisProximo(barco.pos);
                barco.pos = Amarra(cais);
                barco.velocidade = 0;
            }
        }

        internal static void Navegar(Barco barco, float acelerador, float leme, float dt)
        {
            float alvo = acelerador >= 0 ? Mathf.Clamp01(acelerador) * 8f : Mathf.Clamp(acelerador, -1f, 0f) * 3.7f;
            barco.velocidade = Mathf.MoveTowards(barco.velocidade, alvo, dt * (Mathf.Abs(acelerador) < .04f ? 4.8f : 3.6f));
            barco.rumo = Mathf.Repeat(barco.rumo + Mathf.Clamp(leme, -1, 1) *
                (Mathf.Abs(barco.velocidade) > .6f ? 69f : 90f) * dt, 360f);
            Vector3 pos = barco.pos + Quaternion.Euler(0, barco.rumo, 0) * Vector3.forward * (barco.velocidade * dt);
            float x = Mathf.Clamp(pos.x, AguaNavegavel.xMin, AguaNavegavel.xMax);
            float z = Mathf.Clamp(pos.z, AguaNavegavel.yMin, AguaNavegavel.yMax);
            if (x != pos.x || z != pos.z)
                barco.velocidade = 0f;
            barco.pos = new Vector3(x, AmarraDaMarina.y, z);
        }

        internal static bool PosicaoValida(Vector3 pos) => pos.x >= AguaNavegavel.xMin && pos.x <= AguaNavegavel.xMax &&
            pos.z >= AguaNavegavel.yMin && pos.z <= AguaNavegavel.yMax && Mathf.Abs(pos.y - AmarraDaMarina.y) < .1f;

        internal static Transform Construir(HarborBlockout arte, Transform pai, CostaAderecosVivos aderecos)
        {
            Color areia = new(.77f, .70f, .52f), madeira = new(.47f, .33f, .23f);
            Color pedra = new(.49f, .49f, .42f), telha = new(.55f, .23f, .17f);
            Piso("Cais da marina", PierDaMarina, .08f, madeira, CostaAcousticScene.Floor.Wood);
            Piso("Atracadouro da ilha", Passarela, .08f, madeira, CostaAcousticScene.Floor.Wood);
            Piso("Terreno da Ilha das Garças", Ilha, 0f, areia, CostaAcousticScene.Floor.Sand);
            foreach (Rect cais in new[] { PierDaMarina, Passarela })
            {
                Mureta(cais.xMin == PierDaMarina.xMin ? cais.xMax : cais.xMin, cais.center.y, .20f, cais.height);
                Mureta(cais.center.x, cais.yMin, cais.width, .20f);
                Mureta(cais.center.x, cais.yMax, cais.width, .20f);
            }
            Mureta(Ilha.center.x, Ilha.yMin, Ilha.width, .25f);
            Mureta(Ilha.center.x, Ilha.yMax, Ilha.width, .25f);
            Mureta(Ilha.xMax, Ilha.center.y, .25f, Ilha.height);
            Mureta(Ilha.xMin, (Ilha.yMin + Passarela.yMin) * .5f, .25f, Passarela.yMin - Ilha.yMin);
            Mureta(Ilha.xMin, (Ilha.yMax + Passarela.yMax) * .5f, .25f, Ilha.yMax - Passarela.yMax);
            var caminho = arte.Box("Caminho da vila", new(153, .011f, 62), new(19, .022f, 2.9f), pedra, bake: false);
            arte.MarkFootFloor(caminho, CostaAcousticScene.Floor.Stone);
            var raso = arte.Box("Poça salgada", new(146.5f, .018f, 72f), new(3.9f, .036f, 4.3f),
                new Color(.29f, .63f, .67f, .65f), finish: HarborBlockout.Finish.VidroTransparente, bake: false);
            arte.MarkFootFloor(raso, CostaAcousticScene.Floor.Water);
            arte.Sign("MARINA DE SANTA LUZ", Porto + new Vector3(-2f, 1.8f, 1.9f), .17f, Azul);
            arte.Sign("ILHA DAS GARÇAS", Vila + new Vector3(-6f, 1.9f, 2f), .17f, Azul);
            for (int i = 1; i <= 3; i++)
            {
                Vector3 ponto = Vector3.Lerp(AmarraDaMarina, AmarraDaIlha, i * .25f);
                var vermelha = arte.Box("Boia vermelha", ponto + new Vector3(0, .14f, -3f), new Vector3(.38f, .57f, .38f),
                    new Color(.83f, .29f, .18f), bake: false);
                var verde = arte.Box("Boia verde", ponto + new Vector3(0, .14f, 3f), new Vector3(.38f, .57f, .38f),
                    new Color(.28f, .67f, .42f), bake: false);
                arte.Acoustics.MarcarFonte(CostaSinteseDaOrla.Timbre.Boia, vermelha.transform.position);
                arte.Acoustics.MarcarFonte(CostaSinteseDaOrla.Timbre.Boia, verde.transform.position);
                aderecos.Adicionar(vermelha, CostaAderecosVivos.Tipo.Boia);
                aderecos.Adicionar(verde, CostaAderecosVivos.Tipo.Boia);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = 151f + i % 3 * 7.1f;
                float z = i < 3 ? 69f : 55f;
                Color parede = Color.Lerp(new Color(.88f, .72f, .47f), new Color(.42f, .72f, .66f), (i % 3) * .5f);
                arte.Box("Casa da vila", new(x, 1.55f, z), new(5.1f, 3.10f, 4.5f), parede, true, "Concrete");
                // Beiral maior para a porta e cumeeira mais alta na casa central.
                float frente = i < 3 ? -1f : 1f;
                bool central = i % 3 == 1;
                float alturaDoTelhado = central ? .51f : .39f;
                arte.Box("Telhado da vila", new(x, 3.084f + alturaDoTelhado * .5f, z + frente * .14f),
                    new(5.58f, alturaDoTelhado, central ? 5.40f : 5.18f), telha);
                arte.MontarNaRua("CidadeOrla", "Vila", new Vector3(x, 0, z), i % 2 == 0 ? telha : madeira, i >= 3);
                arte.Box("Porta da vila", new(x, 1.01f, z + (i < 3 ? -2.27f : 2.27f)),
                    new(.84f, 2.02f, .10f), madeira);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = 148f + i * 7.5f;
                arte.Box("Jardim da vila", new(x, .20f, 76), new(2.2f, .4f, 1.15f), pedra);
                for (int folha = -1; folha <= 1; folha++)
                {
                    var grupo = arte.Box("Folhas costeiras", new(x + folha * .48f, .48f, 76), new(.67f, .27f, .83f),
                        new Color(.28f, .46f, .29f), bake: false);
                    grupo.transform.localRotation = Quaternion.Euler(0, folha * 22f, folha * 13f);
                    aderecos.Adicionar(grupo, CostaAderecosVivos.Tipo.Folha);
                }
            }
            var lancha = new GameObject("Lancha da travessia").transform;
            lancha.SetParent(pai, false);
            if (arte.ExporAtelie(lancha, HarborBlockout.AlbumBaia, "Travessia", Azul)) return lancha;
            arte.FinishedModel(lancha, "Casco da lancha", Azul, HarborBlockout.Finish.Paint,
                new(-2.14f, .94f, -.16f, .45f), new(-1.69f, 1.02f, -.26f, .48f),
                new(.88f, .99f, -.22f, .50f), new(1.80f, .68f, -.12f, .59f), new(2.40f, .14f, .18f, .67f));
            arte.Part(lancha, PrimitiveType.Cube, "Convés", new Vector3(0, .50f, -.50f), new Vector3(1.68f, .08f, 2.70f), areia);
            arte.Part(lancha, PrimitiveType.Cube, "Console de bordo", new Vector3(0, .87f, .97f), new Vector3(.65f, .68f, .34f), pedra);
            arte.Part(lancha, PrimitiveType.Cube, "Banco", new Vector3(0, .71f, -.18f), new Vector3(.99f, .31f, .44f), madeira);
            return lancha;

            void Piso(string nome, Rect area, float altura, Color cor, CostaAcousticScene.Floor som)
            {
                // O cais usa as réguas métricas de madeira já presentes na orla.
                string superficie = som == CostaAcousticScene.Floor.Wood ? "CaisMadeiraExposta" :
                    som == CostaAcousticScene.Floor.Sand ? "AreiaExposta" : "Concrete";
                var piso = arte.Box(nome, new Vector3(area.center.x, altura - .54f, area.center.y),
                    new Vector3(area.width, 1.08f, area.height), cor, true, superficie);
                arte.MarkFootFloor(piso, som);
            }

            void Mureta(float x, float z, float largura, float fundo)
            {
                var limite = arte.Box("Guarda-corpo costeiro", new Vector3(x, 1.24f, z),
                    new Vector3(largura, 2.48f, fundo), pedra, solid: true, bake: false);
                limite.GetComponent<Renderer>().enabled = false;
                arte.AddNavigationBox(limite.transform.position, limite.transform.rotation, new(largura, 2.48f, fundo));
                // A barreira invisível acima mantém a física original, independente da travessa.
                if (arte.Talha("Guarda de madeira", PrimitiveType.Cube, new Vector3(largura, .95f, fundo)) == null)
                    arte.Box("Corrimão do cais", new Vector3(x, .89f, z),
                        new Vector3(largura, .12f, fundo), madeira, bake: false);
                else
                    arte.Box("Guarda de madeira", new Vector3(x, .475f, z),
                        new Vector3(largura, .95f, fundo), madeira, bake: false);
            }
        }
    }
    // Duas trilhas de espuma por embarcação, malha/arrays reaproveitados
    // e somente um renderer. Usa o shader macio de spray que o jogo já tem.
    internal sealed class CostaEsteiraDaLancha : IDisposable
    {
        private const int N=CostaEspumaDaLancha.Amostras, Segmentos=(N-1)*2;
        private readonly Vector3[] pontos=new Vector3[N];
        private readonly float[] instantes=new float[N],intensidades=new float[N];
        private int total,escrever;
        private float proximo;
        private bool tentou;
        private float mareAplicada=float.NaN;
        private Mesh malha;
        private Material material;
        private MeshRenderer visual;
        private readonly Vector3[] vertices=new Vector3[Segmentos*4];
        private readonly Color32[] cores=new Color32[Segmentos*4];

        private bool Montar(Transform pai)
        {
            if(visual!=null)return true;
            if(tentou)return false;
            tentou=true;
            if(Resources.Load<Shader>("Harbor/CoastalSpray") is not Shader shader||!shader.isSupported)return false;
            material=new Material(shader){name="Costa · espuma da lancha"};
            material.SetFloat("_CostaFita",1f);
            var go=new GameObject("Esteira da lancha");
            go.transform.SetParent(pai,false);
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            malha=new Mesh{name="Costa · esteira de espuma"};
            malha.MarkDynamic();
            int[] indices=new int[Segmentos*6];
            Vector2[] uv=new Vector2[vertices.Length];
            for(int i=0;i<Segmentos;i++)
            {
                int v=i*4,t=i*6;
                uv[v]=new(0,0);uv[v+1]=new(0,1);uv[v+2]=new(1,1);uv[v+3]=new(1,0);
                indices[t]=v;indices[t+1]=v+1;indices[t+2]=v+2;
                indices[t+3]=v;indices[t+4]=v+2;indices[t+5]=v+3;
            }
            malha.vertices=vertices;malha.uv=uv;malha.colors32=cores;malha.triangles=indices;
            // Toda posição é limitada ao retângulo do canal. O AABB nunca
            // muda entre amostras, sem recalcular culling/triângulos a cada tick.
            malha.bounds=new Bounds(new Vector3(111,-.525f,59.5f),new Vector3(46f,2f,37f));
            go.AddComponent<MeshFilter>().sharedMesh=malha;
            visual=go.AddComponent<MeshRenderer>();visual.sharedMaterial=material;
            visual.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            visual.receiveShadows=false;
            visual.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            visual.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
            visual.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            visual.enabled=false;
            return true;
        }

        internal bool TemRastro=>total>0;
        internal bool Indisponivel=>tentou&&visual==null;
        internal bool PrecisaAtualizar(float agora)=>!Indisponivel&&
            CostaEspumaDaLancha.PrecisaAtualizar(agora,proximo,instantes[(escrever+N-1)%N],total>0);

        internal void Limpar()
        {
            total=escrever=0;proximo=0f;
            if(visual!=null&&visual.enabled)visual.enabled=false;
        }

        private void Adicionar(Vector3 p,float agora,float intensidade)
        {
            pontos[escrever]=p;instantes[escrever]=agora;intensidades[escrever]=intensidade;
            escrever=(escrever+1)%N;total=Math.Min(N,total+1);
        }

        internal void Atualizar(Transform pai,Transform modelo,float velocidade,bool jet,float noite,float agora,float mare)
        {
            if(modelo==null||!modelo.gameObject.activeInHierarchy||!float.IsFinite(velocidade)||!float.IsFinite(agora))
            {Limpar();return;}
            if(Indisponivel)return;
            if(agora<proximo-CostaEspumaDaLancha.Intervalo*2f||
                total>0&&agora<instantes[(escrever+N-1)%N])Limpar();
            if(agora<proximo)return;
            proximo=agora+CostaEspumaDaLancha.Intervalo;
            Vector3 pos=modelo.position;
            if(!CostaArquipelago.PosicaoValida(pos)){Limpar();return;}
            // A espuma nasce na popa e fica para trás no espaço do mundo.
            Vector3 p=pos-modelo.forward*(velocidade<0f?-1f:1f)*(jet ? .78f:1.10f);
            p.y=-.525f;
            p.x=Mathf.Clamp(p.x,89f,133f);p.z=Mathf.Clamp(p.z,42f,77f);
            int ultimo=(escrever+N-1)%N;
            if(total>0&&(p-pontos[ultimo]).sqrMagnitude>6.25f)Limpar();
            if(Mathf.Abs(velocidade)>=.9f&&(total==0||
                CostaEspumaDaLancha.Amostrar((p-pontos[ultimo]).sqrMagnitude,velocidade)))
                Adicionar(p,agora,CostaEspumaDaLancha.Intensidade(velocidade,jet));
            int primeiro=(escrever-total+N)%N;
            while(total>0&&agora-instantes[primeiro]>=CostaEspumaDaLancha.Duracao)
            {total--;primeiro=(primeiro+1)%N;}
            if(total<2)
            {
                if(visual!=null&&visual.enabled)visual.enabled=false;
                return;
            }
            if(!Montar(pai))return;
            // A lâmina oscila 19 cm. Uma espuma com Y fixo ficava
            // submersa na maré alta e suspensa na baixa.
            mare=float.IsFinite(mare)?Mathf.Clamp(mare,-.19f,.27f):0f;
            if(mare!=mareAplicada)
            {
                visual.transform.position=Vector3.up*mare;
                mareAplicada=mare;
            }
            byte r=(byte)Mathf.RoundToInt(Mathf.Lerp(192,108,Mathf.Clamp01(noite)));
            byte g=(byte)Mathf.RoundToInt(Mathf.Lerp(222,143,Mathf.Clamp01(noite)));
            byte b=(byte)Mathf.RoundToInt(Mathf.Lerp(233,167,Mathf.Clamp01(noite)));
            int usados=0;
            for(int i=0;i<total-1;i++)
            {
                int a=(primeiro+i)%N,c=(a+1)%N;
                Vector3 p0=pontos[a],p1=pontos[c],d=p1-p0;
                if(d.sqrMagnitude<.0001f)continue;
                Vector3 lado=Vector3.Cross(Vector3.up,d.normalized);
                float t0=agora-instantes[a],t1=agora-instantes[c];
                var w0=CostaEspumaDaLancha.Largura(t0,jet);var w1=CostaEspumaDaLancha.Largura(t1,jet);
                byte a0=(byte)Mathf.RoundToInt(255f*intensidades[a]*CostaEspumaDaLancha.Opacidade(t0));
                byte a1=(byte)Mathf.RoundToInt(255f*intensidades[c]*CostaEspumaDaLancha.Opacidade(t1));
                for(int sinal=-1;sinal<=1;sinal+=2)
                {
                    int v=usados++*4;
                    vertices[v]=Limitar(p0+lado*(sinal*w0.Dentro));
                    vertices[v+1]=Limitar(p1+lado*(sinal*w1.Dentro));
                    vertices[v+2]=Limitar(p1+lado*(sinal*w1.Fora));
                    vertices[v+3]=Limitar(p0+lado*(sinal*w0.Fora));
                    cores[v]=cores[v+3]=new Color32(r,g,b,a0);
                    cores[v+1]=cores[v+2]=new Color32(r,g,b,a1);
                }
            }
            if(usados==0){if(visual.enabled)visual.enabled=false;return;}
            for(int v=usados*4;v<vertices.Length;v++)
            {vertices[v]=vertices[0];cores[v]=default;}
            malha.SetVertices(vertices,0,vertices.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            malha.SetColors(cores);
            if(!visual.enabled)visual.enabled=true;

            static Vector3 Limitar(Vector3 v)=>new(Mathf.Clamp(v.x,89f,133f),-.525f,Mathf.Clamp(v.z,42f,77f));
        }

        public void Dispose()
        {
            if(visual!=null)UnityEngine.Object.Destroy(visual.gameObject);
            if(malha!=null)UnityEngine.Object.Destroy(malha);
            if(material!=null)UnityEngine.Object.Destroy(material);
            visual=null;malha=null;material=null;tentou=false;mareAplicada=float.NaN;Limpar();
        }
    }
}
