using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaJogosDeBairro sinucaSolo22;
        private float botSinucaApos22, sinucaTempo22;
        internal static readonly Vector3 EntradaFutebol22 = new(68.5f, 0f, 16f);

        private void MontarEntradaFutebol22()
        {
            // Placa fora do círculo de interação e sem obstruir a praia.
            Vector3 p = EntradaFutebol22 + new Vector3(2.2f, 0f, -1.8f);
            harbor.Box("Futebol da Praia · suporte", p + Vector3.up * .65f,
                new Vector3(.10f, 1.3f, .10f), new Color(.22f, .27f, .27f));
            harbor.Box("Futebol da Praia · placa", p + Vector3.up * 1.28f,
                new Vector3(1.35f, .44f, .10f), new Color(.08f, .32f, .35f));
            harbor.Sign("FUTEBOL DE AREIA", p + new Vector3(0, 1.28f, -.06f),
                .09f, new Color(.94f, .91f, .77f));
        }

        private bool PodeIniciarSinucaSolo22 => IsSinglePlayer && !session.Online &&
            secondPlayer == null && CampanhaPrincipalPausada && !harborJob && !FreteAtivo &&
            !jobs.InProgress && cinematics?.Active != true && !deathScreen.BlocksGameplay;

        private void IniciarSinucaSolo22(bool mesaLivre = false)
        {
            if (!PodeIniciarSinucaSolo22) return;
            sinucaTempo22 = 0f;
            sinucaSolo22 = mesaLivre ? CostaJogosDeBairro.CriarMesaLivre(2201, sinucaTempo22) :
                new CostaJogosDeBairro(2201, CostaJogosDeBairro.Jogo.Sinuca, sinucaTempo22);
            sinucaSolo22.Iniciar(sinucaTempo22);
            anguloTacada = 0;
            potenciaTacada = 2;
            mesaAnterior = 2201;
            botSinucaApos22 = .8f;
        }

        // Chamar a cada frame antes de o Update retornar pelo painel. A UI e
        // o mesmo motor de sinuca online continuam sendo a única fonte da bola.
        private void AtualizarSinucaSolo22()
        {
            if (sinucaSolo22 == null) return;
            if (overlay != FieldOverlay.JogosBairro || !IsSinglePlayer || session.Online)
            {
                sinucaSolo22 = null;
                return;
            }
            if (!Application.isFocused || pausedForFocus) return;
            float passo = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .1f);
            sinucaTempo22 += passo;
            float agora = sinucaTempo22;
            sinucaSolo22.Tick(agora, passo);
            if (sinucaSolo22.MesaLivre) return;
            var v = sinucaSolo22.Para(0, agora, "Treino");
            if (v.estado != CostaJogosDeBairro.Estado.Jogando || v.vez != 1 || v.bolando)
            {
                botSinucaApos22 = agora + .8f;
                return;
            }
            if (agora < botSinucaApos22 || v.bolas == null || v.bolas.Length != 7) return;
            Vector2 branca = v.bolas[0], melhor = Vector2.zero;
            float menor = float.PositiveInfinity;
            for (int i = 1; i < v.bolas.Length; i++)
            {
                if ((v.fora & (1 << i)) != 0) continue;
                Vector2 delta = v.bolas[i] - branca;
                if (delta.sqrMagnitude < menor && delta.sqrMagnitude > .0001f)
                { menor = delta.sqrMagnitude; melhor = delta; }
            }
            if (float.IsPositiveInfinity(menor)) return;
            int direcao = Mathf.RoundToInt(Mathf.Atan2(melhor.y, melhor.x) * 36f / Mathf.PI);
            direcao = (direcao % 72 + 72) % 72;
            sinucaSolo22.Jogar(1, direcao, 2, agora);
            botSinucaApos22 = agora + .8f;
        }

        private bool PodeJogarFutebolDaPraia22(Vector3 posicao)
        {
            Vector3 delta = posicao - EntradaFutebol22; delta.y = 0f;
            return Mathf.Abs(posicao.y - EntradaFutebol22.y) < .85f && delta.sqrMagnitude <= 2.25f * 2.25f &&
                Lazer22Livre && !boliche22.Ativo && !ceu22.Ativo && car == null && grounded &&
                cinematics?.Active != true && CanStartSoloFootball;
        }

        private bool IniciarFutebolDaPraia22()
        {
            if (!PodeJogarFutebolDaPraia22(player.transform.position)) return false;
            // O modelo original do jogador nunca é deslocado para a cena da
            // partida; ExitFootball já retorna à posição através deste estado.
            futebolDaSedeSolo = true;
            StartSoloFootball(crouching);
            if (football != null) return true;
            futebolDaSedeSolo = false;
            return false;
        }
    }
}
