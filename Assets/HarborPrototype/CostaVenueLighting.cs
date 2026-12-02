using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed class CostaVenueLighting
    {
        private sealed class Venue
        {
            internal Bounds Area;
            internal Light Key, Fill;
            internal float Intensity;
            internal ReflectionProbe Probe;
            internal float CapturedAt = -100f;
        }

        private readonly List<Venue> venues = new(2);

        internal void Add(Transform parent, Bounds area, Color keyColor, Color fillColor, float intensity)
        {
            var plate = new GameObject("Iluminação do interior");
            plate.transform.SetParent(parent, false);
            plate.transform.position = area.center;
            float ceiling = area.extents.y - .25f;
            var venue = new Venue { Area = area, Intensity = intensity };
            venue.Key = Lamp(plate.transform, "Luz principal", new Vector3(-area.extents.x * .37f, ceiling, 0f), keyColor, area);
            venue.Fill = Lamp(plate.transform, "Luz de apoio", new Vector3(area.extents.x * .45f, ceiling, .4f), fillColor, area);
            venues.Add(venue);
        }

        private static Light Lamp(Transform parent, string name, Vector3 offset, Color color, Bounds area)
        {
            var fixture = new GameObject(name);
            fixture.transform.SetParent(parent, false);
            fixture.transform.localPosition = offset;
            var light = fixture.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = Mathf.Min(14f, area.extents.x + area.extents.z * .5f);
            light.color = color;
            light.enabled = false;
            return light;
        }

        internal float Update(Vector3 camera, Vector3 player, int preset)
        {
            float exposure = 0f;
            foreach (var venue in venues)
            {
                bool near = venue.Area.SqrDistance(camera) <= 26f * 26f;
                bool inside = venue.Area.Contains(player);
                bool reflections = near && preset >= 3 && !Application.isMobilePlatform;
                venue.Key.enabled = near;
                venue.Key.intensity = venue.Intensity * (preset <= 1 ? 1.2f : 1f);
                venue.Key.shadows = inside && preset >= 3 ? LightShadows.Soft : LightShadows.None;
                venue.Fill.enabled = near && preset >= 2;
                venue.Fill.intensity = venue.Intensity * .55f;
                if (reflections && venue.Probe == null)
                {
                    var capture = new GameObject("Reflexos do interior");
                    capture.transform.SetParent(venue.Key.transform.parent, false);
                    venue.Probe = capture.AddComponent<ReflectionProbe>();
                    venue.Probe.size = venue.Area.size + Vector3.one;
                    venue.Probe.boxProjection = true;
                    venue.Probe.resolution = 64;
                    venue.Probe.farClipPlane = 32f;
                    venue.Probe.mode = ReflectionProbeMode.Realtime;
                    venue.Probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                    venue.Probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                }
                if (venue.Probe != null)
                {
                    venue.Probe.enabled = reflections;
                    if (reflections && Time.unscaledTime >= venue.CapturedAt + 30f)
                    {
                        venue.CapturedAt = Time.unscaledTime;
                        venue.Probe.RenderProbe();
                    }
                }
                if (inside)
                    exposure = .22f;
            }
            return exposure;
        }
    }
}
