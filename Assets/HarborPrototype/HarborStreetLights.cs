using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace CostaLivre
{
    internal sealed class HarborStreetLights
    {
        private static readonly ProfilerMarker SelectMarker = new("Costa.City.SelectStreetLights");
        private const int MaxLights = 48;
        private const int MaxHdrpRtShadows = 10;
        private const float HdrpLumenScale = 320f;
        private const int ScatteringLights = 6;
        private const float Range = 18f;
        private const float Intensity = 11f;
        private const float OuterCone = 110;
        private const float InnerCone = 60;
        private static readonly int FogLightCount = Shader.PropertyToID("_CostaFogLightCount");
        private static readonly int FogLights = Shader.PropertyToID("_CostaFogLights");
        private static readonly int FogLightColor = Shader.PropertyToID("_CostaFogLightColor");
        private static readonly int FogWeights = Shader.PropertyToID("_CostaFogWeights");
        private static readonly int FogWeightsB = Shader.PropertyToID("_CostaFogWeightsB");
        private const float ScanRange = CostaIndiceDePostes.Alcance;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Color[] CorDosPostes =
        {
            new(1f, .72f, .36f),                         // rodovia
            new(.86f, .91f, .72f), new(.92f, .84f, .61f), new(1f, .75f, .48f), // Calado
            new(.77f, .87f, 1f), new(1f, .72f, .61f),  // Vértice, Costa Rosa
            new(1f, .78f, .47f),                        // Santa Luz
        };

        private readonly Transform root;
        private readonly CostaIndiceDePostes lamps = new();
        private readonly Material[] caladoDiffusers = new Material[CorDosPostes.Length - 1];
        private readonly float[] groupGlows = new float[CorDosPostes.Length];
        private readonly CostaIndiceDePostes.Amostra[] proximas = new CostaIndiceDePostes.Amostra[MaxLights + 1];
        private readonly bool hdrpAtivo = GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset;
        private readonly Light[] lights = new Light[MaxLights];
        private readonly HDAdditionalLightData[] hdLights = new HDAdditionalLightData[MaxLights];
        private readonly CostaLuzDetalhe.EscalarDoPoste[] intensidades = new CostaLuzDetalhe.EscalarDoPoste[MaxLights];
        private readonly CostaLuzDetalhe.EscalarDoPoste[] penumbras = new CostaLuzDetalhe.EscalarDoPoste[MaxLights];
        private readonly CostaIndiceDePostes.Amostra[] principais = new CostaIndiceDePostes.Amostra[MaxLights];
        private readonly CostaIndiceDePostes.Amostra[] secundarias = new CostaIndiceDePostes.Amostra[MaxLights];
        private Vector3 ultimaVista;
        private Vector3? ultimaVistaP2;
        private bool alterada = true;
        private readonly Vector4[] fogLights = new Vector4[ScatteringLights];
        private readonly Vector4[] coresDosHalos = new Vector4[ScatteringLights];
        private static readonly Vector4[] PaletaDosHalos = CriarPaletaDosHalos();
        // O estado global não pode manter um mundo antigo vivo.
        private static object donoDoHalo;
        private readonly object publicacaoDosHalos = new();
        private int halosPublicados = -1;
        private Vector4 pesosDosHalos, pesosDosHalosB;
        private int activeLights;
        private int previousBudget;
        private int posteComSombra = -1;
        private bool sombrasAntes;
        private bool rtAntes;
        private int brightness = -1;

        internal Material Diffuser { get; }
        internal CostaLotesDePostes Lotes { get; } = new();

        internal HarborStreetLights(Transform root, Shader shader)
        {
            this.root = root;
            Material authored = Resources.Load<Material>("Harbor/StreetLamp");
            Diffuser = authored != null ? new Material(authored) : new Material(shader);
            Diffuser.name = "Street lamp diffuser";
            Diffuser.color = new Color(0.50f, 0.49f, 0.43f);
            Diffuser.EnableKeyword("_EMISSION");
            Diffuser.SetColor(Emission, Color.black);
        }

        internal void Alimentar(int id, bool ligado)
        {
            alterada |= lamps.Alimentar(id, ligado);
            Lotes.Invalidar(id);
        }

        internal Material Add(Vector3 position, out int indice)
        {
            // Três fileiras a partir da margem para o interior; o restante da cidade não muda.
            Rect limite = CostaCity.Districts[CostaCity.RegiaoCalado].Area;
            bool calado = position.z >= limite.yMin && position.z <= limite.yMax &&
                position.x >= limite.xMin && position.x <= limite.xMax + 1f;
            int group = calado ? (position.x >= 20f ? 1 : position.x >= -35f ? 2 : 3) : 0;
            if (!calado)
                group = CostaCity.RegionAt(position) switch { 1 => 4, 2 => 5, 4 => 6, _ => 0 };
            indice = lamps.Inserir(position.x, position.y, position.z, group);
            alterada = true;
            if (group == 0)
                return Diffuser;
            Material diffuser = caladoDiffusers[group - 1];
            if (diffuser == null)
            {
                diffuser = new Material(Diffuser) { name = $"Difusor da rua · {group}" };
                // Uma fileira montada após a primeira atualização herda a
                // emissão da rodovia na cópia. Aplique a própria fase imediatamente.
                diffuser.SetColor(Emission, CorDosPostes[group] * (2.65f * groupGlows[group]));
                caladoDiffusers[group - 1] = diffuser;
            }
            return diffuser;
        }

        internal static float Acendimento(float noite, int group)
        {
            if (group == 0 || group >= 4)
                return noite;
            float atraso = .04f + (group - 1) * .16f;
            // Mantém a faixa completa à noite e apaga suavemente no amanhecer.
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(atraso, atraso + .52f, noite));
        }

        internal void Update(float night, Vector3 view, int budget, bool sombrasDePoste, Vector3? vista2 = null)
        {
            int level = Mathf.RoundToInt(CostaClimaVisual.Unidade(night) * 32);
            if (brightness != level)
            {
                brightness = level;
                for (int group = 0; group < groupGlows.Length; group++)
                {
                    float glow = Acendimento(level / 32f, group);
                    groupGlows[group] = glow;
                    Material diffuser = group == 0 ? Diffuser : caladoDiffusers[group - 1];
                    if (diffuser != null)
                        diffuser.SetColor(Emission, CorDosPostes[group] * (2.65f * glow));
                }
                alterada = true;
            }

            if (level == 0 || budget <= 0)
            {
                TurnOffFrom(0);
                previousBudget = 0;
                return;
            }

            budget = Mathf.Min(budget, MaxLights);
            // HarborRun já limita a chamada por tempo e por deslocamento.
            // Um segundo cronômetro aqui deixava os faróis quase 18 m para trás.
            bool segundaMudou = vista2.HasValue != ultimaVistaP2.HasValue ||
                vista2.HasValue && (vista2.Value - ultimaVistaP2.GetValueOrDefault()).sqrMagnitude >= .0625f;
            bool rtAtivo = hdrpAtivo && CostaHdrpRayTracing.RayTracingAtivo;
            if (!alterada && !segundaMudou && sombrasAntes == sombrasDePoste && rtAntes == rtAtivo && budget == previousBudget &&
                (view - ultimaVista).sqrMagnitude < .0625f)
                return;
            alterada = false;
            ultimaVista = view;
            ultimaVistaP2 = vista2;
            previousBudget = budget;
            sombrasAntes = sombrasDePoste;
            rtAntes = rtAtivo;
            int candidatos;
            bool dupla = vista2.HasValue && budget >= 2 && (vista2.Value - view).sqrMagnitude > 9f * 9f;
            using (SelectMarker.Auto())
                if (dupla)
                {
                    Vector3 segunda = vista2.Value;
                    int a = lamps.Selecionar(view.x, view.y, view.z, groupGlows, budget, principais);
                    int b = lamps.Selecionar(segunda.x, segunda.y, segunda.z, groupGlows, budget, secundarias);
                    candidatos = CostaIndiceDePostes.UnirVistas(principais, a, secundarias, b, budget, proximas);
                }
                else
                    candidatos = lamps.Selecionar(view.x, view.y, view.z, groupGlows, budget + 1, proximas);
            int count = Mathf.Min(budget, candidatos);
            float limite = !dupla && candidatos > count ? Mathf.Sqrt(proximas[count].Distancia2) : ScanRange;
            // Mesmas distâncias para a seleção, a atenuação e a penumbra.
            System.Span<float> distancias = stackalloc float[MaxLights];
            int primeiro = -1, mantido = -1;
            for (int i = 0; i < count; i++)
            {
                var p = proximas[i];
                float distancia = distancias[i] = Mathf.Sqrt(p.Distancia2);
                if (!sombrasDePoste) continue;
                bool anterior = p.Id == posteComSombra;
                // Depois do primeiro elegível só o poste anterior pode mudar a escolha.
                if (primeiro >= 0 && !anterior) continue;
                if (groupGlows[p.Grupo] < .25f || !CostaLuzDetalhe.SombraDoPoste(sombrasDePoste, level / 32f,
                    distancia, anterior)) continue;
                if (anterior) mantido = i;
                if (primeiro < 0) primeiro = i;
            }
            int sombra = mantido < 0 || primeiro >= 0 && CostaLuzDetalhe.TrocarPoste(
                distancias[primeiro], distancias[mantido]) ? primeiro : mantido;
            posteComSombra = sombra >= 0 ? proximas[sombra].Id : -1;
            bool rtSombras = rtAtivo && sombrasDePoste;
            int sombrasRtAtivas = 0;
            float escalaIntensidade = hdrpAtivo ? HdrpLumenScale : 1f;
            for (int i = 0; i < count; i++)
            {
                if (lights[i] == null)
                {
                    lights[i] = CreateLight(out hdLights[i]);
                    intensidades[i] = default;
                    penumbras[i] = default;
                }
                Light light = lights[i];
                HDAdditionalLightData hd = hdLights[i];
                var p = proximas[i];
                Vector3 ponto = new(p.X, p.Y, p.Z);
                Transform suporte = light.transform;
                if (!suporte.position.Equals(ponto)) suporte.position = ponto;
                float distancia = distancias[i];
                Color cor = CorDosPostes[p.Grupo];
                if (light.color != cor) light.color = cor;
                float intensidade = Intensity * escalaIntensidade * groupGlows[p.Grupo] * AtenuacaoDaTroca(distancia, limite);
                if (intensidades[i].DeveEnviar(intensidade)) light.intensity = intensidade;
                bool projetarSombra;
                if (rtSombras)
                {
                    projetarSombra = sombrasRtAtivas < MaxHdrpRtShadows && groupGlows[p.Grupo] >= .25f && distancia <= 45f;
                    if (projetarSombra) sombrasRtAtivas++;
                }
                else
                    projetarSombra = i == sombra;
                var projetar = projetarSombra ? LightShadows.Soft : LightShadows.None;
                if (light.shadows != projetar) light.shadows = projetar;
                if (hd != null)
                {
                    if (hd.useRayTracedShadows != (rtSombras && projetarSombra))
                        hd.useRayTracedShadows = rtSombras && projetarSombra;
                    if (!hd.affectsVolumetric)
                        hd.affectsVolumetric = true;
                }
                if (projetarSombra)
                {
                    float forca = Mathf.SmoothStep(0f, .61f, (rtSombras ? 45f - distancia : 17f - distancia) / 6f) * groupGlows[p.Grupo];
                    if (penumbras[i].DeveEnviar(forca)) light.shadowStrength = forca;
                }
                if (!light.enabled)
                    light.enabled = true;
            }
            TurnOffFrom(count);
            PublicarHalos(Mathf.Min(count, ScatteringLights));
        }

        private static Vector4[] CriarPaletaDosHalos()
        {
            float cone = Mathf.Cos(OuterCone * Mathf.Deg2Rad * .5f);
            var paleta = new Vector4[CorDosPostes.Length];
            for (int i = 0; i < paleta.Length; i++)
            {
                Color cor = CorDosPostes[i].linear * Intensity;
                paleta[i] = new Vector4(cor.r, cor.g, cor.b, cone);
            }
            return paleta;
        }

        private void PublicarHalos(int count)
        {
            // Os uniforms são globais: reenvie ao trocar de mundo ou reentrar
            // depois de apagar tudo. Não comparar vetores com tolerância.
            bool mesmoDono = donoDoHalo == publicacaoDosHalos;
            if (count > 0)
            {
                bool enviarLuzes = !mesmoDono || halosPublicados <= 0;
                bool enviarCores = enviarLuzes;
                for (int i = 0; i < count; i++)
                {
                    var p = proximas[i];
                    var posicao = new Vector4(p.X, p.Y, p.Z, Range);
                    Vector4 cor = PaletaDosHalos[p.Grupo];
                    if (!fogLights[i].Equals(posicao))
                    {
                        fogLights[i] = posicao;
                        enviarLuzes = true;
                    }
                    if (!coresDosHalos[i].Equals(cor))
                    {
                        coresDosHalos[i] = cor;
                        enviarCores = true;
                    }
                }
                // Cada halo segue a intensidade real, mesmo na troca de orçamento.
                float baseIntensidade = hdrpAtivo ? Intensity * HdrpLumenScale : Intensity;
                float W(int idx) => idx < count && lights[idx] != null ? lights[idx].intensity / baseIntensidade : 0f;
                var pesos = new Vector4(W(0), W(1), W(2), W(3));
                var pesosB = new Vector4(W(4), W(5), 0f, 0f);
                if (!mesmoDono || halosPublicados <= 0 || !pesosDosHalos.Equals(pesos))
                {
                    Shader.SetGlobalVector(FogWeights, pesos);
                    pesosDosHalos = pesos;
                }
                if (!mesmoDono || halosPublicados <= 0 || !pesosDosHalosB.Equals(pesosB))
                {
                    Shader.SetGlobalVector(FogWeightsB, pesosB);
                    pesosDosHalosB = pesosB;
                }
                if (enviarCores) Shader.SetGlobalVectorArray(FogLightColor, coresDosHalos);
                if (enviarLuzes) Shader.SetGlobalVectorArray(FogLights, fogLights);
            }
            else if (!mesmoDono || halosPublicados != 0)
            {
                Shader.SetGlobalVector(FogWeights, Vector4.zero);
                Shader.SetGlobalVector(FogWeightsB, Vector4.zero);
                pesosDosHalos = pesosDosHalosB = Vector4.zero;
            }
            if (!mesmoDono || halosPublicados != count)
                Shader.SetGlobalFloat(FogLightCount, count);
            halosPublicados = count;
            donoDoHalo = publicacaoDosHalos;
        }

        internal static float AtenuacaoDaTroca(float distancia, float limite) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Min((ScanRange - distancia) / 9f, (limite - distancia) / 4f));

        private Light CreateLight(out HDAdditionalLightData hd)
        {
            GameObject obj = new("Street lamp light");
            obj.transform.SetParent(root, false);
            obj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Light light = obj.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = CorDosPostes[0];
            light.intensity = hdrpAtivo ? Intensity * HdrpLumenScale : Intensity;
            light.range = Range;
            light.spotAngle = OuterCone;
            light.innerSpotAngle = InnerCone;
            light.shadows = LightShadows.None;
            hd = null;
            if (hdrpAtivo)
            {
                hd = obj.AddComponent<HDAdditionalLightData>();
                HDAdditionalLightData.InitDefaultHDAdditionalLightData(hd);
                light.lightUnit = LightUnit.Lumen;
                light.intensity = Intensity * HdrpLumenScale;
                hd.affectsVolumetric = true;
                hd.volumetricDimmer = 1.4f;
                hd.SetShadowResolution(512);
                hd.numRayTracingSamples = 1;
                hd.filterTracedShadow = true;
            }
            return light;
        }

        private void TurnOffFrom(int count)
        {
            for (int i = count; i < activeLights; i++)
                if (lights[i] != null) lights[i].enabled = false;
            if (count == 0 && activeLights != 0)
                PublicarHalos(0);
            activeLights = count;
            if (count == 0) posteComSombra = -1;
        }

        internal void Release()
        {
            Lotes.Liberar();
            TurnOffFrom(0);
            if (donoDoHalo == publicacaoDosHalos) donoDoHalo = null;
            foreach (Light light in lights)
                if (light != null)
                    Object.Destroy(light.gameObject);
            foreach (var diffuser in caladoDiffusers)
                Object.Destroy(diffuser);
            Object.Destroy(Diffuser);
        }
    }
}
