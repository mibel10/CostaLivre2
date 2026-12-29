using UnityEngine;
using UnityEngine.Rendering;
using Surface = CostaLivre.CostaWorldDamage.Surface;
using Floor = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed class CostaImpactParticles
    {
        private readonly ParticleSystem chips;
        private readonly ParticleSystem dust;
        private readonly ParticleSystem sparks;
        private readonly Material material;
        private static readonly int Forma = Shader.PropertyToID("_CostaForma");
        private const float MarkLifetime = 12f;
        private readonly GameObject[] floorMarks;
        private readonly float[] floorMarkExpiry;
        private readonly GameObject[] bulletHoles;
        private readonly float[] bulletHoleExpiry;
        private readonly MaterialPropertyBlock bulletHoleBlock = new();
        private readonly Mesh floorMarkMesh;
        private readonly RaycastHit[] floorMarkHits = new RaycastHit[12];
        private int nextFloorMark, nextBulletHole;
        private static readonly int BaseColor = Shader.PropertyToID("_Color");
        // Marcas privadas do pool (12 no Android, 24 nas outras plataformas).
        // Só SpawnBlood e UpdateFloorMarks mudam activeSelf.
        private readonly uint mascaraDoPool;
        private uint marcasAtivas;
        private float proximoVencimentoMarca = float.PositiveInfinity;
        private uint seed = 29791;
        private int mobileTier = -1;

        internal CostaImpactParticles(Transform root)
        {
            Shader shader = Resources.Load<Shader>("Harbor/ImpactParticle");
            if (shader == null)
                return;
            material = new Material(shader);
            chips = Create(root, "Impact fragments", true);
            dust = Create(root, "Impact dust", false);
            sparks = Create(root, "Impact sparks", true);
            // Um bloco por tipo ao montar; as três filas e o material continuam
            // os mesmos. Alfa passa a controlar só o fade, não a forma da partícula.
            var bloco = new MaterialPropertyBlock();
            bloco.SetFloat(Forma, 1f);
            chips.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(bloco);
            bloco.SetFloat(Forma, 2f);
            dust.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(bloco);
            var sparkRenderer = sparks.GetComponent<ParticleSystemRenderer>();
            bloco.SetFloat(Forma, 3f);
            sparkRenderer.SetPropertyBlock(bloco);
            sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            sparkRenderer.lengthScale = 2.1f;
            sparkRenderer.velocityScale = .043f;

            // Emitters and spatial audio voices already outlive each effect. Give floor
            // marks the same fixed lifetime and reuse their renderers across firefights.
            int capacity = Application.isMobilePlatform ? 12 : 24;
            mascaraDoPool = (1u << capacity) - 1u;
            floorMarks = new GameObject[capacity];
            floorMarkExpiry = new float[capacity];
            floorMarkMesh = NewFloorMarkMesh();
            for (int i = 0; i < capacity; i++)
            {
                GameObject mark = new GameObject("Pooled impact mark");
                mark.SetActive(false);
                mark.transform.SetParent(root, false);
                mark.AddComponent<MeshFilter>().sharedMesh = floorMarkMesh;
                MeshRenderer renderer = mark.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                floorMarks[i] = mark;
            }
            if (!Application.isMobilePlatform)
            {
                const int holeCapacity = 32;
                bulletHoles = new GameObject[holeCapacity];
                bulletHoleExpiry = new float[holeCapacity];
                for (int i = 0; i < holeCapacity; i++)
                {
                    GameObject hole = new GameObject("Pooled bullet hole");
                    hole.SetActive(false);
                    hole.transform.SetParent(root, false);
                    hole.AddComponent<MeshFilter>().sharedMesh = floorMarkMesh;
                    MeshRenderer holeRenderer = hole.AddComponent<MeshRenderer>();
                    holeRenderer.sharedMaterial = material;
                    holeRenderer.shadowCastingMode = ShadowCastingMode.Off;
                    holeRenderer.receiveShadows = false;
                    bulletHoles[i] = hole;
                }
            }
        }

        private ParticleSystem Create(Transform parent, string name, bool collides)
        {
            GameObject emitter = new GameObject(name);
            emitter.SetActive(false);
            emitter.transform.SetParent(parent, false);
            var system = emitter.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.startSpeed = 0;
            main.startLifetime = 0.65f;
            main.maxParticles = collides ? 320 : 150;
            main.gravityModifier = collides ? 0.84f : 0;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            var lifetime = system.colorOverLifetime;
            lifetime.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.83f, .22f), new GradientAlphaKey(0, 1) });
            lifetime.color = new ParticleSystem.MinMaxGradient(fade);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, collides ?
                AnimationCurve.Linear(0, 1, 1, .38f) : AnimationCurve.Linear(0, .25f, 1, 1));

            var collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.quality = collides ? ParticleSystemCollisionQuality.Medium : ParticleSystemCollisionQuality.Low;
            collision.enableDynamicColliders = false;
            collision.maxCollisionShapes = collides ? 64 : 24;
            collision.radiusScale = collides ? .75f : .25f;
            collision.bounce = collides ? .26f : .04f;
            collision.dampen = collides ? .42f : .74f;
            collision.lifetimeLoss = collides ? .13f : .30f;
            ParticleSystemRenderer renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            emitter.SetActive(true);
            system.Play();
            return system;
        }

        internal void SetMobileBudget(int tier)
        {
            tier = System.Math.Clamp(tier, 0, 4);
            if (chips == null || tier == mobileTier)
                return;
            mobileTier = tier;
            var chipsMain = chips.main;
            var sparksMain = sparks.main;
            var dustMain = dust.main;
            chipsMain.maxParticles = sparksMain.maxParticles = 160 - 20 * tier;
            dustMain.maxParticles = 100 - 13 * tier;
            var dustCollision = dust.collision;
            dustCollision.enabled = tier < 2;
        }

        internal void Burst(Surface surface, Vector3 position, Vector3 normal, bool broken, bool mobile)
        {
            if (chips == null)
                return;
            Color tint = surface switch
            {
                Surface.Metal => new Color(1f, .65f, .24f, 1),
                Surface.Wood => new Color(.66f, .43f, .24f, .96f),
                Surface.Glass => new Color(.53f, .84f, .94f, .83f),
                Surface.Earth => new Color(.49f, .35f, .22f, .65f),
                _ => new Color(.69f, .67f, .61f, .85f)
            };
            bool spark = surface == Surface.Metal;
            int count = broken ? 24 : spark ? 12 : 7;
            if (mobile)
                count = (count + 1) / 2;
            Emit(spark ? sparks : chips, count, position, normal, tint, broken ? 6f : spark ? 5f : 3f,
                broken ? .13f : .06f, spark ? .34f : .69f, spark ? 2 : 0);
            if (surface != Surface.Glass || broken)
                Emit(dust, mobile ? 3 : 6, position, normal, new Color(tint.r, tint.g, tint.b, .27f),
                    .9f, broken ? .53f : .32f, 1.05f, 1);
        }

        internal void SpawnBlood(Vector3 position, Vector3 normal, Transform actor)
        {
            if (chips == null)
                return;
            Emit(chips, 14, position, normal.sqrMagnitude > 0.01f ? normal : Vector3.up,
                new Color(0.72f, 0.04f, 0.05f, 0.95f), 4.2f, 0.085f, 0.55f, 0);
            Emit(dust, 4, position, Vector3.up, new Color(0.45f, 0.03f, 0.04f, 0.45f),
                0.8f, 0.28f, 0.9f, 1);

            if (floorMarks == null || !TryFindMarkFloor(position, actor, out RaycastHit floor))
                return;
            int indice = nextFloorMark;
            // As marcas são filhas privadas deste pool, ativadas só aqui.
            // Quando todas estão em uso, a busca não pode mudar o índice.
            int capacidade = floorMarks.Length;
            bool livre = false;
            if (marcasAtivas != mascaraDoPool)
            {
                int candidato = indice;
                do
                {
                    if ((marcasAtivas & (1u << candidato)) == 0)
                    {
                        indice = candidato;
                        livre = true;
                        break;
                    }
                    if (++candidato == capacidade) candidato = 0;
                } while (candidato != indice);
            }
            nextFloorMark = indice + 1 == capacidade ? 0 : indice + 1;
            GameObject mark = floorMarks[indice];
            float radius = UnityEngine.Random.Range(.42f, .85f);
            Quaternion plane = Quaternion.FromToRotation(Vector3.up, floor.normal);
            Transform pose = mark.transform;
            pose.SetPositionAndRotation(floor.point + floor.normal * .022f,
                plane * Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
            pose.localScale = new Vector3(radius, 1f, radius);
            float vence = Time.time + MarkLifetime;
            floorMarkExpiry[indice] = vence;
            if (vence < proximoVencimentoMarca) proximoVencimentoMarca = vence;
            if (livre)
            {
                mark.SetActive(true);
                marcasAtivas |= 1u << indice;
            }
        }

        private bool TryFindMarkFloor(Vector3 position, Transform actor, out RaycastHit floor)
        {
            floor = default;
            float closest = float.PositiveInfinity;
            int count = Physics.RaycastNonAlloc(position + Vector3.up * .08f, Vector3.down, floorMarkHits,
                2.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = floorMarkHits[i];
                var collider = hit.collider;
                if (collider == null || hit.normal.y < .68f || hit.distance >= closest ||
                    (actor != null && collider.transform.IsChildOf(actor)) ||
                    collider.attachedRigidbody != null || collider.GetComponentInParent<CostaNpcReactions>() != null)
                    continue;
                floor = hit;
                closest = hit.distance;
            }
            return closest < float.PositiveInfinity;
        }

        private static Mesh NewFloorMarkMesh()
        {
            // Vertex colour, not _BaseColor: the impact shader reads the mesh's COLOR input.
            var mesh = new Mesh
            {
                name = "Shared impact floor mark",
                vertices = new[] { new Vector3(-.5f, 0f, -.5f), new Vector3(-.5f, 0f, .5f),
                    new Vector3(.5f, 0f, .5f), new Vector3(.5f, 0f, -.5f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
                colors32 = new Color32[4] { new(90, 5, 10, 229), new(90, 5, 10, 229),
                    new(90, 5, 10, 229), new(90, 5, 10, 229) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.UploadMeshData(true);
            return mesh;
        }

        internal void UpdateFloorMarks()
        {
            if (marcasAtivas == 0)
                return;
            float now = Time.time;
            // Substituir a marca mais antiga pode adiantar uma única varredura.
            // Entre vencimentos, não há consultas aos objetos Unity do pool.
            if (now < proximoVencimentoMarca) return;
            float proximo = float.PositiveInfinity;
            for (int i = 0; i < floorMarks.Length; i++)
            {
                uint vaga = 1u << i;
                if ((marcasAtivas & vaga) == 0) continue;
                float vence = floorMarkExpiry[i];
                if (now >= vence)
                {
                    floorMarks[i].SetActive(false);
                    marcasAtivas &= ~vaga;
                }
                else if (vence < proximo)
                    proximo = vence;
            }
            proximoVencimentoMarca = proximo;
            if (bulletHoles != null)
            {
                for (int i = 0; i < bulletHoles.Length; i++)
                {
                    if (bulletHoles[i].activeSelf && now >= bulletHoleExpiry[i])
                        bulletHoles[i].SetActive(false);
                }
            }
        }

        // Ideia 6 (PC/Xbox): marca de bala orientada pela normal do impacto.
        internal void SpawnBulletHole(Vector3 point, Vector3 normal, Surface surface)
        {
            if (bulletHoles == null || bulletHoles.Length == 0 || normal.sqrMagnitude < .001f)
                return;
            Vector3 n = normal.normalized;
            int slot = nextBulletHole;
            nextBulletHole = (nextBulletHole + 1) % bulletHoles.Length;
            GameObject hole = bulletHoles[slot];
            float size = surface == Surface.Glass ? .13f : surface == Surface.Metal ? .065f : .085f;
            hole.transform.SetPositionAndRotation(point + n * .012f,
                Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, Random01() * 360f, 0f));
            hole.transform.localScale = new Vector3(size, 1f, size);
            Color tint = surface switch
            {
                Surface.Metal => new(.14f, .15f, .17f, .92f),
                Surface.Wood => new(.20f, .13f, .08f, .88f),
                Surface.Glass => new(.78f, .90f, .96f, .72f),
                _ => new(.12f, .11f, .10f, .90f)
            };
            bulletHoleBlock.SetColor(BaseColor, tint);
            hole.GetComponent<MeshRenderer>().SetPropertyBlock(bulletHoleBlock);
            bulletHoleExpiry[slot] = Time.unscaledTime + 18f;
            hole.SetActive(true);
            if (surface == Surface.Glass && chips != null)
                Emit(chips, 8, point, n, new Color(.78f, .92f, .98f, .88f), 4.6f, .048f, .75f, 0);
        }

        // Ideia 6 (PC/Xbox): ejeção física de cápsula metálica no disparo.
        internal void SpawnShellCasing(Vector3 origin, Vector3 right)
        {
            if (chips == null || Application.isMobilePlatform)
                return;
            var p = new ParticleSystem.EmitParams
            {
                position = origin,
                velocity = right * (1.8f + .6f * Random01()) + Vector3.up * (1.9f + .5f * Random01()),
                startColor = new Color(.90f, .72f, .30f, 1f),
                startSize = .028f,
                startLifetime = 1.25f,
                rotation = Random01() * 360f
            };
            chips.Emit(p, 1);
        }

        // Ideia 6 (PC/Xbox): filete sutil de fumaça saindo do cano após disparo.
        internal void SpawnBarrelSmoke(Vector3 muzzle, Vector3 forward)
        {
            if (dust == null || Application.isMobilePlatform)
                return;
            Emit(dust, 2, muzzle, forward, new Color(.72f, .74f, .76f, .24f), .55f, .12f, .55f, 1);
        }

        // Ideia 7 (PC/Xbox): faíscas elétricas ao derrubar poste de iluminação.
        internal void SpawnElectricalSparks(Vector3 point)
        {
            if (sparks == null || Application.isMobilePlatform)
                return;
            Emit(sparks, 18, point, Vector3.up, new Color(.62f, .86f, 1f, .95f), 6.2f, .065f, .55f, 2);
        }

        // Ideia 7 (PC/Xbox): jato vertical pressurizado de hidrante derrubado.
        internal void SpawnHydrantJet(Vector3 point, float pressao)
        {
            if (chips == null || Application.isMobilePlatform || pressao <= .05f)
                return;
            float p = Mathf.Clamp01(pressao);
            Emit(chips, 3, point, Vector3.up, new Color(.72f, .88f, .98f, .78f * p),
                Mathf.Lerp(2.8f, 8.2f, p), .055f, .68f, 0);
        }

        internal void Blast(Vector3 position, bool mobile, bool reduzirClaroes)
        {
            if (chips == null)
                return;
            if (!reduzirClaroes)
                Emit(sparks, mobile ? 20 : 40, position, Vector3.up, new Color(1, .54f, .20f, .90f), 9f, .105f, .72f, 2);
            Emit(dust, mobile ? 10 : 20, position, Vector3.up, new Color(.40f, .38f, .35f, .43f), 3.3f, 2.0f, 1.75f, 1);
        }

        internal void SlideDust(Vector3 position, Vector3 direction, float strength, bool mobile)
        {
            if (dust == null)
                return;
            Emit(dust, mobile ? 2 : 4, position - direction * .26f, (Vector3.up * .45f - direction).normalized,
                new Color(.62f, .55f, .45f, Mathf.Lerp(.14f, .40f, strength)),
                Mathf.Lerp(.72f, 2.5f, strength), .35f, .7f, 1);
        }

        // Chama e micro-fumaça na saída do escapamento (pops & bangs).
        internal void ChamaEscapamento(Vector3 posicao, Vector3 tras, bool azul, bool mobile)
        {
            if (sparks == null) return;
            Vector3 eixo = tras.sqrMagnitude > .01f ? tras.normalized : Vector3.back;
            Color corChama = azul ? new Color(.35f, .74f, 1f, 1f) : new Color(1f, .52f, .12f, 1f);
            Emit(sparks, mobile ? 5 : 10, posicao, eixo, corChama, 4.2f, .095f, .13f, 2);
            if (dust != null)
                Emit(dust, mobile ? 2 : 4, posicao, eixo, new Color(.65f, .67f, .70f, .24f), 1.3f, .22f, .34f, 1);
        }

        // Fumaça densa de pneu no drift/burnout ou poeira dourada/terrosa na areia e terra.
        internal void FumacaDePneu(Vector3 posicao, Vector3 direcao, Floor piso, float intensidade, bool mobile)
        {
            if (dust == null || (mobile && mobileTier >= 3)) return;
            float t = Mathf.Clamp01(intensidade);
            Color cor = piso switch
            {
                Floor.Sand => new Color(.76f, .63f, .42f, Mathf.Lerp(.20f, .46f, t)),
                Floor.Earth or Floor.Grass => new Color(.52f, .40f, .27f, Mathf.Lerp(.20f, .46f, t)),
                _ => new Color(.82f, .84f, .87f, Mathf.Lerp(.22f, .54f, t))
            };
            Vector3 normal = (Vector3.up * .75f - direcao * .45f).normalized;
            int qtd = mobile ? 2 : (t > .65f ? 5 : 3);
            Emit(dust, qtd, posicao, normal, cor,
                Mathf.Lerp(.6f, 1.9f, t), Mathf.Lerp(.34f, .72f, t), Mathf.Lerp(.55f, 1.15f, t), 1);
        }

        // Faíscas douradas de atrito (grau alto de moto e pousos fortes de salto).
        internal void FaiscasDeContato(Vector3 posicao, Vector3 tras, float intensidade, bool mobile)
        {
            if (sparks == null) return;
            float t = Mathf.Clamp01(intensidade);
            Vector3 eixo = ((tras.sqrMagnitude > .01f ? tras.normalized : Vector3.back) + Vector3.up * .35f).normalized;
            int qtd = mobile ? 4 : Mathf.Clamp(Mathf.RoundToInt(6 + 8 * t), 6, 14);
            Emit(sparks, qtd, posicao, eixo, new Color(1f, .74f, .24f, 1f),
                Mathf.Lerp(3.2f, 6.8f, t), .055f, .28f, 2);
        }

        internal void Footfall(Floor floor, Vector3 position, Vector3 normal, bool mobile)
        {
            if (chips == null || floor is Floor.Metal or Floor.Carpet || mobile && mobileTier >= 3)
                return;
            Color tint = floor switch
            {
                Floor.Grass => new(.33f, .51f, .19f, .70f),
                Floor.Earth => new(.54f, .38f, .24f, .36f),
                Floor.Sand => new(.73f, .59f, .38f, .44f),
                Floor.Asphalt => new(.31f, .34f, .37f, .21f),
                Floor.Wood => new(.68f, .49f, .32f, .65f),
                Floor.Water => new(.60f, .84f, .93f, .65f),
                _ => new(.58f, .56f, .52f, .30f)
            };
            bool dropsOrChips = floor is Floor.Grass or Floor.Wood or Floor.Water;
            int quantidade = mobile || floor == Floor.Asphalt ? 1 : 3;
            float velocidade = floor == Floor.Water ? 1.65f : floor == Floor.Sand ? .43f : .65f;
            Emit(dropsOrChips ? chips : dust, quantidade, position, normal, tint,
                velocidade, dropsOrChips ? .028f : .16f, .28f, dropsOrChips ? 0 : 1);
        }

        private void Emit(ParticleSystem system, int count, Vector3 point, Vector3 normal, Color color,
            float speed, float size, float life, int style)
        {
            // Emit recebe uma cópia: posição, cor e seus sinalizadores valem
            // para a rajada inteira, mas cada partícula tem a mesma ordem de sorteios.
            var particle = new ParticleSystem.EmitParams
            {
                position = point + normal * .035f,
                startColor = color
            };
            Vector3 eixo = normal * .78f;
            Vector3 impulso = Vector3.up * (style == 1 ? .37f : 0);
            for (int i = 0; i < count; i++)
            {
                Vector3 spread = new Vector3(Random01() * 2 - 1, Random01() * 2 - 1, Random01() * 2 - 1);
                Vector3 direction = (eixo + spread).normalized;
                particle.velocity = direction * (speed * (.31f + .69f * Random01())) + impulso;
                particle.startSize = size * (.38f + .62f * Random01());
                particle.startLifetime = life * (.51f + .49f * Random01());
                particle.rotation = Random01() * 360;
                system.Emit(particle, 1);
            }
        }

        private float Random01()
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return (seed >> 8) / 16777216f;
        }

        internal void Release()
        {
            if (chips != null)
                Object.Destroy(chips.gameObject);
            if (dust != null)
                Object.Destroy(dust.gameObject);
            if (sparks != null)
                Object.Destroy(sparks.gameObject);
            Object.Destroy(material);
            if (floorMarks != null)
                foreach (GameObject mark in floorMarks)
                    Object.Destroy(mark);
            if (bulletHoles != null)
                foreach (GameObject hole in bulletHoles)
                    Object.Destroy(hole);
            if (floorMarkMesh != null)
                Object.Destroy(floorMarkMesh);
        }
    }
}
