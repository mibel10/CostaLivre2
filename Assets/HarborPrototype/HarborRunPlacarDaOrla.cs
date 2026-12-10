using UnityEngine;
using static CostaLivre.CostaText;
using Fase = CostaLivre.CostaSession.ParkourRacePhase;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int ultimaRodadaExibida, pedidoDeRevanche, anfitriaoDoPlacar;
        private float instanteDoPedido;
        private GUIStyle tituloDoPlacar, textoDoPlacar, botaoDoPlacar;

        private CostaSession.ParkourRaceView ResultadoDaOrla =>
            session?.Online == true && session.RooftopRace is { phase: Fase.Results, resultados: { Length: 2 } } prova &&
            CostaParkourCourses.All[prova.city].NaOrla ? prova : null;

        private void AtualizarPlacarDaOrla()
        {
            var prova = ResultadoDaOrla;
            // Novo anfitrião reinicia a numeração das rodadas: rodada coincidente de outra
            // sessão não pode suprimir o placar/revanche desta.
            int anfitriao = session?.IdAnfitriao ?? 0;
            if (anfitriao != anfitriaoDoPlacar)
            {
                anfitriaoDoPlacar = anfitriao;
                ultimaRodadaExibida = pedidoDeRevanche = 0;
            }
            if (prova == null)
            {
                if (overlay == FieldOverlay.PlacarDaOrla)
                    CloseOverlay();
                ultimaRodadaExibida = pedidoDeRevanche = 0;
                return;
            }
            if (ultimaRodadaExibida != prova.rodada && !inMenu && !pausedForFocus && overlay == FieldOverlay.None &&
                football == null && !deathScreen.BlocksGameplay && !vehicleMotion.Active)
            {
                ultimaRodadaExibida = prova.rodada;
                OpenOverlay(FieldOverlay.PlacarDaOrla);
            }
        }

        private void DesenharPlacarDaOrla()
        {
            var prova = ResultadoDaOrla;
            if (prova == null)
                return;
            tituloDoPlacar ??= new GUIStyle(GUI.skin.label) { fontSize = 29, fontStyle = FontStyle.Bold };
            textoDoPlacar ??= new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleLeft };
            botaoDoPlacar ??= new GUIStyle(GUI.skin.button) { fontSize = 19, fontStyle = FontStyle.Bold };
            tituloDoPlacar.normal.textColor = textoDoPlacar.normal.textColor = new Color(.96f, .97f, .95f);
            Rect area = SafeAreaFitter.AreaDaTela;
            if (area.width <= 0 || area.height <= 0)
                area = new Rect(0, 0, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            float escala = Mathf.Min(area.width / 640f, area.height / 348f, 1.85f);
            Matrix4x4 matrizAnterior = GUI.matrix;
            GUI.matrix = matrizAnterior * Matrix4x4.TRS(new Vector3(area.center.x - 290f * escala,
                Screen.height - area.center.y - 151f * escala, 0), Quaternion.identity, new Vector3(escala, escala, 1));
            PintarPlacar(new Rect(0, 0, 580, 302), new Color(.046f, .074f, .096f, .97f));
            PintarPlacar(new Rect(0, 0, 580, 4), CostaParkourCourses.All[prova.city].Accent);
            GUI.Label(new Rect(20, 15, 540, 40), CostaParkourCourses.All[prova.city].Name, tituloDoPlacar);
            string resultado = prova.tiedWinner ? L("Tie for first", "Empate na liderança")
                : string.IsNullOrEmpty(prova.winner) ? L("No finisher", "Ninguém concluiu")
                : L($"Winner · {prova.winner}", $"Vitória · {prova.winner}");
            GUI.Label(new Rect(20, 60, 540, 29), resultado, textoDoPlacar);
            for (int i = 0; i < prova.resultados.Length; i++)
            {
                var linha = prova.resultados[i];
                float y = 99 + i * 43;
                PintarPlacar(new Rect(20, y, 540, 38), new Color(.105f, .16f, .19f));
                string posicao = linha.tempo < 0 ? "—" : $"{(prova.tiedWinner ? 1 : i + 1)}º";
                GUI.Label(new Rect(31, y, 46, 38), posicao, textoDoPlacar);
                GUI.Label(new Rect(80, y, 299, 38), linha.nome, textoDoPlacar);
                string tempo = linha.abandonou || linha.tempo < 0 ? L("Did not finish", "Não concluiu") : $"{linha.tempo:0.00} s";
                GUI.Label(new Rect(390, y, 160, 38), tempo, textoDoPlacar);
            }
            string votos = L($"Both must vote · {prova.votos}/2 · {Mathf.CeilToInt(prova.seconds)}s",
                $"Os dois precisam aceitar · {prova.votos}/2 · {Mathf.CeilToInt(prova.seconds)} s");
            GUI.Label(new Rect(20, 193, 540, 27), votos, textoDoPlacar);
            bool habilitado = GUI.enabled;
            bool aguardando = pedidoDeRevanche == prova.rodada && Time.unscaledTime - instanteDoPedido < 2f;
            GUI.enabled = habilitado && !prova.votou && !aguardando;
            string acao = prova.votou || aguardando ? L("Rematch requested", "Revanche pedida") : L("Rematch", "Pedir revanche");
            if (CostaUi.Button(new Rect(20, 234, 254, 43), acao, botaoDoPlacar))
            {
                pedidoDeRevanche = prova.rodada;
                instanteDoPedido = Time.unscaledTime;
                session.PedirRevancheDaOrla(prova);
            }
            GUI.enabled = habilitado;
            bool fechar = CostaUi.Button(new Rect(293, 234, 267, 43), L("Close", "Fechar"), botaoDoPlacar);
            GUI.matrix = matrizAnterior;
            if (fechar)
                CloseOverlay();
        }

        private static void PintarPlacar(Rect area, Color cor)
        {
            Color anterior = GUI.color;
            GUI.color = cor;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = anterior;
        }
    }
}
