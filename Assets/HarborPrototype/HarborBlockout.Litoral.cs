using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        internal enum PerfilLitoral { Reto, Afunilado, Copa, Tenda, SaiaTenda }

        // Volume de revolução, base em y=0, raio unitário. Tampas e gomos
        // independentes: os vincos continuam legíveis com luz rasante.
        private readonly Mesh[] perfisLitoraneos = new Mesh[5];

        internal static Mesh CriarPerfilLitoral(PerfilLitoral perfil)
        {
            const int lados = 10;
            float raio = perfil switch
            {
                PerfilLitoral.Afunilado => .66f,
                PerfilLitoral.Copa => 1.44f,
                PerfilLitoral.Tenda => .14f,
                _ => 1f
            };
            Vector3[] vertices = new Vector3[lados * 10];
            int[] indices = new int[lados * 12];
            Vector3 Raio(int i)
            {
                float t = i % lados * (2f * Mathf.PI / lados);
                return new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t));
            }
            for (int i = 0; i < lados; i++)
            {
                int j = i * 10, k = i * 12;
                Vector3 a = Raio(i), b = Raio(i + 1);
                // A bainha usa a mesma malha de 10 gomos e o mesmo lote.
                // Cantos compartilhados, topo nivelado com a lona.
                bool saia = perfil == PerfilLitoral.SaiaTenda;
                Vector3 baixoA = a + Vector3.up * (saia && (i & 1) != 0 ? .40f : 0f);
                Vector3 baixoB = b + Vector3.up * (saia && (i & 1) == 0 ? .40f : 0f);
                vertices[j] = vertices[j+5] = baixoA;
                vertices[j+1] = vertices[j+9] = a * raio + Vector3.up;
                vertices[j+2] = vertices[j+8] = b * raio + Vector3.up;
                vertices[j+3] = vertices[j+6] = baixoB;
                vertices[j+4] = saia ? Vector3.up * .20f : Vector3.zero;
                vertices[j+7] = Vector3.up;
                indices[k] = j; indices[k+1] = j+1; indices[k+2] = j+2;
                indices[k+3] = j; indices[k+4] = j+2; indices[k+5] = j+3;
                for (int m = 0; m < 6; m++) indices[k+6+m] = j+4+m;
            }
            var forma = new Mesh { name = "Costa · " + perfil, vertices = vertices, triangles = indices };
            forma.RecalculateNormals();
            return forma;
        }

        private Mesh chapaFrisadaDaMare;
        // Mesma área e altura máxima da antiga laje. O volume da chapa tem
        // cumeeiras alternadas, com uma única malha por todas as casas de zinco.
        internal void ChapaFrisadaDaMare(Vector3 centro,Vector3 tamanho,Color cor)
        {
            if(chapaFrisadaDaMare==null)
            {
                const int segmentos=8;
                var vertices=new System.Collections.Generic.List<Vector3>(108);
                var indices=new System.Collections.Generic.List<int>(162);
                var uv=new System.Collections.Generic.List<Vector2>(108);
                void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
                {
                    int k=vertices.Count;
                    vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                    uv.Add(new Vector2(a.x+.5f,a.z+.5f));uv.Add(new Vector2(b.x+.5f,b.z+.5f));
                    uv.Add(new Vector2(c.x+.5f,c.z+.5f));uv.Add(new Vector2(d.x+.5f,d.z+.5f));
                    indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                    indices.Add(k);indices.Add(k+2);indices.Add(k+3);
                }
                for(int i=0;i<segmentos;i++)
                {
                    float a=(float)i/segmentos-.5f,b=(float)(i+1)/segmentos-.5f;
                    float ya=(i&1)==0?.50f:.11f,yb=(i&1)==0?.11f:.50f;
                    Face(new(a,ya,-.5f),new(a,ya,.5f),new(b,yb,.5f),new(b,yb,-.5f));
                    Face(new(a,-.5f,-.5f),new(a,ya,-.5f),new(b,yb,-.5f),new(b,-.5f,-.5f));
                    Face(new(a,-.5f,.5f),new(b,-.5f,.5f),new(b,yb,.5f),new(a,ya,.5f));
                }
                // O fundo era oito quads coplanares com a mesma normal e
                // UV linear. Um único quad cobre o mesmo domínio: 14 triângulos
                // e 28 vértices a menos por telhado, até visto por baixo.
                Face(new(-.5f,-.5f,-.5f),new(.5f,-.5f,-.5f),new(.5f,-.5f,.5f),new(-.5f,-.5f,.5f));
                Face(new(-.5f,-.5f,-.5f),new(-.5f,-.5f,.5f),new(-.5f,.5f,.5f),new(-.5f,.5f,-.5f));
                Face(new(.5f,-.5f,-.5f),new(.5f,.5f,-.5f),new(.5f,.5f,.5f),new(.5f,-.5f,.5f));
                chapaFrisadaDaMare=new Mesh{name="Maré · chapa de zinco frisada"};
                chapaFrisadaDaMare.SetVertices(vertices);chapaFrisadaDaMare.SetUVs(0,uv);
                chapaFrisadaDaMare.SetTriangles(indices,0);
                chapaFrisadaDaMare.RecalculateNormals();chapaFrisadaDaMare.RecalculateBounds();
                models.Add(chapaFrisadaDaMare);
            }
            var material=SolidMaterial(cor,Finish.Standard);
            if(decorationFinished)MeshDaCidade("Zinco frisado",chapaFrisadaDaMare,centro,tamanho,Quaternion.identity,material,false);
            else modulosUrbanos.Add((centro,chapaFrisadaDaMare,Matrix4x4.TRS(centro,Quaternion.identity,tamanho),material));
        }

        private Mesh frutaDaFeira;
        // Silhueta facetada de fruta apenas no fallback do ateliê. Compartilha
        // uma forma de 18 vértices, não acrescenta colisores ou textura.
        internal void FrutaDaFeira(Vector3 centro,Vector3 tamanho,Color cor)
        {
            if(frutaDaFeira==null)
            {
                const int lados=8;
                var v=new Vector3[2*lados+2];
                var n=new Vector3[v.Length];
                var uv=new Vector2[v.Length];
                var t=new int[lados*12];
                for(int j=0;j<2;j++)
                    for(int i=0;i<lados;i++)
                    {
                        float angulo=i*(2f*Mathf.PI/lados);
                        int k=i+j*lados;
                        v[k]=new Vector3(Mathf.Cos(angulo)*.44f,j==0?-.22f:.22f,Mathf.Sin(angulo)*.44f);
                        n[k]=v[k].normalized;
                        uv[k]=new Vector2((float)i/lados,j==0?.25f:.75f);
                    }
                v[16]=Vector3.down*.5f;v[17]=Vector3.up*.5f;
                n[16]=Vector3.down;n[17]=Vector3.up;
                uv[16]=new Vector2(.5f,0);uv[17]=new Vector2(.5f,1);
                for(int i=0;i<lados;i++)
                {
                    int a=i,b=(i+1)%lados,c=a+lados,d=b+lados,k=i*12;
                    t[k]=16;t[k+1]=a;t[k+2]=b;
                    t[k+3]=a;t[k+4]=c;t[k+5]=d;
                    t[k+6]=a;t[k+7]=d;t[k+8]=b;
                    t[k+9]=17;t[k+10]=d;t[k+11]=c;
                }
                frutaDaFeira=new Mesh{name="Feira · fruta",vertices=v,normals=n,uv=uv,triangles=t};
                frutaDaFeira.RecalculateBounds();
                models.Add(frutaDaFeira);
            }
            var material=SolidMaterial(cor,Finish.Standard);
            if(decorationFinished)MeshDaCidade("Fruta da feira",frutaDaFeira,centro,tamanho,Quaternion.identity,material,false);
            else modulosUrbanos.Add((centro,frutaDaFeira,Matrix4x4.TRS(centro,Quaternion.identity,tamanho),material));
        }

        private Mesh esmalteDaOrla;
        private Texture2D texturaDaPiscina;
        private Material materialDaPiscina;
        internal void LaminaDePiscina(Vector3 ponto,Vector3 dimensoes,Color cor)
        {
            if(materialDaPiscina==null)
            {
                const int lado=64;
                texturaDaPiscina=new Texture2D(lado,lado,TextureFormat.RGBA32,true,false)
                {
                    name="Nácar · ondulações na piscina",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear
                };
                var pixels=texturaDaPiscina.GetPixelData<Color32>(0).AsSpan();
                for(int y=0;y<lado;y++)
                for(int x=0;x<lado;x++)
                {
                    float brilho=CostaClimaVisual.CausticaDaPiscina((x+.5f)/lado,(y+.5f)/lado);
                    byte c=(byte)Mathf.RoundToInt(brilho*255f);
                    pixels[y*lado+x]=new Color32(c,(byte)Mathf.Min(255,c+5),(byte)Mathf.Min(255,c+12),255);
                }
                texturaDaPiscina.Apply(true,true);
                materialDaPiscina=NovaSuperficie(SolidMaterial(cor,Finish.Glass));
                materialDaPiscina.name="Nácar · água ornamental";
                if(materialDaPiscina.HasProperty("_BaseMap")||materialDaPiscina.HasProperty("_MainTex"))
                {
                    materialDaPiscina.mainTexture=texturaDaPiscina;
                    materialDaPiscina.mainTextureScale=new Vector2(4f,2f);
                }
            }
            if(decorationFinished)CriarDetalheTardio(ponto,dimensoes,materialDaPiscina,UnityEngine.Rendering.ReflectionProbeUsage.BlendProbesAndSkybox);
            else cubeDetails.Add((ponto,dimensoes,materialDaPiscina,UnityEngine.Rendering.ReflectionProbeUsage.BlendProbesAndSkybox,false));
        }

        private void LiberarLaminaDePiscina()
        {
            Object.Destroy(materialDaPiscina);
            Object.Destroy(texturaDaPiscina);
            materialDaPiscina=null;
            texturaDaPiscina=null;
        }

        // Um mesmo par de linhas recortadas para os dois frisos. Conserva
        // a célula e o material dos antigos traços verticais da placa.
        internal void FrisoDeEsmalteDaOrla(Vector3 centro, Color cor)
        {
            if (esmalteDaOrla == null)
            {
                esmalteDaOrla = DesenharEsmalteDaOrla();
                models.Add(esmalteDaOrla);
            }
            modulosUrbanos.Add((centro, esmalteDaOrla,
                Matrix4x4.TRS(centro, Quaternion.Euler(0,90,0), Vector3.one),
                SolidMaterial(cor, Finish.Standard)));
        }

        private static Mesh DesenharEsmalteDaOrla()
        {
            const int segmentos = 8, linha = (segmentos + 1) * 2;
            var pontos = new Vector3[2 * linha];
            var indices = new int[2 * segmentos * 6];
            for (int onda = 0; onda < 2; onda++)
                for (int i = 0; i <= segmentos; i++)
                {
                    float u = (float)i / segmentos;
                    float x = (u - .5f) * .88f, y = Mathf.Sin(u * 2 * Mathf.PI) * .065f + (onda - .5f) * .145f;
                    int a = onda * linha + i * 2;
                    pontos[a] = new(x, y - .024f, 0);
                    pontos[a + 1] = new(x, y + .024f, 0);
                    if (i == segmentos) continue;
                    int b = (onda * segmentos + i) * 6;
                    indices[b] = a; indices[b+1] = a+1; indices[b+2] = a+2;
                    indices[b+3] = a+2; indices[b+4] = a+1; indices[b+5] = a+3;
                }
            var malha = new Mesh { name = "Orla de Calado · esmalte ondulado", vertices = pontos, triangles = indices };
            malha.RecalculateNormals();
            malha.RecalculateBounds();
            return malha;
        }

        // Construção anterior a FinishDecoration: mesmo lote por célula e
        // descarte da cidade. Nenhum GameObject de decoração por gomo ou ripa.
        internal void FusteLitoral(Vector3 baseDoPilar, float raio, float altura, Color cor,
            PerfilLitoral perfil = PerfilLitoral.Reto)
        {
            ref Mesh forma = ref perfisLitoraneos[(int)perfil];
            if (forma == null)
            {
                forma = CriarPerfilLitoral(perfil);
                models.Add(forma);
            }
            modulosUrbanos.Add((baseDoPilar, forma, Matrix4x4.TRS(baseDoPilar, Quaternion.identity,
                new Vector3(raio, altura, raio)), SolidMaterial(cor, Finish.Standard)));
        }

        internal void DiscoDoSupino(Vector3 centro,float raio,float espessura,Color cor)
        {
            ref Mesh forma=ref perfisLitoraneos[(int)PerfilLitoral.Reto];
            if(forma==null){forma=CriarPerfilLitoral(PerfilLitoral.Reto);models.Add(forma);}
            var giro=Quaternion.Euler(0,0,-90);
            var inicio=centro-Vector3.right*(espessura*.5f);
            var escala=new Vector3(raio,espessura,raio);
            var material=SolidMaterial(cor,Finish.Metal);
            if(decorationFinished)MeshDaCidade("Anilha do supino",forma,inicio,escala,giro,material,false);
            else modulosUrbanos.Add((inicio,forma,Matrix4x4.TRS(inicio,giro,escala),material));
        }

        internal void TravessaLitoral(Vector3 inicio, Vector3 fim, float largura, float espessura, Color cor)
        {
            var eixo = fim - inicio;
            if (eixo.sqrMagnitude < .00001f) return;
            var meio = (fim + inicio) * .5f;
            var cima = eixo.x * eixo.x + eixo.z * eixo.z < .00001f ? Vector3.right : Vector3.up;
            modulosUrbanos.Add((meio, cubeMesh, Matrix4x4.TRS(meio, Quaternion.LookRotation(eixo, cima),
                new Vector3(largura, espessura, eixo.magnitude)), SolidMaterial(cor, Finish.Standard)));
        }
    }
}
