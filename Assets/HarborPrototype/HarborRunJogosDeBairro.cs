using UnityEngine;
using static CostaLivre.CostaText;
using Estado = CostaLivre.CostaJogosDeBairro.Estado;
using Jogo = CostaLivre.CostaJogosDeBairro.Jogo;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int anguloTacada, ladoDomino, mesaAnterior;
        private int potenciaTacada = 2;
        private float proximoPedidoDaMesa;

        private void MontarBoteco()
        {
            Vector3 baseDoBar = CostaSede.Boteco;
            harbor.Sign("BOTECO DA ORLA · SINUCA, DOMINÓ E FLIPERAMA", baseDoBar + new Vector3(0, 2.3f, 1.95f),
                .13f, new Color(.87f,.72f,.38f));
            harbor.Box("Balcão do boteco", baseDoBar + new Vector3(0,.52f,2.26f), new Vector3(5.3f,1.03f,.49f),
                new Color(.51f,.32f,.20f), true);
            harbor.MontarNaRua("CidadeBar", "BalcaoDaOrla", baseDoBar + new Vector3(0, 1.035f, 2.26f), Color.white);
            if (!harbor.MontarNaRua("CidadeBar", "Bilhar", baseDoBar + new Vector3(2.85f, 0f, .65f), new Color(.20f, .45f, .35f)))
                harbor.Box("Mesa de sinuca", baseDoBar + new Vector3(2.85f,.69f,.65f), new Vector3(2.5f,.71f,1.30f),
                    new Color(.20f,.45f,.35f));
            if (!harbor.MontarNaRua("CidadeBar", "Domino", baseDoBar + new Vector3(-2.7f, 0f, .55f), new Color(.55f, .42f, .26f)))
                harbor.Box("Mesa de dominó", baseDoBar + new Vector3(-2.7f,.58f,.55f), new Vector3(1.1f,.62f,1.1f),
                    new Color(.55f,.42f,.26f));
            harbor.Box("Fliperama do boteco", baseDoBar + new Vector3(-3.55f,.89f,1.98f), new Vector3(.68f,1.77f,.73f),
                new Color(.39f,.19f,.58f));
            harbor.MontarNaRua("CidadeBar", "Fichas", baseDoBar + new Vector3(-3.55f, .005f, 1.98f),
                HarborBlockout.Mint, escala: new Vector3(.68f / .75f, 1.77f / 1.9f, .73f / .72f));
        }

        private bool UsarBoteco()
        {
            if (car != null || !CostaSede.Perto(player.transform.position, CostaSede.Boteco) || session.UsesChaosRounds)
                return false;
            sinucaSolo22 = null;
            OpenOverlay(FieldOverlay.JogosBairro);
            return true;
        }

        private void DesenharJogosBairro()
        {
            CostaJogosDeBairro.Vista vista = session.Online ? session.JogoDoBairro :
                sinucaSolo22?.Para(0, sinucaTempo22, L("Practice", "Treino"));
            bool mesaLivre = !session.Online && sinucaSolo22?.MesaLivre == true;
            DrawServiceFrame(vista == null ? L("WATERFRONT BAR", "BOTECO DA ORLA") : CostaJogosDeBairro.Nome(vista.jogo), 398);
            if (vista == null)
            {
                GUI.Label(new Rect(22, 56, 570, 26), session.Online
                    ? L("Choose the same table as your friend.", "Escolha a mesma mesa que seu amigo.")
                    : PodeIniciarSinucaSolo22
                        ? L("Solo practice · no entry fee or cash prize.", "Treino solo · sem aposta ou prêmio em dinheiro.")
                        : L("Available solo in Free Roam with no active activity.", "Disponível sozinho no Modo Livre, sem atividade em andamento."));
                if (PodeIniciarSinucaSolo22)
                {
                    if (CostaUi.Button(new Rect(23, 102, 220, 42), L("Practice pool", "Treinar sinuca"), serviceButton))
                        IniciarSinucaSolo22();
                    if (CostaUi.Button(new Rect(252, 102, 285, 42), L("Open table · No timer", "Mesa livre · Sem cronômetro"), serviceButton))
                        IniciarSinucaSolo22(mesaLivre: true);
                }
                if (session.Online)
                    for (int i = 0; i < 3; i++)
                        if (CostaUi.Button(new Rect(23 + i * 187, 102, 170, 42), CostaJogosDeBairro.Nome((Jogo)i), serviceButton)
                            && Time.unscaledTime >= proximoPedidoDaMesa)
                        {
                            proximoPedidoDaMesa = Time.unscaledTime + .5f;
                            session.Request("bairro_entrar", i);
                        }
                EndServiceFrame();
                return;
            }
            if (mesaAnterior != vista.id)
            {
                mesaAnterior = vista.id;
                anguloTacada = ladoDomino = 0;
                potenciaTacada = 2;
            }
            if (mesaLivre)
                GUI.Label(new Rect(22, 54, 570, 25),
                    L($"Open table · {sinucaSolo22.TacadasLivres} shots", $"Mesa livre · {sinucaSolo22.TacadasLivres} tacadas"));
            else GUI.Label(new Rect(22, 54, 570, 25), $"{Mathf.CeilToInt(vista.tempo)} s  ·  " +
                (vista.estado == Estado.Espera ? L("Waiting for your friend", "Aguardando seu amigo") : vista.adversario ?? L("Opponent left", "Adversário saiu")));
            if (vista.estado == Estado.Resultado)
            {
                string resultado = vista.vencedor < 0 ? L("Draw", "Empate") : vista.vencedor == vista.lado
                    ? L("You won", "Você venceu") : L("Your opponent won", "Seu adversário venceu");
                GUI.Label(new Rect(22, 92, 570, 24), mesaLivre ? L("Table cleared!", "Mesa limpa!") :
                    $"{resultado}  ·  {vista.a} × {vista.b}");
                if (sinucaSolo22 != null && !session.Online)
                {
                    if (CostaUi.Button(new Rect(22, 134, 240, 42), L("Play again", "Jogar novamente"), serviceButton))
                        IniciarSinucaSolo22(mesaLivre);
                    GUI.Label(new Rect(22, 182, 570, 24), mesaLivre ? L("No opponent or timer", "Sem adversário nem cronômetro") :
                        L("Practice against the house", "Treino contra a casa"));
                    EndServiceFrame();
                    return;
                }
                bool habilitado = GUI.enabled;
                GUI.enabled = habilitado && !vista.votou && !string.IsNullOrEmpty(vista.adversario);
                if (CostaUi.Button(new Rect(22, 134, 240, 42), L("Request rematch", "Pedir revanche"), serviceButton))
                    session.Request("bairro_revanche", vista.id);
                GUI.enabled = habilitado;
                GUI.Label(new Rect(22, 182, 570, 24), $"{L("Rematch votes", "Votos para revanche")} · {vista.votos}/2");
            }
            else if (vista.estado == Estado.Jogando)
            {
                switch (vista.jogo)
                {
                    case Jogo.Sinuca: DesenharSinuca(vista); break;
                    case Jogo.Domino: DesenharDomino(vista); break;
                    case Jogo.Fliperama: DesenharFliperama(vista); break;
                }
            }
            EndServiceFrame();
        }

        private void DesenharSinuca(CostaJogosDeBairro.Vista vista)
        {
            if (vista.bolas?.Length != 7)
                return;
            Rect mesa = new(93, 110, 430, 194);
            Color anterior = GUI.color;
            GUI.color = new Color(.29f,.18f,.13f);
            GUI.DrawTexture(new Rect(mesa.x - 8, mesa.y - 8, mesa.width + 16, mesa.height + 16), Texture2D.whiteTexture);
            GUI.color = new Color(.15f,.43f,.33f);
            GUI.DrawTexture(mesa, Texture2D.whiteTexture);
            GUI.color = anterior;
            for (int i = -1; i <= 1; i++)
            {
                MostrarBola(new Vector2(mesa.center.x + i * 211f, mesa.y + 2), new Color(.045f,.10f,.07f), 21f);
                MostrarBola(new Vector2(mesa.center.x + i * 211f, mesa.yMax - 2), new Color(.045f,.10f,.07f), 21f);
            }
            for (int i = 0; i < vista.bolas.Length; i++)
                if ((vista.fora & (1 << i)) == 0)
                    MostrarBola(Ponto(vista.bolas[i]), i == 0 ? Color.white : Color.Lerp(new Color(.92f,.66f,.22f),
                        new Color(.71f,.29f,.30f), i / 7f), 21f);
            bool mesaLivre = !session.Online && sinucaSolo22?.MesaLivre == true;
            GUI.Label(new Rect(22, 80, 560, 22), mesaLivre ? L($"Pocketed: {vista.a}/6", $"Encaçapadas: {vista.a}/6") :
                $"{vista.a} × {vista.b}  ·  " +
                (vista.vez == vista.lado ? L("Your turn", "Sua vez") : L("Waiting for opponent", "Vez do adversário")));
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && vista.vez == vista.lado && !vista.bolando;
            if (GUI.enabled && Event.current.type == EventType.Repaint)
            {
                Vector2 branca = Ponto(vista.bolas[0]);
                Matrix4x4 matriz = GUI.matrix;
                GUIUtility.RotateAroundPivot(anguloTacada * 5, branca);
                GUI.DrawTexture(new Rect(branca.x + 9, branca.y - 1, 37, 2), Texture2D.whiteTexture);
                GUI.matrix = matriz;
            }
            if (CostaUi.Button(new Rect(35, 327, 80, 38), "◀", serviceButton)) anguloTacada = (anguloTacada + 70) % 72;
            if (CostaUi.Button(new Rect(123, 327, 80, 38), "▶", serviceButton)) anguloTacada = (anguloTacada + 2) % 72;
            if (CostaUi.Button(new Rect(211, 327, 160, 38), $"{L("Power", "Força")} {potenciaTacada}/4", serviceButton))
                potenciaTacada = potenciaTacada % 4 + 1;
            if (CostaUi.Button(new Rect(378, 327, 200, 38), L("Shoot", "Dar tacada"), serviceButton))
            {
                if (!session.Online && sinucaSolo22 != null)
                    sinucaSolo22.Jogar(0, anguloTacada, potenciaTacada, sinucaTempo22);
                else
                    session.EnviarJogada(vista, anguloTacada, potenciaTacada);
            }
            GUI.enabled = habilitado;
            if (mesaLivre && CostaUi.Button(new Rect(380, 368, 198, 28), L("Reset rack", "Remontar mesa"), serviceButton))
                IniciarSinucaSolo22(mesaLivre: true);
            Vector2 Ponto(Vector2 p) => mesa.center + p * 215f;
        }

        private static void MostrarBola(Vector2 ponto, Color cor, float tamanho)
        {
            Color anterior = GUI.color;
            GUI.color = cor;
            GUI.Label(new Rect(ponto.x - tamanho * .42f, ponto.y - tamanho * .49f, tamanho, tamanho), "●");
            GUI.color = anterior;
        }

        private void DesenharDomino(CostaJogosDeBairro.Vista vista)
        {
            GUI.Label(new Rect(22, 90, 560, 24), L($"Open ends · {vista.esquerda} / {vista.direita}",
                $"Pontas abertas · {vista.esquerda} / {vista.direita}"));
            GUI.Label(new Rect(22, 117, 560, 24),
                L($"Opponent's tiles {vista.rival} · Draw pile {vista.monte}", $"Peças do adversário {vista.rival} · Monte {vista.monte}"));
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && vista.vez == vista.lado;
            if (CostaUi.Button(new Rect(22, 152, 260, 38), ladoDomino == 0 ? L("Playing on left", "Jogando à esquerda")
                : L("Playing on right", "Jogando à direita"), serviceButton))
                ladoDomino ^= 1;
            if (CostaUi.Button(new Rect(295, 152, 280, 38), vista.monte > 0 ? L("Draw if blocked", "Comprar se travado")
                : L("Pass if blocked", "Passar se travado"), serviceButton))
                session.EnviarJogada(vista, -1, ladoDomino);
            if (vista.mao != null)
                for (int i = 0; i < vista.mao.Length; i++)
                {
                    int peca = vista.mao[i];
                    if (CostaUi.Button(new Rect(24 + i % 8 * 70, 211 + i / 8 * 38, 64, 34),
                        $"{peca / 7} | {peca % 7}", serviceButton))
                        session.EnviarJogada(vista, peca, ladoDomino);
                }
            GUI.enabled = habilitado;
        }

        private void DesenharFliperama(CostaJogosDeBairro.Vista vista)
        {
            GUI.Label(new Rect(22, 84, 560, 23), $"{vista.a} × {vista.b}  ·  " + L("Hit the lit target", "Acerte o alvo aceso"));
            Color anterior = GUI.backgroundColor;
            for (int i = 0; i < 9; i++)
            {
                GUI.backgroundColor = vista.alvo == i ? new Color(.38f,.9f,.57f) : anterior;
                if (CostaUi.Button(new Rect(155 + i % 3 * 101, 124 + i / 3 * 63, 92, 55),
                    vista.alvo == i ? "●" : "·", serviceButton, focusId: 0x62000000 + i))
                    session.EnviarJogada(vista, i, vista.alvoId);
            }
            GUI.backgroundColor = anterior;
        }
    }
}
