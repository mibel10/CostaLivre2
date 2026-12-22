using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    internal sealed class CostaMirrors
    {
        private sealed class Surface
        {
            internal Renderer Renderer;
            internal CostaVehicle Vehicle;
            internal int Posicao; // -1 esquerdo, 1 direito, 0 interno/sala
            internal int Slot = -1;
            internal float Updated = -100;
        }

        private sealed class Slot
        {
            internal RenderTexture Texture;
            internal Surface Surface;
            internal float Time;
        }

        private static readonly int ReflectionTexture = Shader.PropertyToID("_ReflectionTexture");
        private static readonly int ReflectionQuadProjection = Shader.PropertyToID("_ReflectionQuadProjection");
        private static readonly int ReflectionAmount = Shader.PropertyToID("_ReflectionAmount");
        private static readonly ProfilerMarker CaptureMarker = new("Costa.Mirror.Capture");
        private static readonly ProfilerMarker SubmitMarker = new("Costa.Mirror.SubmitRenderRequest");
        private readonly List<Surface> surfaces = new();
        private readonly List<Renderer> ocultados = new();
        private readonly MaterialPropertyBlock properties = new();
        private readonly Plane[] frustum = new Plane[6];
        private readonly Slot[] slots = { new(), new(), new() };
        private readonly Camera viewer;
        private readonly Material glass;
        private Mesh quadro;
        private Camera reflected;
        private readonly UniversalRenderPipeline.SingleCameraRequest request = new();
        private float nextCapture;
        private int resolution;
        private bool bloqueado;
        private readonly bool leve = Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ||
            HarborGraphics.PerfilLeveDoLauncher ||
            SystemInfo.systemMemorySize is > 0 and <= 4096;
        internal int Captures { get; private set; }

        internal CostaMirrors(Camera viewer)
        {
            this.viewer = viewer;
            Shader shader = Resources.Load<Shader>("Harbor/PlanarMirror");
            if (shader != null && shader.isSupported)
                glass = new Material(shader) { name = "Costa Planar Mirror" };
        }

        internal Renderer Install(Transform parent, Vector3 position, Vector3 normal, Vector2 dimensions, CostaVehicle vehicle = null)
        {
            if (glass == null)
                return null;
            var panel = new GameObject("Planar mirror glass");
            panel.AddComponent<MeshFilter>().sharedMesh = Quadro();
            panel.transform.SetParent(parent, false);
            panel.transform.localPosition = position;
            panel.transform.localRotation = Quaternion.LookRotation(-normal);
            panel.transform.localScale = new Vector3(dimensions.x, dimensions.y, 1);
            Renderer renderer = panel.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glass;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            surfaces.Add(new Surface { Renderer = renderer, Vehicle = vehicle,
                Posicao = Mathf.Abs(position.x) < .12f ? 0 : position.x < 0 ? -1 : 1 });
            return renderer;
        }

        private Mesh Quadro()
        {
            if (quadro != null) return quadro;
            // UV e posição local têm a correspondência explícita abaixo. O
            // shader usa UV porque o batching pode entregar vértices em mundo.
            quadro = new Mesh
            {
                name = "Costa mirror quad",
                vertices = new Vector3[] { new(-.5f, -.5f, 0), new(-.5f, .5f, 0), new(.5f, .5f, 0), new(.5f, -.5f, 0) },
                uv = new Vector2[] { new(0, 0), new(0, 1), new(1, 1), new(1, 0) },
                triangles = new int[] { 0, 1, 2, 0, 2, 3 }
            };
            quadro.UploadMeshData(true);
            return quadro;
        }

        // Com os reflexos desligados, Tick não percorre as superfícies. Retire
        // a referência na origem, mesmo que o Unity já tenha destruído o objeto.
        internal bool Uninstall(Renderer renderer)
        {
            if (ReferenceEquals(renderer, null)) return false;
            for (int i = surfaces.Count - 1; i >= 0; --i)
            {
                Surface surface = surfaces[i];
                if (!ReferenceEquals(surface.Renderer, renderer)) continue;
                RetirarSuperficie(i);
                return true;
            }
            return false;
        }

        internal void RetirarVeiculo(CostaVehicle veiculo)
        {
            if (veiculo == null) return;
            for (int i = surfaces.Count - 1; i >= 0; --i)
                if (ReferenceEquals(surfaces[i].Vehicle, veiculo))
                    RetirarSuperficie(i);
        }

        private void RetirarSuperficie(int i)
        {
            Surface surface = surfaces[i];
            if (surface.Slot >= 0 && ReferenceEquals(slots[surface.Slot].Surface, surface))
                Clear(slots[surface.Slot], false);
            surfaces.RemoveAt(i);
        }

        internal void Tick(int preset, int quality, bool active, CostaVehicle car, bool sobPressao = false)
        {
            bool mobile = Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android;
            int requested = ResolucaoSobOrcamento(preset, quality, mobile, leve, sobPressao);
            if (requested != resolution)
            {
                foreach (Slot slot in slots)
                    Clear(slot, true);
                resolution = requested;
                bloqueado = false;
            }

            int slotsAtivos = !leve && !mobile && !sobPressao && preset >= 2 ? slots.Length : 1;
            for (int i = slotsAtivos; i < slots.Length; i++)
                if (slots[i].Texture != null || slots[i].Surface != null)
                    Clear(slots[i], true);

            float now = Time.unscaledTime;
            if (!active || bloqueado || resolution == 0 || viewer == null || viewer.pixelWidth <= 0 ||
                viewer.pixelHeight <= 0 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                foreach (Slot slot in slots)
                {
                    if (slot.Surface != null) Clear(slot, false);
                    LiberarSeOcioso(slot, now, sobPressao);
                }
                return;
            }

            foreach (Slot slot in slots)
            {
                if (slot.Surface != null &&
                    (!Visivel(slot.Surface, car) || now - slot.Time > (leve ? .75f : .49f)))
                    Clear(slot, false);
                LiberarSeOcioso(slot, now, sobPressao);
            }
            if (surfaces.Count == 0 || now < nextCapture)
                return;

            // Também limita a busca quando nenhuma superfície está visível.
            float intervalo = (mobile || leve) ? .25f : preset >= 3 ? .09f : preset == 2 ? .14f : .20f;
            nextCapture = now + intervalo * (sobPressao ? 1.45f : 1f);
            GeometryUtility.CalculateFrustumPlanes(viewer, frustum);
            Vector3 cameraPosition = viewer.transform.position;
            Surface nearest = null;
            float best = float.PositiveInfinity;
            int maxRaycasts = leve ? 3 : 5;
            for (int i = surfaces.Count - 1; i >= 0; i--)
            {
                Surface surface = surfaces[i];
                Renderer renderer = surface.Renderer;
                if (renderer == null)
                {
                    surfaces.RemoveAt(i);
                    continue;
                }
                if (!Visivel(surface, car)) continue;

                // Sem nenhum passo de simulação entre os testes: use o
                // mesmo ponto para distância e visada, sem voltar ao motor.
                Transform panel = renderer.transform;
                Vector3 panelPosition = panel.position;
                Vector3 delta = cameraPosition - panelPosition;
                float dist = delta.sqrMagnitude;
                float age = Mathf.Clamp(now - surface.Updated, .01f, 3);
                bool interno = surface.Vehicle != null && surface.Posicao == 0;
                float priority = dist / age;
                float alcance = interno ? 2.3f : 10f;
                if (dist > alcance * alcance || priority >= best || Vector3.Dot(delta, -panel.forward) < .045f ||
                    !GeometryUtility.TestPlanesAABB(frustum, renderer.bounds))
                    continue;
                if (maxRaycasts-- == 0) break;
                if (Physics.Linecast(cameraPosition, panelPosition, out RaycastHit hit,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    (surface.Vehicle == null || !surface.Vehicle.OwnsCollider(hit.collider)))
                    continue;
                nearest = surface;
                best = priority;
            }
            if (nearest == null)
                return;

            int index = nearest.Slot;
            if (index < 0)
            {
                index = 0;
                for (int i = 1; i < slotsAtivos; i++)
                    if (slots[i].Surface == null || slots[i].Time < slots[index].Time)
                        index = i;
                Clear(slots[index], false);
            }
            try
            {
                Capture(nearest, index, now);
            }
            catch (System.Exception erro)
            {
                bloqueado = true;
                foreach (Slot slot in slots) Clear(slot, true);
                Debug.LogWarning("Costa: retrovisor em modo estático (" + erro.GetType().Name + ").");
            }
        }

        private static void LiberarSeOcioso(Slot slot, float agora, bool sobPressao)
        {
            if (slot.Surface == null && slot.Texture != null &&
                CostaJanelaDeLimpeza.EspelhoOcioso(agora, slot.Time, sobPressao))
                Clear(slot, true);
        }

        private static bool Visivel(Surface surface, CostaVehicle car)
        {
            Renderer renderer = surface.Renderer;
            if (renderer == null || !renderer.enabled || renderer.forceRenderingOff || !renderer.gameObject.activeInHierarchy)
                return false;
            return surface.Vehicle == null || (surface.Vehicle == car &&
                surface.Vehicle.RetrovisorApto(surface.Posicao));
        }

        internal static int ResolucaoSobOrcamento(int preset, int quality, bool mobile, bool leve, bool pressao)
        {
            if (mobile && quality == 0) return 0;
            int lado = MirrorResolution(preset, quality);
            return mobile || leve || pressao ? Mathf.Min(lado, 128) : lado;
        }

        internal static int MirrorResolution(int preset, int quality) => quality switch
        {
            1 => 0,
            2 => 128,
            3 => 256,
            4 => 512,
            _ => preset switch { >= 3 => 512, 2 => 256, 1 => 128, _ => 0 }
        };

        private void Capture(Surface surface, int index, float now)
        {
            using var profile = CaptureMarker.Auto();
            if (reflected == null)
            {
                reflected = new GameObject("Planar reflection camera").AddComponent<Camera>();
                reflected.transform.SetParent(viewer.transform, false);
                reflected.enabled = false;
                var settings = reflected.GetUniversalAdditionalCameraData();
                settings.renderPostProcessing = false;
                settings.renderShadows = false;
                settings.requiresDepthOption = CameraOverrideOption.Off;
                settings.requiresColorOption = CameraOverrideOption.Off;
                settings.antialiasing = AntialiasingMode.None;
            }

            Slot slot = slots[index];
            int height = Mathf.Max(64, Mathf.RoundToInt(resolution / Mathf.Clamp(viewer.aspect, 1, 2.8f)));
            if (slot.Texture != null && slot.Texture.height != height)
                Clear(slot, true);
            if (slot.Texture == null)
            {
                slot.Texture = new RenderTexture(resolution, height, 16, RenderTextureFormat.ARGB32)
                    { name = "Costa mirror capture", useMipMap = false, wrapMode = TextureWrapMode.Clamp };
                if (!slot.Texture.Create()) throw new System.InvalidOperationException("Não foi possível criar a captura");
            }
            if (!slot.Texture.IsCreated() && !slot.Texture.Create())
                throw new System.InvalidOperationException("Não foi possível restaurar a captura");
            Transform panel = surface.Renderer.transform;
            Vector3 normal = -panel.forward;
            Vector3 position = panel.position;
            Matrix4x4 reflection = ReflectionMatrix(position, normal);
            Matrix4x4 view = viewer.worldToCameraMatrix * reflection;
            Transform cameraTransform = viewer.transform;
            reflected.transform.SetPositionAndRotation(reflection.MultiplyPoint(cameraTransform.position),
                Quaternion.LookRotation(reflection.MultiplyVector(cameraTransform.forward),
                    reflection.MultiplyVector(cameraTransform.up)));
            reflected.worldToCameraMatrix = view;
            reflected.fieldOfView = viewer.fieldOfView;
            reflected.aspect = viewer.aspect;
            reflected.nearClipPlane = viewer.nearClipPlane;
            reflected.farClipPlane = surface.Vehicle == null ? 28 : 42;
            reflected.cullingMask = viewer.cullingMask;
            reflected.clearFlags = viewer.clearFlags;
            reflected.backgroundColor = viewer.backgroundColor;
            reflected.allowHDR = false;
            reflected.allowMSAA = false;
            reflected.useOcclusionCulling = false;
            reflected.ResetProjectionMatrix();
            Vector3 clipPoint = view.MultiplyPoint(position + normal * .018f);
            Vector3 clipNormal = view.MultiplyVector(normal).normalized;
            reflected.projectionMatrix = reflected.CalculateObliqueMatrix(
                new Vector4(clipNormal.x, clipNormal.y, clipNormal.z, -Vector3.Dot(clipPoint, clipNormal)));
            // Congele também o modelo do painel. O carro se move entre
            // capturas; usar o mundo do quadro atual deslocava a imagem
            // do quadro anterior até escapar pela borda da textura.
            Matrix4x4 projecaoDoQuadro = ProjecaoDoQuadro(
                GL.GetGPUProjectionMatrix(reflected.projectionMatrix, true), view, panel.localToWorldMatrix);
            bool previous = GL.invertCulling;
            try
            {
                request.destination = slot.Texture;
                if (!RenderPipeline.SupportsRenderRequest(reflected, request))
                    throw new System.InvalidOperationException("URP recusou a captura");
                foreach (Surface candidato in surfaces)
                    if (candidato.Renderer != null && !candidato.Renderer.forceRenderingOff)
                    {
                        ocultados.Add(candidato.Renderer);
                        candidato.Renderer.forceRenderingOff = true;
                    }
                GL.invertCulling = !previous;
                using (SubmitMarker.Auto())
                    RenderPipeline.SubmitRenderRequest(reflected, request);
            }
            finally
            {
                request.destination = null;
                reflected.targetTexture = null;
                GL.invertCulling = previous;
                foreach (Renderer renderer in ocultados)
                    if (renderer != null) renderer.forceRenderingOff = false;
                ocultados.Clear();
            }

            surface.Slot = index;
            surface.Updated = slot.Time = now;
            slot.Surface = surface;
            properties.Clear();
            properties.SetTexture(ReflectionTexture, slot.Texture);
            properties.SetMatrix(ReflectionQuadProjection, projecaoDoQuadro);
            properties.SetFloat(ReflectionAmount, 1);
            surface.Renderer.SetPropertyBlock(properties);
            Captures++;
        }

        internal static Matrix4x4 ProjecaoDoQuadro(Matrix4x4 projecao, Matrix4x4 vista, Matrix4x4 modelo) =>
            projecao * (vista * modelo);

        internal static Matrix4x4 ReflectionMatrix(Vector3 point, Vector3 normal)
        {
            Matrix4x4 matrix = Matrix4x4.identity;
            float plano = Vector3.Dot(normal, point);
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                    matrix[row, col] -= 2 * normal[row] * normal[col];
                matrix[row, 3] = 2 * normal[row] * plano;
            }
            return matrix;
        }

        private static void Clear(Slot slot, bool destroy)
        {
            if (slot.Surface != null)
            {
                slot.Surface.Slot = -1;
                if (slot.Surface.Renderer != null)
                    slot.Surface.Renderer.SetPropertyBlock(null);
                slot.Surface = null;
            }
            if (destroy && slot.Texture != null)
            {
                slot.Texture.Release();
                Object.Destroy(slot.Texture);
                slot.Texture = null;
            }
        }

        internal void Release()
        {
            foreach (Slot slot in slots)
                Clear(slot, true);
            Object.Destroy(glass);
            Object.Destroy(quadro);
            quadro = null;
            if (reflected != null)
                Object.Destroy(reflected.gameObject);
            surfaces.Clear();
        }
    }
}
