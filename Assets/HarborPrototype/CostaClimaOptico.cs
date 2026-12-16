using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Visual local: não altera relógio, clima ou aderência da sessão.
    internal sealed class CostaClimaOptico
    {
        private static readonly int FarolPonto = Shader.PropertyToID("_CostaFarolPonto");
        private static readonly int FarolDirecao = Shader.PropertyToID("_CostaFarolDirecao");
        private static readonly int FarolEnergia = Shader.PropertyToID("_CostaFarolEnergia");
        private static readonly int Bruma = Shader.PropertyToID("_CostaBrumaLocal");
        private static readonly Vector2 Marina = new(74f, 46f);
        private static readonly Vector2 Tunel = new(CostaCity.HighwayX, CostaCity.HighwayEnd - 8f);
        private static readonly int Calor = Shader.PropertyToID("_Calor");
        private const float PesoAtivo = .01f;
        private readonly Transform pai;
        private readonly Transform[] miragens = new Transform[2];
        private readonly Material[] materiais = new Material[2];
        private Mesh cartao;
        private bool tentouCalor, farolAtivo;
        private float calorAtual;
        private Vector4 brumaAtual;
        internal CostaClimaOptico(Transform pai) => this.pai = pai;

        internal void AtualizarFarol(bool ativo)
        {
            if (ativo && CostaFarolLocal.TryCone(out Vector4 ponto, out Vector4 direcao, out Vector4 energia))
            {
                Shader.SetGlobalVector(FarolPonto, ponto);
                Shader.SetGlobalVector(FarolDirecao, direcao);
                Shader.SetGlobalVector(FarolEnergia, energia);
                farolAtivo = true;
            }
            else if (farolAtivo)
            {
                Shader.SetGlobalVector(FarolEnergia, Vector4.zero);
                farolAtivo = false;
            }
        }

        internal void AtualizarBruma(Camera camera, float umidade)
        {
            Vector4 nova = Vector4.zero;
            if (camera != null && umidade > .015f)
            {
                Vector3 posicao = camera.transform.position;
                var plano = new Vector2(posicao.x, posicao.z);
                float forca = umidade * CostaClimaVisual.PesoDaBruma((Marina - plano).sqrMagnitude, true);
                if (forca > PesoAtivo)
                    nova = new Vector4(Marina.x, Marina.y, 27f, forca);
                else
                {
                    forca = umidade * .94f * CostaClimaVisual.PesoDaBruma((Tunel - plano).sqrMagnitude, false);
                    if (forca > PesoAtivo)
                        nova = new Vector4(Tunel.x, Tunel.y, 17f, forca);
                }
            }
            if (brumaAtual != nova)
            {
                brumaAtual = nova;
                Shader.SetGlobalVector(Bruma, nova);
            }
        }

        internal static float PesoDoCalor(float alturaSolar, float chuva, float nuvens, float umidade) =>
            CostaClimaVisual.Miragem(alturaSolar, chuva, nuvens, umidade);

        internal void AtualizarMiragem(Camera camera, CostaVehicle carro, float peso, bool habilitada)
        {
            bool pode = habilitada && camera != null;
            calorAtual = pode ? Mathf.MoveTowards(calorAtual, peso, Time.unscaledDeltaTime * 1.2f) : 0f;
            if (calorAtual <= PesoAtivo)
            {
                Mostrar(0, false);
                Mostrar(1, false);
                return;
            }
            if (!tentouCalor)
                CriarMiragens();
            if (cartao == null) return;

            bool carroAtivo = carro != null && !carro.IsBike && carro.Root.gameObject.activeInHierarchy;
            Vector3 olho = camera.transform.position, eixoXz = camera.transform.forward;
            eixoXz.y = 0f;
            bool mostrarEscape = false;
            if (carroAtivo)
            {
                Transform t = carro.Root;
                float distanciaTraseira = carro.BodyLength * .53f;
                Vector3 escape = t.TransformPoint(new Vector3(.34f, .35f, -distanciaTraseira));
                Vector3 direcaoDoAr = t.forward;
                Vector3 ateOlho = olho - escape;
                float pesoEscape = calorAtual * CostaClimaVisual.PesoDoEscape(ateOlho.sqrMagnitude,
                    Vector3.Dot(ateOlho, direcaoDoAr), olho.y);
                if (pesoEscape > PesoAtivo)
                {
                    float motor = Mathf.Lerp(.40f, 1f, Mathf.Clamp01(carro.Speed / 27f));
                    float intensidade = pesoEscape * motor;
                    if (intensidade > PesoAtivo)
                    {
                        float alcance = Mathf.Lerp(.35f, .70f, motor);
                        Vector3 posicao = escape - direcaoDoAr * alcance;
                        posicao.y += .25f;
                        Posicionar(0, posicao, olho, new Vector2(.62f + motor * .46f, .61f), intensidade);
                        mostrarEscape = true;
                    }
                }
            }
            Mostrar(0, mostrarEscape);

            // Um recorte longe e rente ao asfalto, sem retângulo sobre céu,
            // jogador ou veículo. Limita-se à laje plana existente do porto.
            Vector3 arDaRua = olho + eixoXz.normalized * 22f;
            float pesoRua = calorAtual * CostaClimaVisual.PesoDoAsfalto(arDaRua.x, arDaRua.z, olho.y) * .45f;
            bool mostrarRua = pesoRua > PesoAtivo;
            Mostrar(1, mostrarRua);
            if (mostrarRua)
            {
                arDaRua.y = .23f;
                Posicionar(1, arDaRua, olho, new Vector2(5.8f, .55f), pesoRua);
            }
        }

        private void CriarMiragens()
        {
            tentouCalor = true;
            Shader shader = Resources.Load<Shader>("Harbor/CoastalHeat");
            if (shader == null || !shader.isSupported) return;
            cartao = new Mesh
            {
                name = "Área curta de refração do ar",
                vertices = new[] { new Vector3(-.5f, -.5f, 0f), new Vector3(-.5f, .5f, 0f),
                    new Vector3(.5f, .5f, 0f), new Vector3(.5f, -.5f, 0f) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            for (int i = 0; i < miragens.Length; ++i)
            {
                var objeto = new GameObject(i == 0 ? "Ar quente do escapamento" : "Ar quente da rua");
                objeto.SetActive(false);
                objeto.transform.SetParent(pai, false);
                objeto.AddComponent<MeshFilter>().sharedMesh = cartao;
                var renderer = objeto.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = materiais[i] = new Material(shader);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                miragens[i] = objeto.transform;
            }
        }

        private void Posicionar(int i, Vector3 ponto, Vector3 olho, Vector2 tamanho, float peso)
        {
            var t = miragens[i];
            Vector3 emDirecaoAoOlho = olho - ponto;
            if (emDirecaoAoOlho.sqrMagnitude <= .001f)
            {
                Mostrar(i, false);
                return;
            }
            t.SetPositionAndRotation(ponto, Quaternion.LookRotation(emDirecaoAoOlho, Vector3.up));
            t.localScale = new Vector3(tamanho.x, tamanho.y, 1f);
            materiais[i].SetFloat(Calor, peso);
        }

        private void Mostrar(int i, bool visivel)
        {
            if (miragens[i] != null && miragens[i].gameObject.activeSelf != visivel)
                miragens[i].gameObject.SetActive(visivel);
        }

        internal void Liberar()
        {
            AtualizarFarol(false);
            AtualizarBruma(null, 0f);
            for (int i = 0; i < miragens.Length; ++i)
            {
                if (miragens[i] != null) Object.Destroy(miragens[i].gameObject);
                Object.Destroy(materiais[i]);
            }
            Object.Destroy(cartao);
        }
    }
}
