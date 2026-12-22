using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal static class CostaDadosDeLuzAssada
    {
        internal static byte[] Ler(string recurso)
        {
            var fonte=Resources.Load<TextAsset>("Harbor/"+recurso);
            if (!fonte) return null;
            try { return fonte.bytes; }
            finally { Resources.UnloadAsset(fonte); }
        }

        internal static bool Valido(byte[] bytes,int tamanho,uint identidade,uint assinatura)
        {
            if (bytes==null || bytes.Length!=tamanho || bytes.Length<4) return false;
            uint marca=(uint)bytes[0] | (uint)bytes[1]<<8 | (uint)bytes[2]<<16 | (uint)bytes[3]<<24;
            if (marca!=identidade) return false;
            uint codigo=2166136261u;
            foreach(byte valor in bytes)codigo=unchecked((codigo^valor)*16777619u);
            return codigo==assinatura;
        }
    }

    // Dois volumes térreos que não usam o rebote escalar dos andares altos.
    // Cinco superfícies, RGB linear assado; nenhum novo emissor em tempo real.
    internal sealed class CostaRebotesDaConcessionaria
    {
        internal const int Lado=32, N=5, Bytes=4*Lado*Lado;
        private static readonly int Ganho=Shader.PropertyToID("_CostaGanho");
        private readonly Material[] materiais=new Material[N];
        private readonly Texture2D[] texturas=new Texture2D[N];
        private readonly MeshFilter[] superficies=new MeshFilter[N];
        private readonly GameObject[] celulas=new GameObject[2];
        private readonly int[] ultimoGanho={-1,-1};
        private bool tentou,pronto;
        private float proxima;

        internal static bool Valido(byte[] d) => CostaDadosDeLuzAssada.Valido(d,4+N*Bytes,0x31424c43,0xee7c7059u);

        internal void Atualizar(Transform raiz,bool permitido,Vector3 olho,Vector3? olho2,float noite,float nuvens)
        {
            if(!permitido)
            {
                if(pronto)Liberar();
                return;
            }

            if(pronto && Time.unscaledTime<proxima)return;
            float d0=Distancia(CostaDealership.SantaLuzShowroom,olho,olho2);
            float d1=Distancia(CostaBuildTuning.CityWorkshop+new Vector3(-2.5f,0,-.8f),olho,olho2);
            if(!pronto)
            {
                if(tentou || Mathf.Min(d0,d1)>38f*38f)return;
                tentou=true;
                try
                {
                    var shader=Resources.Load<Shader>("Harbor/CostaRebotesAssados");
                    var bytes=CostaDadosDeLuzAssada.Ler("CostaRebotesLocais");
                    if(shader && shader.isSupported && Valido(bytes))
                    {
                        Montar(raiz,shader,bytes);
                        pronto=true;
                    }
                }
                catch(System.Exception erro)
                {
                    Liberar();
                    tentou=true;
                    Debug.LogWarning("Costa: rebote assado local indisponível ("+erro.GetType().Name+").");
                }
                if(!pronto)return;
            }
            if(Time.unscaledTime<proxima)return;
            proxima=Time.unscaledTime+.17f;
            int faixa=Mathf.RoundToInt(Mathf.Lerp(.78f,1.07f,noite)*(1f-.17f*nuvens)*48f);
            AplicarCelula(0,d0,faixa);
            AplicarCelula(1,d1,faixa);
        }

        private static float Distancia(Vector3 ponto,Vector3 olho,Vector3? outro)
        {
            float d=(ponto-olho).sqrMagnitude;
            return outro.HasValue ? Mathf.Min(d,(ponto-outro.Value).sqrMagnitude) : d;
        }
        private void AplicarCelula(int id,float distancia,int intensidade)
        {
            GameObject sala=celulas[id];
            float r=sala.activeSelf ? 38f : 33f;
            bool perto=distancia<=r*r;
            if(sala.activeSelf!=perto)sala.SetActive(perto);
            if(!perto || ultimoGanho[id]==intensidade)return;
            ultimoGanho[id]=intensidade;
            for(int i=id==0 ? 0:2;i<(id==0 ? 2:N);i++)
                materiais[i].SetFloat(Ganho,intensidade/48f);
        }

        private void Montar(Transform raiz,Shader shader,byte[] bytes)
        {
            for(int i=0;i<2;i++)
            {
                var no=new GameObject(i==0 ? "Costa Motors · resposta RGB pré-calculada" :
                    "Oficina Costeira · resposta RGB pré-calculada");
                no.transform.SetParent(raiz,false);
                no.transform.localPosition=i==0 ? CostaDealership.SantaLuzShowroom : CostaBuildTuning.CityWorkshop;
                no.SetActive(false);
                celulas[i]=no;
            }
            // Coordenadas relativas compartilhadas com o gerador offline:
            // UV U→eixo+U, V→eixo+V; U × V aponta para a área que recebe.
            Quad(0,0,new(0,.164f,0),new(6.35f,0,0),new(0,0,-4.55f));
            Quad(0,1,new(0,3.035f,.2f),new(6.14f,0,0),new(0,0,4.12f));
            Quad(1,2,new(-2.5f,.064f,-.8f),new(11.46f,0,0),new(0,0,-7.56f));
            Quad(1,3,new(.375f,.064f,3.8f),new(5.71f,0,0),new(0,0,-1.56f));
            Quad(1,4,new(-7.769f,2.26f,-.8f),new(0,0,7.54f),new(0,-4.44f,0));

            void Quad(int grupo,int i,Vector3 p,Vector3 u,Vector3 v)
            {
                var texture=new Texture2D(Lado,Lado,TextureFormat.RGBA32,false,true)
                    { filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name="Irradiância Costa "+i };
                texturas[i]=texture;
                texture.SetPixelData(bytes,0,4+i*Bytes);
                texture.Apply(false,true);
                var material=new Material(shader){name="Costa · rebote "+i};
                materiais[i]=material;
                material.SetTexture("_Resposta",texture);
                var no=new GameObject("Superfície de rebote "+i);
                no.transform.SetParent(celulas[grupo].transform,false);
                var filtro=no.AddComponent<MeshFilter>();
                superficies[i]=filtro;
                u*=.5f;v*=.5f;
                var malha=new Mesh
                {
                    name="Costa · receptor "+i, vertices=new[]{p-u-v,p+u-v,p+u+v,p-u+v},
                    uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)},
                    triangles=new[]{0,1,2,0,2,3}
                };
                filtro.sharedMesh=malha;
                malha.UploadMeshData(true);
                var render=no.AddComponent<MeshRenderer>();
                render.sharedMaterial=material;
                render.shadowCastingMode=ShadowCastingMode.Off;
                render.receiveShadows=false;
                render.lightProbeUsage=LightProbeUsage.Off;
                render.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
        }

        internal void Liberar()
        {
            foreach(var filtro in superficies) if(filtro) Object.Destroy(filtro.sharedMesh);
            foreach(var material in materiais) if(material) Object.Destroy(material);
            foreach(var textura in texturas) if(textura) Object.Destroy(textura);
            for(int i=0;i<2;i++)
            {
                if(celulas[i])
                {
                    celulas[i].SetActive(false);
                    Object.Destroy(celulas[i]);
                    celulas[i]=null;
                }
                ultimoGanho[i]=-1;
            }
            System.Array.Clear(superficies,0,superficies.Length);
            System.Array.Clear(materiais,0,materiais.Length);
            System.Array.Clear(texturas,0,texturas.Length);
            proxima=0;
            pronto=tentou=false;
        }
    }
}
