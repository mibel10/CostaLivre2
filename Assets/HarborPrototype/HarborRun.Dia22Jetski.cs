using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Local-only until a server owns the vessel and course.
        private CostaArquipelago.Barco jetSolo = new();
        private Transform modeloDoJet;
        private bool usandoJet, jetPasseioLivre, jetNaIlhaLivre;
        private int slotDoPasseioJet;
        private CostaLedger.Account contaDoPasseioJet;
        private readonly CostaJetCircuito circuitoJet = new();
        private CostaWorldBeacon farolJet;
        internal static readonly Vector3 EntradaJet = new(82.2f, .08f, 59.2f);


        private void ConstruirJetSki()
        {
            if (modeloDoJet != null) return;
            modeloDoJet = new GameObject("Jet ski da Marina").transform;
            modeloDoJet.SetParent(transform, false);
            var casco = new Color(.07f, .65f, .68f);
            var preto = new Color(.10f, .14f, .16f);
            var branco = new Color(.91f, .92f, .85f);
            void Parte(string nome, Vector3 pos, Vector3 escala, Color cor) =>
                harbor.Part(modeloDoJet, PrimitiveType.Cube, nome, pos, escala, cor);
            // Perfil afilado e chanfrado no mesmo envelope do modelo antigo.
            // As duas malhas substituem os dois blocos, sem peças/colisores novos.
            harbor.FinishedModel(modeloDoJet,"Casco",casco,HarborBlockout.Finish.Standard,
                new(-1.14f,.46f,.15f,.46f),new(-.76f,.51f,.125f,.48f),
                new(.35f,.48f,.14f,.48f),new(.95f,.36f,.19f,.50f),
                new(1.27f,.08f,.28f,.47f));
            harbor.FinishedModel(modeloDoJet,"Proa",branco,HarborBlockout.Finish.Standard,
                new(.55f,.28f,.47f,.51f),new(.95f,.24f,.49f,.515f),
                new(1.25f,.04f,.455f,.495f));
            Parte("Rabeta", new(0,.26f,-1.1f), new(.92f,.27f,.30f), preto);
            Parte("Assento", new(0,.58f,-.20f), new(.56f,.20f,1.10f), preto);
            Parte("Console", new(0,.73f,.52f), new(.30f,.35f,.26f), casco);
            Parte("Guidão", new(0,.97f,.59f), new(.84f,.07f,.09f), preto);
            Parte("Empunhadura esquerda", new(-.39f,.98f,.59f), new(.12f,.10f,.22f), preto);
            Parte("Empunhadura direita", new(.39f,.98f,.59f), new(.12f,.10f,.22f), preto);
            MostrarJet();
        }

        private bool JetEmRede => session != null &&
            (session.Online || session.Connecting || session.Hosting || session.Migrating);

        private bool RecolherJetAoConectar()
        {
            if (!usandoJet || !JetEmRede) return false;
            Vector3 cais = CostaArquipelago.CaisMaisProximo(jetSolo.pos);
            EncerrarJet();
            MoverAoCais(cais);
            return true;
        }

        private void MostrarJet()
        {
            if(modeloDoJet==null){poseJet.Invalidar();return;}
            if (jetNaIlhaLivre && (!MesmoDonoDoPasseioJet || JetEmRede || secondPlayer != null))
            {
                EncerrarJet();
                return;
            }
            // O barco permanece visível e estacionado; o jet tem seu próprio estado.
            bool disponivel = !JetEmRede && secondPlayer == null;
            if(modeloDoJet.gameObject.activeSelf!=disponivel)
            {
                poseJet.Invalidar();
                modeloDoJet.gameObject.SetActive(disponivel);
            }
            if(!disponivel)return;
            AplicarPoseDaEmbarcacao(modeloDoJet,jetSolo.pos+(usandoJet?Vector3.zero:Vector3.back*1.35f),
                jetSolo.rumo,ref poseJet);
        }

        private bool MesmoDonoDoPasseioJet => contaDoPasseioJet != null &&
            ReferenceEquals(contaDoPasseioJet,jobs?.Account) && slotDoPasseioJet == CostaSlots.Atual;

        private bool PermitePasseioLivreDeJet => Lazer22Livre && !pursuit && wantedLevel == 0 &&
            !vehicleMotion.Active && !trocandoSlot && !photoActive && !AberturaAtiva && !UsandoPlanoSolo &&
            jobs?.Account != null;

        private CostaJetPasseio.Entrada EntradaDoJet(Vector3 pe)
        {
            Vector3 cais = CostaArquipelago.Atracadouro;
            bool marina = CostaJobs.Near(pe, EntradaJet, 1.15f) && Mathf.Abs(pe.y - EntradaJet.y) < .8f;
            bool ilha = CostaJobs.Near(pe, cais, 1.85f) && Mathf.Abs(pe.y - cais.y) < .8f && CostaArquipelago.Terra(pe);
            return CostaJetPasseio.Escolher(marina,ilha,crouching,PermitePasseioLivreDeJet,jetNaIlhaLivre && MesmoDonoDoPasseioJet);
        }

        private string AvisoDoJet(string usar, Vector3 pos)
        {
            if (session == null || JetEmRede || secondPlayer != null || usandoJet || car != null ||
                !PodeFazerServico21 || !LazerExclusivoDisponivel() || BecoAtivo || EventoSantaLuzAtivo || EstouNaLancha || Mergulhando || !grounded) return "";
            return EntradaDoJet(pos) switch
            {
                CostaJetPasseio.Entrada.Passeio => textoConducao.Acao(usar,L("Jet ski · Free ride","Jet ski · Passeio livre")),
                CostaJetPasseio.Entrada.Retomar => textoConducao.Acao(usar,L("Board your jet ski","Reembarcar no jet ski")),
                CostaJetPasseio.Entrada.Prova => textoConducao.Acao(usar,PermitePasseioLivreDeJet && !jetNaIlhaLivre
                    ? L("Jet ski race · Crouch for free ride","Prova de jet ski · Agache para passeio livre")
                    : L("Jet ski · Time trial","Jet ski · Desafio de tempo")),
                _ => ""
            };
        }

        private bool UsarJet()
        {
            if (session == null || JetEmRede || secondPlayer != null || car != null || vehicleMotion.Active ||
                Mergulhando || !grounded || usandoJet || EstouNaLancha || !PodeFazerServico21 || !LazerExclusivoDisponivel() || BecoAtivo || EventoSantaLuzAtivo) return false;
            var entrada = EntradaDoJet(player.transform.position);
            if (entrada == CostaJetPasseio.Entrada.Nenhuma) return false;
            bool retornando = entrada == CostaJetPasseio.Entrada.Retomar;
            if (!retornando)
                jetSolo = new CostaArquipelago.Barco();
            else
                jetSolo.rumo = 270f; // Fora da proa do cais, olhando para a Marina.
            jetSolo.piloto = 1;
            jetSolo.destinoIlha = !retornando;
            usandoJet = true;
            jetNaIlhaLivre = false;
            jetPasseioLivre = entrada != CostaJetPasseio.Entrada.Prova;
            if (jetPasseioLivre)
            {
                contaDoPasseioJet = jobs.Account;
                slotDoPasseioJet = CostaSlots.Atual;
                circuitoJet.Cancelar();
                farolJet?.Set(null);
            }
            else
            {
                contaDoPasseioJet = null;
                circuitoJet.Iniciar();
                farolJet ??= new CostaWorldBeacon(transform, new Color(.2f,.85f,.82f));
            }
            player.enabled = false;
            player.transform.position = jetSolo.Assento(1);
            arsenal.SetVisible(false);
            ShowWorldNotice(jetPasseioLivre
                ? L("Free ride · Dock at the marina or island.","Passeio livre · Atraque na marina ou na ilha.")
                : L("Jet ski: cross the four beacons!", "Jet ski: passe pelas quatro boias!"));
            return true;
        }

        private void AtualizarProvaJet()
        {
            if (!usandoJet || !circuitoJet.Ativo || farolJet == null) return;
            var resultado = circuitoJet.Avancar(Time.deltaTime, jetSolo.pos.x, jetSolo.pos.z);
            if (resultado == CostaJetCircuito.Resultado.Esgotado)
                ShowWorldNotice(L("Time up. Dock and try again.", "Tempo esgotado. Atraque e tente de novo."));
            else if (resultado == CostaJetCircuito.Resultado.Concluido)
                ShowWorldNotice(L("Jet ski route completed!", "Percurso de jet ski concluído!"));
            else if (resultado == CostaJetCircuito.Resultado.Portao)
                ShowWorldNotice(L($"Gate {circuitoJet.Portao}/4", $"Boia {circuitoJet.Portao}/4"));
            if (!circuitoJet.Ativo)
            {
                farolJet.Set(null);
                return;
            }
            var alvo = CostaJetCircuito.Ponto(circuitoJet.Portao);
            farolJet.Set(new Vector3(alvo.x, 0f, alvo.z), 3.5f);
            farolJet.Update(Time.unscaledTime);
        }

        private string StatusDoJet => !usandoJet ? "" : jetPasseioLivre
            ? L("Jet ski · Free ride","Jet ski · Passeio livre") : circuitoJet.Ativo
            ? L($"Jet ski · Gate {circuitoJet.Portao + 1}/{CostaJetCircuito.Total} · {Mathf.CeilToInt(circuitoJet.Tempo)}s",
                $"Jet ski · Boia {circuitoJet.Portao + 1}/{CostaJetCircuito.Total} · {Mathf.CeilToInt(circuitoJet.Tempo)} s")
            : circuitoJet.Portao >= CostaJetCircuito.Total
                ? L("Finished · Dock to disembark", "Concluído · Atraque para descer")
                : L($"Time up · {circuitoJet.Portao}/{CostaJetCircuito.Total} · Dock",
                    $"Tempo esgotado · {circuitoJet.Portao}/{CostaJetCircuito.Total} · Atraque");

        private void DesembarcarJetNoCais(Vector3 cais)
        {
            if (!CostaJetPasseio.ManterNaIlha(jetPasseioLivre, cais == CostaArquipelago.Atracadouro, MesmoDonoDoPasseioJet))
            {
                EncerrarJet();
                return;
            }
            // Liberar já confirmou e amarrou na água, sem piloto.
            usandoJet = false;
            jetPasseioLivre = false;
            jetNaIlhaLivre = true;
            MostrarJet();
            ShowWorldNotice(L("Jet ski moored · Crouch + Use on this dock to board again.",
                "Jet ski atracado · Agache e use o cais para reembarcar."));
        }

        private void EncerrarJet()
        {
            usandoJet = false;
            jetPasseioLivre = false;
            jetNaIlhaLivre = false;
            contaDoPasseioJet = null;
            circuitoJet.Cancelar();
            jetSolo = new CostaArquipelago.Barco();
            farolJet?.Set(null);
            MostrarJet();
        }
    }
}
