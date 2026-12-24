using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Cubos analíticos pré-filtrados por rugosidade. Nenhuma Camera,
    // RenderTexture, cópia de framebuffer ou fila de RenderProbe aqui.
    internal sealed class CostaReflexosEspeciais
    {
        internal const int Mapas=4, Faces=6, Mips=6, Lado=32, BytesPorFace=5460;
        private const int CostaMotors=0, Oficina=1, Vertice=2, Estudio=3;
        private readonly Cubemap[] mapas=new Cubemap[Mapas];
        private readonly ReflectionProbe[] zonas=new ReflectionProbe[Mapas];
        private readonly int[] brilho = { -1,-1,-1,-1 };
        private bool tentou;
        private byte[] dadosValidados;
        private int mapasCriados;
        private float proximaCor;

        internal static bool Valido(byte[] bytes) =>
            CostaDadosDeLuzAssada.Valido(bytes,4+Mapas*Faces*BytesPorFace,0x32524c43,0xfc2f9943u);
        internal static int Inicio(int mapa,int face,int mip) =>
            4+(mapa*Faces+face)*BytesPorFace+4*(Lado*Lado-((Lado*Lado)>>(2*mip)))*4/3;

        internal void AtualizarMundo(Transform raiz,bool permitido,Vector3 olho,Vector3? olho2,float noite,float nuvens)
        {
            if(!permitido)
            {
                DesligarMundo();
                return;
            }
            if(Time.unscaledTime<proximaCor)return;
            proximaCor=Time.unscaledTime+.25f;
            Vector3 sala=CostaDealership.SantaLuzShowroom+new Vector3(0,1.59f,.19f);
            Vector3 oficina=CostaBuildTuning.CityWorkshop+new Vector3(-2.5f,2.21f,-.44f);
            float z=CostaCity.Districts[1].Center;
            Vector3 escritorio=new(12f,4.4f,z+4.4f);
            CriarSePerto(CostaMotors,sala,new(6.24f,3.36f,4.18f),.88f,7,43f,interior:true);
            CriarSePerto(Oficina,oficina,new(12.54f,5.44f,8.78f),1.2f,6,51f,interior:true);
            // Inclui Costa Motors de Vértice e o Pátio do Brasil. O perímetro
            // misturado devolve aos cubos de rua/orla quanto mais se afasta.
            CriarSePerto(Vertice,escritorio,new(61f,35f,135f),11f,4,112f,interior:false);

            void CriarSePerto(int i,Vector3 p,Vector3 volume,float mistura,int peso,float r,bool interior)
            {
                float d=CostaPlantaDaOrlaCinematica.Distancia2(p,olho,olho2);
                // Uma faixa de saída discreta evita alternar sondas no
                // mesmo limite com pequenos movimentos da câmera.
                float limite=zonas[i] && zonas[i].enabled ? r+3f : r;
                if(d>limite*limite)
                {
                    if(zonas[i] && zonas[i].enabled)zonas[i].enabled=false;
                    return;
                }
                if(!zonas[i] && !Montar(raiz,i,p,volume,mistura,peso))return;
                var sonda=zonas[i];
                if(!sonda.enabled)sonda.enabled=true;
                int quanta=Mathf.RoundToInt(48f*CostaLuzDetalhe.IntensidadeDoReflexo(noite,nuvens,interior,false));
                if(quanta==brilho[i])return;
                sonda.intensity=quanta/48f;
                brilho[i]=quanta;
            }
        }

        internal void ConfigurarEstudio(Transform raiz,Vector3 centro,bool ligado)
        {
            if(!ligado)
            {
                if(zonas[Estudio])zonas[Estudio].enabled=false;
                return;
            }
            if(!zonas[Estudio] && !Montar(raiz,Estudio,centro+Vector3.up,new(13f,6f,13f),1.12f,8))return;
            zonas[Estudio].intensity=.93f;
            zonas[Estudio].enabled=true;
        }

        private bool Montar(Transform raiz,int i,Vector3 p,Vector3 volume,float mistura,int peso)
        {
            if(!mapas[i] && !MontarCubo(i))return false;
            var no=new GameObject("Costa · cubo pré-calculado "+i);
            no.SetActive(false);
            no.transform.SetParent(raiz,false);
            no.transform.localPosition=p;
            var sonda=no.AddComponent<ReflectionProbe>();
            zonas[i]=sonda;
            sonda.mode=ReflectionProbeMode.Custom;
            sonda.customBakedTexture=mapas[i];
            sonda.boxProjection=true;
            sonda.size=volume;
            sonda.blendDistance=mistura;
            sonda.importance=peso;
            sonda.enabled=false;
            no.SetActive(true);
            return true;
        }

        private bool MontarCubo(int i)
        {
            if(mapas[i])return true;
            try
            {
                if(!tentou)
                {
                    tentou=true;
                    if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null || SystemInfo.maxCubemapSize<Lado ||
                        !SystemInfo.SupportsTextureFormat(TextureFormat.RGBA32))return false;
                    byte[] dados=CostaDadosDeLuzAssada.Ler("CostaReflexosEspeciais");
                    if(!Valido(dados))return false;
                    dadosValidados=dados;
                }
                if(dadosValidados==null)return false;
                // Só o ambiente pedido é enviado à GPU. Visitar a oficina
                // não precisa criar o estúdio e os demais bairros no mesmo quadro.
                var cubo=new Cubemap(Lado,TextureFormat.RGBA32,true){filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                mapas[i]=cubo;
                for(int face=0;face<Faces;face++)
                    for(int mip=0;mip<Mips;mip++)
                        cubo.SetPixelData(dadosValidados,mip,(CubemapFace)face,Inicio(i,face,mip));
                cubo.Apply(false,true);
                if(++mapasCriados==Mapas) dadosValidados=null;
                return true;
            }
            catch(System.Exception erro)
            {
                Liberar();
                tentou=true;
                Debug.LogWarning("Costa: cubos locais extras indisponíveis ("+erro.GetType().Name+").");
                return false;
            }
        }

        private void DesligarMundo()
        {
            for(int i=0;i<Estudio;i++)
                if(zonas[i] && zonas[i].enabled)zonas[i].enabled=false;
            proximaCor=0;
        }

        internal void Liberar()
        {
            for(int i=0;i<Mapas;i++)
            {
                if(zonas[i]){ zonas[i].enabled=false;Object.Destroy(zonas[i].gameObject); }
                if(mapas[i])Object.Destroy(mapas[i]);
                zonas[i]=null;
                mapas[i]=null;
                brilho[i]=-1;
            }
            tentou=false;
            dadosValidados=null;
            mapasCriados=0;
            proximaCor=0;
        }
    }
}
