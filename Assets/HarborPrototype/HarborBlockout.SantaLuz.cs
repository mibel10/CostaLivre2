using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        internal readonly CostaPocas PocasDaRua = new();
        private Material impressaoRua;
        private readonly Mesh[] recortes = new Mesh[5];
        private bool buscouImpressao;
        private Mesh reservatorio, cinta, aroDaTampa, pneu, rampa;
        private Transform cortinaDeAco;
        private float ultimaAbertura = -1;
        private readonly int ChuvaNaRua = Shader.PropertyToID("_ChuvaNaRua");
        internal enum Marca { Contato, Poca, Remendo, Pneu, Tinta }

        private bool TemMarcas()
        {
            if (!buscouImpressao)
            {
                buscouImpressao = true;
                Shader shader = Resources.Load<Shader>("Harbor/CostaMarcasDeRua");
                if (shader != null && shader.isSupported)
                {
                    impressaoRua = new Material(shader);
                    impressaoRua.SetFloat(ChuvaNaRua, wetness);
                }
            }
            return impressaoRua != null;
        }

        // Quads estáticos entram nos mesmos setores do desgaste, sem um material por marca.
        private Mesh Recorte(Marca marca)
        {
            int i = (int)marca;
            if (recortes[i] != null) return recortes[i];
            Vector2 tipo = new(i, 0);
            var mesh = new Mesh
            {
                name = "Rua • " + marca,
                vertices = new Vector3[] {new(-.5f,0,-.5f),new(-.5f,0,.5f),new(.5f,0,.5f),new(.5f,0,-.5f)},
                uv = new Vector2[] {new(0,0),new(0,1),new(1,1),new(1,0)},
                uv2 = new[] {tipo,tipo,tipo,tipo},
                triangles = new[] {0,1,2,0,2,3}
            };
            mesh.RecalculateNormals();
            models.Add(mesh);
            return recortes[i] = mesh;
        }

        internal void ImprimirRua(Marca marca, Vector3 ponto, float largura, float fundo, float giro = 0)
        {
            if (!TemMarcas()) return;
            Vector3 plano = ponto + Vector3.up * .009f;
            if (marca == Marca.Poca) PocasDaRua.Adicionar(plano, largura * .5f, fundo * .5f, giro, false);
            MeshDaCidade("Rua • detalhe", Recorte(marca), plano,
                new(largura, 1, fundo),Quaternion.Euler(0, giro, 0), impressaoRua);
        }

        internal void ContatoNoCarro(CostaVehicle carro)
        {
            if (!TemMarcas()) return;
            // Filho do chassi, não da carroceria que inclina nas curvas. Não deixa
            // uma sombra fantasma no estacionamento ao entrar no veículo.
            var objeto = new GameObject("Contato • chassi");
            objeto.transform.SetParent(carro.Root, false);
            objeto.transform.localPosition = new(0,.022f,0);
            objeto.transform.localScale = new(carro.IsBike ? 1.03f : 2.92f,1,carro.BodyLength * 1.22f);
            objeto.AddComponent<MeshFilter>().sharedMesh = Recorte(Marca.Contato);
            var r = objeto.AddComponent<MeshRenderer>();
            r.sharedMaterial = impressaoRua;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
        }

        internal void Cisterna(Vector3 baseDaCaixa, float escala, Color cor)
        {
            if (reservatorio == null)
            {
                reservatorio = CostaMesh.PerfilCircular("Caixa costeira",16,
                    new(.025f,0), new(.81f,0), new(.89f,.11f), new(.99f,1.18f),
                    new(1.04f,1.22f), new(1.04f,1.30f), new(.86f,1.34f), new(.36f,1.48f), new(.001f,1.48f));
                cinta = CostaMesh.PerfilCircular("Faixa de cal",16,new(.913f,.34f),new(.951f,.71f));
                models.Add(reservatorio);
                models.Add(cinta);
            }
            MeshDaCidade("Reservatório", reservatorio, baseDaCaixa, Vector3.one * escala,
                Quaternion.identity, SolidMaterial(cor, Finish.Standard));
            // Nas caixas plásticas dos telhados, a segunda faixa já
            // existente vira a borda azul-escura da tampa. A grande torre
            // do porto conserva o anel claro pelo qual é reconhecida.
            if (escala <= 1f)
            {
                if (aroDaTampa == null)
                {
                    aroDaTampa = CostaMesh.PerfilCircular("Aro da tampa de caixa", 16,
                        new(1.055f, 1.222f), new(1.055f, 1.298f));
                    models.Add(aroDaTampa);
                }
                MeshDaCidade("Aro da tampa", aroDaTampa, baseDaCaixa, Vector3.one * escala,
                    Quaternion.identity, SolidMaterial(new(.115f,.19f,.265f),Finish.Standard));
            }
            else MeshDaCidade("Faixa pintada", cinta, baseDaCaixa, Vector3.one * escala,
                Quaternion.identity, SolidMaterial(new(.88f,.81f,.63f),Finish.Standard));
        }

        internal void PneusDaOficina(Vector3 baseDaPilha)
        {
            if (pneu == null)
            {
                pneu = CostaMesh.PerfilCircular("Pneu avulso",14,
                    new(.18f,0),new(.31f,0),new(.365f,.032f),new(.365f,.19f),
                    new(.32f,.22f),new(.18f,.22f),new(.18f,0));
                models.Add(pneu);
            }
            for (int i = 0; i < 3; i++)
                MeshDaCidade("Pneus de serviço",pneu,baseDaPilha + new Vector3(i == 1 ? .034f : 0,.22f * i,0),
                    Vector3.one,Quaternion.identity,SolidMaterial(new(.085f,.093f,.095f), Finish.Rubber));
            ImprimirRua(Marca.Contato,baseDaPilha,1.2f,1.12f);
        }

        internal void AcessoDaCalcada(Vector3 inicio)
        {
            // Liga o piso da rua à ponta da calçada decorativa, sem criar quinas físicas.
            if (rampa == null)
            {
                rampa = CostaMesh.Loft("Rampa de meio-fio",new(-1.14f,.77f,-.01f,.006f),
                    new(-.09f,.77f,-.01f,.101f),new(.012f,.77f,-.01f,.101f));
                models.Add(rampa);
            }
            MeshDaCidade("Acesso da calçada", rampa, inicio,Vector3.one,Quaternion.identity,
                SolidMaterial(new(.64f,.61f,.52f),Finish.Standard));
        }

        internal void PortaDaPadaria(Vector3 frente)
        {
            cortinaDeAco = Box("Padaria • cortina de aço",frente,new(5.53f,.25f,.056f),
                new(.37f,.414f,.414f),bake:false,finish:Finish.Metal).transform;
            // A moldura é fixa; só a cortina e o puxador se movem. O prédio continua sólido.
            Part(cortinaDeAco,PrimitiveType.Cube,"Travessa",new(0,-.482f,-.9f),
                new(1,.036f,1.6f),new(.18f,.19f,.18f),false,Finish.Metal);
            AjustarPadaria(0);
        }

        private void AjustarPadaria(float noite)
        {
            if (cortinaDeAco == null) return;
            float fechamento = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.27f,.83f,noite));
            if (Mathf.Abs(fechamento - ultimaAbertura) < .001f) return;
            ultimaAbertura = fechamento;
            float h = Mathf.Lerp(.22f,2.47f,fechamento);
            Vector3 p = cortinaDeAco.localPosition;
            p.y = 2.77f - h * .5f;
            cortinaDeAco.localPosition = p;
            cortinaDeAco.localScale = new(5.53f,h,.056f);
        }
    }
}
