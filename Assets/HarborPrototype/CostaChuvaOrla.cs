using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed class CostaChuvaOrla
    {
        private static readonly int Molhado = Shader.PropertyToID("_Molhado");
        private static readonly int Chuva = Shader.PropertyToID("_Chuva");
        private static readonly int Detalhe = Shader.PropertyToID("_Detalhe");
        private static readonly int Noite = Shader.PropertyToID("_Noite");
        private readonly GameObject raiz;
        private readonly Material materialPocas, materialGotas;
        private readonly Mesh malhaPocas;
        private readonly CostaPocas avenida = new();
        private readonly MeshRenderer pocas;
        private readonly ParticleSystem gotas;
        private readonly System.Random acasoDasGotas = new();
        private float proximaEmissao;
        private int orcamentoAnterior = -1;

        internal CostaChuvaOrla(Transform pai)
        {
            raiz = new GameObject("Poças e respingos da orla");
            raiz.transform.SetParent(pai, false);
            if (Resources.Load<Shader>("Harbor/CoastalPuddle") is Shader shaderPocas && shaderPocas.isSupported)
            {
                materialPocas = new Material(shaderPocas);
                malhaPocas = MontarPocas();
                raiz.AddComponent<MeshFilter>().sharedMesh = malhaPocas;
                pocas = raiz.AddComponent<MeshRenderer>();
                pocas.sharedMaterial = materialPocas;
                pocas.shadowCastingMode = ShadowCastingMode.Off;
                pocas.receiveShadows = false;
                pocas.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
                pocas.enabled = false;
            }
            if (Resources.Load<Shader>("Harbor/CoastalSpray") is Shader shaderGotas && shaderGotas.isSupported)
            {
                materialGotas = new Material(shaderGotas);
                var emissor = new GameObject("Respingos dos pneus e goteiras");
                emissor.SetActive(false);
                emissor.transform.SetParent(raiz.transform, false);
                gotas = emissor.AddComponent<ParticleSystem>();
                var parametros = gotas.main;
                parametros.playOnAwake = false;
                parametros.useUnscaledTime = true;
                parametros.simulationSpace = ParticleSystemSimulationSpace.World;
                parametros.gravityModifier = .66f;
                parametros.startSpeed = 0f;
                parametros.maxParticles = 140;
                var emissao = gotas.emission;
                emissao.enabled = false;
                var mutacao = gotas.colorOverLifetime;
                var cores = new Gradient();
                cores.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(.55f, .55f), new GradientAlphaKey(0, 1) });
                mutacao.enabled = true;
                mutacao.color = cores;
                var renderizador = gotas.GetComponent<ParticleSystemRenderer>();
                renderizador.sharedMaterial = materialGotas;
                renderizador.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
                {
                    ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
                });
                renderizador.shadowCastingMode = ShadowCastingMode.Off;
                renderizador.receiveShadows = false;
                emissor.SetActive(true);
                gotas.Play();
            }
        }

        internal static float Rajada(float chuva) =>
            chuva * Mathf.SmoothStep(0f, 1f, .5f + .5f * Mathf.Sin(Time.time * 1.7f + Mathf.Sin(Time.time * .6f)));

        private Mesh MontarPocas()
        {
            const int quantidade = 32;
            var vertices = new Vector3[quantidade * 4];
            var uv = new Vector2[vertices.Length];
            var indices = new int[quantidade * 6];
            var acaso = new System.Random(718);
            for (int i = 0; i < quantidade; i++)
            {
                float altura = .011f;
                bool baia = i >= 15;
                float x = baia ? 59.8f + (i & 1) * 1.2f : 64.9f + i % 3 * 1.24f;
                float z = 44f + (baia ? (i - 15) * 6.8f : i * 2.14f) + (float)acaso.NextDouble();
                if (i >= 20)
                {
                    // Dois trechos da calçada oeste da avenida, entre as travessias.
                    int ponto = i - 20;
                    x = 61.2f + ((float)acaso.NextDouble() - .5f) * .36f;
                    z = 38.5f + ponto % 6 * 5.5f + ponto / 6 * 47f;
                    altura = .106f;
                }
                float largura = .36f + (float)acaso.NextDouble() * .62f;
                float comprimento = .47f + (float)acaso.NextDouble() * 1.05f;
                avenida.Adicionar(new Vector3(x, altura, z), largura, comprimento, 0, true);
                int vertice = i * 4, indice = i * 6;
                vertices[vertice] = new(x - largura, altura, z - comprimento);
                vertices[vertice + 1] = new(x - largura, altura, z + comprimento);
                vertices[vertice + 2] = new(x + largura, altura, z + comprimento);
                vertices[vertice + 3] = new(x + largura, altura, z - comprimento);
                uv[vertice] = Vector2.zero;
                uv[vertice + 1] = Vector2.up;
                uv[vertice + 2] = Vector2.one;
                uv[vertice + 3] = Vector2.right;
                indices[indice] = indices[indice + 3] = vertice;
                indices[indice + 1] = vertice + 1;
                indices[indice + 2] = indices[indice + 4] = vertice + 2;
                indices[indice + 5] = vertice + 3;
            }
            return new Mesh { name = "Poças da avenida da orla", vertices = vertices, uv = uv, triangles = indices };
        }

        internal void Atualizar(float molhado, float chuva, Vector3 observador, float noite, int preset, int mobileTier,
            CostaPocas ruas, CostaVehicle local, CostaVehicle[] frota, CostaVehicle[] trafego)
        {
            if (pocas != null)
            {
                pocas.enabled = molhado > .06f;
                if (pocas.enabled)
                {
                    materialPocas.SetFloat(Molhado, molhado);
                    materialPocas.SetFloat(Chuva, chuva);
                    materialPocas.SetFloat(Noite, noite);
                    materialPocas.SetFloat(Detalhe, preset >= 3 && (!Application.isMobilePlatform || mobileTier == 0) ? 1 : 0);
                }
            }
            if (gotas == null || molhado <= .13f || Time.unscaledTime < proximaEmissao)
                return;
            bool economico = preset < 3 || Application.isMobilePlatform && mobileTier > 0;
            proximaEmissao = Time.unscaledTime + (economico ? .14f : .085f);
            int limite = economico ? 72 : 140;
            if (orcamentoAnterior != limite)
            {
                orcamentoAnterior = limite;
                var parametros = gotas.main;
                parametros.maxParticles = limite;
            }
            if (chuva > .18f && (observador - CostaEntregaOrla.Marquise).sqrMagnitude < 32f * 32f)
            {
                Vector3 borda = CostaEntregaOrla.Marquise - Vector3.forward * (CostaEntregaOrla.TamanhoMarquise.z * .5f);
                for (int i = 0; i < (economico ? 1 : 3); i++)
                {
                    gotas.Emit(new ParticleSystem.EmitParams
                    {
                        position = borda + Vector3.right * Valor(-2f, 2f),
                        velocity = new Vector3(0, -Valor(2.1f, 3.1f), -.13f),
                        startLifetime = .53f,
                        startSize = Valor(.024f, .052f),
                        startColor = new Color(.78f, .87f, .93f, .70f)
                    }, 1);
                }
            }
            float rajada = Rajada(chuva);
            if (rajada > .24f && observador.y < 5f)
            {
                Vector3 origem = observador + new Vector3(-4f, 0, Valor(-5f, 5f));
                bool ilha = CostaArquipelago.Ilha.Contains(new Vector2(origem.x, origem.z));
                bool orla = observador.x > 54f && observador.x < 85f && origem.z > 30f && origem.z < 120f;
                if (ilha || orla)
                {
                    if (!ilha)
                        origem.x = 70f;
                    for (int i = 0; i < (economico ? 2 : 5); i++)
                        gotas.Emit(new ParticleSystem.EmitParams
                        {
                            position = origem + new Vector3(Valor(-1f, 1f), .07f, Valor(-.65f, .65f)),
                            velocity = new Vector3(4f + 5f * rajada, Valor(1.1f, 2.1f), 1.2f),
                            startLifetime = .48f,
                            startSize = Valor(.12f, .33f),
                            startColor = new Color(.88f, .73f, .48f, .42f * rajada)
                        }, 1);
                }
            }
            int disponiveis = economico ? 2 : 4;
            if (EmitirVeiculo(local))
                disponiveis--;
            EmitirFrota(frota);
            EmitirFrota(trafego);

            void EmitirFrota(CostaVehicle[] carros)
            {
                if (carros == null)
                    return;
                foreach (CostaVehicle carro in carros)
                {
                    if (disponiveis == 0)
                        break;
                    if (carro != local && EmitirVeiculo(carro))
                        disponiveis--;
                }
            }

            bool EmitirVeiculo(CostaVehicle carro)
            {
                if (carro == null || !carro.Root.gameObject.activeInHierarchy || carro.Speed < 3f ||
                    (carro.Root.position - observador).sqrMagnitude > 32f * 32f)
                    return false;
                return carro.EmitirSpray(gotas, avenida, ruas, molhado, economico, acasoDasGotas);
            }
        }

        private float Valor(float minimo, float maximo) => Mathf.Lerp(minimo, maximo, (float)acasoDasGotas.NextDouble());

        internal void Release()
        {
            Object.Destroy(raiz);
            Object.Destroy(materialPocas);
            Object.Destroy(materialGotas);
            Object.Destroy(malhaPocas);
        }
    }
}
