using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaEventosMundo
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly GameObject raiz;
        private readonly GameObject grupoBlitz;
        private readonly GameObject grupoCarnaval;
        private readonly Light[] luzesBlitz;
        private readonly Light[] luzesCarnaval;
        private readonly List<Material> materiais = new List<Material>();
        private readonly AudioSource audioTrovao;
        private readonly AudioClip clipTrovao;

        private float proximoTrovao = 9f;
        private float tempoPisca;
        private int ultimaSeqBlitz;
        private int ultimaSeqObjetivo;
        private Texture2D fundoHud;
        private GUIStyle estiloHud;
        private int ultimoTipoHud = -1;
        private int ultimoSegundosHud = -1;
        private string textoHudCache = string.Empty;

        internal float IntensidadeTemporal { get; private set; }

        private readonly HarborBlockout arte;

        internal CostaEventosMundo(Transform pai, HarborBlockout arte = null)
        {
            this.arte = arte;
            raiz = new GameObject("Eventos da cidade");
            if (pai != null)
                raiz.transform.SetParent(pai, false);

            Shader shader = Shader.Find("Standard") ?? Shader.Find("Sprites/Default");

            grupoBlitz = new GameObject("Blitz policial");
            grupoBlitz.transform.SetParent(raiz.transform, false);
            Material matCone = CriarMaterial(shader, new Color(0.95f, 0.38f, 0.08f), "Blitz cone");
            Material matBarreira = CriarMaterial(shader, new Color(0.92f, 0.92f, 0.94f), "Blitz barreira");
            CriarPrimitiva(grupoBlitz.transform, "Cone 1", PrimitiveType.Cylinder, new Vector3(-3.2f, 0.45f, -2.4f), new Vector3(0.45f, 0.45f, 0.45f), matCone);
            CriarPrimitiva(grupoBlitz.transform, "Cone 2", PrimitiveType.Cylinder, new Vector3(3.2f, 0.45f, -2.4f), new Vector3(0.45f, 0.45f, 0.45f), matCone);
            CriarPrimitiva(grupoBlitz.transform, "Barreira 1", PrimitiveType.Cube, new Vector3(-2.4f, 0.5f, 2.4f), new Vector3(2.2f, 0.9f, 0.35f), matBarreira);
            CriarPrimitiva(grupoBlitz.transform, "Barreira 2", PrimitiveType.Cube, new Vector3(2.4f, 0.5f, 2.4f), new Vector3(2.2f, 0.9f, 0.35f), matBarreira);
            luzesBlitz = new[]
            {
                CriarLuz(grupoBlitz.transform, "Giroflex vermelho", new Vector3(-1.8f, 1.5f, 0f), new Color(1f, 0.16f, 0.14f), 11f, 2.2f),
                CriarLuz(grupoBlitz.transform, "Giroflex azul", new Vector3(1.8f, 1.5f, 0f), new Color(0.16f, 0.46f, 1f), 11f, 2.2f)
            };
            grupoBlitz.SetActive(false);

            grupoCarnaval = new GameObject("Carnaval na orla");
            grupoCarnaval.transform.SetParent(raiz.transform, false);
            Material matPilar = CriarMaterial(shader, new Color(0.96f, 0.22f, 0.56f), "Carnaval pilar");
            Material matTopo = CriarMaterial(shader, new Color(0.98f, 0.78f, 0.14f), "Carnaval topo");
            CriarPrimitiva(grupoCarnaval.transform, "Pilar esquerdo", PrimitiveType.Cube, new Vector3(-4.2f, 2.5f, 0f), new Vector3(0.55f, 5f, 0.55f), matPilar);
            CriarPrimitiva(grupoCarnaval.transform, "Pilar direito", PrimitiveType.Cube, new Vector3(4.2f, 2.5f, 0f), new Vector3(0.55f, 5f, 0.55f), matPilar);
            CriarPrimitiva(grupoCarnaval.transform, "Arco superior", PrimitiveType.Cube, new Vector3(0f, 5.15f, 0f), new Vector3(9.2f, 0.7f, 0.7f), matTopo);

            int qtdLuzes = Application.isMobilePlatform ? 2 : 4;
            luzesCarnaval = new Light[qtdLuzes];
            Color[] coresCarnaval =
            {
                new Color(1f, 0.25f, 0.65f),
                new Color(0.18f, 0.88f, 0.96f),
                new Color(1f, 0.82f, 0.18f),
                new Color(0.32f, 0.95f, 0.42f)
            };
            for (int i = 0; i < qtdLuzes; i++)
            {
                float t = qtdLuzes == 1 ? 0.5f : (float)i / (qtdLuzes - 1);
                float lx = Mathf.Lerp(-3.2f, 3.2f, t);
                luzesCarnaval[i] = CriarLuz(grupoCarnaval.transform, $"Luz carnaval {i + 1}", new Vector3(lx, 4.4f, 0f), coresCarnaval[i], 14f, 2.0f);
            }
            grupoCarnaval.SetActive(false);

            audioTrovao = raiz.AddComponent<AudioSource>();
            audioTrovao.playOnAwake = false;
            audioTrovao.spatialBlend = 0f;
            audioTrovao.volume = 0.55f;
            clipTrovao = Resources.Load<AudioClip>("Harbor/Sfx2026/Thunder");
        }

        internal void Atualizar(CostaEventoCidadeFrame estado, Vector3 jogadorPos, CostaVehicle car, int nivelProcurado,
            float dt, out bool disparouBlitz, out bool concluiuObjetivo)
        {
            disparouBlitz = false;
            concluiuObjetivo = false;

            TipoEventoCidade tipo = estado != null && estado.restante > 0f
                ? (TipoEventoCidade)estado.tipo
                : TipoEventoCidade.Nenhum;

            float alvoTemporal = tipo == TipoEventoCidade.TemporalOrla ? 1f : 0f;
            IntensidadeTemporal = Mathf.MoveTowards(IntensidadeTemporal, alvoTemporal, dt * 0.35f);
            tempoPisca += dt;

            bool blitzAtiva = tipo == TipoEventoCidade.BlitzPolicial;
            if (grupoBlitz.activeSelf != blitzAtiva)
                grupoBlitz.SetActive(blitzAtiva);
            if (blitzAtiva)
            {
                grupoBlitz.transform.position = new Vector3(estado.x, estado.y, estado.z);
                if (CostaTvSettings.ReduzirClaroes)
                {
                    luzesBlitz[0].intensity = 1.6f;
                    luzesBlitz[1].intensity = 1.6f;
                }
                else
                {
                    bool faseA = Mathf.FloorToInt(tempoPisca * 2f) % 2 == 0;
                    luzesBlitz[0].intensity = faseA ? 2.6f : 0.35f;
                    luzesBlitz[1].intensity = faseA ? 0.35f : 2.6f;
                }
            }

            bool carnavalAtivo = tipo == TipoEventoCidade.CarnavalOrla;
            if (grupoCarnaval.activeSelf != carnavalAtivo)
                grupoCarnaval.SetActive(carnavalAtivo);
            if (carnavalAtivo)
            {
                grupoCarnaval.transform.position = new Vector3(estado.x, estado.y, estado.z);
                for (int i = 0; i < luzesCarnaval.Length; i++)
                {
                    luzesCarnaval[i].intensity = CostaTvSettings.ReduzirClaroes
                        ? 1.8f
                        : 1.4f + 0.7f * Mathf.Sin(tempoPisca * 3f + i * 1.4f);
                }
            }

            if (tipo == TipoEventoCidade.TemporalOrla && clipTrovao != null && audioTrovao != null)
            {
                proximoTrovao -= dt;
                if (proximoTrovao <= 0f)
                {
                    audioTrovao.PlayOneShot(clipTrovao, 0.52f);
                    proximoTrovao = 9f + (Mathf.Abs(estado.sequence * 37 + Mathf.RoundToInt(estado.restante * 10f)) % 6);
                }
            }
            else if (tipo != TipoEventoCidade.TemporalOrla)
            {
                proximoTrovao = 4f;
            }

            if (tipo == TipoEventoCidade.Nenhum || estado == null)
                return;

            Vector3 centro = new Vector3(estado.x, estado.y, estado.z);
            float dist = Vector3.Distance(jogadorPos, centro);
            float vel = car != null ? car.Speed : 0f;

            switch (tipo)
            {
                case TipoEventoCidade.BlitzPolicial:
                    if (ultimaSeqBlitz != estado.sequence &&
                        CostaEventosCidadeRegras.BlitzDisparaPerseguicao(dist, nivelProcurado, vel))
                    {
                        ultimaSeqBlitz = estado.sequence;
                        disparouBlitz = true;
                    }

                    if (ultimaSeqObjetivo != estado.sequence)
                    {
                        bool evadiu = (estado.restante <= 5f && dist > CostaEventosCidadeRegras.RaioBlitz)
                            || (ultimaSeqBlitz == estado.sequence && nivelProcurado == 0);
                        if (evadiu)
                        {
                            ultimaSeqObjetivo = estado.sequence;
                            concluiuObjetivo = true;
                        }
                    }
                    break;

                case TipoEventoCidade.TemporalOrla:
                    if (ultimaSeqObjetivo != estado.sequence && estado.restante <= 5f)
                    {
                        ultimaSeqObjetivo = estado.sequence;
                        concluiuObjetivo = true;
                    }
                    break;

                case TipoEventoCidade.CarnavalOrla:
                    if (ultimaSeqObjetivo != estado.sequence && dist <= CostaEventosCidadeRegras.RaioCarnaval)
                    {
                        ultimaSeqObjetivo = estado.sequence;
                        concluiuObjetivo = true;
                    }
                    break;
            }
        }

        internal void DesenharHud(CostaEventoCidadeFrame estado)
        {
            if (estado == null || estado.tipo == 0 || estado.restante <= 0f || Event.current.type != EventType.Repaint)
                return;

            if (fundoHud == null)
            {
                fundoHud = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                fundoHud.SetPixel(0, 0, new Color(0.06f, 0.08f, 0.12f, 0.82f));
                fundoHud.Apply();
            }

            if (estiloHud == null)
            {
                estiloHud = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                estiloHud.normal.textColor = new Color(0.98f, 0.94f, 0.84f);
            }

            int seg = Mathf.CeilToInt(estado.restante);
            if (estado.tipo != ultimoTipoHud || seg != ultimoSegundosHud)
            {
                ultimoTipoHud = estado.tipo;
                ultimoSegundosHud = seg;
                textoHudCache = $"{TituloDoEvento((TipoEventoCidade)estado.tipo)}  {seg}s";
            }

            string texto = textoHudCache;

            float largura = Mathf.Clamp(texto.Length * 9.5f + 36f, 210f, 360f);
            float altura = 30f;
            float x = (Screen.width - largura) * 0.5f;
            float y = 14f;

            Color anterior = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x, y, largura, altura), fundoHud);
            GUI.Label(new Rect(x, y, largura, altura), texto, estiloHud);
            GUI.color = anterior;
        }

        internal void Reset()
        {
            IntensidadeTemporal = 0f;
            ultimaSeqBlitz = 0;
            ultimaSeqObjetivo = 0;
            proximoTrovao = 9f;
            tempoPisca = 0f;
            if (grupoBlitz != null)
                grupoBlitz.SetActive(false);
            if (grupoCarnaval != null)
                grupoCarnaval.SetActive(false);
        }

        internal void Release()
        {
            if (fundoHud != null)
            {
                Object.Destroy(fundoHud);
                fundoHud = null;
            }
            for (int i = 0; i < materiais.Count; i++)
            {
                if (materiais[i] != null)
                    Object.Destroy(materiais[i]);
            }
            materiais.Clear();
            if (raiz != null)
                Object.Destroy(raiz);
        }

        private static string TituloDoEvento(TipoEventoCidade tipo)
        {
            switch (tipo)
            {
                case TipoEventoCidade.BlitzPolicial:
                    return CostaText.L("Police Checkpoint", "Blitz policial");
                case TipoEventoCidade.TemporalOrla:
                    return CostaText.L("Coastal Storm", "Temporal na orla");
                case TipoEventoCidade.CarnavalOrla:
                    return CostaText.L("Waterfront Carnival", "Carnaval na orla");
                default:
                    return string.Empty;
            }
        }

        private Material CriarMaterial(Shader shader, Color cor, string nome)
        {
            Material mat = new Material(shader) { name = nome };
            if (mat.HasProperty(ColorId))
                mat.SetColor(ColorId, cor);
            else
                mat.color = cor;
            materiais.Add(mat);
            return mat;
        }

        private void CriarPrimitiva(Transform pai, string nome, PrimitiveType tipo, Vector3 pos, Vector3 escala, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(tipo);
            Mesh talha = arte?.Talha(nome, tipo, escala);
            if (talha != null)
                go.GetComponent<MeshFilter>().sharedMesh = talha;
            go.name = nome;
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = mat;
        }

        private static Light CriarLuz(Transform pai, string nome, Vector3 pos, Color cor, float alcance, float intensidade)
        {
            GameObject go = new GameObject(nome);
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos;
            Light luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = cor;
            luz.range = alcance;
            luz.intensity = intensidade;
            return luz;
        }
    }
}
