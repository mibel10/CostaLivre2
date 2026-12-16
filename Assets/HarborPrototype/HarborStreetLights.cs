using Unity.Profiling;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class HarborStreetLights
    {
        private static readonly ProfilerMarker SelectMarker = new("Costa.City.SelectStreetLights");
        private const int MaxLights = 10;
        private const int ScatteringLights = 2;
        private const float Range = 18f;
        private const float Intensity = 11f;
        private const float OuterCone = 110;
        private const float InnerCone = 60;
        private static readonly int FogLightCount = Shader.PropertyToID("_CostaFogLightCount");
        private static readonly int FogLights = Shader.PropertyToID("_CostaFogLights");
        private static readonly int FogLightColor = Shader.PropertyToID("_CostaFogLightColor");
        private static readonly int FogWeights = Shader.PropertyToID("_CostaFogWeights");
        private const float ScanRange = CostaIndiceDePostes.Alcance;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Warm = new(1f, 0.72f, 0.36f);

        private readonly Transform root;
        private readonly CostaIndiceDePostes lamps = new();
        private readonly Material[] caladoDiffusers = new Material[3];
        private readonly float[] groupGlows = new float[4];
        private readonly CostaIndiceDePostes.Amostra[] proximas = new CostaIndiceDePostes.Amostra[MaxLights + 1];
        private readonly Light[] lights = new Light[MaxLights];
        private Vector3 ultimaVista;
        private bool alterada = true;
        private readonly Vector4[] fogLights = new Vector4[ScatteringLights];
        private readonly Vector4 corDoHalo;
        private int activeLights;
        private int previousBudget;
        private int posteComSombra = -1;
        private bool sombrasAntes;
        private int brightness = -1;

        internal Material Diffuser { get; }
        internal CostaLotesDePostes Lotes { get; } = new();

        internal HarborStreetLights(Transform root, Shader shader)
        {
            this.root = root;
            Color color = Warm.linear * Intensity;
            corDoHalo = new Vector4(color.r, color.g, color.b, Mathf.Cos(OuterCone * Mathf.Deg2Rad * 0.5f));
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
            indice = lamps.Inserir(position.x, position.y, position.z, group);
            alterada = true;
            if (group == 0)
                return Diffuser;
            return caladoDiffusers[group - 1] ??= new Material(Diffuser)
                { name = $"Difusor de Calado · {group}" };
        }

        internal static float Acendimento(float noite, int group)
        {
            if (group == 0)
                return noite;
            float atraso = .04f + (group - 1) * .16f;
            // Mantém a faixa completa à noite e apaga suavemente no amanhecer.
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(atraso, atraso + .52f, noite));
        }

        internal void Update(float night, Vector3 view, int budget, bool sombrasDePoste)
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
                        diffuser.SetColor(Emission, Warm * (2.65f * glow));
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
            if (!alterada && sombrasAntes == sombrasDePoste && budget == previousBudget && (view - ultimaVista).sqrMagnitude < .0625f)
                return;
            alterada = false;
            ultimaVista = view;
            previousBudget = budget;
            sombrasAntes = sombrasDePoste;
            int candidatos;
            using (SelectMarker.Auto())
                candidatos = lamps.Selecionar(view.x, view.y, view.z, groupGlows, budget + 1, proximas);
            int count = Mathf.Min(budget, candidatos);
            float limite = candidatos > count ? Mathf.Sqrt(proximas[count].Distancia2) : ScanRange;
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
            for (int i = 0; i < count; i++)
            {
                if (lights[i] == null) lights[i] = CreateLight();
                Light light = lights[i];
                var p = proximas[i];
                Vector3 ponto = new(p.X, p.Y, p.Z);
                Transform suporte = light.transform;
                if (!suporte.position.Equals(ponto)) suporte.position = ponto;
                float distancia = distancias[i];
                light.intensity = Intensity * groupGlows[p.Grupo] * AtenuacaoDaTroca(distancia, limite);
                var projetar = i == sombra ? LightShadows.Soft : LightShadows.None;
                if (light.shadows != projetar) light.shadows = projetar;
                if (i == sombra)
                    light.shadowStrength = Mathf.SmoothStep(0f, .61f,
                        (17f - distancia) / 6f) * groupGlows[p.Grupo];
                if (!light.enabled)
                    light.enabled = true;
            }
            TurnOffFrom(count);
            int fogCount = Mathf.Min(count, ScatteringLights);
            for (int i = 0; i < fogCount; i++)
                fogLights[i] = new Vector4(proximas[i].X, proximas[i].Y, proximas[i].Z, Range);
            if (fogCount > 0)
            {
                // Cada halo segue a emissão real, inclusive ao sair do orçamento.
                // Não transferir o brilho do poste aceso ao que ainda está apagado.
                Shader.SetGlobalVector(FogWeights, new Vector4(lights[0].intensity / Intensity,
                    fogCount > 1 ? lights[1].intensity / Intensity : 0f, 0f, 0f));
                Shader.SetGlobalVector(FogLightColor, corDoHalo);
                Shader.SetGlobalVectorArray(FogLights, fogLights);
            }
            Shader.SetGlobalFloat(FogLightCount, fogCount);
        }

        internal static float AtenuacaoDaTroca(float distancia, float limite) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Min((ScanRange - distancia) / 9f, (limite - distancia) / 4f));

        private Light CreateLight()
        {
            GameObject obj = new("Street lamp light");
            obj.transform.SetParent(root, false);
            obj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Light light = obj.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = Warm;
            light.intensity = Intensity;
            light.range = Range;
            light.spotAngle = OuterCone;
            light.innerSpotAngle = InnerCone;
            light.shadows = LightShadows.None;
            return light;
        }

        private void TurnOffFrom(int count)
        {
            for (int i = count; i < activeLights; i++)
                if (lights[i] != null) lights[i].enabled = false;
            if (count == 0 && activeLights != 0)
                Shader.SetGlobalFloat(FogLightCount, 0);
            activeLights = count;
            if (count == 0) posteComSombra = -1;
        }

        internal void Release()
        {
            Lotes.Liberar();
            TurnOffFrom(0);
            foreach (Light light in lights)
                if (light != null)
                    Object.Destroy(light.gameObject);
            foreach (var diffuser in caladoDiffusers)
                Object.Destroy(diffuser);
            Object.Destroy(Diffuser);
        }
    }
}
