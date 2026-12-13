using System.Collections.Generic;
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
        private const float ScanRange = 66f;
        private const float ScanRangeSquared = ScanRange * ScanRange;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Warm = new(1f, 0.72f, 0.36f);

        private readonly Transform root;
        private readonly List<(Vector3 Position, int Group)> lamps = new();
        private readonly Material[] caladoDiffusers = new Material[3];
        private readonly float[] groupGlows = new float[4];
        private readonly int[] nearestGroup = new int[MaxLights + 1];
        private readonly Light[] lights = new Light[MaxLights];
        private readonly Vector3[] nearest = new Vector3[MaxLights + 1];
        private readonly float[] distances = new float[MaxLights + 1];
        private readonly Vector4[] fogLights = new Vector4[ScatteringLights];
        private int activeLights;
        private int previousBudget;
        private double nextScan;
        private int brightness = -1;

        internal Material Diffuser { get; }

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

        internal Material Add(Vector3 position)
        {
            // Três fileiras a partir da margem para o interior; o restante da cidade não muda.
            Rect limite = CostaCity.Districts[CostaCity.RegiaoCalado].Area;
            bool calado = position.z >= limite.yMin && position.z <= limite.yMax &&
                position.x >= limite.xMin && position.x <= limite.xMax + 1f;
            int group = calado ? (position.x >= 20f ? 1 : position.x >= -35f ? 2 : 3) : 0;
            lamps.Add((position, group));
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

        internal void Update(float night, Vector3 view, int budget)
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
                nextScan = 0;
            }

            if (level == 0 || budget <= 0)
            {
                TurnOffFrom(0);
                previousBudget = 0;
                return;
            }

            budget = Mathf.Min(budget, MaxLights);
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextScan && budget == previousBudget)
                return;
            previousBudget = budget;
            nextScan = now + 0.23;
            int candidatos = SelectNearest(view, budget + 1);
            int count = Mathf.Min(budget, candidatos);
            float limite = candidatos > count ? Mathf.Sqrt(distances[count]) : ScanRange;
            for (int i = 0; i < count; i++)
            {
                if (lights[i] == null) lights[i] = CreateLight();
                Light light = lights[i];
                light.transform.position = nearest[i];
                light.intensity = Intensity * groupGlows[nearestGroup[i]] * AtenuacaoDaTroca(Mathf.Sqrt(distances[i]), limite);
                if (!light.enabled)
                    light.enabled = true;
            }
            TurnOffFrom(count);
            int fogCount = Mathf.Min(count, ScatteringLights);
            for (int i = 0; i < fogCount; i++)
                fogLights[i] = new Vector4(nearest[i].x, nearest[i].y, nearest[i].z, Range);
            if (fogCount > 0)
            {
                // Cada halo segue a emissão real, inclusive ao sair do orçamento.
                // Não transferir o brilho do poste aceso ao que ainda está apagado.
                Shader.SetGlobalVector(FogWeights, new Vector4(lights[0].intensity / Intensity,
                    fogCount > 1 ? lights[1].intensity / Intensity : 0f, 0f, 0f));
                Color color = Warm.linear * Intensity;
                Shader.SetGlobalVector(FogLightColor, new Vector4(color.r, color.g, color.b,
                    Mathf.Cos(OuterCone * Mathf.Deg2Rad * 0.5f)));
                Shader.SetGlobalVectorArray(FogLights, fogLights);
            }
            Shader.SetGlobalFloat(FogLightCount, fogCount);
        }

        internal static float AtenuacaoDaTroca(float distancia, float limite) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Min((ScanRange - distancia) / 9f, (limite - distancia) / 4f));

        private int SelectNearest(Vector3 view, int budget)
        {
            using var profiling = SelectMarker.Auto();
            int count = 0;
            foreach (var lamp in lamps)
            {
                if (groupGlows[lamp.Group] <= .001f)
                    continue;
                Vector3 position = lamp.Position;
                float distance = (position - view).sqrMagnitude;
                if (distance > ScanRangeSquared || (count == budget && distance >= distances[count - 1]))
                    continue;

                int insert = Mathf.Min(count, budget - 1);
                while (insert > 0 && distance < distances[insert - 1])
                {
                    nearest[insert] = nearest[insert - 1];
                    nearestGroup[insert] = nearestGroup[insert - 1];
                    distances[insert] = distances[insert - 1];
                    insert--;
                }
                nearest[insert] = position;
                nearestGroup[insert] = lamp.Group;
                distances[insert] = distance;
                count = Mathf.Min(count + 1, budget);
            }
            return count;
        }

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
        }

        internal void Release()
        {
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
