using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Cenografia local. Nunca interfere no estado de missão, NavMesh ou física.
    // A placa fica no mapa; os objetos de missão nascem sob demanda e são reutilizados.
    internal sealed class CostaMareAltaCenario
    {
        internal static readonly Vector3 Entrada = new(CostaMareAltaMissoes.Entrada.X,
            CostaMareAltaMissoes.Entrada.Y, CostaMareAltaMissoes.Entrada.Z);

        private static readonly Color Marinho = new(.09f,.16f,.23f);
        private static readonly Color Papel = new(.96f,.9f,.72f);
        private static readonly Color Verde = new(.26f,.76f,.72f);
        private static readonly Color Cobre = new(.94f,.61f,.29f);
        private static readonly Color TintaCaixa = new(.44f,.31f,.23f);
        private readonly HarborBlockout arte;
        private readonly Transform raiz;
        private readonly Transform[] aderecos = new Transform[7];
        private Transform radio, lente, hasteDaBoia, piloto, navegador;
        private CostaMareAltaEtapa anterior;
        private bool liberadoAnterior;
        private float acenderAte;

        internal CostaMareAltaCenario(HarborBlockout harbor, Transform pai)
        {
            arte = harbor;
            raiz = Grupo(pai, "Campanha Frequência das Garças");
            Transform cartaz = Grupo(raiz, "Posto Frequência das Garças");
            // No bordo sul: deixa toda a faixa de pedestres e o leme do jet livres.
            cartaz.position = Entrada + new Vector3(.06f,0,-1.62f);
            P(cartaz,"Pés do cartaz",new(-.66f,.58f,0),new(.07f,1.16f,.09f),Marinho);
            P(cartaz,"Pés do cartaz",new(.66f,.58f,0),new(.07f,1.16f,.09f),Marinho);
            P(cartaz,"Painel esmaltado",new(0,1.23f,0),new(1.58f,.57f,.10f),Marinho);
            P(cartaz,"Faixa da marina",new(0,1.0f,-.058f),new(1.5f,.037f,.018f),Verde);
            Letra("MARÉ ALTA", new(0,1.29f,-.075f), .103f, 0);
            Letra("FREQUÊNCIA DAS GARÇAS", new(0,1.105f,-.075f), .053f, 0);
            P(cartaz,"Faixa da marina",new(0,1f,.058f),new(1.5f,.037f,.018f),Verde);
            Letra("MARÉ ALTA", new(0,1.29f,.075f), .103f, 180);
            Letra("FREQUÊNCIA DAS GARÇAS", new(0,1.105f,.075f), .053f, 180);

            void Letra(string texto, Vector3 local, float tamanho, float giro)
            {
                TextMesh placa = arte.Sign(texto, cartaz.position + local, tamanho, Papel, giro);
                if (placa != null) placa.transform.SetParent(cartaz, true);
            }
        }

        // O painel não mostra a resposta do outro papel. Para etapas de
        // navegação a boia também fica escondida até a rota ser transmitida.
        internal void Atualizar(CostaMareAltaEtapa etapa, bool roteiroLiberado, float tempo)
        {
            if (!ReferenceEquals(anterior, etapa) || roteiroLiberado != liberadoAnterior)
            {
                if (!ReferenceEquals(anterior, etapa) && anterior?.Adereco == CostaMareAltaAdereco.Farol &&
                    etapa?.Adereco == CostaMareAltaAdereco.Amarra)
                {
                    lente ??= FazerLente();
                    lente.gameObject.SetActive(true);
                    acenderAte = tempo + 6f;
                }

                if (piloto != null) piloto.gameObject.SetActive(false);
                if (etapa != null && (!etapa.DescobrirRota || roteiroLiberado))
                {
                    int i = (int)etapa.Adereco;
                    piloto = aderecos[i] ??= Construir(etapa.Adereco);
                    piloto.position = new Vector3(etapa.X, Mathf.Max(etapa.Y, .02f), etapa.Z);
                    piloto.gameObject.SetActive(true);
                }
                else piloto = null;

                if (etapa != null)
                {
                    navegador = radio ??= FazerRadio();
                    navegador.position = new Vector3(etapa.NavegadorX, etapa.NavegadorY, etapa.NavegadorZ);
                    navegador.gameObject.SetActive(true);
                }
                else
                {
                    if (navegador != null) navegador.gameObject.SetActive(false);
                    if (lente != null) lente.gameObject.SetActive(false);
                    acenderAte = 0f;
                }
                anterior = etapa;
                liberadoAnterior = roteiroLiberado;
            }

            if (piloto != null && etapa?.Adereco == CostaMareAltaAdereco.Boia && hasteDaBoia != null)
                hasteDaBoia.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(tempo * 2.5f) * (etapa.Temporal ? 9f : 4f));

            if (lente != null && lente.gameObject.activeSelf)
            {
                if (tempo >= acenderAte) lente.gameObject.SetActive(false);
                else
                {
                    float a = Mathf.Clamp01((acenderAte - tempo) * .75f);
                    lente.rotation = Quaternion.Euler(0, tempo * 71f, 0);
                    lente.localScale = new Vector3(a, Mathf.Min(1f,.65f+a), a);
                }
            }
        }

        private Transform Construir(CostaMareAltaAdereco tipo)
        {
            Transform n = Grupo(raiz, "Maré Alta · " + tipo);
            switch (tipo)
            {
                case CostaMareAltaAdereco.Radio:
                    P(n,"Maleta azul",new(0,.28f,0),new(.73f,.52f,.56f),Marinho);
                    P(n,"Dial",new(0,.565f,0),new(.48f,.061f,.28f),Verde);
                    P(n,"Antena",new(.28f,.84f,.2f),new(.039f,.62f,.042f),Papel);
                    break;
                case CostaMareAltaAdereco.Caixa:
                    P(n,"Caixa da equipe",new(0,.24f,0),new(.78f,.46f,.64f),TintaCaixa);
                    for (int s=-1; s<=1; s+=2)
                        P(n,"Cinta da caixa",new(s*.25f,.253f,0),new(.052f,.501f,.664f),Cobre);
                    P(n,"Etiqueta branca",new(0,.31f,-.328f),new(.23f,.12f,.018f),Papel);
                    break;
                case CostaMareAltaAdereco.Farol:
                case CostaMareAltaAdereco.Quadro:
                    P(n,"Poste do relé",new(0,.46f,0),new(.13f,.92f,.13f),Marinho);
                    P(n,"Caixa do quadro",new(0,.855f,0),new(.64f,.41f,.30f),Marinho);
                    P(n,"Face de serviço",new(0,.86f,-.17f),new(.48f,.28f,.055f),Papel);
                    P(n,"Indicador",new(0,.89f,-.205f),new(.22f,.055f,.032f),
                        tipo == CostaMareAltaAdereco.Farol ? Cobre : Verde);
                    break;
                case CostaMareAltaAdereco.Boia:
                    hasteDaBoia = Grupo(n, "Boia balizadora");
                    P(hasteDaBoia,"Flutuador",new(0,.17f,0),new(.64f,.16f,.64f),Cobre,PrimitiveType.Cylinder);
                    P(hasteDaBoia,"Mastro",new(0,.51f,0),new(.07f,.58f,.07f),Marinho);
                    P(hasteDaBoia,"Topo visível",new(0,.83f,0),new(.30f,.14f,.30f),Papel,PrimitiveType.Sphere);
                    break;
                case CostaMareAltaAdereco.Amarra:
                    P(n,"Barra de parada",new(0,.09f,0),new(1.55f,.12f,.21f),Verde);
                    for (int s=-1; s<=1; s+=2)
                        P(n,"Batente visual",new(s*.75f,.39f,0),new(.13f,.72f,.13f),Cobre);
                    break;
                default:
                    P(n,"Faixa de passagem",new(0,.07f,0),new(1.8f,.09f,.18f),Papel);
                    P(n,"Seta lateral",new(0,.22f,0),new(.44f,.23f,.12f),Verde);
                    break;
            }
            return n;
        }

        private Transform FazerRadio()
        {
            Transform grupo = Grupo(raiz, "Posto navegador");
            P(grupo,"Haste curta",new(0,.42f,0),new(.08f,.84f,.08f),Marinho);
            P(grupo,"Caixa turquesa",new(0,.81f,0),new(.57f,.27f,.33f),Verde);
            P(grupo,"Faixa clara",new(0,.81f,-.175f),new(.32f,.08f,.025f),Papel);
            P(grupo,"Antena do apoio",new(-.22f,1.11f,.08f),new(.034f,.56f,.036f),Marinho);
            return grupo;
        }

        private Transform FazerLente()
        {
            // Sem Light, decalque ou partícula. O clarão é geometria leve e
            // funciona nos perfis baixos e no campo de visão das duas câmeras.
            Transform n = Grupo(raiz, "Resposta do Farol de Cobre");
            n.position = new(174.6f,10.53f,71.5f);
            var corpo = P(n,"Lente quente",Vector3.zero,new(1.48f,.69f,1.48f),Cobre,PrimitiveType.Sphere);
            corpo.GetComponent<Renderer>().lightProbeUsage = LightProbeUsage.Off;
            var a = P(n,"Faixa luminosa",new(1.65f,0,0),new(2.75f,.094f,.27f),Papel);
            var b = P(n,"Faixa luminosa",new(-1.65f,0,0),new(2.75f,.094f,.27f),Papel);
            a.transform.localRotation = Quaternion.Euler(0,-4,0);
            b.transform.localRotation = Quaternion.Euler(0,4,0);
            return n;
        }

        private GameObject P(Transform pai, string nome, Vector3 p, Vector3 s, Color c,
            PrimitiveType forma = PrimitiveType.Cube)
        {
            var parte = arte.Part(pai, forma, nome, p, s, c, solid:false);
            var renderer = parte.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return parte;
        }

        private static Transform Grupo(Transform pai, string nome)
        {
            var grupo = new GameObject(nome).transform;
            grupo.SetParent(pai, false);
            return grupo;
        }

        internal void Dispose()
        {
            if (raiz != null) Object.Destroy(raiz.gameObject);
        }
    }
}
