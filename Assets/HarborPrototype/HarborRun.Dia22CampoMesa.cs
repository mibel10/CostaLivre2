using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaJogosDeBairro sinucaSolo22;
        private CostaSerieDeMesa serieDoBoteco;
        private CostaArcadeTreino arcadeDoBoteco;
        private int recordeArcadeDoBoteco;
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

        private bool PodeIniciarSinucaSolo22 =>
            CostaSerieDeMesa.ContextoValido(overlay==FieldOverlay.JogosBairro, IsSinglePlayer,
                worldReady && enteredRun && !worldLoading && !blockingWorldLoad && !worldLoadFailed && !trocandoSlot,
                player!=null && car==null && CostaSede.Perto(player.transform.position,CostaSede.Boteco),
                LazerExclusivoDisponivel() && !BecoAtivo && !EventoSantaLuzAtivo && secondPlayer==null &&
                CampanhaPrincipalPausada && !harborJob && !FreteAtivo && jobs!=null && !jobs.InProgress &&
                cinematics?.Active!=true && !deathScreen.BlocksGameplay);

        private void LimparMesaSolo22()
        {
            sinucaSolo22=null;
            serieDoBoteco=default;
            arcadeDoBoteco=default;
            recordeArcadeDoBoteco=0;
        }

        private void IniciarSinucaSolo22(bool mesaLivre = false, bool continuarSerie = false)
        {
            if (!PodeIniciarSinucaSolo22) return;
            if (continuarSerie)
            {
                if (mesaLivre || !serieDoBoteco.AbrirRodada(false)) return;
            }
            else serieDoBoteco=default;
            sinucaTempo22 = 0f;
            sinucaSolo22 = mesaLivre ? CostaJogosDeBairro.CriarMesaLivre(2201, sinucaTempo22) :
                new CostaJogosDeBairro(2201, CostaJogosDeBairro.Jogo.Sinuca, sinucaTempo22);
            sinucaSolo22.Iniciar(sinucaTempo22);
            anguloTacada = 0;
            potenciaTacada = 2;
            mesaAnterior = 2201;
            botSinucaApos22 = .8f;
        }

        private void IniciarDominoSolo22(bool continuarSerie = false)
        {
            if (!PodeIniciarSinucaSolo22 || overlay != FieldOverlay.JogosBairro) return;
            if (continuarSerie)
            {
                if (!serieDoBoteco.AbrirRodada(true)) return;
            }
            else serieDoBoteco=default;
            sinucaTempo22 = 0f;
            sinucaSolo22 = new CostaJogosDeBairro(2202, CostaJogosDeBairro.Jogo.Domino, sinucaTempo22);
            sinucaSolo22.Iniciar(sinucaTempo22);
            ladoDomino = 0;
            mesaAnterior = 2202;
            botSinucaApos22 = .55f;
        }

        private void IniciarArcadeSolo22()
        {
            if(!PodeIniciarSinucaSolo22)return;
            serieDoBoteco=default;
            arcadeDoBoteco=default;
            sinucaTempo22=0f;
            sinucaSolo22=new CostaJogosDeBairro(2203,CostaJogosDeBairro.Jogo.Fliperama,sinucaTempo22);
            sinucaSolo22.Iniciar(sinucaTempo22);
            mesaAnterior=2203;
        }

        private void TocarArcadeDoBoteco(int valor,int id)
        {
            if(PodeIniciarSinucaSolo22 && sinucaSolo22!=null &&
                sinucaSolo22.TocarArcadeSolo(valor,id,sinucaTempo22,out bool acertou))
                arcadeDoBoteco.Registrar(id,acertou);
        }

        private void IniciarSerieDoBoteco(bool domino)
        {
            if (!PodeIniciarSinucaSolo22 || overlay != FieldOverlay.JogosBairro || sinucaSolo22 != null) return;
            serieDoBoteco.Iniciar(domino);
            if(domino) IniciarDominoSolo22(continuarSerie:true);
            else IniciarSinucaSolo22(continuarSerie:true);
        }

        private void RegistrarResultadoDoBoteco()
        {
            if (serieDoBoteco.Ativa && sinucaSolo22?.Fase==CostaJogosDeBairro.Estado.Resultado)
                serieDoBoteco.Registrar(sinucaSolo22.Vencedor);
        }

        private string PlacarDaSerieDoBoteco() => L(
            $"Series {serieDoBoteco.Rodadas}/{CostaSerieDeMesa.Total} · You {serieDoBoteco.Vitorias} × {serieDoBoteco.Derrotas} House · Draws {serieDoBoteco.Empates}",
            $"Série {serieDoBoteco.Rodadas}/{CostaSerieDeMesa.Total} · Você {serieDoBoteco.Vitorias} × {serieDoBoteco.Derrotas} Casa · Empates {serieDoBoteco.Empates}");

        // Chamar a cada frame antes de o Update retornar pelo painel. A UI e
        // o mesmo motor de sinuca online continuam sendo a única fonte da bola.
        private void AtualizarSinucaSolo22()
        {
            if (sinucaSolo22 == null) return;
            // Sinuca, mesa livre e dominó devem validar antes de Tick: antes
            // só o dominó verificava depois de avançar o relógio.
            bool contexto = PodeIniciarSinucaSolo22;
            if (!contexto) { LimparMesaSolo22(); return; }
            if (!CostaSerieDeMesa.PodeAvancar(contexto,Application.isFocused && !pausedForFocus,aplicativoSuspenso)) return;
            float passo = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .1f);
            sinucaTempo22 += passo;
            float agora = sinucaTempo22;
            sinucaSolo22.Tick(agora, passo);
            RegistrarResultadoDoBoteco();
            if(sinucaSolo22.Tipo==CostaJogosDeBairro.Jogo.Fliperama)
            {
                arcadeDoBoteco.AtualizarAlvo(sinucaSolo22.AlvoArcadeAtual);
                if(sinucaSolo22.Fase==CostaJogosDeBairro.Estado.Resultado)
                    recordeArcadeDoBoteco=Mathf.Max(recordeArcadeDoBoteco,arcadeDoBoteco.Acertos);
                return;
            }
            if (sinucaSolo22.Tipo == CostaJogosDeBairro.Jogo.Domino)
            {
                if (agora >= botSinucaApos22 && sinucaSolo22.JogarDominoDaCasa(1, agora))
                    botSinucaApos22 = agora + .55f;
                RegistrarResultadoDoBoteco();
                return;
            }
            if (sinucaSolo22.MesaLivre) return;
            if(!sinucaSolo22.CasaPodeTacar)
            {
                botSinucaApos22=agora+.8f;
                return;
            }
            if(agora>=botSinucaApos22 && sinucaSolo22.JogarSinucaDaCasa(agora))
                botSinucaApos22=agora+.8f;
        }

        private bool PodeJogarFutebolDaPraia22(Vector3 posicao)
        {
            Vector3 delta = posicao - EntradaFutebol22; delta.y = 0f;
            return Mathf.Abs(posicao.y - EntradaFutebol22.y) < .85f && delta.sqrMagnitude <= 2.25f * 2.25f &&
                Lazer22Livre && LazerExclusivoDisponivel() && !BecoAtivo && !EventoSantaLuzAtivo && car == null && grounded &&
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
