using UnityEngine;
using static CostaLivre.CostaText;
using Carrilhao = CostaLivre.CostaCarrilhaoDaBrisa;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Carrilhao carrilhaoDaBrisa;
        private CostaLedger.Account contaDoCarrilhao;
        private int slotDoCarrilhao, notaApresentada = -1;
        private float apagarTeclaEm;
        private Transform cenaDoCarrilhao;
        private readonly GameObject[] brilhoDoCarrilhao = new GameObject[Carrilhao.Teclas];
        private string textoDoCarrilhao;
        private bool portuguesDoCarrilhao;
        private static readonly Color[] CoresDoCarrilhao =
        {
            new(.31f, .85f, .73f), new(.98f, .62f, .33f),
            new(.61f, .77f, .98f), new(.90f, .63f, .86f)
        };
        private static readonly string[] NumerosDoCarrilhao = { "1", "2", "3", "4" };
        private static readonly float[] TonsDoCarrilhao = { .80f, 1f, 1.2f, 1.5f };
        // O piso circular já existe, livre dos bancos do corredor e das
        // colunas da galeria. As teclas são cênicas, sem colisores.
        internal static readonly Vector3 EntradaDoCarrilhao = new(CostaCity.ParqueRegional(1).center.x, .04f,
            CostaCity.ParqueRegional(1).yMin + 40f);
        private static Vector3 PontoDoCarrilhao(int tecla) => EntradaDoCarrilhao + (tecla switch
        {
            0 => new Vector3(-2.39f, 0f, 0f), 1 => new Vector3(0f, 0f, -2.39f),
            2 => new Vector3(2.39f, 0f, 0f), _ => new Vector3(0f, 0f, 2.39f)
        });

        private bool ContextoDoCarrilhao => Lazer22Livre && LazerExclusivoDisponivel(LazerAtividade.Carrilhao) && !AberturaAtiva && !UsandoPlanoSolo && !photoActive &&
            cinematics?.Active != true && car == null && !usandoJet && !BecoAtivo && !EventoSantaLuzAtivo &&
            !circuitoDoMorro31.Ativo && !mototaxiDaMare.Ativo && !pipasDasVelas.Ativa && !bandejaDoMorro.Ativa &&
            !mostrandoRegata && !boliche22.Ativo && !ceu22.Ativo && copaDaMare == null && !pursuit &&
            !despachoDeCalado.Ativo && !travessiaGuiada.Ativa && !lunetaAtiva &&
            wantedLevel == 0 && !trocandoSlot && !worldLoadFailed && jobs?.Account != null;

        private void MontarPlacaDoCarrilhao()
        {
            Vector3 p = EntradaDoCarrilhao + new Vector3(.74f, .95f, .78f);
            harbor.Part(transform, PrimitiveType.Cube, "Poste do Carrilhão", p - Vector3.up * .45f,
                new(.10f, .92f, .10f), new Color(.18f, .28f, .24f));
            harbor.Part(transform, PrimitiveType.Cube, "Placa do Carrilhão", p,
                new(1.78f, .39f, .08f), new Color(.09f, .28f, .29f));
            harbor.Sign("CARRILHÃO DA BRISA", p + Vector3.forward * .047f, .083f,
                new Color(.95f, .91f, .76f), yaw: 180f);
        }

        private void MontarTeclasDoCarrilhao()
        {
            if (cenaDoCarrilhao != null) return;
            cenaDoCarrilhao = new GameObject("Carrilhão da Brisa").transform;
            cenaDoCarrilhao.SetParent(transform, false);
            for (int i = 0; i < Carrilhao.Teclas; i++)
            {
                Vector3 pos = PontoDoCarrilhao(i);
                var c = CoresDoCarrilhao[i];
                harbor.Part(cenaDoCarrilhao, PrimitiveType.Cylinder, "Base do sino", pos + Vector3.up * .20f,
                    new(.40f, .20f, .40f), new Color(.13f, .23f, .24f));
                harbor.Part(cenaDoCarrilhao, PrimitiveType.Cylinder, "Sino " + NumerosDoCarrilhao[i], pos + Vector3.up * .53f,
                    new(.47f, .13f, .47f), c);
                brilhoDoCarrilhao[i] = harbor.Part(cenaDoCarrilhao, PrimitiveType.Cylinder, "Pulso do sino",
                    pos + Vector3.up * .70f, new(.61f, .071f, .61f), Color.Lerp(c, Color.white, .73f));
                brilhoDoCarrilhao[i].SetActive(false);
                Vector3 frente = (EntradaDoCarrilhao - pos).normalized;
                float yaw = Mathf.Atan2(-frente.x, -frente.z) * Mathf.Rad2Deg;
                var placa = harbor.Sign(NumerosDoCarrilhao[i], pos + Vector3.up * .52f + frente * .251f,
                    .12f, new Color(.06f, .14f, .17f), yaw);
                if (placa != null) placa.transform.SetParent(cenaDoCarrilhao, true);
            }
        }

        private static int PertoDaTecla(Vector3 pos)
        {
            for (int i = 0; i < Carrilhao.Teclas; i++)
                if ((pos - PontoDoCarrilhao(i)).sqrMagnitude <= 1.08f * 1.08f) return i;
            return -1;
        }

        private string DicaCarrilhao(Vector3 pos, string usar)
        {
            if ((pos - EntradaDoCarrilhao).sqrMagnitude > 3.55f * 3.55f ||
                !ContextoDoCarrilhao || !grounded || Sliding || rollClock > 0f) return "";
            if ((pos - EntradaDoCarrilhao).sqrMagnitude <= 1.08f * 1.08f)
                return textoConducao.Acao(usar, carrilhaoDaBrisa.Estado switch
                {
                    Carrilhao.Fase.Inativa => crouching ? L("Free play · no reward", "Toque livre · sem prêmio") :
                        L("Chime challenge · crouch for free play", "Desafio do carrilhão · agache para tocar livre"),
                    Carrilhao.Fase.Premio => L("Collect reward", "Receber recompensa"),
                    Carrilhao.Fase.Livre => L("Leave free play", "Sair do toque livre"),
                    _ => L("Leave chime challenge", "Sair do carrilhão")
                });
            if (!carrilhaoDaBrisa.PodeTocar) return "";
            int perto = PertoDaTecla(pos);
            return perto < 0 ? "" : textoConducao.Acao(usar,
                L($"Ring bell {NumerosDoCarrilhao[perto]}", $"Tocar sino {NumerosDoCarrilhao[perto]}"));
        }

        private bool UsarCarrilhao()
        {
            Vector3 pos = player.transform.position;
            if ((pos - EntradaDoCarrilhao).sqrMagnitude > 3.55f * 3.55f ||
                !ContextoDoCarrilhao || !grounded || Sliding || rollClock > 0f) return false;
            if ((pos - EntradaDoCarrilhao).sqrMagnitude <= 1.08f * 1.08f)
            {
                if (carrilhaoDaBrisa.Estado == Carrilhao.Fase.Premio)
                {
                    if (carrilhaoDaBrisa.Creditar(GuardarCarrilhao)) EncerrarCarrilhao();
                    return true;
                }
                if (carrilhaoDaBrisa.Ativo) { EncerrarCarrilhao(); return true; }
                if (crouching) carrilhaoDaBrisa.IniciarLivre();
                else carrilhaoDaBrisa.Iniciar(unchecked((uint)Time.frameCount * 22695477u + 1u));
                contaDoCarrilhao = jobs.Account;
                slotDoCarrilhao = CostaSlots.Atual;
                MontarTeclasDoCarrilhao();
                cenaDoCarrilhao.gameObject.SetActive(true);
                AtualizarTextoDoCarrilhao();
                ShowWorldNotice(carrilhaoDaBrisa.Estado == Carrilhao.Fase.Livre
                    ? L("Play any bells. Use the centre to leave.", "Toque qualquer sino. Use o centro para sair.")
                    : L("Watch the numbered bells, then walk to them and repeat the melody.",
                        "Olhe os sinos numerados e depois caminhe até eles pra repetir a melodia."));
                return true;
            }
            if (!carrilhaoDaBrisa.PodeTocar) return false;
            int tecla = PertoDaTecla(pos);
            if (tecla < 0) return false;
            var resposta = carrilhaoDaBrisa.Tocar(tecla);
            MarcarSino(tecla, resposta != Carrilhao.Resposta.Errou);
            apagarTeclaEm = Time.time + .30f;
            if (resposta == Carrilhao.Resposta.Errou)
                ShowWorldNotice(L("Wrong bell · Watch the same phrase again.", "Sino errado · Veja a mesma frase de novo."));
            else if (resposta == Carrilhao.Resposta.Ganhou)
                ShowWorldNotice(L("Melody complete · Return to the middle for your reward.",
                    "Melodia completa · Volte ao centro pra receber."));
            AtualizarTextoDoCarrilhao();
            return true;
        }

        private bool GuardarCarrilhao(int premio)
        {
            string medalha = carrilhaoDaBrisa.Erros == 0 ? L("Gold", "Ouro") :
                carrilhaoDaBrisa.Erros <= 2 ? L("Silver", "Prata") : L("Bronze", "Bronze");
            return TryRewardWorldActivity(premio,
                L($"Chime garden · {medalha} · +{Money(premio)}", $"Carrilhão da Brisa · {medalha} · +{Money(premio)}"));
        }

        private void AtualizarCarrilhao()
        {
            if (!carrilhaoDaBrisa.Ativo) return;
            if (trocandoSlot || worldLoading || blockingWorldLoad || !enteredRun ||
                !ReferenceEquals(contaDoCarrilhao, jobs?.Account) || slotDoCarrilhao != CostaSlots.Atual)
            { EncerrarCarrilhao(); return; }
            if ((inMenu && pauseMenu) || photoActive || pausedForFocus || aplicativoSuspenso || overlay == FieldOverlay.Map)
                return;
            if (!ContextoDoCarrilhao || (player.transform.position - EntradaDoCarrilhao).sqrMagnitude > 9f * 9f)
            { EncerrarCarrilhao(); return; }
            var antes = carrilhaoDaBrisa.Estado;
            carrilhaoDaBrisa.Avancar(Time.deltaTime);
            int nota = carrilhaoDaBrisa.NotaAcesa;
            if (nota >= 0 && nota != notaApresentada) { apagarTeclaEm = 0f; MarcarSino(nota, true); }
            else if (nota < 0 && notaApresentada >= 0 && Time.time >= apagarTeclaEm) MarcarSino(-1, false);
            if (antes != carrilhaoDaBrisa.Estado || numeroDoCarrilhao != carrilhaoDaBrisa.NotaAcesa)
                AtualizarTextoDoCarrilhao();
        }

        private int numeroDoCarrilhao;
        private void AtualizarTextoDoCarrilhao()
        {
            portuguesDoCarrilhao = Portuguese;
            numeroDoCarrilhao = carrilhaoDaBrisa.NotaAcesa;
            if (carrilhaoDaBrisa.Estado == Carrilhao.Fase.Livre)
            {
                textoDoCarrilhao = L("Free play · any bell · no reward", "Toque livre · qualquer sino · sem prêmio");
                return;
            }
            if (carrilhaoDaBrisa.Estado == Carrilhao.Fase.Premio)
            {
                textoDoCarrilhao = L("Chimes · Claim your reward in the middle", "Carrilhão · Pegue o prêmio no centro");
                return;
            }
            int frase = carrilhaoDaBrisa.Frase;
            string rodada = $"{frase}/{Carrilhao.Frases}";
            string sino = numeroDoCarrilhao >= 0 ? L($" · Bell {NumerosDoCarrilhao[numeroDoCarrilhao]}",
                $" · Sino {NumerosDoCarrilhao[numeroDoCarrilhao]}") : "";
            textoDoCarrilhao = carrilhaoDaBrisa.Estado == Carrilhao.Fase.Ouvindo
                ? L($"Watch · {rodada}{sino}", $"Observe · {rodada}{sino}")
                : L($"Your turn · {rodada} · Note {carrilhaoDaBrisa.Posicao + 1}/{carrilhaoDaBrisa.Notas}",
                    $"Sua vez · {rodada} · Nota {carrilhaoDaBrisa.Posicao + 1}/{carrilhaoDaBrisa.Notas}");
        }

        private string StatusDoCarrilhao()
        {
            if (portuguesDoCarrilhao != Portuguese) AtualizarTextoDoCarrilhao();
            return textoDoCarrilhao;
        }

        private void MarcarSino(int nota, bool certo)
        {
            if (notaApresentada >= 0 && brilhoDoCarrilhao[notaApresentada] != null)
                brilhoDoCarrilhao[notaApresentada].SetActive(false);
            notaApresentada = nota;
            if (nota < 0) return;
            if (brilhoDoCarrilhao[nota] != null) brilhoDoCarrilhao[nota].SetActive(true);
            if (certo) effects?.PlayWithPitch(CostaEffects.Cue.LiftChime, .45f, TonsDoCarrilhao[nota]);
        }

        private void EncerrarCarrilhao()
        {
            carrilhaoDaBrisa.Parar();
            contaDoCarrilhao = null;
            MarcarSino(-1, false);
            if (cenaDoCarrilhao != null) cenaDoCarrilhao.gameObject.SetActive(false);
        }
    }
}
