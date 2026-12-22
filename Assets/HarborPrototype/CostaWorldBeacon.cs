using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaWorldBeacon
    {
        private readonly Color tint;
        private const float Escala = .40f;
        private bool aroFixo;
        private float raioAnterior,pulsoAnterior=float.NaN;
        private Vector3 posicaoAnterior;
        private bool temPosicao;
        private Vector3 escalaDoAro=new(4.4f,.012f,4.4f);
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private readonly Transform root;
        private readonly Transform beam;
        private readonly Transform ring;
        private readonly Mesh malhaDoAro;
        private readonly Material material;
        private readonly bool temCor;
        private bool visible;

        internal CostaWorldBeacon(Transform parent, Color? cor = null)
        {
            tint = cor ?? new Color(0.96f, 0.68f, 0.36f);
            root = new GameObject("Objective beacon").transform;
            root.SetParent(parent, false);
            // A redução vale para a geometria inteira (pulso inclusive), não
            // para o raio da missão, que pertence ao simulador.
            root.localScale = Vector3.one * Escala;
            Shader shader = Resources.Load<Shader>("Harbor/CostaBeacon");
            material = new Material(shader != null ? shader : Shader.Find("Sprites/Default"))
            {
                name = "Objective beacon material"
            };
            // O marcador mantém o mesmo material e shader até o descarte.
            temCor = material.HasProperty(ColorId);
            if (temCor)
                material.SetColor(ColorId, new Color(tint.r, tint.g, tint.b, .44f));
            beam = Primitive("Beacon beam", PrimitiveType.Cylinder, new Vector3(0, 3.4f, 0),
                new Vector3(0.72f, 3.4f, 0.72f));
            malhaDoAro=MontarAro();
            var aro=new GameObject("Beacon ring");
            ring=aro.transform;ring.SetParent(root,false);
            ring.localPosition=new Vector3(0,.07f,0);
            ring.localScale=new Vector3(4.4f,.012f,4.4f);
            aro.AddComponent<MeshFilter>().sharedMesh=malhaDoAro;
            var visual=aro.AddComponent<MeshRenderer>();
            visual.sharedMaterial=material;
            visual.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            root.gameObject.SetActive(false);
        }

        // A antiga tampa sólida do cilindro usava uma UV que escurecia
        // partes diferentes do disco. Agora só a faixa correspondente ao
        // objetivo é desenhada e a UV radial suaviza as duas bordas.
        private static Mesh MontarAro()
        {
            const int lados=48;
            var v=new Vector3[(lados+1)*2];
            var uv=new Vector2[v.Length];
            var t=new int[lados*6];
            for(int i=0;i<=lados;i++)
            {
                float ang=2f*Mathf.PI*(i%lados)/lados;
                var d=new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang));
                int k=i*2;
                v[k]=d*.425f;v[k+1]=d*.5f;
                uv[k]=new Vector2(0,.33f);uv[k+1]=new Vector2(1,.33f);
                if(i==lados)continue;
                int j=i*6;
                t[j]=k;t[j+1]=k+2;t[j+2]=k+3;
                t[j+3]=k;t[j+4]=k+3;t[j+5]=k+1;
            }
            var m=new Mesh{name="Objetivo · círculo leve",vertices=v,uv=uv,triangles=t};
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }

        internal void Set(Vector3? point) => Set(point, 0f);

        internal void Set(Vector3? point, float raio)
        {
            if (!point.HasValue||!float.IsFinite(point.Value.x)||!float.IsFinite(point.Value.y)||!float.IsFinite(point.Value.z))
            {
                if (!visible) return;
                visible = false;
                root.gameObject.SetActive(false);
                return;
            }
            bool fixo=raio>0f&&raio<=2000f&&float.IsFinite(raio);
            if(fixo&&(!aroFixo||raioAnterior!=raio))
            {
                float diametro=2f*raio/Escala;
                DefinirEscalaAro(new Vector3(diametro,.012f,diametro));
                raioAnterior=raio;
            }
            if(aroFixo!=fixo)pulsoAnterior=float.NaN;
            aroFixo=fixo;
            // Mesmo destino pode mover no espaço se o pai foi deslocado.
            Vector3 posicao=point.Value+Vector3.up*.02f;
            if(!temPosicao||!posicao.Equals(posicaoAnterior)||!root.position.Equals(posicao))
            {
                root.position=posicao;
                temPosicao=true;
                posicaoAnterior=posicao;
            }
            if (!visible)
            {
                visible = true;
                root.gameObject.SetActive(true);
            }
        }

        internal void Update(float time)
        {
            if (!visible)
                return;
            // A zona continua legível com conforto visual: sem pulsação
            // nem rotação em modo de redução de clarões/movimento.
            bool estatico=CostaTvSettings.ReduzirClaroes||!float.IsFinite(time);
            float pulse=estatico?.5f:.5f+.5f*Mathf.Sin(time*2.8f);
            if(pulse!=pulsoAnterior)
            {
                pulsoAnterior=pulse;
                if(temCor)material.SetColor(ColorId,new Color(tint.r,tint.g,tint.b,.20f+pulse*.26f));
                beam.localScale=new Vector3(.58f+pulse*.18f,3.4f,.58f+pulse*.18f);
                if(!aroFixo)DefinirEscalaAro(new Vector3(3.6f+pulse*1.6f,.012f,3.6f+pulse*1.6f));
            }
            float dt=Time.deltaTime;
            if(!estatico&&float.IsFinite(dt)&&dt>0f)beam.Rotate(0f,24f*dt,0f,Space.Self);
        }

        private void DefinirEscalaAro(Vector3 escala)
        {
            if(escala.Equals(escalaDoAro))return;
            ring.localScale=escala;
            escalaDoAro=escala;
        }

        internal void Dispose()
        {
            if (root != null)
                Object.Destroy(root.gameObject);
            if (material != null)
                Object.Destroy(material);
            if(malhaDoAro!=null)Object.Destroy(malhaDoAro);
        }

        private Transform Primitive(string name, PrimitiveType type, Vector3 localPosition, Vector3 scale)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(root, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }
    }
}
