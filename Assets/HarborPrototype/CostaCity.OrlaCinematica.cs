using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Plano = CostaLivre.CostaPlantaDaOrlaCinematica;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private CostaCenarioDaOrlaCinematica orlaCinematica;

        internal void AtualizarOrlaCinematica(bool ativa, Vector3 vista, Vector3? vista2, float noite, bool limitarLuzes)
        {
            if (!ativa)
            {
                LiberarOrlaCinematica();
                return;
            }

            if (orlaCinematica == null)
            {
                if (Plano.Distancia2(new Vector3(47, 2.6f, 52),vista,vista2) > 148f * 148f)
                    return;
                orlaCinematica = new CostaCenarioDaOrlaCinematica(art,root);
            }
            orlaCinematica.Atualizar(vista,vista2,noite,limitarLuzes);
        }

        internal void LiberarOrlaCinematica()
        {
            if (orlaCinematica == null) return;
            orlaCinematica.Liberar();
            orlaCinematica = null;
        }
    }

    internal sealed partial class HarborBlockout
    {
        internal Material MaterialMineralDaOrlaHd(Color cor) =>
            Surface("Concrete",cor,Vector2.one,CostaPacoteHd.Grupo.Fachada);
        internal Material MaterialMadeiraDaOrlaHd(Color cor) =>
            Surface("CaisMadeira",cor,Vector2.one);
    }

    internal sealed class CostaCenarioDaOrlaCinematica
    {
        private static readonly Color DouradoNoite = new(1f,.68f,.31f);
        private static readonly Color DouradoDia = new(.86f,.74f,.55f);
        private readonly Transform raiz;
        private readonly HarborBlockout art;
        private readonly Plano.Trecho[] trechos;
        private readonly GameObject[] objetos;
        private readonly Mesh[] malhas;
        private readonly Material[] materiais;
        private readonly List<Light> luzes = new(10);
        private int proximoTrecho;
        private float proximoAjuste;
        private readonly int emissao = Shader.PropertyToID("_EmissionColor");

        internal CostaCenarioDaOrlaCinematica(HarborBlockout arte,Transform pai)
        {
            art=arte;
            trechos=Plano.Montar();
            objetos=new GameObject[trechos.Length];
            malhas=new Mesh[trechos.Length];
            raiz=new GameObject("Orla Cinemática · cenário opcional").transform;
            raiz.SetParent(pai,false);

            var lente=new Material(art.MaterialNeon(DouradoDia)){name="Lente âmbar da orla HD"};
            materiais=new[]
            {
                art.MaterialMineralDaOrlaHd(new Color(.88f,.83f,.71f)),
                art.MaterialDeCena(new Color(.61f,.42f,.19f)),
                art.MaterialDeCena(new Color(.11f,.33f,.35f)),
                art.MaterialDeCena(new Color(.66f,.32f,.22f)),
                art.MaterialMadeiraDaOrlaHd(new Color(.72f,.56f,.42f)),
                art.MaterialDeCena(new Color(.16f,.26f,.28f)),
                lente
            };
        }

        internal void Atualizar(Vector3 vista,Vector3? vista2,float noite,bool limitarLuzes)
        {
            // Espalha a montagem do primeiro cenário por quatro quadros.
            if (proximoTrecho < trechos.Length)
            {
                CriarTrecho(proximoTrecho++);
                proximoAjuste=0;
            }
            if (Time.unscaledTime < proximoAjuste) return;
            proximoAjuste=Time.unscaledTime+.20f;

            for (int i=0; i<proximoTrecho; i++)
            {
                bool atual=objetos[i].activeSelf;
                float limite=atual ? Plano.DistanciaDeDetalhe+14f : Plano.DistanciaDeDetalhe;
                bool perto=Plano.Distancia2(trechos[i].Centro,vista,vista2)<=limite*limite;
                if (perto!=atual) objetos[i].SetActive(perto);
            }
            noite=Mathf.Clamp01(noite);
            materiais[(int)Plano.Material.Lente].SetColor(emissao,DouradoNoite*Mathf.Lerp(.025f,2.20f,noite));
            int maisPerto=-1, segundo=-1;
            float max=Plano.DistanciaDaLuz*Plano.DistanciaDaLuz;
            if (!limitarLuzes && noite>.11f)
            {
                maisPerto=MaisPerto(vista,max);
                // Cada metade pode escolher uma lâmpada; no solo só uma
                // acompanha a câmera. Nunca mais de duas, sem sombras.
                if (vista2.HasValue)
                    segundo=MaisPerto(vista2.Value,max);
            }
            for(int i=0; i<luzes.Count; i++)
            {
                var l=luzes[i];
                bool ligada=i==maisPerto || i==segundo;
                if(ligada) l.intensity=2.2f*noite;
                if(l.enabled!=ligada) l.enabled=ligada;
            }
        }

        private int MaisPerto(Vector3 vista,float max)
        {
            int retorno=-1;
            for(int i=0; i<luzes.Count; i++)
            {
                var luz=luzes[i];
                if(!luz.gameObject.activeInHierarchy) continue;
                float d=(luz.transform.position-vista).sqrMagnitude;
                if(d>=max) continue;
                retorno=i;
                max=d;
            }
            return retorno;
        }

        private void CriarTrecho(int indice)
        {
            Plano.Trecho trecho=trechos[indice];
            var go=new GameObject(trecho.Nome);
            go.transform.SetParent(raiz,false);
            go.transform.localPosition=trecho.Centro;
            objetos[indice]=go;
            var lote=new CostaMalhaDaOrlaCinematica(materiais.Length);
            foreach(var peca in trecho.Pecas) lote.Adicionar(peca,trecho.Centro);
            malhas[indice]=lote.Concluir(trecho.Nome);
            go.AddComponent<MeshFilter>().sharedMesh=malhas[indice];
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=materiais;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=true;
            foreach(var placa in trecho.Placas)
            {
                var texto=art.Sign(placa.Texto,raiz.TransformPoint(placa.Centro),placa.Tamanho,
                    new Color(.98f,.91f,.73f),placa.Giro,raised:true);
                if(texto!=null) texto.transform.SetParent(go.transform,true);
            }
            foreach(var pos in trecho.Luzes)
            {
                var no=new GameObject("Lanterna âmbar · sem sombra").transform;
                no.SetParent(go.transform,false);
                no.localPosition=pos-trecho.Centro;
                no.localRotation=Quaternion.Euler(90,0,0);
                var l=no.gameObject.AddComponent<Light>();
                l.enabled=false;
                l.type=LightType.Spot;
                l.range=7.6f;
                l.spotAngle=116;
                l.innerSpotAngle=70;
                l.color=DouradoNoite;
                l.shadows=LightShadows.None;
                l.cullingMask=~CostaItemPreview.Mask;
                luzes.Add(l);
            }
        }

        internal void Liberar()
        {
            raiz.gameObject.SetActive(false);
            Object.Destroy(raiz.gameObject);
            foreach(var malha in malhas)
                if(malha) Object.Destroy(malha);
            Object.Destroy(materiais[(int)Plano.Material.Lente]);
        }
    }

    internal sealed class CostaMalhaDaOrlaCinematica
    {
        private readonly List<Vector3> pontos=new();
        private readonly List<Vector2> uv=new();
        private readonly List<int>[] indices;
        private static readonly Vector2 A=new(0,0), B=new(1,0), C=new(1,1), D=new(0,1);
        internal CostaMalhaDaOrlaCinematica(int materiais)
        {
            indices=new List<int>[materiais];
            for(int i=0;i<materiais;i++) indices[i]=new List<int>();
        }

        private void Plano4(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat)
        {
            int i=pontos.Count;
            pontos.Add(a); pontos.Add(b); pontos.Add(c); pontos.Add(d);
            uv.Add(A); uv.Add(B); uv.Add(C); uv.Add(D);
            var alvo=indices[mat];
            alvo.Add(i); alvo.Add(i+1); alvo.Add(i+2);
            alvo.Add(i); alvo.Add(i+2); alvo.Add(i+3);
        }

        private void Plano3(Vector3 a,Vector3 b,Vector3 c,Vector2 uvB,Vector2 uvC,int mat)
        {
            int i=pontos.Count;
            pontos.Add(a); pontos.Add(b); pontos.Add(c);
            uv.Add(new(.5f,.5f)); uv.Add(uvB); uv.Add(uvC);
            var alvo=indices[mat];
            alvo.Add(i); alvo.Add(i+1); alvo.Add(i+2);
        }

        internal void Adicionar(Plano.Peca p,Vector3 origine)
        {
            Vector3 centro=p.Centro-origine;
            Vector3 h=p.Medida*.5f;
            Quaternion q=Quaternion.Euler(0,p.Giro,0);
            int mat=(int)p.Superficie;
            Vector3 Local(float x,float y,float z) => centro+q*new Vector3(x*h.x,y*h.y,z*h.z);

            if(p.Forma==Plano.Perfil.Caixa)
            {
                var a=Local(-1,-1,-1); var b=Local(1,-1,-1);
                var c=Local(1,1,-1); var d=Local(-1,1,-1);
                var e=Local(-1,-1,1); var f=Local(1,-1,1);
                var g=Local(1,1,1); var j=Local(-1,1,1);
                Plano4(b,a,d,c,mat); Plano4(e,f,g,j,mat);
                Plano4(a,e,j,d,mat); Plano4(f,b,c,g,mat);
                Plano4(a,b,f,e,mat); Plano4(d,j,g,c,mat);
                return;
            }
            int n=p.Forma==Plano.Perfil.Octogono ? 8 : 12;
            for(int i=0;i<n;i++)
            {
                float u=i*2f*Mathf.PI/n, v=(i+1)*2f*Mathf.PI/n;
                float x0=Mathf.Cos(u), z0=Mathf.Sin(u), x1=Mathf.Cos(v), z1=Mathf.Sin(v);
                var p0=Local(x0,-1,z0); var p1=Local(x0,1,z0);
                var p2=Local(x1,1,z1); var p3=Local(x1,-1,z1);
                Plano4(p0,p1,p2,p3,mat);
                Vector2 rad0=new(.5f+.5f*x0,.5f+.5f*z0);
                Vector2 rad1=new(.5f+.5f*x1,.5f+.5f*z1);
                Plano3(Local(0,1,0),p2,p1,rad1,rad0,mat);
                Plano3(Local(0,-1,0),p0,p3,rad0,rad1,mat);
            }
        }

        internal void AdicionarTelhadoGable(Plano.Peca p,Vector3 origem)
        {
            // Duas águas e empenas triangulares: é volume, não uma textura de telha.
            Vector3 centro=p.Centro-origem;
            Vector3 h=p.Medida*.5f;
            Vector3 V(float x,float y,float z)=>centro+new Vector3(x*h.x,y*h.y,z*h.z);
            var a=V(-1,-1,-1);var b=V(1,-1,-1);var c=V(0,1,-1);
            var d=V(-1,-1,1);var e=V(1,-1,1);var f=V(0,1,1);
            int m=(int)p.Superficie;
            Plano3(c,b,a,B,A,m); Plano3(f,d,e,A,B,m);
            Plano4(a,d,f,c,m); Plano4(e,b,c,f,m); Plano4(a,b,e,d,m);
        }

        internal Mesh Concluir(string nome)
        {
            var malha=new Mesh {name=nome,subMeshCount=indices.Length};
            malha.SetVertices(pontos);
            malha.SetUVs(0,uv);
            for(int i=0;i<indices.Length;i++)
                malha.SetTriangles(indices[i],i,false);
            malha.RecalculateNormals();
            malha.RecalculateTangents();
            malha.RecalculateBounds();
            malha.UploadMeshData(true);
            return malha;
        }
    }
}
