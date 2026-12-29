using System.Collections.Generic;
using UnityEngine;
using Floor = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        internal static Vector3 MarcoDoEixoCorporativoVertice =>
            CostaVerticeRemake.PortaNorte(Districts[1].Center);
        internal static Vector3 PlacaParaPostalVertice
        {
            get
            {
                float z=Districts[1].Center;
                float x=(CostaVerticeRemake.PortaNorte(z).x+CostaVerticeRemake.PortaSul(z).x)*.5f;
                return new Vector3(x,2.98f,z-31.54f);
            }
        }


        // Três blocos genéricos da fileira sul são substituídos, não duplicados.
        // O eixo fica do lado leste da rodovia e recebe o pedestre por trás da
        // praça atual. Não corta a avenida, a Tunagem, o Motel, o Centro ou o parque.
        private IEnumerable<float> MontarRemakeVertice(CostaWorldBuildSlice fatia)
        {
            float z = Districts[1].Center;
            bool leve = RuaLeve;
            for (int i = 0; i < CostaVerticeRemake.Torres.Length; i++)
            {
                if (fatia.Exhausted) { yield return .14f * i; fatia.BeginFrame(); }
                var torre = CostaVerticeRemake.Torres[i];
                var centro = torre.Centro(z);
                Footprints.Add(torre.Pegada(z));
                art.Box(torre.Nome + " · embasamento em pedra", centro + Vector3.up * 1.86f,
                    new(torre.L,3.72f,torre.P), CostaVerticeRemake.Pedra, true, "Concrete", new(4,2), macico: true);
                art.DetalharPortariaVertice(torre,centro,i);
                if (fatia.Exhausted) { yield return .14f * i + .042f; fatia.BeginFrame(); }
                for (int corpo = 0; corpo < torre.Corpos.Length; corpo++)
                {
                    art.MontarVidroVertice(torre.Nome,centro,torre.Corpos[corpo],i,leve);
                    if (fatia.Exhausted) { yield return .14f * i + .078f + .036f * corpo; fatia.BeginFrame(); }
                }
            }

            var norte = CostaVerticeRemake.PortaNorte(z);
            var sul = CostaVerticeRemake.PortaSul(z);
            var caminho = (norte + sul)*.5f;
            float comprimento = norte.z - sul.z;
            Piso("Passagem pública · Galeria do Eixo", caminho, 4.16f, comprimento,
                CostaVerticeRemake.Granito, .034f);
            for (int lado = -1; lado <= 1; lado += 2)
                art.BatchDecoration(caminho + new Vector3(lado*1.58f,.0365f,0),
                    new(.10f,.008f,comprimento-.45f), CostaVerticeRemake.Bronze);
            for (int guia = 0; guia < 3; guia++)
            {
                if (fatia.Exhausted) { yield return .51f + .08f * guia; fatia.BeginFrame(); }
                float pz = z - 43.6f + guia * 5.17f;
                // Vão central livre de 3,5 m e três janelas de luz
                // entre as marquises. As colunas não entram na circulação.
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    float x = caminho.x + lado * 1.94f;
                    for (int borda = -1; borda <= 1; borda += 2)
                        art.Box("Galeria do Eixo · coluna estrutural", new(x,1.61f,pz + borda * 1.6f),
                            new(.19f,3.22f,.25f), CostaVerticeRemake.Estrutura, true);
                    art.BatchDecoration(new(x,3.09f,pz),new(.27f,.11f,3.54f),
                        CostaVerticeRemake.Bronze);
                }
                var marquise = new Vector3(caminho.x,3.24f,pz);
                art.Box("Galeria do Eixo · marquise", marquise, new(4.08f,.18f,3.7f),
                    CostaVerticeRemake.Estrutura, true, bake: false);
                art.MarcarAbrigo(marquise,4.08f,3.7f);
                art.NeonTrim(marquise + new Vector3(0,-.11f,0),new(2.2f,.032f,.096f),
                    CostaVerticeRemake.LuzQuente);
                int ripas = leve ? 4 : 8;
                for (int f = 0; f < ripas; f++)
                {
                    float dz = -1.55f + 3.10f*f/(ripas-1);
                    // As nervuras entram na chapa e ganham perfil mais fundo nas extremidades.
                    float altura = .093f+.093f*Mathf.Abs(dz)/1.55f;
                    art.BatchDecoration(marquise + new Vector3(0,-.082f-altura*.5f,dz),
                        new(3.77f,altura,.124f), CostaVerticeRemake.Bronze, fine: !leve);
                }
            }
            var portal = PlacaParaPostalVertice;
            art.BatchDecoration(portal,new(3.22f,.40f,.151f),CostaVerticeRemake.Estrutura);
            // Régua de bronze em cima e embaixo, sem aumentar o vão nem
            // encobrir as duas inscrições fotografáveis do pórtico.
            for(int lado=-1;lado<=1;lado+=2)
                art.BatchDecoration(portal+Vector3.up*(lado*.183f),
                    new(3.22f,.036f,.165f),CostaVerticeRemake.Bronze);
            art.Sign("GALERIA DO EIXO",portal + new Vector3(0,0,.084f),.133f,LinenSign,180f);
            art.Sign("PÁTIO DO BRASIL",portal + new Vector3(0,0,-.084f),.133f,LinenSign);

            if (fatia.Exhausted) { yield return .78f; fatia.BeginFrame(); }
            // A quadra existente acaba em z-65. O pátio (z-60..-48)
            // nunca encosta no limite; a praça e os dois acessos ficam em nível.
            var patio = CostaVerticeRemake.Patio(z);
            Piso("Pátio do Brasil · calçada de pedra", patio, 40f, 10.8f, CostaVerticeRemake.Granito, .024f);
            // Dois espaços menores criam um caminho lateral pela ponta sul
            // da fileira de torres sem levar o pedestre para a rodovia.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float cx = patio.x + lado * 15.2f;
                var canteiro = new Vector3(cx,.22f,patio.z - 2.48f);
                art.Box("Pátio do Brasil · banco jardineira", canteiro,
                    new(4.7f,.44f,1.7f), CostaVerticeRemake.Pedra, true);
                art.BatchDecoration(canteiro + new Vector3(0,.236f,-.26f),
                    new(4.28f,.035f,.89f),Musgo);
                art.BatchDecoration(canteiro + new Vector3(0,.237f,.55f),
                    new(4.25f,.034f,.39f),CostaVerticeRemake.Bronze);
                art.NeonTrim(canteiro + new Vector3(0,-.095f,.86f),
                    new(3.72f,.034f,.028f),CostaVerticeRemake.LuzQuente);
            }
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float pz = patio.z + lado * 4.52f;
                art.BatchDecoration(new(patio.x,.026f,pz),new(36f,.008f,.088f),CostaVerticeRemake.Bronze);
                // Pedra portuguesa geométrica, sem collider, sem material novo por peça.
                for (int faixa = -5; faixa <= 5; faixa++)
                    art.BatchDecoration(new(patio.x + faixa*3.13f,.028f,pz - lado*.33f),
                        new(1.38f,.006f,.21f),CostaVerticeRemake.Pedra);
            }
            var pedestal = new Vector3(patio.x+10f,.40f,patio.z+.66f);
            art.Box("Pátio do Brasil · Marco do Circuito",pedestal,new(1.54f,.80f,1.54f),
                CostaVerticeRemake.Pedra,true);
            var monumento = pedestal + Vector3.up * .40f;
            art.MarcoDeVertice(monumento);
            var placa = pedestal + new Vector3(0,.06f,.787f);
            art.BatchDecoration(placa,new(1.26f,.21f,.06f),CostaVerticeRemake.Estrutura);
            art.Sign("MARCO DO CIRCUITO",placa + Vector3.forward*.034f,.075f,LinenSign,180f);
            yield return 1;

            void Piso(string nome,Vector3 centro,float l,float p,Color cor,float topo)
            {
                // Sem segundo piso físico sobre o asfalto: a superfície
                // da quadra é a mesma do NavMesh existente.
                var piso = art.Box(nome,centro + Vector3.up * (topo*.5f),new(l,topo,p),cor,
                    false,"ExposedPaving",new(l*.42f,p*.42f));
                art.MarkFootFloor(piso,Floor.Stone);
            }
        }
    }

    internal static class CostaVerticeRemake
    {
        internal static readonly Color Pedra = new(.81f,.82f,.76f);
        internal static readonly Color Estrutura = new(.079f,.168f,.221f);
        internal static readonly Color Granito = new(.64f,.67f,.64f);
        internal static readonly Color Bronze = new(.63f,.46f,.232f);
        internal static readonly Color LuzQuente = new(.91f,.74f,.49f);
        internal static readonly Color[] Vidro =
        {
            new(.105f,.317f,.286f), // Vértice: verde-petróleo
            new(.155f,.302f,.47f),  // Prisma: azul das fachadas voltadas ao mar
            new(.383f,.338f,.269f), // Horizonte: vidro fumê, pedra mais clara
        };
        internal static readonly Torre[] Torres =
        {
            // Vértice: base estreita e topo aberto, com contraventamento branco.
            new("TORRE VÉRTICE",-4,11,19,
                new Corpo(3.72f,35.5f,0,0,7.1f,14.3f,.05f,0,10.5f,18.2f,10)),
            // Prisma: dois corpos inclinados e um recuo pronunciado na cobertura.
            new("EDIFÍCIO PRISMA",12,11,15,
                new Corpo(3.72f,18.9f,.02f,0,10.3f,14.3f,.40f,0,9.1f,13f,5),
                new Corpo(18.9f,29.6f,-.93f,.05f,6.1f,10.25f,-1.55f,.18f,5.9f,9.2f,4)),
            // Horizonte: corpo largo baixo, planos horizontais e terraço voltado ao pátio.
            new("EDIFÍCIO HORIZONTE",28,11,17,
                new Corpo(3.72f,16.62f,0,0,10.5f,16.4f,0,0,10.5f,16.4f,4),
                new Corpo(16.62f,22.45f,-.05f,.41f,8f,11.2f,-.27f,.47f,7.6f,10.7f,2))
        };
        internal static Vector3 PortaNorte(float z) => new(4,0,z-21.8f);
        internal static Vector3 PortaSul(float z) => new(4,0,z-52f);
        internal static Vector3 Patio(float z) => new(12,0,z-53.5f);

        internal readonly struct Torre
        {
            internal readonly string Nome;
            internal readonly float X,L,P;
            internal readonly Corpo[] Corpos;
            internal Torre(string nome,float x,float l,float p,params Corpo[] corpos)
            {
                Nome=nome; X=x; L=l; P=p; Corpos=corpos;
            }
            internal Vector3 Centro(float z) => new(X,0,z-37f);
            internal Rect Pegada(float z) => new(X-L*.5f,z-37f-P*.5f,L,P);
        }

        internal readonly struct Corpo
        {
            internal readonly float Y0,Y1,X0,Z0,L0,P0,X1,Z1,L1,P1;
            internal readonly int Pisos;
            internal Corpo(float y0,float y1,float x0,float z0,float l0,float p0,
                float x1,float z1,float l1,float p1,int pisos)
            {
                Y0=y0; Y1=y1; X0=x0; Z0=z0; L0=l0; P0=p0;
                X1=x1; Z1=z1; L1=l1; P1=p1; Pisos=pisos;
            }

            internal Vector3 Fachada(int face,float u,float v,float fora=0)
            {
                float x = X0+(X1-X0)*v, z = Z0+(Z1-Z0)*v, h = Y0+(Y1-Y0)*v;
                float l = (L0+(L1-L0)*v)*.5f, p = (P0+(P1-P0)*v)*.5f;
                return face switch
                {
                    0 => new(x+(2*u-1)*l,h,z-p-fora),
                    1 => new(x+l+fora,h,z+(2*u-1)*p),
                    2 => new(x+(1-2*u)*l,h,z+p+fora),
                    _ => new(x-l-fora,h,z+(1-2*u)*p)
                };
            }

            internal Bounds CaixaInterna()
            {
                float x0=Mathf.Max(X0-L0*.5f,X1-L1*.5f), x1=Mathf.Min(X0+L0*.5f,X1+L1*.5f);
                float z0=Mathf.Max(Z0-P0*.5f,Z1-P1*.5f), z1=Mathf.Min(Z0+P0*.5f,Z1+P1*.5f);
                return new(new((x0+x1)*.5f,(Y0+Y1)*.5f,(z0+z1)*.5f),new(x1-x0,Y1-Y0,z1-z0));
            }
        }

        internal sealed class Placas
        {
            internal readonly List<Vector3> Pontos = new();
            internal readonly List<Vector2> Uvs = new();
            internal readonly List<int> Indices = new();
            internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int p = Pontos.Count;
                Pontos.Add(a); Pontos.Add(b); Pontos.Add(c); Pontos.Add(d);
                Uvs.Add(new(0,0)); Uvs.Add(new(0,1)); Uvs.Add(new(1,1)); Uvs.Add(new(1,0));
                Indices.Add(p); Indices.Add(p+1); Indices.Add(p+2);
                Indices.Add(p); Indices.Add(p+2); Indices.Add(p+3);
            }
        }

        internal static Placas[] Paineis(Corpo corpo,int modelo,bool leve)
        {
            // Três materiais opacos reutilizados nos vidros. A união entre
            // placas alterna cor, sem camada transparente e sem overdraw.
            var partes = new[] {new Placas(),new Placas(),new Placas(),new Placas(),new Placas()};
            int pisos = leve ? (corpo.Pisos+1)/2 : corpo.Pisos;
            int formato = leve ? 3 : 4;
            for (int face = 0; face < 4; face++)
                for (int andar = 0; andar < pisos; andar++)
                {
                    float v0=(float)andar/pisos, v1=(float)(andar+1)/pisos;
                    float beiral=v0+(v1-v0)*(modelo==2 ? .19f : .075f);
                    // Fachadas do Horizonte têm faixas grossas de pedra, as
                    // outras duas apresentam perfis de alumínio mais delgados.
                    Pano(3,face,0,1,v0,beiral);
                    for (int b = 0; b < formato; b++)
                    {
                        float u0=(float)b/formato, u1=(float)(b+1)/formato;
                        float montante=u1-.0125f;
                        // Cada torre tem uma tonalidade dominante, com as duas
                        // vizinhas nas juntas. Conserva os três lotes de vidro.
                        int painel = (face + andar + b) & 3;
                        int cor = (painel & 1) == 0 ? modelo : (modelo + (painel == 1 ? 1 : 2)) % 3;
                        Pano(cor,face,u0,montante,beiral,v1);
                        Pano(3,face,montante,u1,beiral,v1);
                    }
                }
            partes[3].Quad(corpo.Fachada(0,0,1),corpo.Fachada(3,0,1),
                corpo.Fachada(2,0,1),corpo.Fachada(1,0,1));
            if (modelo == 0)
                for (int face = 0; face <= 2; face += 2)
                {
                    // Contraventamento geométrico leve; só nas duas faces
                    // largas. A margem fica toda dentro do contorno inclinado.
                    Trava(face,.45f,.07f,.08f,.97f);
                    Trava(face,.55f,.93f,.08f,.97f);
                }
            return partes;

            void Pano(int cor,int face,float u0,float u1,float v0,float v1) =>
                partes[cor].Quad(corpo.Fachada(face,u0,v0),corpo.Fachada(face,u0,v1),
                    corpo.Fachada(face,u1,v1),corpo.Fachada(face,u1,v0));

            void Trava(int face,float a,float b,float v0,float v1) =>
                partes[4].Quad(corpo.Fachada(face,a-.017f,v0,.029f),corpo.Fachada(face,b-.017f,v1,.029f),
                    corpo.Fachada(face,b+.017f,v1,.029f),corpo.Fachada(face,a+.017f,v0,.029f));
        }
    }

    internal sealed partial class HarborBlockout
    {
        private void ColisaoVertice(string nome,Vector3 centro,Vector3 tamanho)
        {
            var bloco = new GameObject(nome);
            bloco.transform.SetParent(root,false);
            bloco.transform.localPosition=centro;
            var caixa=bloco.AddComponent<BoxCollider>();
            caixa.size=tamanho;
            volumesFixos?.Add(caixa);
        }

        internal void MontarVidroVertice(string nome, Vector3 centro,CostaVerticeRemake.Corpo corpo,
            int modelo,bool leve)
        {
            var paineis = CostaVerticeRemake.Paineis(corpo,modelo,leve);
            var caixa = corpo.CaixaInterna();
            ColisaoVertice(nome+" · corpo sólido",centro+caixa.center,caixa.size);
            for (int i=0;i<paineis.Length;i++)
            {
                var lote=paineis[i];
                if (lote.Indices.Count==0) continue;
                var mesh=new Mesh {name=nome+" · fachada "+i};
                mesh.SetVertices(lote.Pontos);
                mesh.SetUVs(0,lote.Uvs);
                mesh.SetTriangles(lote.Indices,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                models.Add(mesh);
                Color cor = i < 3 ? CostaVerticeRemake.Vidro[i] :
                    i == 4 || modelo == 2 ? CostaVerticeRemake.Pedra : CostaVerticeRemake.Estrutura;
                var material=SolidMaterial(cor,i < 3 ? Finish.Glass : Finish.Standard);
                modulosUrbanos.Add((centro,mesh,Matrix4x4.Translate(centro),material));
            }
        }

        internal void DetalharPortariaVertice(CostaVerticeRemake.Torre torre,Vector3 centro,int modelo)
        {
            // Só decoração e sombra de marquise, sem portas anunciadas como
            // interativas. A galeria central é inteiramente atravessável.
            for (int lado=-1;lado<=1;lado+=2)
            {
                float zs = centro.z + lado*torre.P*.5f;
                BatchDecoration(new(centro.x,1.62f,zs+lado*.029f),new(torre.L-.94f,2.32f,.06f),
                    CostaVerticeRemake.Vidro[modelo],Finish.Glass);
                for(int m=-2;m<=2;m++)
                    BatchDecoration(new(centro.x + 1.83f*m,1.61f,zs+lado*.076f),
                        new(.082f,2.40f,.08f),CostaVerticeRemake.Estrutura);
                BatchDecoration(new(centro.x,2.935f,zs+lado*.292f),
                    new(torre.L-.40f,.13f,.60f),CostaVerticeRemake.Estrutura);
                BatchDecoration(new(centro.x,3.27f,zs+lado*.065f),
                    new(4.4f,.39f,.146f),CostaVerticeRemake.Estrutura);
                Sign(torre.Nome,new(centro.x,3.264f,zs+lado*.142f),.149f,
                    CostaVerticeRemake.Pedra,lado<0 ? 0 : 180);
                NeonTrim(new(centro.x,2.85f,zs+lado*.557f),new(torre.L-.9f,.048f,.047f),
                    CostaVerticeRemake.LuzQuente);
            }
        }

        internal void MarcoDeVertice(Vector3 pos)
        {
            // Escultura estática de três fitas. Uma só malha no lote urbano,
            // fora do eixo livre, apoiada no pedestal sólido.
            var lote=new CostaVerticeRemake.Placas();
            for (int i=-1;i<=1;i++)
            {
                float x=i*.309f;
                var a=new Vector3(x-.10f,-.10f,-.087f);
                var b=new Vector3(x+.58f,1.92f+i*.34f,-.087f);
                var c=b+new Vector3(.30f,.27f,0);
                var d=a+Vector3.right*.23f;
                Vector3 esp=Vector3.forward*.174f;
                lote.Quad(a,b,c,d); lote.Quad(d+esp,c+esp,b+esp,a+esp);
                lote.Quad(a+esp,b+esp,b,a); lote.Quad(d,c,c+esp,d+esp);
                lote.Quad(b,b+esp,c+esp,c);
            }
            var mesh=new Mesh {name="Marco do Circuito · fitas de latão"};
            mesh.SetVertices(lote.Pontos);
            mesh.SetUVs(0,lote.Uvs);
            mesh.SetTriangles(lote.Indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            models.Add(mesh);
            modulosUrbanos.Add((pos,mesh,Matrix4x4.Translate(pos),
                SolidMaterial(CostaVerticeRemake.Bronze, Finish.Standard)));
        }
    }
}
