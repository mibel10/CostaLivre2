using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaCampaignRunner
    {
        // Um único carro leve ligado à cena do runner. Não ocupa vaga, não
        // entra em snapshots da rede e não concorre com a frota do jogador.
        private CostaVehicle compactoDaMare;
        private bool fugaAtiva, placaConfirmada, visadaDaPlaca;
        private int proximaCurva, sentidoDaVolta, seguidor = -1;
        private float velocidadeDaFuga, caminhoLivre, esperaDaFila, reverVisada, acompanhado;
        private Vector3 anteriorDoSeguidor;

        private bool LargadaNaPonte => trecho.Partida.HasValue && trecho.Partida.Value.z > 200f;
        private Vector3 SaidaDoCompacto => LargadaNaPonte
            ? new Vector3(CostaCity.HighwayX - 2f, 0f, trecho.Partida.Value.z - 18f)
            : new Vector3(-12f, 0f, 74f);

        private void EncerrarPerseguicaoMare()
        {
            if (fugaAtiva && compactoDaMare?.Root != null)
                compactoDaMare.Root.gameObject.SetActive(false);
            fugaAtiva = placaConfirmada = visadaDaPlaca = false;
            caminhoLivre = esperaDaFila = reverVisada = acompanhado = 0f;
            seguidor = -1;
        }

        // O piloto encosta à direita na rodovia e escolhe entre duas voltas
        // nas avenidas 18 e -30, saindo do lado de aproximação do jogador.
        private Vector3 CurvaDaFuga => proximaCurva switch
        {
            -1 => new(-32f, 0f, 81f),
            0 => new(12f, 0f, 74f),
            1 => new(18f, 0f, 76f),
            2 => new(20f, 0f, 76f + sentidoDaVolta * 6f),
            3 => new(20f, 0f, 76f + sentidoDaVolta * 42f),
            4 => new(15f, 0f, 76f + sentidoDaVolta * 47f),
            5 => new(-27f, 0f, 76f + sentidoDaVolta * 47f),
            6 => new(-32f, 0f, 76f + sentidoDaVolta * 42f),
            7 => new(-32f, 0f, 76f + sentidoDaVolta * 5f),
            _ => new(-26f, 0f, 74f)
        };

        private void MoverCompacto(Vector3 jogador, float dt)
        {
            if (!fugaAtiva)
            {
                float rumo = LargadaNaPonte ? 180f : 90f;
                compactoDaMare ??= new CostaVehicle(art, root, SaidaDoCompacto, rumo, new Color(1f,.67f,.07f),
                    style: CostaVehicle.Style.Compact, traffic: true, preview: true);
                compactoDaMare.Root.gameObject.SetActive(true);
                compactoDaMare.ApplyNetwork(SaidaDoCompacto, rumo, 0f, true);
                compactoDaMare.SetRunningLights(1f);
                proximaCurva = LargadaNaPonte ? -1 : 0;
                sentidoDaVolta = 1;
                velocidadeDaFuga = 9f;
                fugaAtiva = true;
            }
            if (dt <= 0f) return;
            Vector3 posicao = compactoDaMare.Root.position;
            float separacao2 = (jogador - posicao).sqrMagnitude;
            if ((CurvaDaFuga - posicao).sqrMagnitude < 1.25f)
            {
                if (proximaCurva == 0)
                    sentidoDaVolta = separacao2 < 28f * 28f && jogador.z > 76f ? -1 : 1;
                proximaCurva = proximaCurva < 0 ? 8 : (proximaCurva + 1) % 9;
                caminhoLivre = esperaDaFila = 0f;
            }
            Vector3 ateCurva = CurvaDaFuga - posicao;
            float distancia = ateCurva.magnitude;
            Vector3 direcao = ateCurva.normalized;
            float yaw = Mathf.Atan2(direcao.x, direcao.z) * Mathf.Rad2Deg;
            float limite = distancia < 9f ? 8f : separacao2 < 22f * 22f ? 15f : separacao2 < 45f * 45f ? 11f : 7f;
            velocidadeDaFuga = Mathf.MoveTowards(velocidadeDaFuga, limite, 6f * dt);
            // Usa o mesmo volume de circulação dos carros. Mede poucos metros
            // por vez, reaproveita o espaço já testado e espera o trânsito sair.
            esperaDaFila -= dt;
            if (caminhoLivre <= .015f && esperaDaFila <= 0f)
            {
                caminhoLivre = compactoDaMare.SimulatedTravel(posicao, Quaternion.Euler(0f, yaw, 0f),
                    direcao, Mathf.Min(2.35f, distancia));
                if (caminhoLivre <= .015f) esperaDaFila = .12f;
            }
            float passo = Mathf.Min(caminhoLivre, velocidadeDaFuga * dt);
            caminhoLivre -= passo;
            // Não descarte o primeiro avanço submilimétrico a 120 Hz.
            if (passo <= 0f) velocidadeDaFuga = 0f;
            // ApplyNetwork aplica só pose, suspensão e rodas localmente. O
            // carro de apresentação não tem colisão contra o jogador.
            compactoDaMare.ApplyNetwork(posicao + direcao * passo, yaw, passo / dt, true);
        }

        private void AcompanharCompacto(Vector3 jogador, bool dirigindo, float dt)
        {
            int id = dirigindo ? CurrentVehicle?.Invoke() ?? -1 : -1;
            Vector3 alvo = compactoDaMare.Root.position;
            float deslocamento = (jogador - anteriorDoSeguidor).magnitude;
            bool perto = id >= 0 && Mathf.Abs(jogador.y - alvo.y) <= 1.5f && CostaJobs.Near(jogador, alvo, 14f);
            reverVisada -= dt;
            if (perto && (reverVisada <= 0f || id != seguidor))
            {
                visadaDaPlaca = !Physics.Linecast(jogador + Vector3.up * 2.1f, alvo + Vector3.up * 1.6f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                reverVisada = .1f;
            }
            bool lendo = tempoLocalMare > 0f;
            if (id != seguidor || !perto || !visadaDaPlaca || deslocamento > 18f)
                tempoLocalMare = acompanhado = 0f;
            else
            {
                tempoLocalMare += dt;
                acompanhado += deslocamento;
            }
            seguidor = perto ? id : -1;
            anteriorDoSeguidor = jogador;
            if (lendo != (tempoLocalMare > 0f)) cachedStatus = null;
            // Nem esperar no portão, nem encostar por um único quadro conta.
            if (tempoLocalMare < 1.3f || acompanhado < 3f) return;
            placaConfirmada = true;
            cachedStatus = null;
            notice?.Invoke(L("Lia: Plate confirmed. Head for the waterfront gate.",
                "Lia: Placa confirmada. Agora cruze o portão da orla."));
        }
    }
}
