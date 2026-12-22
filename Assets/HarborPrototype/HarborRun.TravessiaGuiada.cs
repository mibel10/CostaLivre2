using UnityEngine;
using static CostaLivre.CostaText;
using Guiada = CostaLivre.CostaTravessiaGuiada;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Guiada travessiaGuiada;
        private CostaLedger.Account contaDaTravessiaGuiada;
        private int slotDaTravessiaGuiada;
        private int segundosGuiadaHud = -1;
        private bool idiomaGuiadaHud, panoramicaGuiadaHud;
        private string textoGuiadaHud;
        private string StatusTravessiaGuiada()
        {
            int segundos = Mathf.CeilToInt(travessiaGuiada.Restante);
            bool panorama = travessiaGuiada.Panoramica;
            if (textoGuiadaHud == null || segundosGuiadaHud != segundos || idiomaGuiadaHud != Portuguese ||
                panoramicaGuiadaHud != panorama)
            {
                segundosGuiadaHud = segundos;
                idiomaGuiadaHud = Portuguese;
                panoramicaGuiadaHud = panorama;
                textoGuiadaHud = panorama ? L($"Scenic crossing · {segundos}s · Steer to take over",
                    $"Passeio · {segundos}s · Vire para assumir") :
                    L($"Guided crossing · {segundos}s · Steer to take over",
                        $"Travessia · {segundos}s · Vire para assumir");
            }
            return textoGuiadaHud;
        }
        internal static readonly Vector3 PontoGuiadaNaMarina = new(81.7f, .08f, 58.65f);
        internal static readonly Vector3 PontoGuiadaNaIlha = new(139.8f, .08f, 62.75f);

        private bool ContextoGuiadaNoCais => Lazer22Livre && LazerExclusivoDisponivel(LazerAtividade.Travessia) && car == null && grounded &&
            !photoActive && !AberturaAtiva && !vehicleMotion.Active && !Sliding && rollClock <= 0 &&
            !pursuit && wantedLevel == 0 && CinematicasDaGuiadaLivres && jobs?.Account != null && !usandoJet &&
            !MareAltaLocalEmAndamento && !BecoAtivo && !EventoSantaLuzAtivo && !pipasDasVelas.Ativa &&
            !mostrandoRegata && !bandejaDoMorro.Ativa && !carrilhaoDaBrisa.Ativo && !despachoDeCalado.Ativo &&
            !circuitoDoMorro31.Ativo && !mototaxiDaMare.Ativo && !boliche22.Ativo && !ceu22.Ativo && copaDaMare == null;
        private bool CinematicasDaGuiadaLivres => cinematics?.Active != true && !UsandoPlanoSolo && !CenaLocalIsolada;
        private bool ContextoGuiadaNaAgua => worldReady && enteredRun && IsSinglePlayer &&
            CampanhaPrincipalPausada && CinematicasDaGuiadaLivres && secondPlayer == null && !usandoJet &&
            !trocandoSlot && !worldLoadFailed && !worldLoading && !deathScreen.BlocksGameplay &&
            barcoSolo?.piloto == 1 && barcoSolo.passageiro == 0 &&
            contaDaTravessiaGuiada != null && ReferenceEquals(contaDaTravessiaGuiada, jobs?.Account) &&
            CostaSlots.Atual == slotDaTravessiaGuiada;

        private void MontarSinaisDaTravessiaGuiada()
        {
            Placa(PontoGuiadaNaMarina + new Vector3(.30f, 0f, .65f), 0f, false);
            Placa(PontoGuiadaNaIlha + new Vector3(.30f, 0f, .65f), 0f, true);

            void Placa(Vector3 p, float giro, bool ilha)
            {
                var escura = ilha ? new Color(.12f,.31f,.25f) : new Color(.10f, .26f, .29f);
                harbor.Part(transform, PrimitiveType.Cube, "Poste da travessia", p + Vector3.up * .58f,
                    new(.10f, 1.16f, .10f), escura);
                harbor.Part(transform, PrimitiveType.Cube, "Placa da lancha guiada", p + Vector3.up * 1.13f,
                    new(1.58f, .35f, .094f), escura);
                harbor.Sign("TRAVESSIA GUIADA", p + new Vector3(0f, 1.13f, -.053f), .083f,
                    new Color(.92f, .93f, .77f), giro);
            }
        }

        private static int EntradaDaTravessiaGuiada(Vector3 p)
        {
            if (p.x < 79f || p.x > 142f || p.z < 56f || p.z > 65f || Mathf.Abs(p.y) > .9f) return -1;
            if ((p - PontoGuiadaNaMarina).sqrMagnitude <= 1.13f * 1.13f) return 0;
            if ((p - PontoGuiadaNaIlha).sqrMagnitude <= 1.13f * 1.13f) return 1;
            return -1;
        }

        private string DicaDaTravessiaGuiada(Vector3 p, string usar)
        {
            int lado = EntradaDaTravessiaGuiada(p);
            if (lado < 0 || !ContextoGuiadaNoCais) return "";
            if (travessiaGuiada.Ativa || barcoSolo == null || barcoSolo.piloto != 0 || barcoSolo.passageiro != 0)
                return L("Guided boat unavailable.", "Lancha guiada indisponível.");
            return textoConducao.Acao(usar, crouching ? L("Scenic crossing", "Travessia panorâmica") :
                lado == 0 ? L("To Heron Island · Crouch for scenic", "Ilha das Garças · Agache para passeio")
                : L("To marina · Crouch for scenic", "Marina · Agache para passeio"));
        }

        private bool UsarTravessiaGuiada()
        {
            int lado = EntradaDaTravessiaGuiada(player.transform.position);
            if (lado < 0 || !ContextoGuiadaNoCais || travessiaGuiada.Ativa || barcoSolo == null ||
                barcoSolo.piloto != 0 || barcoSolo.passageiro != 0) return false;
            bool panoramica = crouching;
            Vector3 cais = lado == 0 ? CostaArquipelago.Porto : CostaArquipelago.Atracadouro;
            // Mesma política de embarque solo do cais, partindo de um segundo
            // ponto validado no píer. Não tocar na réplica nem criar outra lancha.
            if (!CostaArquipelago.Embarcar(barcoSolo, MeuAssento, cais)) return false;
            Vector3 inicio = barcoSolo.pos;
            Vector3 fim = lado == 0 ? CostaArquipelago.AmarraDaIlha : CostaArquipelago.AmarraDaMarina;
            if (!travessiaGuiada.Iniciar(inicio.x, inicio.z, fim.x, fim.z, barcoSolo.rumo, panoramica))
            {
                CostaArquipelago.Liberar(barcoSolo, MeuAssento);
                return false;
            }
            contaDaTravessiaGuiada = jobs.Account;
            slotDaTravessiaGuiada = CostaSlots.Atual;
            player.enabled = false;
            player.transform.position = barcoSolo.Assento(MeuAssento);
            arsenal.SetVisible(false);
            ClearFootInput();
            MostrarLancha(direto: true);
            string destinoDaTravessia = lado == 0 ? L("Heron Island", "Ilha das Garças") : "Marina";
            ShowWorldNotice(L($"To {destinoDaTravessia} · Steer or accelerate to take over.",
                $"Destino: {destinoDaTravessia} · Vire ou acelere para assumir."));
            return true;
        }

        private bool AtualizarTravessiaGuiada(CostaArquipelago.Barco barco, Vector2 comando)
        {
            if (!travessiaGuiada.Ativa || !ReferenceEquals(barco, barcoSolo) || !ContextoGuiadaNaAgua)
                return false;
            var resposta = travessiaGuiada.Avancar(Time.deltaTime, comando.x, comando.y);
            if (resposta == Guiada.Resultado.Assumiu)
            {
                EncerrarTravessiaGuiada();
                ShowWorldNotice(L("You're at the helm.", "Você assumiu o leme."));
                return false;
            }
            if (resposta == Guiada.Resultado.Nenhum) return true;
            Vector3 destino = new(travessiaGuiada.X, CostaArquipelago.AmarraDaMarina.y, travessiaGuiada.Z);
            if (!CostaArquipelago.PosicaoValida(destino))
            {
                EncerrarTravessiaGuiada();
                return false;
            }
            barco.pos = destino;
            barco.rumo = travessiaGuiada.Rumo;
            barco.velocidade = travessiaGuiada.Velocidade;
            if (resposta == Guiada.Resultado.Atracou)
            {
                EncerrarTravessiaGuiada();
                bool naIlha = CostaArquipelago.CaisMaisProximo(destino) == CostaArquipelago.Atracadouro;
                ShowWorldNotice(naIlha ? L("Heron Island · You can disembark.", "Ilha das Garças · Pode desembarcar.")
                    : L("Marina · You can disembark.", "Marina · Pode desembarcar."));
            }
            return true;
        }

        private void EncerrarTravessiaGuiada()
        {
            travessiaGuiada.Cancelar();
            contaDaTravessiaGuiada = null;
            textoGuiadaHud = null;
        }
    }
}
