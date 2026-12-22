using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Local-only until a server owns the vessel and course.
        private CostaArquipelago.Barco jetSolo = new();
        private Transform modeloDoJet;
        private bool usandoJet;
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
            Parte("Casco", new(0,.31f,0), new(1.02f,.37f,2.28f), casco);
            Parte("Proa", new(0,.35f,.96f), new(.72f,.33f,.62f), branco);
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
            if (modeloDoJet == null) return;
            // O barco permanece visível e estacionado; o jet tem seu próprio estado.
            bool disponivel = !JetEmRede && secondPlayer == null;
            if (modeloDoJet.gameObject.activeSelf != disponivel)
                modeloDoJet.gameObject.SetActive(disponivel);
            if (!disponivel) return;
            modeloDoJet.position = jetSolo.pos + (usandoJet ? Vector3.zero : Vector3.back * 1.35f);
            modeloDoJet.rotation = Quaternion.Euler(0, jetSolo.rumo, 0);
        }

        private string AvisoDoJet(string usar, Vector3 pos)
        {
            if (session == null || JetEmRede || secondPlayer != null || usandoJet || car != null ||
                !PodeFazerServico21 || EstouNaLancha || Mergulhando || !grounded) return "";
            return CostaJobs.Near(pos, EntradaJet, 1.15f) && Mathf.Abs(pos.y - EntradaJet.y) < .8f
                ? L($"{usar} Jet ski · time trial", $"{usar} Jet ski · desafio de tempo") : "";
        }

        private bool UsarJet()
        {
            if (session == null || JetEmRede || secondPlayer != null || car != null || vehicleMotion.Active ||
                Mergulhando || !grounded || usandoJet || EstouNaLancha || !PodeFazerServico21 ||
                !CostaJobs.Near(player.transform.position, EntradaJet, 1.15f) ||
                Mathf.Abs(player.transform.position.y - EntradaJet.y) > .8f) return false;
            jetSolo = new CostaArquipelago.Barco();
            jetSolo.piloto = 1;
            jetSolo.destinoIlha = true;
            usandoJet = true;
            circuitoJet.Iniciar();
            farolJet ??= new CostaWorldBeacon(transform, new Color(.2f,.85f,.82f));
            player.enabled = false;
            player.transform.position = jetSolo.Assento(1);
            arsenal.SetVisible(false);
            ShowWorldNotice(L("Jet ski: cross the four beacons!", "Jet ski: passe pelas quatro boias!"));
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

        private string StatusDoJet => !usandoJet ? "" : circuitoJet.Ativo
            ? L($"Jet ski · Gate {circuitoJet.Portao + 1}/{CostaJetCircuito.Total} · {Mathf.CeilToInt(circuitoJet.Tempo)}s",
                $"Jet ski · Boia {circuitoJet.Portao + 1}/{CostaJetCircuito.Total} · {Mathf.CeilToInt(circuitoJet.Tempo)} s")
            : circuitoJet.Portao >= CostaJetCircuito.Total
                ? L("Finished · Dock to disembark", "Concluído · Atraque para descer")
                : L($"Time up · {circuitoJet.Portao}/{CostaJetCircuito.Total} · Dock",
                    $"Tempo esgotado · {circuitoJet.Portao}/{CostaJetCircuito.Total} · Atraque");

        private void EncerrarJet()
        {
            usandoJet = false;
            circuitoJet.Cancelar();
            jetSolo = new CostaArquipelago.Barco();
            farolJet?.Set(null);
            MostrarJet();
        }
    }
}
