using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaTireTracks : MonoBehaviour
    {
        private const int MaxDesktopSegments = 192;
        private const int MaxMobileSegments = 96;

        private struct Segment { internal LineRenderer lr; internal float born, until; }
        private readonly List<Segment> segments = new();
        private readonly Queue<LineRenderer> pool = new();
        private Material mat;
        private float nextEmit;
        private float nextEmitTraseiro;
        private int frameEmitPrincipal;
        private float nextCleanup;
        private int SegmentLimit => Application.isMobilePlatform ? MaxMobileSegments : MaxDesktopSegments;

        internal void Emit(Vector3 pos, Vector3 dir, float speed, bool braking)
        {
            float now = Time.time;
            if (speed < 8f && !braking) return;
            // O segundo Emit do mesmo quadro (trilha traseira do nitro) usa a
            // própria cadência: senão ele cairia sempre no throttle do primeiro.
            if (now >= nextEmit)
            {
                nextEmit = now + 0.06f;
                frameEmitPrincipal = Time.frameCount;
            }
            else if (Time.frameCount == frameEmitPrincipal && now >= nextEmitTraseiro)
                nextEmitTraseiro = now + 0.06f;
            else return;
            if (segments.Count >= SegmentLimit)
                RecycleOldest();
            LineRenderer lr = Get();
            if (lr == null) return;
            Vector3 right = Vector3.Cross(Vector3.up, dir.normalized) * 0.18f;
            lr.positionCount = 2;
            Vector3 a = pos + right + Vector3.up * 0.02f;
            Vector3 b = pos - right + Vector3.up * 0.02f;
            lr.SetPosition(0, a); lr.SetPosition(1, b);
            float alpha = braking ? 0.35f : 0.18f;
            lr.startColor = lr.endColor = new Color(0.08f,0.08f,0.08f,alpha);
            lr.widthMultiplier = braking ? 0.22f : 0.14f;
            lr.enabled = true;
            segments.Add(new Segment { lr = lr, born = now, until = now + (braking ? 18f : 10f) });
        }

        private LineRenderer Get()
        {
            while (pool.Count > 0) { var lr = pool.Dequeue(); if (lr != null) return lr; }
            if (mat == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) return null;
                mat = new Material(shader);
            }
            var go = new GameObject("TireTrack");
            go.transform.SetParent(transform, false);
            var lr2 = go.AddComponent<LineRenderer>();
            lr2.sharedMaterial = mat;
            lr2.useWorldSpace = true; lr2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr2.receiveShadows = false;
            return lr2;
        }

        private void OnDestroy()
        {
            foreach (var segment in segments)
                if (segment.lr != null) Destroy(segment.lr.gameObject);
            foreach (var renderer in pool)
                if (renderer != null) Destroy(renderer.gameObject);
            if (mat != null) Destroy(mat);
        }

        private void RecycleOldest()
        {
            int oldest = 0;
            for (int i = 1; i < segments.Count; i++)
                if (segments[i].born < segments[oldest].born)
                    oldest = i;
            RecycleAt(oldest);
        }

        private void RecycleAt(int i)
        {
            var lr = segments[i].lr;
            if (lr != null)
            {
                lr.enabled = false;
                pool.Enqueue(lr);
            }
            int last = segments.Count - 1;
            if (i < last)
                segments[i] = segments[last];
            segments.RemoveAt(last);
        }

        private void LateUpdate()
        {
            float now = Time.time;
            if (now < nextCleanup)
                return;
            nextCleanup = now + .12f;
            for (int i = segments.Count - 1; i >= 0; i--)
                if (now >= segments[i].until)
                    RecycleAt(i);
        }
    }
}
