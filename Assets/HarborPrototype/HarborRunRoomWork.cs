using UnityEngine;
using static CostaLivre.CostaText;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private GameObject palcoDaFesta;
        private GameObject caixasDaFesta;
        private GameObject sinalDoGolpe;
        private int ultimaFaseDoGolpe = -1;

        private bool PertoDoGolpe(Vector3 position, CostaSession.GolpeVista golpe) => golpe != null &&
            golpe.participante && !golpe.pausa && !golpe.concluido &&
            (CostaJobs.Near(position, golpe.ponto, golpe.fase == 2 ? 4.5f : 3.6f) ||
                golpe.temAlternativa && CostaJobs.Near(position, golpe.alternativa, 3.6f));

        private bool PertoDoProjeto(Vector3 position)
        {
            if (session.ProjetoAtual == null || session.ProjetoAtual.festa)
                return false;
            if (session.LevandoCaixa)
                return CostaJobs.Near(position, CostaSession.PracaDaOrla, 4.2f);
            foreach (Vector3 caixa in CostaSession.CaixasDaFesta)
                if (CostaJobs.Near(position, caixa, 3.5f))
                    return true;
            return false;
        }

        private bool UsarAtividadeDaSala()
        {
            if (car == null && session.TentarColetarSaqueAutorizado(player.transform.position)) return true;
            if (!session.Online || car != null)
                return false;
            Vector3 pos = player.transform.position;
            if (PertoDoGolpe(pos, session.GolpeAtual))
            {
                session.UsarGolpe();
                return true;
            }
            if (!PertoDoProjeto(pos))
                return false;
            session.UsarProjeto();
            return true;
        }

        private Vector3? ObjetivoDaSala(Vector3 from, bool mapa = false)
        {
            var plano = PlanoVisivel;
            if (plano?.plano?.EmJogo == true && !plano.concluido && !plano.pausa) return plano.ponto;
            if (!session.Online) return null;
            if (ObjetivoEntregaOrla() is Vector3 entrega)
                return entrega;
            var golpe = session.GolpeAtual;
            if (golpe?.participante == true && !golpe.pausa && !golpe.concluido)
                return golpe.temAlternativa && (from - golpe.alternativa).sqrMagnitude < (from - golpe.ponto).sqrMagnitude
                    ? golpe.alternativa : golpe.ponto;

            if (session.GuiaDoEncontro)
                return CostaBuildTuning.CityWorkshop;

            if (!mapa && !session.LevandoCaixa && (from - CostaSession.PracaDaOrla).sqrMagnitude > 55f * 55f)
                return null;
            if (session.ProjetoAtual?.festa == true || session.LevandoCaixa)
                return CostaSession.PracaDaOrla;
            if (session.ProjetoAtual == null)
                return null;
            Vector3[] caixas = CostaSession.CaixasDaFesta;
            return (from - caixas[0]).sqrMagnitude <= (from - caixas[1]).sqrMagnitude ? caixas[0] : caixas[1];
        }

        private string StatusDaSala()
        {
            var vista = PlanoVisivel;
            if (vista?.plano?.PodeDesviar == true)
                return vista.membro == 0
                    ? L("Cargo recovered · Choose the destination in the heist planner", "Carga recuperada · Escolha o destino no planejador")
                    : L("Waiting for the leader's decision", "Aguardando decisão do líder");
            if (vista?.plano?.TrechoDeFuga == true)
                return InstrucaoDoPlano(vista);
            if (vista?.plano != null && (!vista.plano.Encerrado || vista.recebivel > 0))
                return $"{CostaSession.NomeGolpe(vista.id)} · {NomeDaFase(vista.plano.fase)} {vista.feitos}/{vista.total} · {vista.segundos}s";
            if (!session.Online)
                return "";
            if (session.GolpeAtual is { participante: true } golpe)
            {
                string nome = CostaSession.NomeGolpe(golpe.id);
                if (golpe.pausa)
                    return L($"{nome} · Reconnect in {golpe.segundos}s", $"{nome} · Reconexão em {golpe.segundos}s");
                string fase = golpe.fase switch
                {
                    0 => L("Recon", "Reconhecimento"),
                    1 => L("Execution", "Execução"),
                    _ => L("Escape", "Fuga")
                };
                return $"{nome} · {fase} {golpe.feitos}/{golpe.total} · {golpe.segundos}s";
            }
            if (session.ProjetoAtual is { } projeto &&
                (session.LevandoCaixa || (player.transform.position - CostaSession.PracaDaOrla).sqrMagnitude <= 55f * 55f))
            {
                if (projeto.festa)
                    return L($"Waterfront festival · Open {projeto.segundos}s", $"Festa da orla · Aberta por {projeto.segundos}s");
                string tarefa = session.LevandoCaixa ? L("Deliver box", "Entregue a caixa") : L("Collect box", "Recolha uma caixa");
                return $"{L("Waterfront festival", "Festa da orla")} · {tarefa} {projeto.entregas}/{CostaSession.MetaDaFesta}";
            }
            return "";
        }

        private string PromptDaSala(string use, Vector3 pos)
        {
            if (session.Online && car == null)
                foreach (var saque in session.SaquesRecebidos)
                    if (saque != null && CostaJobs.Near(pos, saque.ponto, 2.2f)) return L($"{use} Collect authorized cash", $"{use} Recolher saque confirmado");
            var vista = PlanoVisivel;
            if (vista?.plano?.EmJogo == true && !vista.concluido && !vista.pausa && CostaJobs.Near(pos, vista.ponto, 4.5f))
                return $"{use} {InstrucaoDoPlano(vista)}";
            if (!session.Online || car != null)
                return "";
            if (PertoDoGolpe(pos, session.GolpeAtual))
                return session.GolpeAtual.fase switch
                {
                    0 => L($"{use} Survey this point", $"{use} Reconhecer este ponto"),
                    1 => L($"{use} Collect the cargo", $"{use} Recolher a carga"),
                    _ => L($"{use} Confirm escape", $"{use} Confirmar fuga")
                };
            if (!PertoDoProjeto(pos))
                return "";
            return session.LevandoCaixa ? L($"{use} Deliver box", $"{use} Entregar caixa") : L($"{use} Pick up box", $"{use} Pegar caixa");
        }

        private GameObject desfileDeCalado;

        private void ApresentarDesfile()
        {
            bool perto = !inMenu && campaignRunner?.NoEmExecucao == "cl2_05" &&
                campaignRunner.Active && !UsandoPlanoSolo && session.GolpeAtual?.plano?.EmJogo != true &&
                CostaJobs.Near(player.transform.position, new Vector3(45, 0, 281), 85f);
            if (perto && desfileDeCalado == null)
            {
                desfileDeCalado = new GameObject("Desfile da orla");
                desfileDeCalado.transform.SetParent(transform, false);
                // Cordões acima da passagem, sem colisão nem luz por lâmpada.
                for (int i = 0; i < 3; ++i)
                {
                    Transform arco = new GameObject("Bandeirolas").transform;
                    arco.SetParent(desfileDeCalado.transform, false);
                    arco.position = new Vector3(45.5f, .92f, 270f + i * 9f);
                    Color cor = i == 1 ? HarborBlockout.Amber : HarborBlockout.Mint;
                    harbor.ExporAtelie(arco, "CidadeFesta", "CordaoDaPraca", cor);
                    for (int lado = -1; lado <= 1; lado += 2)
                        harbor.Part(arco, PrimitiveType.Cylinder, "Poste festivo", new Vector3(lado * 4.4f, .8f, 2.9f),
                            new Vector3(.075f, 1.65f, .075f), cor, false);
                }
            }
            if (desfileDeCalado != null && desfileDeCalado.activeSelf != perto)
                desfileDeCalado.SetActive(perto);
        }

        private void ApresentarAtividadesDaSala()
        {
            ApresentarDesfile();
            ApresentarEntregaOrla();
            var projeto = session.Online ? session.ProjetoAtual : null;
            if (projeto != null && palcoDaFesta == null)
                MontarFestaDaOrla();
            if (palcoDaFesta != null && palcoDaFesta.activeSelf != (projeto?.festa == true))
                palcoDaFesta.SetActive(projeto?.festa == true);
            if (caixasDaFesta != null && caixasDaFesta.activeSelf != (projeto != null && !projeto.festa))
                caixasDaFesta.SetActive(projeto != null && !projeto.festa);

            var golpe = PlanoVisivel;
            if (golpe?.participante != true || golpe.pausa || golpe.concluido)
            {
                if (sinalDoGolpe != null) sinalDoGolpe.SetActive(false);
                ultimaFaseDoGolpe = -1;
                return;
            }

            if (sinalDoGolpe == null)
            {
                sinalDoGolpe = harbor.Part(transform, PrimitiveType.Cylinder, "Sinal do golpe", Vector3.zero,
                    new Vector3(1.65f, .045f, 1.65f), HarborBlockout.Amber);
            }
            Vector3 pos = ObjetivoDaSala(player.transform.position) ?? golpe.ponto;
            sinalDoGolpe.transform.position = pos + Vector3.up * .12f;
            sinalDoGolpe.SetActive(true);
            if (ultimaFaseDoGolpe != golpe.fase)
            {
                ultimaFaseDoGolpe = golpe.fase;
                effects.Play(Cue.Alert, .31f);
            }
        }

        private void MontarFestaDaOrla()
        {
            palcoDaFesta = new GameObject("Festa da orla");
            palcoDaFesta.transform.SetParent(transform, false);
            palcoDaFesta.transform.position = CostaSession.PracaDaOrla;
            Color azul = new(.18f, .54f, .83f);
            Color rosa = new(.90f, .29f, .48f);
            harbor.Part(palcoDaFesta.transform, PrimitiveType.Cube, "Palco", new Vector3(-2.8f, .17f, 1.2f),
                new Vector3(3.1f, .27f, 3.2f), azul, false, HarborBlockout.Finish.Paint);
            for (int i = 0; i < 5; i++)
            {
                float x = -4f + i * 1.8f;
                harbor.Part(palcoDaFesta.transform, PrimitiveType.Cylinder, "Poste festivo", new Vector3(x, 1.25f, 2.9f),
                    new Vector3(.08f, 1.25f, .08f), azul);
                for (int flag = 0; flag < 3; flag++)
                {
                    var bandeirola = harbor.Part(palcoDaFesta.transform, PrimitiveType.Cube, "Bandeirola",
                        new Vector3(x + .334f + flag * .53f, 2.46f - flag * .06f, 2.9f),
                        new Vector3(.20f, .31f, .035f), (i + flag) % 2 == 0 ? rosa : HarborBlockout.Amber);
                    bandeirola.transform.localRotation = Quaternion.Euler(0f, 0f, flag * 11f - 13f);
                }
            }
            harbor.Part(palcoDaFesta.transform, PrimitiveType.Cylinder, "Poste festivo", new Vector3(5f, 1.25f, 2.9f),
                new Vector3(.08f, 1.25f, .08f), azul);
            harbor.ExporAtelie(palcoDaFesta.transform, "CidadeFesta", "CordaoDaPraca", azul);
            var luz = new GameObject("Luz do palco").AddComponent<Light>();
            luz.transform.SetParent(palcoDaFesta.transform, false);
            luz.transform.localPosition = new Vector3(0f, 3f, 0f);
            luz.type = LightType.Point;
            luz.range = 11f;
            luz.intensity = 3.6f;
            luz.color = rosa;

            caixasDaFesta = new GameObject("Suprimentos da festa");
            caixasDaFesta.transform.SetParent(transform, false);
            foreach (Vector3 pos in CostaSession.CaixasDaFesta)
                harbor.Part(caixasDaFesta.transform, PrimitiveType.Cube, "Caixa da festa", pos + Vector3.up * .32f,
                    new Vector3(.83f, .62f, .81f), new Color(.57f, .34f, .18f));
        }
    }
}
