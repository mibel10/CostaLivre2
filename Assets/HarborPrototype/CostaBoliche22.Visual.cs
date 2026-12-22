using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaBoliche22
    {
        internal void Iniciar(Camera camera, bool treino = false)
        {
            Iniciar(treino);
            if (camera != null) CriarVisual(camera);
        }

        // Visual local, sem corpos físicos: a simulação continua sendo a
        // fonte de verdade dos acertos. Não cria scripts por pino.
        private GameObject visualBoliche;
        private Camera cameraBoliche;
        private Vector3 posicaoAnterior;
        private Quaternion rotacaoAnterior;
        private float fovAnterior;
        private Transform bolaVisual;
        private readonly Transform[] pinosVisuais = new Transform[10];
        private float impactoRestante;
        private ushort pinosAntesImpacto, pinosDepoisImpacto;
        private QuadroDosPinos quadroDosPinos;

        private static Transform CriarPeca(string nome, PrimitiveType forma, Transform pai, Color cor)
        {
            var peca=GameObject.CreatePrimitive(forma);
            peca.name=nome;
            peca.transform.SetParent(pai,false);
            var collider=peca.GetComponent<Collider>();
            if(collider != null) { collider.enabled=false; UnityEngine.Object.Destroy(collider); }
            var renderer=peca.GetComponent<Renderer>();
            if(renderer != null)
            {
                var propriedades=new MaterialPropertyBlock();
                propriedades.SetColor("_BaseColor",cor);
                propriedades.SetColor("_Color",cor);
                renderer.SetPropertyBlock(propriedades);
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            return peca.transform;
        }

        private void CriarVisual(Camera origem)
        {
            DestruirVisual();
            if (origem == null) return;
            visualBoliche=new GameObject("Boliche · peças locais");
            bolaVisual=CriarPeca("Bola",PrimitiveType.Sphere,visualBoliche.transform,new Color(.10f,.56f,.68f));
            bolaVisual.localScale=Vector3.one*.30f;
            for(int i=0;i<pinosVisuais.Length;i++)
            {
                var pino=CriarPeca("Pino "+(i+1),PrimitiveType.Capsule,visualBoliche.transform,new Color(.96f,.91f,.83f));
                pino.localScale=new Vector3(.14f,.20f,.14f);
                pinosVisuais[i]=pino;
            }
            // Reuse the real game camera: additional URP data, filters and
            // the streaming observer stay synchronized with the lane view.
            cameraBoliche=origem;
            posicaoAnterior=origem.transform.position;
            rotacaoAnterior=origem.transform.rotation;
            fovAnterior=origem.fieldOfView;
            Vector3 vista=new(-140f,2.45f,19.1f);
            cameraBoliche.transform.SetPositionAndRotation(vista,
                Quaternion.LookRotation(new Vector3(-140f,.12f,10.25f)-vista,Vector3.up));
            cameraBoliche.fieldOfView=51f;
            impactoRestante=0f;
            AtualizarVisual(0f);
        }

        partial void DestruirVisual()
        {
            if(cameraBoliche != null)
            {
                cameraBoliche.transform.SetPositionAndRotation(posicaoAnterior,rotacaoAnterior);
                cameraBoliche.fieldOfView=fovAnterior;
            }
            if(visualBoliche != null) UnityEngine.Object.Destroy(visualBoliche);
            cameraBoliche=null; visualBoliche=null; bolaVisual=null;
            for(int i=0;i<pinosVisuais.Length;i++) pinosVisuais[i]=null;
            impactoRestante=0f;
            quadroDosPinos=default;
        }

        partial void RegistrarImpactoVisual(ushort antes, ushort depois)
        {
            if(visualBoliche == null) return;
            pinosAntesImpacto=antes; pinosDepoisImpacto=depois;
            impactoRestante=.8f;
        }

        private void AtualizarVisual(float delta)
        {
            if(visualBoliche == null) return;
            if(float.IsFinite(delta) && delta>0) impactoRestante=Mathf.Max(0,impactoRestante-delta);
            bool impacto=impactoRestante>0;
            ushort visiveis=impacto ? pinosAntesImpacto : pinos;
            if (quadroDosPinos.RequerPose(visiveis,impacto))
            {
                float queda=impacto ? 1f-impactoRestante/.8f : 0f;
                for(int i=0;i<pinosVisuais.Length;i++)
                {
                    var tr=pinosVisuais[i]; if(tr == null) continue;
                    bool visivel=(visiveis & (1<<i))!=0;
                    if (tr.gameObject.activeSelf!=visivel) tr.gameObject.SetActive(visivel);
                    if(!visivel) continue;
                    bool caiu=impacto && (pinosDepoisImpacto & (1<<i))==0;
                    float x=-140f+posicoes[i].x;
                    float z=6.591667f+2.583333f*posicoes[i].y;
                    tr.position=new Vector3(x,caiu?Mathf.Lerp(.20f,.08f,queda):.20f,z);
                    tr.rotation=caiu?Quaternion.Euler(queda*85f,0,((i%2)*2-1)*queda*20f):Quaternion.identity;
                }
            }
            if (bolaVisual==null) return;
            bool bolaEmPista=Estado==Fase.Bola || impacto;
            float progresso=Estado==Fase.Bola ? Mathf.Clamp01(tempo/1.05f) : impactoRestante>0 ? 1f : 0f;
            float xBola=bolaEmPista ? (Estado==Fase.Bola?bolaX:bolaFim) : Mira;
            bolaVisual.position=new Vector3(-140f+xBola,.23f,Mathf.Lerp(16.1f,8.2f,progresso));
            bolaVisual.rotation=Quaternion.Euler(progresso*720f,0,0);
        }
    }
}
