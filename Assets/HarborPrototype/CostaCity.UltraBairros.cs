using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Planta = CostaLivre.CostaPlantaBairrosUltra;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private CostaBairrosUltra bairrosUltra;

        private static Planta.Lote[] PrepararBairrosUltra(float vertice)
        {
            var lotes=new Planta.Lote[8];
            // Mesmas cotas da rotina base: o detalhe segue o que já existe.
            for (int nivel=0; nivel<3; nivel++)
            {
                float z=-33f-nivel*9f-7.18f;
                float y=TerracosDoMorro[nivel+1];
                var t=new Planta.Lote("Morro da Maré · fachadas em degraus "+(nivel+1),new(-96,y,z));
                for(int i=0; i<EixosDasCasasDoMorro.Length; i++)
                    Planta.Casa(t,new(EixosDasCasasDoMorro[i],y,z),nivel*8+i);
                lotes[nivel]=t;
            }
            var casasBaixas=new Planta.Lote("Morro da Maré · casario baixo",new(-96,0,-17));
            for(int lado=-1; lado<=1; lado+=2)
                for(int i=0; i<3; i++)
                    Planta.Casa(casasBaixas,new((lado<0 ? -131f : -60f)+(i==1 ? lado*1.15f : 0),0,-8.4f-i*8.6f),
                        (lado<0 ? 24 : 27)+i);
            lotes[3]=casasBaixas;
            lotes[4]=Planta.Loja();
            lotes[5]=Planta.Torres(vertice);
            lotes[6]=Planta.Galeria(vertice);
            lotes[7]=Planta.Garagem(vertice);
            // O pátio pertence ao mesmo campus, mas é construído separado
            // para manter a liberação das colisões independente dos interiores.
            var todos=new Planta.Lote[lotes.Length+1];
            System.Array.Copy(lotes,todos,lotes.Length);
            todos[lotes.Length]=Planta.Passagem(vertice);
            return todos;
        }

        internal void AtualizarBairrosUltra(bool ativo,bool compartilhado,Vector3 vista,Vector3? segunda,
            Vector3? pessoa,Vector3? pessoa2,float noite,bool limitarLuzes)
        {
            if(!ativo)
            {
                LiberarBairrosUltra();
                return;
            }
            if(bairrosUltra==null)
            {
                float vertice=Districts[1].Center;
                if(CostaPlantaDaOrlaCinematica.Distancia2(Planta.EixoMorro,vista,segunda)>155f*155f &&
                    CostaPlantaDaOrlaCinematica.Distancia2(Planta.EixoVertice(vertice),vista,segunda)>155f*155f)
                    return;
                bairrosUltra=new CostaBairrosUltra(art,root,PrepararBairrosUltra(vertice));
            }
            bairrosUltra.Atualizar(compartilhado,vista,segunda,pessoa,pessoa2,noite,limitarLuzes);
        }

        internal void LiberarBairrosUltra()
        {
            bairrosUltra?.Liberar();
            bairrosUltra=null;
        }
    }

    internal sealed partial class HarborBlockout
    {
        internal Material ConcretoDosBairrosUltra() => Surface("Concrete",
            new Color(.86f,.83f,.73f),Vector2.one);
        internal Material TijoloDosBairrosUltra() => Surface("TijoloDaOrla",
            new Color(.91f,.73f,.62f),Vector2.one);
        internal Material AcoDosBairrosUltra() => Surface("Steel",
            new Color(.52f,.58f,.60f),Vector2.one);
        internal Material MadeiraDosBairrosUltra() => Surface("CaisMadeira",
            new Color(.71f,.56f,.38f),Vector2.one);
    }

    internal sealed class CostaBairrosUltra
    {
        private readonly Transform raiz;
        private readonly HarborBlockout art;
        private readonly Planta.Lote[] plantas;
        private readonly GameObject[] objetos;
        private readonly Mesh[] malhas;
        private readonly Light[] luzes;
        private readonly Material[] materiais;
        private readonly Material lampada;
        private float proximoTick;
        private bool estavaEmRede;

        internal CostaBairrosUltra(HarborBlockout arte,Transform pai,Planta.Lote[] planta)
        {
            art=arte; plantas=planta;
            objetos=new GameObject[plantas.Length];malhas=new Mesh[plantas.Length];luzes=new Light[plantas.Length];
            raiz=new GameObject("Bairros Ultra · conteúdo opcional").transform;
            raiz.SetParent(pai,false);
            var quente=new Color(1f,.71f,.38f);
            lampada=new Material(art.MaterialNeon(quente)){name="Iluminação discreta · bairros Ultra"};
            materiais=new[]
            {
                art.ConcretoDosBairrosUltra(),
                art.TijoloDosBairrosUltra(),
                art.MaterialDeCena(new Color(.18f,.44f,.40f)),
                art.MaterialDeCena(new Color(.11f,.28f,.40f)),
                art.MaterialDeCena(new Color(.67f,.40f,.18f)),
                art.MaterialDeCena(new Color(.12f,.18f,.20f)),
                lampada,
                art.AcoDosBairrosUltra(),
                art.MadeiraDosBairrosUltra(),
                art.MaterialDeCenaUltra(new Color(.89f,.88f,.81f), CostaPacoteUltra.Grupo.Azulejo)
            };
        }

        internal void Atualizar(bool emRede,Vector3 vista,Vector3? vista2,Vector3? pessoa,Vector3? pessoa2,
            float noite,bool limitarLuzes)
        {
            if(estavaEmRede!=emRede)
            {
                // Não transportar ao multiplayer colisores particulares de
                // uma edição gráfica. A decoração externa é independente.
                estavaEmRede=emRede;
                if(emRede)
                    for(int i=0;i<plantas.Length;i++)
                        if(plantas[i].Interior) LimparLote(i);
            }
            for(int i=0;i<plantas.Length;i++)
            {
                var t=plantas[i];
                if(objetos[i] || (emRede && t.Interior))continue;
                float lim=t.Interior? 105f:135f;
                if(CostaPlantaDaOrlaCinematica.Distancia2(t.Centro,vista,vista2)>lim*lim ||
                    (t.Interior && (Interfere(t,pessoa) || Interfere(t,pessoa2))))
                    continue;
                CriarLote(i);
                // Montagem repartida em uma malha por quadro.
                break;
            }
            if(Time.unscaledTime<proximoTick)return;
            proximoTick=Time.unscaledTime+.20f;
            lampada.SetColor("_EmissionColor",new Color(1f,.71f,.38f)*Mathf.Lerp(.11f,1.65f,noite));
            int l1=limitarLuzes ? -1 : MaisPerto(vista);
            int l2=limitarLuzes || !vista2.HasValue ? -1 : MaisPerto(vista2.Value);
            for(int i=0;i<luzes.Length;i++)
            {
                if(!luzes[i])continue;
                bool liga=i==l1 || i==l2;
                luzes[i].enabled=liga;
                if(liga)luzes[i].intensity=Mathf.Lerp(1.35f,2.85f,noite);
            }
        }

        private static bool Interfere(Planta.Lote lote,Vector3? pessoa)
        {
            if(!pessoa.HasValue)return false;
            foreach(var p in lote.Partes)
            {
                if(!p.Solida || p.M.y<=.055f) continue;
                var d=pessoa.Value-p.P;
                if(Mathf.Abs(d.x)<p.M.x*.5f+.63f && Mathf.Abs(d.z)<p.M.z*.5f+.63f &&
                    d.y<p.M.y*.5f+.12f && d.y+2.12f>-p.M.y*.5f)
                    return true;
            }
            return false;
        }

        private int MaisPerto(Vector3 vista)
        {
            int escolhido=-1;float distancia=9f*9f;
            for(int i=0;i<luzes.Length;i++)
            {
                if(!luzes[i])continue;
                float d=(luzes[i].transform.position-vista).sqrMagnitude;
                if(d>=distancia)continue;
                escolhido=i;distancia=d;
            }
            return escolhido;
        }

        private void CriarLote(int i)
        {
            var planta=plantas[i];
            var go=new GameObject(planta.Nome);
            go.transform.SetParent(raiz,false);
            go.transform.localPosition=planta.Centro;
            objetos[i]=go;
            var lote=new CostaMalhaDaOrlaCinematica(materiais.Length);
            foreach(var p in planta.Partes)
            {
                var forma=p.Forma==Planta.Perfil.Torre ? CostaPlantaDaOrlaCinematica.Perfil.Octogono :
                    CostaPlantaDaOrlaCinematica.Perfil.Caixa;
                var peca=new CostaPlantaDaOrlaCinematica.Peca(p.P,p.M,
                    (CostaPlantaDaOrlaCinematica.Material)(int)p.Tinta,forma,0);
                if(p.Forma==Planta.Perfil.Gable) lote.AdicionarTelhadoGable(peca,planta.Centro);
                else lote.Adicionar(peca,planta.Centro);
                if(p.Solida)
                {
                    // Não usar AddNavigationBox: o cenário base já possui um
                    // NavMesh. Os poucos volumes locais podem abrir recortes
                    // dinâmicos; os acessos e o piso continuam navegáveis.
                    var no = new GameObject("Colisão do anexo Ultra");
                    no.transform.SetParent(go.transform,false);
                    no.transform.localPosition=p.P-planta.Centro;
                    no.AddComponent<BoxCollider>().size=p.M;
                    if(p.Carva)
                    {
                        var obstaculo=no.AddComponent<NavMeshObstacle>();
                        obstaculo.shape=NavMeshObstacleShape.Box;
                        obstaculo.size=p.M;
                        obstaculo.carveOnlyStationary=true;
                        obstaculo.carving=true;
                    }
                }
            }
            malhas[i]=lote.Concluir(planta.Nome);
            go.AddComponent<MeshFilter>().sharedMesh=malhas[i];
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=materiais;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=true;
            foreach(var placa in planta.Placas)
            {
                var texto=art.Sign(placa.Texto,raiz.TransformPoint(placa.P),placa.Escala,
                    new Color(.99f,.92f,.76f),placa.Giro,raised:true);
                if(texto!=null)texto.transform.SetParent(go.transform,true);
            }
            if(planta.Luzes.Count!=0)
            {
                var no=new GameObject("Luz de teto Ultra").transform;
                no.SetParent(go.transform,false);
                no.localPosition=planta.Luzes[0]-planta.Centro;
                no.localRotation=Quaternion.Euler(90,0,0);
                var luz=no.gameObject.AddComponent<Light>();
                luz.enabled=false;
                luz.type=LightType.Spot;
                luz.range=6.3f;
                luz.spotAngle=142f;
                luz.innerSpotAngle=100f;
                luz.color=new(.99f,.80f,.58f);
                luz.shadows=LightShadows.None;
                luz.cullingMask=~CostaItemPreview.Mask;
                luzes[i]=luz;
            }
        }

        private void LimparLote(int i)
        {
            if(objetos[i])
            {
                objetos[i].SetActive(false);
                Object.Destroy(objetos[i]);
                objetos[i]=null;
            }
            if(malhas[i])
            {
                Object.Destroy(malhas[i]);
                malhas[i]=null;
            }
            luzes[i]=null;
        }

        internal void Liberar()
        {
            for(int i=0;i<objetos.Length;i++)LimparLote(i);
            Object.Destroy(raiz.gameObject);
            Object.Destroy(lampada);
        }
    }
}
