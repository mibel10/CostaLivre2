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
        private Vector4 parametrosPocas = new(float.NaN, float.NaN, float.NaN, float.NaN);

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
            }
        }

        private Mesh MontarPocas()
        {
            const int antigas = 32, quantidade = antigas + 4;
            var vertices = new Vector3[quantidade * 4];
            var cores = new Color32[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[quantidade * 6];
            var acaso = new System.Random(718);
            for (int i = 0; i < antigas; i++)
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
                Adicionar(i, x, altura, z, largura, comprimento, default);
            }
            // Dois reflexos partidos de cada placa, na frente sul. Deixar a
            // calçada elevada e a área de embarque secas sob os respectivos tetos.
            float parada = CostaOrlaPorto.Abrigo.X;
            Adicionar(antigas, parada - 1.28f, .011f, 32.02f, .83f, 1.14f, CostaCity.NeonGold);
            Adicionar(antigas + 1, parada + 1.07f, .011f, 31.33f, .98f, 1.65f, CostaCity.NeonGold);
            Vector3 coleta = CostaEntregaOrla.Coleta;
            Adicionar(antigas + 2, coleta.x - .14f, .011f, coleta.z - 1.90f, .50f, .96f, CostaEntregaOrla.CorDaColeta);
            Adicionar(antigas + 3, coleta.x + .33f, .011f, coleta.z - 3.77f, .47f, .72f, CostaEntregaOrla.CorDaColeta);
            return new Mesh { name = "Poças da avenida da orla", vertices = vertices,
                uv = uv, colors32 = cores, triangles = indices };

            void Adicionar(int i, float x, float altura, float z, float largura, float comprimento, Color32 placa)
            {
                avenida.Adicionar(new Vector3(x, altura, z), largura, comprimento, 0, true);
                int vertice = i * 4, indice = i * 6;
                cores[vertice] = cores[vertice + 1] = cores[vertice + 2] = cores[vertice + 3] = placa;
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
        }

        internal void Atualizar(float molhado, float reservaOrla, float chuvaGeral, float chuvaLocal,
            Vector3 observador, float noite, int preset, int pressao, float rajada,
            CostaPocas ruas, CostaVehicle local, CostaVehicle[] frota, CostaVehicle[] trafego,
            Vector3? observador2 = null, float chuvaP2 = 0f, float rajadaP2 = 0f)
        {
            if (pocas != null)
            {
                bool visivel = Mathf.Max(molhado, reservaOrla) > .06f;
                bool mudou = pocas.enabled != visivel;
                if (mudou) pocas.enabled = visivel;
                if (visivel)
                {
                    // Material exclusivo. Comparação exata por canal, inclusive nas transições lentas.
                    float detalhe = preset >= 3 && pressao == 0 ? 1f : 0f;
                    if (mudou || parametrosPocas.x != molhado) materialPocas.SetFloat(Molhado, molhado);
                    if (mudou || parametrosPocas.y != chuvaGeral) materialPocas.SetFloat(Chuva, chuvaGeral);
                    if (mudou || parametrosPocas.z != noite) materialPocas.SetFloat(Noite, noite);
                    if (mudou || parametrosPocas.w != detalhe) materialPocas.SetFloat(Detalhe, detalhe);
                    parametrosPocas = new Vector4(molhado, chuvaGeral, noite, detalhe);
                }
            }
            if (gotas == null) return;
            if (molhado <= .13f && (reservaOrla <= .13f ||
                !CostaClimaVisual.FrentePerto(observador.x, observador.z, 32f) &&
                (!observador2.HasValue || !CostaClimaVisual.FrentePerto(observador2.Value.x, observador2.Value.z, 32f))))
            {
                if (gotas.isPlaying) gotas.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }
            if (Time.unscaledTime < proximaEmissao) return;
            if (!gotas.isPlaying) gotas.Play(false);
            bool economico = preset < 3 || pressao > 0;
            proximaEmissao = Time.unscaledTime + (economico ? .14f : .085f);
            int limite = economico ? 72 : 140;
            if (orcamentoAnterior != limite)
            {
                orcamentoAnterior = limite;
                var parametros = gotas.main;
                parametros.maxParticles = limite;
            }
            var aguaNoturna = CostaClimaVisual.TomDoSpray(noite, areia: false);
            var areiaNoturna = CostaClimaVisual.TomDoSpray(noite, areia: true);
            Color gotaDaMarquise = new(.78f * aguaNoturna.R, .87f * aguaNoturna.G, .93f * aguaNoturna.B, .70f);
            Color sprayDePneu = new(.69f * aguaNoturna.R, .77f * aguaNoturna.G, .81f * aguaNoturna.B);
            if (chuvaLocal > .18f && (observador - CostaEntregaOrla.Marquise).sqrMagnitude < 32f * 32f ||
                chuvaP2 > .18f && observador2.HasValue && (observador2.Value - CostaEntregaOrla.Marquise).sqrMagnitude < 32f * 32f)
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
                        startColor = gotaDaMarquise
                    }, 1);
                }
            }
            // Alterne a origem sem duplicar a quantidade de respingos.
            bool usarP2 = observador2.HasValue && (rajada <= .24f ||
                rajadaP2 > .24f && ((int)(Time.unscaledTime / .27f) & 1) != 0);
            Vector3 vistaDaRajada = usarP2 ? observador2.Value : observador;
            float ventoLocal = usarP2 ? rajadaP2 : rajada;
            if (ventoLocal > .24f && vistaDaRajada.y < 5f)
            {
                Vector3 origem = vistaDaRajada + new Vector3(-4f, 0, Valor(-5f, 5f));
                bool ilha = CostaArquipelago.Ilha.Contains(new Vector2(origem.x, origem.z));
                bool orla = vistaDaRajada.x > 54f && vistaDaRajada.x < 85f && origem.z > 30f && origem.z < 120f;
                if (ilha || orla)
                {
                    if (!ilha)
                        origem.x = 70f;
                    for (int i = 0; i < (economico ? 2 : 5); i++)
                        gotas.Emit(new ParticleSystem.EmitParams
                        {
                            position = origem + new Vector3(Valor(-1f, 1f), .07f, Valor(-.65f, .65f)),
                            velocity = new Vector3(4f + 5f * ventoLocal, Valor(1.1f, 2.1f), 1.2f),
                            startLifetime = .48f,
                            startSize = Valor(.12f, .33f),
                            startColor = new Color(.88f * areiaNoturna.R, .73f * areiaNoturna.G, .48f * areiaNoturna.B, .42f * ventoLocal)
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
                if (carro == null || carro.Root == null || !carro.Root.gameObject.activeInHierarchy || carro.Speed < 3f)
                    return false;
                Vector3 ponto = carro.Root.position;
                if ((ponto - observador).sqrMagnitude > 32f * 32f &&
                    (!observador2.HasValue || (ponto - observador2.Value).sqrMagnitude > 32f * 32f))
                    return false;
                float agua = CostaClimaVisual.ChuvaNaRua(molhado, reservaOrla, ponto.x, ponto.z);
                return agua > .13f && carro.EmitirSpray(gotas, avenida, ruas, agua, economico, sprayDePneu, acasoDasGotas);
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
