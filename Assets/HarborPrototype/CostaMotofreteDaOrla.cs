using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // A vaga de espera fica no pátio, atrás do calçadão, alinhada com a
    // metade oeste da marquise. Não ocupa a parada 02 nem a pista de carros.
    internal sealed class CostaMotofreteDaOrla
    {
        internal const float Percurso = 4.65f;
        internal static readonly Vector3 Abrigo = new(CostaEntregaOrla.Marquise.x - 1.12f, 0f,
            CostaEntregaOrla.Marquise.z);
        internal static readonly Vector3 Vaga = Abrigo - Vector3.forward * Percurso;

        // A mesma histerese que impede o pedestre de sair a cada trégua curta.
        internal struct Manobra
        {
            private CostaReacaoAoTempo tempo;
            private bool recolher;
            internal float Metros { get; private set; }

            internal bool PrecisaMover(float chuva, double agora)
            {
                recolher = tempo.Decidir(new CostaCompromisso(CostaPeriodo.Expediente), agora,
                    chuva, true, false, 0) == CostaCitizenGoal.Shelter;
                return recolher ? Metros < Percurso : Metros > 0f;
            }

            internal float Avancar(float dt, bool livre)
            {
                if (!livre || !float.IsFinite(dt) || dt <= 0f) return 0f;
                float anterior = Metros;
                // Entrar devagar e recuar ainda mais devagar. Nunca compensar
                // um quadro perdido com um salto ou atravessar a vaga ocupada.
                float passo = Mathf.Min(.08f, dt) * (recolher ? 1.55f : .83f);
                Metros = Mathf.MoveTowards(anterior, recolher ? Percurso : 0f, passo);
                return Metros - anterior;
            }
        }

        private readonly CostaVehicle moto;
        private readonly HarborCharacter entregador;
        private Manobra manobra;
        private float tentarEm;

        internal CostaMotofreteDaOrla(HarborBlockout arte, Transform raiz)
        {
            // Reaproveita o modelo leve, manoplas, pose e materiais da frota.
            // Preview desliga o collider e não registra dano ou obstáculo de
            // navegação. Esta figura ambiente não cria um slot na garagem.
            moto = new CostaVehicle(arte, raiz, Vaga, 0, new(.08f,.62f,.58f),
                style: CostaVehicle.Style.StreetBike, traffic: true, preview: true);
            moto.Root.name = "Motofrete · coleta do porto";
            entregador = arte.Person("Entregador da orla", moto.Root, moto.RaizOcupante(0),
                new Color(.97f,.64f,.17f));
            entregador.Root.rotation = moto.RotacaoMoto;
            var pecas = moto.Root.GetComponentsInChildren<Renderer>(true);
            foreach (var p in pecas)
                p.shadowCastingMode = ShadowCastingMode.Off;
            var grupo = moto.Root.gameObject.AddComponent<LODGroup>();
            grupo.SetLODs(new[] { new LOD(Application.isMobilePlatform ? .028f : .016f, pecas) });
            grupo.RecalculateBounds();
            moto.Root.gameObject.SetActive(false);
        }

        internal void Atualizar(bool solo, Vector3 jogador, Transform segundo, CostaCitizenWeather clima)
        {
            if (moto.Root.gameObject.activeSelf != solo)
            {
                moto.Root.gameObject.SetActive(solo);
                // O Animator pode voltar à pose de importação após o menu.
                if (solo) entregador.PosaAoVolante(moto);
            }
            if (!solo || Time.deltaTime <= 0f) return;
            if ((jogador - Abrigo).sqrMagnitude > 64f * 64f &&
                (segundo == null || (segundo.position - Abrigo).sqrMagnitude > 64f * 64f)) return;
            if (!manobra.PrecisaMover(clima.RainAt(Abrigo), Time.timeAsDouble) || Time.time < tentarEm) return;

            // Consulta somente durante a manobra. Verificar todo o corredor
            // evita entrar sem espaço para a roda dianteira ou a ré. A caixa
            // deixa o piso abaixo e o teto acima; inclui a altura do piloto.
            bool livre = !Physics.CheckBox((Vaga + Abrigo) * .5f + Vector3.up * 1.06f,
                new Vector3(.58f, .96f, Percurso * .5f + 1.24f), Quaternion.identity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float passo = manobra.Avancar(Time.deltaTime, livre);
            if (!livre) tentarEm = Time.time + .28f;
            if (passo != 0f)
                moto.RolarNaColeta(Vaga + Vector3.forward * manobra.Metros, passo);
        }

        internal void Liberar()
        {
            entregador.Release();
            if (moto.Root != null) Object.Destroy(moto.Root.gameObject);
        }
    }

    internal sealed partial class CostaVehicle
    {
        // Deslocamento da figura, sem simulação de motor, física ou rede.
        internal void RolarNaColeta(Vector3 destino, float passo)
        {
            Root.position = destino;
            SpinWheels(passo);
            PoseSteering();
        }
    }
}
