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
            Vector3 arcade=baseDoBar+new Vector3(-3.55f,0f,1.98f);
            harbor.Box("Fliperama do boteco", arcade+Vector3.up*.89f, new Vector3(.68f,1.77f,.73f),
                new Color(.39f,.19f,.58f));
            if(!harbor.MontarNaRua("CidadeBar", "Fichas", arcade+Vector3.up*.005f,
                HarborBlockout.Mint, escala: new Vector3(.68f / .75f, 1.77f / 1.9f, .73f / .72f)))
            {
                // Fallback desenhado no gabinete existente, sem novo collider
                // ou GameObject por detalhe. Painel e mostrador legíveis.
                Color moldura=new(.065f,.09f,.12f), vidro=new(.10f,.30f,.30f);
                harbor.BatchDecoration(arcade+new Vector3(0,1.36f,-.372f),new(.57f,.47f,.020f),moldura);
                harbor.BatchDecoration(arcade+new Vector3(0,1.36f,-.385f),new(.46f,.32f,.014f),vidro);
                harbor.BatchDecoration(arcade+new Vector3(0,.98f,-.384f),new(.58f,.20f,.028f),moldura);
                for(int i=0;i<3;i++)
                    harbor.BatchDecoration(arcade+new Vector3(.02f+i*.10f,.99f,-.405f),new(.055f,.055f,.012f),
                        i==1?new Color(.96f,.69f,.23f):HarborBlockout.Mint);
                harbor.BatchDecoration(arcade+new Vector3(-.18f,.985f,-.403f),new(.095f,.095f,.014f),new Color(.77f,.25f,.28f));
                harbor.BatchDecoration(arcade+new Vector3(0,.44f,-.372f),new(.33f,.34f,.016f),moldura);
                harbor.BatchDecoration(arcade+new Vector3(0,.51f,-.385f),new(.09f,.026f,.012f),new Color(.64f,.65f,.65f),HarborBlockout.Finish.Metal);
            }
            // A placa vale para os dois modelos: pequena, acima do gabinete.
            harbor.BatchDecoration(arcade+new Vector3(0,1.88f,-.31f),new(.67f,.19f,.10f),new Color(.10f,.20f,.24f));
            harbor.Sign("30s · FLIPERAMA",arcade+new Vector3(0,1.88f,-.367f),.073f,HarborBlockout.Mint);
        }

        private bool UsarBoteco()
        {
            if (car != null || !CostaSede.Perto(player.transform.position, CostaSede.Boteco) || session.UsesChaosRounds)
                return false;
            LimparMesaSolo22();
            OpenOverlay(FieldOverlay.JogosBairro);
            return true;
        }

        private void DesenharJogosBairro()
        {
            CostaJogosDeBairro.Vista vista = session.Online ? session.JogoDoBairro :
                sinucaSolo22?.ParaSolo(sinucaTempo22, L("Practice", "Treino"));
            bool mesaLivre = !session.Online && sinucaSolo22?.MesaLivre == true;
            bool dominoSolo = !session.Online && sinucaSolo22?.Tipo == Jogo.Domino;
            bool arcadeSolo = !session.Online && sinucaSolo22?.Tipo == Jogo.Fliperama;
            DrawServiceFrame(vista == null ? L("WATERFRONT BAR", "BOTECO DA ORLA") : CostaJogosDeBairro.Nome(vista.jogo), 398);
            // Voltar é executado no próprio DrawServiceFrame.
            if(overlay!=FieldOverlay.JogosBairro){EndServiceFrame();return;}
            if(!session.Online && vista!=null && !PodeIniciarSinucaSolo22)
            {
                LimparMesaSolo22();
                EndServiceFrame();
                return;
            }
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
                    if (CostaUi.Button(new Rect(23, 153, 220, 42), L("Solo dominoes", "Dominó solo"), serviceButton))
                        IniciarDominoSolo22();
                    if(CostaUi.Button(new Rect(252,153,285,42),L("Arcade · 30s challenge","Fliperama · Desafio de 30s"),serviceButton))
                        IniciarArcadeSolo22();
                    if (CostaUi.Button(new Rect(23, 214, 248, 42), L("Pool · 3-round series", "Sinuca · Série de 3"), serviceButton))
                        IniciarSerieDoBoteco(false);
                    if (CostaUi.Button(new Rect(285, 214, 248, 42), L("Dominoes · 3-round series", "Dominó · Série de 3"), serviceButton))
                        IniciarSerieDoBoteco(true);
                    GUI.Label(new Rect(23, 265, 540, 24),L("Three games against the house. No wagers.", "Três partidas contra a casa. Sem apostas."));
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
            bool serie = !session.Online && serieDoBoteco.Ativa;
            if (serie && vista.estado==Estado.Jogando)
                GUI.Label(new Rect(340,54,255,25),$"{L("Round","Rodada")} {serieDoBoteco.RodadaAtual}/{CostaSerieDeMesa.Total} · {serieDoBoteco.Vitorias} × {serieDoBoteco.Derrotas}");
            if (vista.estado == Estado.Resultado)
            {
                string resultado = vista.vencedor < 0 ? L("Draw", "Empate") : vista.vencedor == vista.lado
                    ? L("You won", "Você venceu") : L("Your opponent won", "Seu adversário venceu");
                GUI.Label(new Rect(22, 92, 570, 24), mesaLivre ? L("Table cleared!", "Mesa limpa!") :
                    arcadeSolo ? L($"Score {arcadeDoBoteco.Acertos} · Best combo {arcadeDoBoteco.MelhorCombo}",
                        $"Pontos {arcadeDoBoteco.Acertos} · Maior combo {arcadeDoBoteco.MelhorCombo}") :
                    dominoSolo ? resultado : $"{resultado}  ·  {vista.a} × {vista.b}");
                if (sinucaSolo22 != null && !session.Online)
                {
                    if (serie)
                    {
                        bool habilitadoSerie=GUI.enabled;
                        GUI.enabled=habilitadoSerie && !serieDoBoteco.AguardandoResultado;
                        string acao=serieDoBoteco.Concluida ? L("Back to tables","Voltar às mesas") : L("Next round","Próxima partida");
                        if (CostaUi.Button(new Rect(22,134,240,42),acao,serviceButton))
                        {
                            if(serieDoBoteco.Concluida){sinucaSolo22=null;serieDoBoteco=default;}
                            else if(dominoSolo)IniciarDominoSolo22(continuarSerie:true);
                            else IniciarSinucaSolo22(continuarSerie:true);
                        }
                        GUI.enabled=habilitadoSerie;
                        if(serieDoBoteco.Ativa)
                        {
                            GUI.Label(new Rect(22,182,570,24),PlacarDaSerieDoBoteco());
                            if(serieDoBoteco.Concluida)
                                GUI.Label(new Rect(22,212,570,26),serieDoBoteco.Resultado switch
                                {
                                    0=>L("Series won!","Você venceu a série!"),
                                    1=>L("House wins the series.","A casa venceu a série."),
                                    _=>L("Series tied.","Série empatada.")
                                });
                        }
                        EndServiceFrame();
                        return;
                    }
                    if (CostaUi.Button(new Rect(22, 134, 240, 42), L("Play again", "Jogar novamente"), serviceButton))
                    {
                        if (dominoSolo) IniciarDominoSolo22();
                        else if(arcadeSolo)IniciarArcadeSolo22();
                        else IniciarSinucaSolo22(mesaLivre);
                    }
                    GUI.Label(new Rect(22, 182, 570, 24), mesaLivre ? L("No opponent or timer", "Sem adversário nem cronômetro") :
                        arcadeSolo ? L($"Visit record: {recordeArcadeDoBoteco} · {arcadeDoBoteco.Tentativas} attempts",
                            $"Recorde da visita: {recordeArcadeDoBoteco} · {arcadeDoBoteco.Tentativas} tentativas") :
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
            string placarDaMesa = mesaLivre ? L($"Pocketed: {vista.a}/6", $"Encaçapadas: {vista.a}/6") : $"{vista.a} × {vista.b}";
            string momentoDaMesa = vista.bolando ? L("Wait for the balls to stop", "Aguarde as bolas pararem") :
                mesaLivre ? "" : vista.vez == vista.lado ? L("Your turn", "Sua vez") : L("Opponent's turn", "Vez do adversário");
            if (momentoDaMesa.Length > 0) placarDaMesa += "  ·  " + momentoDaMesa;
            GUI.Label(new Rect(22, 80, 560, 22), placarDaMesa);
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
                if (session.Online)
                    session.EnviarJogada(vista, anguloTacada, potenciaTacada);
                else if (sinucaSolo22 != null && PodeIniciarSinucaSolo22)
                    sinucaSolo22.Jogar(0, anguloTacada, potenciaTacada, sinucaTempo22);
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
            string pontas = vista.esquerda<0
                ? L("Choose the first tile","Escolha a primeira peça")
                : L($"Open ends · {vista.esquerda} / {vista.direita}",$"Pontas abertas · {vista.esquerda} / {vista.direita}");
            GUI.Label(new Rect(22,90,360,24),pontas);
            GUI.Label(new Rect(385,90,205,24),vista.vez==vista.lado?L("Your turn","Sua vez"):L("Other player's turn","Vez do adversário"));
            GUI.Label(new Rect(22,117,560,24),
                L($"Opponent's tiles {vista.rival} · Draw pile {vista.monte}", $"Peças do adversário {vista.rival} · Monte {vista.monte}"));
            bool habilitado=GUI.enabled, suaVez=habilitado && vista.vez==vista.lado && vista.mao!=null;
            bool temJogada=CostaGuiaDeDomino.TemJogada(vista.mao,vista.esquerda,vista.direita);
            GUI.enabled=suaVez && temJogada;
            if(CostaUi.Button(new Rect(22,152,260,38),ladoDomino==0?L("Prefer left end","Preferir esquerda"):L("Prefer right end","Preferir direita"),serviceButton) && suaVez && temJogada)
                ladoDomino^=1;
            GUI.enabled=suaVez && !temJogada;
            if(CostaUi.Button(new Rect(295,152,280,38),vista.monte>0?L("Draw tile","Comprar peça"):L("Pass turn","Passar a vez"),serviceButton) && suaVez && !temJogada)
                EnviarJogadaDeDomino(vista,-1);
            Color anterior=GUI.color;
            if(vista.mao!=null)
                for(int i=0;i<vista.mao.Length;i++)
                {
                    int peca=vista.mao[i], lados=CostaGuiaDeDomino.Pontas(peca,vista.esquerda,vista.direita);
                    int ponta=CostaGuiaDeDomino.PontaDaJogada(lados,ladoDomino);
                    GUI.enabled=suaVez && ponta>=0;
                    string indicacao=lados==3?"↔":lados==1?"←":lados==2?"→":"";
                    Rect controle=new(24+i%8*70,211+i/8*38,64,34);
                    // Hitbox e navegação seguem a UI nativa; pintas desenhadas
                    // no mesmo botão, sem texturas ou objetos de cena novos.
                    bool clicou=CostaUi.Button(controle,"",serviceButton,focusId:0x62010000+peca);
                    if(Event.current.type==EventType.Repaint)
                        DesenharPecaDeDomino(controle,peca,indicacao,GUI.enabled);
                    if(clicou && suaVez && ponta>=0)
                    {
                        ladoDomino=ponta;
                        EnviarJogadaDeDomino(vista,peca);
                    }
                }
            GUI.color=anterior;
            GUI.enabled=habilitado;
            if(vista.ultimaPeca>=0)
                GUI.Label(new Rect(22,326,560,24),L($"Last tile · {vista.ultimaPeca/7} | {vista.ultimaPeca%7}",
                    $"Última peça · {vista.ultimaPeca/7} | {vista.ultimaPeca%7}"));
            GUI.Label(new Rect(22,353,560,24),L("Arrows show valid ends. One valid end: automatic.",
                "Setas indicam pontas válidas. Uma única ponta: encaixe automático."));
        }

        private void DesenharPecaDeDomino(Rect controle,int peca,string lado,bool jogavel)
        {
            if(peca<0||peca>48||peca/7>peca%7)return;
            Color anterior=GUI.color;
            GUI.color=Color.white;
            Rect ficha=new(controle.x+4,controle.y+4,43,26);
            Color marfim=jogavel?new Color(.96f,.91f,.76f):new Color(.56f,.55f,.51f);
            if(CostaTvSettings.ContrasteNaTv)marfim=jogavel?Color.white:new Color(.65f,.65f,.65f);
            Color tinta=new(.045f,.068f,.073f);
            GUI.DrawTexture(ficha,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,marfim,0,3f);
            GUI.DrawTexture(new Rect(ficha.center.x-.5f,ficha.y+3,1,20),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,tinta,0,0);
            Pintas(peca/7,ficha.x+5);
            Pintas(peca%7,ficha.center.x+4);
            GUI.color=anterior;
            GUI.Label(new Rect(controle.x+47,controle.y,16,controle.height),lado,serviceButton);

            void Pintas(int valor,float x)
            {
                int mascara=CostaGuiaDeDomino.Pintas(valor);
                for(int i=0;i<9;i++)
                {
                    if((mascara&(1<<i))==0)continue;
                    Rect ponto=new(x+i%3*5f,ficha.y+6+i/3*5.5f,3.8f,3.8f);
                    GUI.DrawTexture(ponto,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,tinta,0,1.9f);
                }
            }
        }

        private void EnviarJogadaDeDomino(CostaJogosDeBairro.Vista vista, int peca)
        {
            if (session.Online)
                session.EnviarJogada(vista, peca, ladoDomino);
            else if (overlay == FieldOverlay.JogosBairro && PodeIniciarSinucaSolo22 && sinucaSolo22?.Tipo == Jogo.Domino)
            {
                sinucaSolo22.Jogar(0, peca, ladoDomino, sinucaTempo22);
                botSinucaApos22 = sinucaTempo22 + .55f;
            }
        }

        private void DesenharFliperama(CostaJogosDeBairro.Vista vista)
        {
            bool solo=!session.Online && sinucaSolo22?.Tipo==Jogo.Fliperama;
            GUI.Label(new Rect(22,84,560,23),solo?
                L($"Points {vista.a} · Hit the lit target", $"Pontos {vista.a} · Acerte o alvo aceso") :
                $"{vista.a} × {vista.b}  ·  "+L("Hit the lit target", "Acerte o alvo aceso"));
            bool habilitado=GUI.enabled;
            var estado = solo ? arcadeDoBoteco.Estado(vista.alvoId) : CostaArcadeTreino.EstadoAlvo.Pronto;
            if(solo)GUI.enabled=habilitado && sinucaSolo22.ArcadeSoloPodeTocar;
            for(int i=0;i<9;i++)
            {
                bool alvo=vista.alvo==i;
                Rect celula=new(155+i%3*101,124+i/3*63,92,55);
                bool clicou=CostaUi.Button(celula,"",serviceButton,focusId:0x62000000+i);
                if(Event.current.type==EventType.Repaint)
                {
                    // Superfície de serviço não usa backgroundColor: marca
                    // explícita preserva leitura no mobile/TV e foco externo.
                    Color anterior=GUI.color;
                    GUI.color=Color.white;
                    if(alvo)
                    {
                        Color cor=estado switch
                        {
                            CostaArcadeTreino.EstadoAlvo.Acerto=>new Color(.12f,.44f,.31f),
                            CostaArcadeTreino.EstadoAlvo.Erro=>new Color(.47f,.21f,.17f),
                            _=>new Color(.12f,.48f,.40f)
                        };
                        if(CostaTvSettings.ContrasteNaTv)cor=new Color(.16f,.16f,.16f);
                        Rect miolo=new(celula.x+10,celula.y+7,celula.width-20,celula.height-14);
                        GUI.DrawTexture(miolo,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,cor,0,5f);
                        GUI.Label(miolo,estado==CostaArcadeTreino.EstadoAlvo.Acerto?"✓":
                            estado==CostaArcadeTreino.EstadoAlvo.Erro?"×":"◎",serviceButton);
                    }
                    else GUI.Label(celula,"·",serviceButton);
                    GUI.color=anterior;
                }
                if(clicou)
                {
                    if(solo)TocarArcadeDoBoteco(i,vista.alvoId);
                    else if(session.Online)session.EnviarJogada(vista,i,vista.alvoId);
                }
            }
            GUI.enabled=habilitado;
            if(solo)
            {
                GUI.Label(new Rect(22,326,560,24),
                    L($"Combo {arcadeDoBoteco.Combo} · Best {arcadeDoBoteco.MelhorCombo} · Visit record {recordeArcadeDoBoteco}",
                        $"Combo {arcadeDoBoteco.Combo} · Melhor {arcadeDoBoteco.MelhorCombo} · Recorde da visita {recordeArcadeDoBoteco}"));
                GUI.Label(new Rect(22,353,560,24),estado switch
                {
                    CostaArcadeTreino.EstadoAlvo.Acerto=>L("Hit! Wait for the next target.","Acertou! Aguarde o próximo alvo."),
                    CostaArcadeTreino.EstadoAlvo.Erro=>L("Missed. Try the next target.","Errou. Tente o próximo alvo."),
                    _=>L("One attempt per target.","Uma tentativa por alvo.")
                });
            }
        }

    }
}
