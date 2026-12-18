using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaEventosMundo
    {
        private readonly GameObject raiz;
        private readonly GameObject grupoBlitz;
        private readonly GameObject grupoCarnaval;
        private readonly Light[] luzesBlitz;
        private readonly Light[] luzesCarnaval;
        private readonly AudioSource audioTrovao;
        private readonly AudioClip clipTrovao;

        private static readonly Color CorDaRonda = new(.25f, .94f, .81f);
        private CostaWorldBeacon baliza;
        private CostaRondaUrbana.Guia guia, guiaHud;
        private CostaRondaUrbana rotaSolo;
        private int seqRota, sinalRota, etapaVisivel = -1;
        private int distancia, distanciaHud = -1, faseHud = -1;
        private float rumo, renovarDistanciaEm;

        private float proximoTrovao = 9f;
        private float tempoPisca;
        // Só este controlador ativa os dois grupos e escreve nas suas luzes.
        private bool blitzVisivel, carnavalVisivel, carnavalFixo;
        private int faseBlitz = -1;
        private Transform ancoraVisivel;
        private CostaPassagemBlitz passagemBlitz;
        private CostaPremioEventoSolo premioSolo;
        private bool? soloAnterior;
        private int ultimaSeqObjetivo;
        private Texture2D fundoHud;
        private GUIStyle estiloHud;
        private readonly GUIContent textoHud = new();
        private int ultimoTipoHud = -1;
        private int ultimoSegundosHud = -1;

        internal float IntensidadeTemporal { get; private set; }

        private readonly HarborBlockout arte;

        internal CostaEventosMundo(Transform pai, HarborBlockout arte)
        {
            this.arte = arte;
            raiz = new GameObject("Eventos da cidade");
            if (pai != null)
                raiz.transform.SetParent(pai, false);

            grupoBlitz = new GameObject("Blitz policial");
            grupoBlitz.transform.SetParent(raiz.transform, false);
            Material matCone = arte.MaterialDeCena(new Color(0.95f, 0.38f, 0.08f));
            Material matBarreira = arte.MaterialDeCena(new Color(0.92f, 0.92f, 0.94f));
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
            Material matPilar = arte.MaterialDeCena(new Color(0.96f, 0.22f, 0.56f));
            Material matTopo = arte.MaterialDeCena(new Color(0.98f, 0.78f, 0.14f));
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
            float dt, out bool disparouBlitz, out bool concluiuObjetivo, int sinalHost, bool livre)
        {
            disparouBlitz = false;
            concluiuObjetivo = false;
            bool solo = sinalHost < 0;
            // As sequências começam em 1 tanto no solo quanto na sala.
            // Um ingresso/saída de sala não herda recibos nem carimbos.
            if (soloAnterior.HasValue && soloAnterior.Value != solo) Reset();
            soloAnterior = solo;

            TipoEventoCidade tipo = estado != null && estado.restante > 0f
                ? (TipoEventoCidade)estado.tipo
                : TipoEventoCidade.Nenhum;

            float alvoTemporal = tipo == TipoEventoCidade.TemporalOrla ? 1f : 0f;
            IntensidadeTemporal = Mathf.MoveTowards(IntensidadeTemporal, alvoTemporal, dt * 0.35f);
            tempoPisca += dt;

            AtualizarCenario(tipo, estado);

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

            float agora = Time.unscaledTime;
            if (solo)
                premioSolo.Atualizar(tipo == TipoEventoCidade.Nenhum ? 0 : estado.sequence, false, agora);

            if (CostaRondaUrbana.Suporta(tipo))
            {
                bool completou = AtualizarRota(estado, tipo, jogadorPos, car, dt, sinalHost, livre);
                concluiuObjetivo = solo && premioSolo.Atualizar(estado.sequence, completou, agora);
                return;
            }
            if (seqRota != 0) LimparRota();
            if (tipo == TipoEventoCidade.Nenhum || estado == null)
                return;

            bool objetivo = false;
            switch (tipo)
            {
                case TipoEventoCidade.BlitzPolicial:
                    if (!solo || livre)
                    {
                        float dist = Vector3.Distance(jogadorPos, new Vector3(estado.x, estado.y, estado.z));
                        float vel = car != null ? car.Speed : 0f;
                        objetivo = passagemBlitz.Atualizar(estado.sequence, dist, nivelProcurado, vel,
                            estado.restante, out disparouBlitz);
                    }
                    break;

                case TipoEventoCidade.TemporalOrla:
                    objetivo = estado.restante <= 5f;
                    break;

                case TipoEventoCidade.CarnavalOrla:
                    objetivo = Vector3.Distance(jogadorPos, new Vector3(estado.x, estado.y, estado.z)) <=
                        CostaEventosCidadeRegras.RaioCarnaval;
                    break;
            }
            if (solo)
                concluiuObjetivo = premioSolo.Atualizar(estado.sequence, livre && objetivo, agora);
            else if (ultimaSeqObjetivo != estado.sequence && objetivo)
            {
                ultimaSeqObjetivo = estado.sequence;
                concluiuObjetivo = true;
            }
        }

        private void AtualizarCenario(TipoEventoCidade tipo, CostaEventoCidadeFrame estado)
        {
            bool blitz = tipo == TipoEventoCidade.BlitzPolicial;
            bool carnaval = tipo == TipoEventoCidade.CarnavalOrla;
            if (blitzVisivel != blitz)
            {
                grupoBlitz.SetActive(blitz);
                blitzVisivel = blitz;
                faseBlitz = -1;
                if (blitz) ancoraVisivel = grupoBlitz.transform;
            }
            if (carnavalVisivel != carnaval)
            {
                grupoCarnaval.SetActive(carnaval);
                carnavalVisivel = carnaval;
                carnavalFixo = false;
                if (carnaval) ancoraVisivel = grupoCarnaval.transform;
            }
            if (!blitz && !carnaval) return;

            // Compare no mundo (inclusive se o pai se moveu), sem tolerância.
            var centro = new Vector3(estado.x, estado.y, estado.z);
            if (!ancoraVisivel.position.Equals(centro)) ancoraVisivel.position = centro;
            bool fixo = CostaTvSettings.ReduzirClaroes;
            if (blitz)
            {
                int fase = fixo ? 2 : (Mathf.FloorToInt(tempoPisca * 2f) & 1);
                if (fase == faseBlitz) return;
                faseBlitz = fase;
                luzesBlitz[0].intensity = fixo ? 1.6f : fase == 0 ? 2.6f : 0.35f;
                luzesBlitz[1].intensity = fixo ? 1.6f : fase == 0 ? 0.35f : 2.6f;
                return;
            }
            if (fixo && carnavalFixo) return;
            carnavalFixo = fixo;
            for (int i = 0; i < luzesCarnaval.Length; i++)
                luzesCarnaval[i].intensity = fixo ? 1.8f : 1.4f + 0.7f * Mathf.Sin(tempoPisca * 3f + i * 1.4f);
        }

        private void LimparRota()
        {
            if (etapaVisivel >= 0) baliza.Set(null);
            rotaSolo = default;
            seqRota = sinalRota = 0;
            etapaVisivel = faseHud = distanciaHud = -1;
            renovarDistanciaEm = 0f;
        }

        // Só o solo calcula progresso local. Na sala até a seta segue o
        // último carimbo do anfitrião, não a trajetória prevista da câmera.
        private bool AtualizarRota(CostaEventoCidadeFrame estado, TipoEventoCidade tipo, Vector3 posicao,
            CostaVehicle car, float dt, int sinalHost, bool livre)
        {
            if (seqRota != estado.sequence)
            {
                LimparRota();
                seqRota = estado.sequence;
            }
            Vector3 ponto = car != null ? car.Root.position : posicao;
            if (sinalHost < 0)
            {
                rotaSolo.Avancar(tipo, dt, ponto.x, ponto.y, ponto.z, livre && car == null,
                    livre && car != null && !car.Wrecked, car != null ? car.SignedSpeed : 0f);
                sinalRota = premioSolo.Pago ? CostaRondaUrbana.Recebido : rotaSolo.Sinal(tipo);
            }
            else sinalRota = sinalHost;

            if (sinalRota >= CostaRondaUrbana.Entregue)
            {
                if (etapaVisivel >= 0) baliza.Set(null);
                etapaVisivel = -1;
                // A sala já emite o crédito ao validar a chegada. No solo,
                // só uma gravação confirma a entrega.
                return sinalHost < 0 && sinalRota == CostaRondaUrbana.Entregue;
            }

            int etapa = sinalRota / 100;
            var indicacao = CostaRondaUrbana.Orientar(tipo, etapa, ponto.x, ponto.z, out var alvo);
            if (etapaVisivel != etapa || indicacao != guia)
            {
                guia = indicacao;
                etapaVisivel = etapa;
                baliza ??= new CostaWorldBeacon(raiz.transform, CorDaRonda);
                float raio = guia == CostaRondaUrbana.Guia.Objetivo ? CostaRondaUrbana.Raio(tipo, etapa) : .72f;
                baliza.Set(new Vector3(alvo.X, .07f, alvo.Z), raio);
            }
            if (!CostaTvSettings.ReduzirClaroes) baliza.Update(tempoPisca);
            distancia = Mathf.RoundToInt(Mathf.Sqrt(alvo.Distancia2(ponto.x, ponto.z)));
            rumo = Mathf.Atan2(alvo.X - ponto.x, alvo.Z - ponto.z) * Mathf.Rad2Deg;
            return false;
        }

        internal void ResultadoDoPremioSolo(bool gravou)
        {
            premioSolo.Confirmar(gravou, Time.unscaledTime);
            if (gravou && seqRota != 0 && sinalRota == CostaRondaUrbana.Entregue)
                sinalRota = CostaRondaUrbana.Recebido;
        }

        private string Instrucao(TipoEventoCidade tipo, int etapa)
        {
            if (etapa == CostaRondaUrbana.Recebido / 100) return CostaText.L("Route finished", "Percurso concluído");
            if (etapa == CostaRondaUrbana.Entregue / 100) return CostaText.L("Saving reward…", "Salvando prêmio…");
            if (tipo == TipoEventoCidade.RitmoDaLinha)
                return etapa == 2 ? CostaText.L("Stop for 1.5 s", "Pare por 1,5 s")
                    : CostaText.L("Drive: 11–43 km/h", "Dirija: 11–43 km/h");
            if (guia == CostaRondaUrbana.Guia.SaidaNorte)
                return CostaText.L("Exit for market", "Saia para a feira");
            if (guia != CostaRondaUrbana.Guia.Objetivo)
                return CostaText.L("Walk into club", "Entre no clube");
            return etapa switch
            {
                0 => CostaText.L("Walk to bus stop", "A pé até o abrigo"),
                1 => CostaText.L("Stamp at board", "Carimbe no mural"),
                _ => CostaText.L("Deliver on foot", "A pé até a feira")
            };
        }

        private static void DesenharSeta(Vector2 centro, float angulo)
        {
            Matrix4x4 anterior = GUI.matrix;
            GUIUtility.RotateAroundPivot(angulo, centro);
            GUI.DrawTexture(new Rect(centro.x - 1.5f, centro.y - 7f, 3f, 16f), Texture2D.whiteTexture);
            Vector2 ponta = centro + new Vector2(0f, -9f);
            GUIUtility.RotateAroundPivot(42f, ponta);
            GUI.DrawTexture(new Rect(ponta.x - 1.5f, ponta.y, 3f, 10f), Texture2D.whiteTexture);
            GUIUtility.RotateAroundPivot(-84f, ponta);
            GUI.DrawTexture(new Rect(ponta.x - 1.5f, ponta.y, 3f, 10f), Texture2D.whiteTexture);
            GUI.matrix = anterior;
        }

        internal void DesenharHud(CostaEventoCidadeFrame estado, Camera camera)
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
                    wordWrap = false,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                estiloHud.normal.textColor = new Color(0.98f, 0.94f, 0.84f);
            }

            int seg = Mathf.CeilToInt(estado.restante);
            var tipo = (TipoEventoCidade)estado.tipo;
            bool rota = CostaRondaUrbana.Suporta(tipo);
            int fase = rota ? sinalRota / 100 : -1;
            bool guiando = rota && fase < CostaRondaUrbana.Etapas;
            if (estado.tipo != ultimoTipoHud || seg != ultimoSegundosHud || fase != faseHud || guia != guiaHud ||
                (guiando && distanciaHud != distancia && Time.unscaledTime >= renovarDistanciaEm))
            {
                ultimoTipoHud = estado.tipo;
                ultimoSegundosHud = seg;
                faseHud = fase;
                guiaHud = guia;
                distanciaHud = distancia;
                renovarDistanciaEm = Time.unscaledTime + .25f;
                string titulo = TituloDoEvento(tipo);
                textoHud.text = guiando ? $"{titulo}\n{seg}s · {fase + 1}/{CostaRondaUrbana.Etapas} · {distancia} m\n{Instrucao(tipo, fase)}"
                    : rota ? $"{titulo}\n{Instrucao(tipo, fase)}" : $"{titulo}\n{seg}s";
            }

            // A faixa central pertence à bússola e às instruções da missão.
            // No toque, reserve também o saldo abaixo do mapa e não alcance
            // o controle virtual (FaixaAndroid = 210, em unidades do HUD).
            var layout = CostaHudLayout.Current;
            var safe = layout.Safe;
            var mapa = layout.MiniMapa(1f);
            float largura = mapa.width;
            float altura = guiando ? (layout.Xbox ? 62f : layout.Android ? 40f : 48f) : (layout.Xbox ? 46f : 34f);
            float x = mapa.x;
            float y = mapa.yMax + (layout.Android ? 34f : 7f);
            float recuo = guiando ? 24f : 0f;
            estiloHud.fontSize = layout.Xbox ? 15 : layout.Android ? 10 : 12;
            Matrix4x4 matriz = GUI.matrix;
            Color anterior = GUI.color;
            Vector2 origem = safe.TopLeft;
            GUI.matrix = Matrix4x4.TRS(new Vector3(origem.x, origem.y, 0f), Quaternion.identity,
                new Vector3(safe.Scale, safe.Scale, 1f));
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x, y, largura, altura), fundoHud);
            GUI.Label(new Rect(x + recuo, y, largura - recuo, altura), textoHud, estiloHud);
            if (guiando)
            {
                GUI.color = CorDaRonda;
                if (distancia > 0 && camera != null)
                    DesenharSeta(new Vector2(x + 14f, y + altura * .5f), rumo - camera.transform.eulerAngles.y);
                if (sinalRota % 100 > 0)
                    GUI.DrawTexture(new Rect(x, y + altura - 3f, largura * ((sinalRota % 100) * .01f), 3f), Texture2D.whiteTexture);
            }
            GUI.matrix = matriz;
            GUI.color = anterior;
        }

        internal void Reset()
        {
            IntensidadeTemporal = 0f;
            LimparRota();
            passagemBlitz = default;
            premioSolo = default;
            soloAnterior = null;
            ultimaSeqObjetivo = 0;
            proximoTrovao = 9f;
            tempoPisca = 0f;
            blitzVisivel = carnavalVisivel = carnavalFixo = false;
            faseBlitz = -1;
            ancoraVisivel = null;
            if (grupoBlitz != null)
                grupoBlitz.SetActive(false);
            if (grupoCarnaval != null)
                grupoCarnaval.SetActive(false);
        }

        internal void Release()
        {
            baliza?.Dispose();
            if (fundoHud != null)
            {
                Object.Destroy(fundoHud);
                fundoHud = null;
            }
            if (raiz != null)
                Object.Destroy(raiz);
        }

        internal static string TituloDoEvento(TipoEventoCidade tipo)
        {
            switch (tipo)
            {
                case TipoEventoCidade.BlitzPolicial:
                    return CostaText.L("Police Checkpoint", "Blitz policial");
                case TipoEventoCidade.TemporalOrla:
                    return CostaText.L("Coastal Storm", "Temporal na orla");
                case TipoEventoCidade.CarnavalOrla:
                    return CostaText.L("Waterfront Carnival", "Carnaval na orla");
                case TipoEventoCidade.CorreioDoClube:
                    return CostaText.L("Club mail", "Correio do clube");
                case TipoEventoCidade.RitmoDaLinha:
                    return CostaText.L("Line 02 flow", "Ritmo da linha");
                default:
                    return string.Empty;
            }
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
            {
                col.enabled = false;
                Object.Destroy(col);
            }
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
