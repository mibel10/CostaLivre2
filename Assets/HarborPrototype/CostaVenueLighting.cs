using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace CostaLivre
{
    internal sealed class CostaVenueLighting
    {
        private static readonly ProfilerMarker SelectMarker = new("Costa.City.SelectVenueLighting");
        private const float HdrpLumenScale = 260f;

        private sealed class Venue
        {
            internal Bounds Area;
            internal Light Key, Fill;
            internal HDAdditionalLightData KeyHd, FillHd;
            internal float Intensity;
            internal int Opens, Closes;
            internal Color Day, Evening;
            internal Color FillDay, FillEvening;
        }

        private readonly List<Venue> venues = new(10);
        // O mesmo plano que abre a porta governa a persiana. Sem Update por vitrine.
        private readonly List<(CostaInteriorPlan Plano, GameObject Cortina)> vitrines = new(12);
        private int horaExibida = -1;

        internal void RegistrarVitrine(CostaInteriorPlan plano, GameObject cortina)
        {
            vitrines.Add((plano, cortina));
            cortina.SetActive(!plano.IsOpen(HarborDaylight.StartHour));
            horaExibida = -1;
        }

        internal void AtualizarVitrines(float hora)
        {
            // As regras de CostaInteriorPlan têm resolução de uma hora, inclusive
            // no salto de tempo de uma missão ou depois de entrar numa sessão.
            int faixa = Mathf.FloorToInt(hora);
            if (faixa == horaExibida) return;
            horaExibida = faixa;
            foreach (var (plano, cortina) in vitrines)
            {
                bool fechada = !plano.IsOpen(hora);
                if (cortina != null && cortina.activeSelf != fechada)
                    cortina.SetActive(fechada);
            }
        }

        private Venue lit, ultimoLocal;
        private Vector3 ultimaCamera, ultimoJogador;
        private bool selecaoValida, ultimoDentro;
        private float exposure;
        private float nextUpdate;
        private float noiteAplicada, aberturaAplicada;
        private bool apoioLigado, rtAplicado;

        internal void Add(Transform parent, Bounds area, Color keyColor, Color fillColor, float intensity,
            int opens = 0, int closes = 0)
        {
            var plate = new GameObject("Iluminação do interior");
            plate.transform.SetParent(parent, false);
            plate.transform.position = area.center;
            float ceiling = area.extents.y - .25f;
            var venue = new Venue { Area = area, Intensity = intensity, Opens = opens, Closes = closes,
                Day = Color.Lerp(keyColor, new Color(.88f, .95f, 1f), .32f), Evening = keyColor,
                FillDay = Color.Lerp(fillColor, new Color(.86f, .94f, 1f), .24f),
                FillEvening = Color.Lerp(fillColor, keyColor, .12f) };
            venue.Key = Lamp(plate.transform, "Luz principal", new Vector3(-area.extents.x * .37f, ceiling, 0f), keyColor, area, out venue.KeyHd);
            venue.Fill = Lamp(plate.transform, "Luz de apoio", new Vector3(area.extents.x * .45f, ceiling, .4f), fillColor, area, out venue.FillHd);
            venues.Add(venue);
            selecaoValida = false;
        }

        private static Light Lamp(Transform parent, string name, Vector3 offset, Color color, Bounds area, out HDAdditionalLightData hd)
        {
            var fixture = new GameObject(name);
            fixture.transform.SetParent(parent, false);
            fixture.transform.SetLocalPositionAndRotation(offset, Quaternion.Euler(90f, 0f, 0f));
            var light = fixture.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = Mathf.Clamp(area.extents.z + 2f, 6f, 10f);
            light.spotAngle = 156f;
            light.innerSpotAngle = 128f;
            light.shadows = LightShadows.None;
            light.color = color;
            light.enabled = false;
            hd = null;
            if (CostaHdrpRayTracing.HdrpAtivo)
            {
                hd = fixture.AddComponent<HDAdditionalLightData>();
                HDAdditionalLightData.InitDefaultHDAdditionalLightData(hd);
                light.lightUnit = LightUnit.Lumen;
                hd.affectsVolumetric = true;
                hd.volumetricDimmer = 0.85f;
                hd.SetShadowResolution(512);
                hd.numRayTracingSamples = 1;
                hd.filterTracedShadow = true;
            }
            return light;
        }

        internal float Update(Vector3 camera, Vector3 player, int preset, float? hour)
        {
            float now = Time.unscaledTime;
            if (hour.HasValue && now < nextUpdate)
                return exposure;
            nextUpdate = now + .12f;
            using var profiling = SelectMarker.Auto();
            Venue nearest = null;
            bool inside = false;
            if (hour.HasValue)
            {
                AtualizarVitrines(hour.Value);
                // Só reaproveite a escolha geométrica com posições idênticas.
                // Horário, exposição, vitrine e luz continuam atualizados.
                if (selecaoValida && ultimaCamera.Equals(camera) && ultimoJogador.Equals(player))
                {
                    nearest = ultimoLocal;
                    inside = ultimoDentro;
                }
                else
                {
                    float best = 24f * 24f;
                    foreach (Venue venue in venues)
                    {
                        if (venue.Area.Contains(player))
                        {
                            nearest = venue;
                            inside = true;
                            break;
                        }
                        float distance = venue.Area.SqrDistance(camera);
                        if (distance >= best)
                            continue;
                        best = distance;
                        nearest = venue;
                    }
                    ultimaCamera = camera;
                    ultimoJogador = player;
                    ultimoLocal = nearest;
                    ultimoDentro = inside;
                    selecaoValida = true;
                }
            }
            bool mudouLocal = lit != nearest;
            if (mudouLocal)
            {
                if (lit != null)
                {
                    lit.Key.enabled = false;
                    lit.Fill.enabled = false;
                }
                lit = nearest;
            }

            exposure = 0f;
            if (lit != null)
            {
                float time = hour.Value;
                float night = HarborDaylight.CityNight(time);
                float open = OpeningLight(time, lit.Opens, lit.Closes);
                // Só esta classe escreve nas duas lâmpadas. Trocar de local
                // reaplica tudo, mesmo entre lojas com horários iguais. A câmera
                // continua ajustando a exposição abaixo, mesmo com luz estável.
                bool apoio = open > .05f && preset >= 2 && !Application.isMobilePlatform;
                bool mudouCor = mudouLocal || night != noiteAplicada;
                bool mudouEnergia = mudouCor || open != aberturaAplicada;
                bool hdrp = CostaHdrpRayTracing.HdrpAtivo;
                bool rtAtivo = hdrp && CostaHdrpRayTracing.RayTracingAtivo;
                float escala = hdrp ? HdrpLumenScale : 1f;
                if (mudouLocal) lit.Key.enabled = true;
                if (mudouLocal || rtAtivo != rtAplicado)
                {
                    lit.Key.shadows = rtAtivo ? LightShadows.Soft : LightShadows.None;
                    if (lit.KeyHd != null)
                        lit.KeyHd.useRayTracedShadows = rtAtivo;
                }
                if (mudouCor) lit.Key.color = Color.Lerp(lit.Day, lit.Evening, night);
                float intensity = mudouEnergia ? lit.Intensity * escala * Mathf.Lerp(.27f, Mathf.Lerp(.63f, 1f, night), open) : 0f;
                if (mudouEnergia) lit.Key.intensity = intensity;
                if (mudouLocal || apoio != apoioLigado) lit.Fill.enabled = apoio;
                if (mudouCor) lit.Fill.color = Color.Lerp(lit.FillDay, lit.FillEvening, night);
                if (mudouEnergia) lit.Fill.intensity = intensity * Mathf.Lerp(.32f, .56f, night) * open;
                noiteAplicada = night;
                aberturaAplicada = open;
                apoioLigado = apoio;
                rtAplicado = rtAtivo;

                if (inside && lit.Area.Contains(camera))
                {
                    // Grade the doorway using the camera, not just the player.
                    // In third person the player can be inside while the view is still outdoors.
                    Vector3 margem = lit.Area.extents - new Vector3(
                        Mathf.Abs(camera.x - lit.Area.center.x), 0f, Mathf.Abs(camera.z - lit.Area.center.z));
                    float fundo = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, 1.8f, Mathf.Min(margem.x, margem.z)));
                    exposure = Mathf.Lerp(.09f, .19f, night) * fundo;
                }
            }
            return exposure;
        }

        // A circular lighting schedule preserves the authored open/closed gameplay times.
        internal static float OpeningLight(float hour, int opens, int closes)
        {
            if (opens == closes) return 1f;
            float duration = Mathf.Repeat(closes - opens, 24f);
            float elapsed = Mathf.Repeat(hour - opens + .22f, 24f);
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .44f, elapsed));
            float down = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(duration, duration + .44f, elapsed));
            return up * down;
        }
    }
}
