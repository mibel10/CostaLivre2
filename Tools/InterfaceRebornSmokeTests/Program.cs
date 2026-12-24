using System.Globalization;
using System.Runtime.Loader;
using CostaLivre;
using UnityEngine;
using UnityEngine.InputSystem;
using Plataforma = CostaLivre.CostaHudLayout.Plataforma;
using PaginaDiario = CostaLivre.CostaInterfaceNativa.PaginaDiario;
using ConfirmacaoDaDupla = CostaLivre.CostaInterfaceNativa.ConfirmacaoDaDupla;

// CostaHudLayout.Atual é calculado uma vez por processo. Cada contexto inicia uma
// cópia limpa das classes do jogo, sem ganchos de teste no código de produção.
foreach (string perfil in new[] { "Xbox", "Android", "Padrao" })
{
    var contexto = new AssemblyLoadContext(perfil, isCollectible: true);
    var assembly = contexto.LoadFromAssemblyPath(typeof(Jornada).Assembly.Location);
    assembly.GetType(nameof(Jornada)).GetMethod(nameof(Jornada.Testar)).Invoke(null, new object[] { perfil });
    contexto.Unload();
}

static class Jornada
{
    static int total;
    static readonly Rect A = new(10,10,120,40), B = new(390,350,120,40), Regua = new(8,75,220,40);
    static float valor = .5f;
    static readonly GUIStyle estilo = new() { fontSize = 15 };
    static void Ver(bool ok, string caso)
    {
        if (!ok) throw new Exception(caso);
        total++;
    }

    public static void Testar(string perfil)
    {
        Windows.System.Profile.AnalyticsInfo.VersionInfo.DeviceFamily = "Windows." + perfil;
        Application.platform = perfil == "Android" ? RuntimePlatform.Android : RuntimePlatform.Desktop;
        Ver(CostaHudLayout.Atual.ToString()==perfil,"perfil");
        Areas();
        ConfortoVisual();
        RotulosDaMochila();
        SaldoDaPartida();
        DicasDeConducao();
        TextoDoDeposito();
        if (perfil == "Android") { Icones(); CameraEPedaisMobile(); DonoDoToqueEmJogo(); RecorteAntesDaLeitura(); Toque(); ToqueNoMapa(); }
        else if (perfil == "Xbox") { Controle(); FocoDaTvEmBotoesDesiguais(); }
        else Desktop();
        if (perfil!="Android") MochilaDesktopOuTv(perfil=="Xbox");
        if (perfil=="Xbox") ReconectarDupla();
        Simultaneos();
        ControleNoMapa();
        DiarioDaCampanha(perfil);
        SaidaDaDupla(perfil);
        OficinaNoRecorte(perfil);
        Console.WriteLine($"{perfil}: {total} verificações de lógica, sem renderizar");
    }

    static void ConfortoVisual()
    {
        var dados = CostaPreferencias.Dados;
        Ver(!CostaTvSettings.ConfortoVisual && !CostaTvSettings.MovimentoReduzido(false) &&
            CostaTvSettings.MovimentoReduzido(true), "conforto opt-in e redução individual respeitada");
        CostaTvSettings.AlternarClaroes();
        CostaTvSettings.AlternarConforto();
        Ver(CostaTvSettings.ReduzirClaroes && CostaTvSettings.MovimentoReduzido(false) &&
            dados["CostaReduzirClaroes"] == 1 && dados["CostaConfortoVisual"] == 1,
            "perfil aplica sem escrever opções individuais");
        CostaTvSettings.AlternarConforto();
        Ver(CostaTvSettings.ReduzirClaroes && !CostaTvSettings.MovimentoReduzido(false),
            "desligar perfil restaura claroes reduzidos configurados");
        CostaTvSettings.AlternarClaroes();
        CostaTvSettings.AlternarConforto();
        Ver(CostaTvSettings.ReduzirClaroes && dados["CostaReduzirClaroes"] == 0,
            "claroes reduzidos por efeito do perfil, não por alteração de preferência");
        CostaTvSettings.AlternarConforto();
        Ver(!CostaTvSettings.ReduzirClaroes && !CostaTvSettings.ConfortoVisual,
            "restaurar ajuste individual original");
        for (int i = 0; i < 4; i++)
        {
            Ver(Mathf.RoundToInt(16f * CostaTvSettings.EscalaLegendas) is >= 16 and <= 26,
                "prévia de tamanho cabe na faixa de 29 unidades");
            CostaTvSettings.MudarLegendas(1);
        }
        CostaTvSettings.MudarLegendas(-3);
    }

    static void OficinaNoRecorte(string perfil)
    {
        bool tv = perfil == "Xbox", mobile = perfil == "Android";
        float h = CostaInterfaceNativa.AlturaDaOficina;
        foreach (var (largura, altura) in new[] { (320, 530), (569, 290), (1024, 576),
            (1250, 680), (1920, 1005), (2530, 1060) })
        foreach (float zoom in new[] { .8f, 1f, 1.3f })
        {
            var oficina = new CostaInterfaceNativa.Painel(largura, altura, h, mobile, tv, false, zoom);
            Ver(oficina.Escala > 0 && oficina.X >= 0 && oficina.Y >= 0 &&
                oficina.X + CostaInterfaceNativa.Painel.Largura * oficina.Escala <= largura &&
                oficina.Y + (h + oficina.Rodape) * oficina.Escala <= altura,
                "oficina inteira cabe na área segura, inclusive as opções inferiores e o rodapé");
        }
    }

    static void SaidaDaDupla(string perfil)
    {
        bool tv = perfil=="Xbox", android = perfil=="Android";
        CostaText.Language(true);
        Ver(ConfirmacaoDaDupla.Acao(false)=="Tela dividida (2 jogadores)" &&
            ConfirmacaoDaDupla.Acao(true)=="Encerrar tela dividida" &&
            ConfirmacaoDaDupla.Cancelar=="Continuar em dupla" &&
            ConfirmacaoDaDupla.Confirmar=="Encerrar 2P" && ConfirmacaoDaDupla.Pergunta.EndsWith("?"),
            "ações PT distinguem entrar, manter e encerrar o 2P");
        CostaText.Language(false);
        Ver(ConfirmacaoDaDupla.Acao(false)=="Split screen (2 players)" &&
            ConfirmacaoDaDupla.Acao(true)=="End split screen" &&
            ConfirmacaoDaDupla.Cancelar=="Keep playing together" &&
            ConfirmacaoDaDupla.Aviso.Contains("Player 1 keeps playing."),"EN explica o que acontece com P1");
        CostaText.Language(true);
        foreach (var (w,h) in new[]{(640,360),(1280,720),(1920,1080),(800,600),(540,960),(2560,1080)})
        foreach (int margem in new[]{0,2,4})
        foreach (Rect recorte in new[]{new Rect(0,0,w,h),new Rect(w*.17f,h*.08f,w*.67f,h*.84f)})
        {
            Rect seguro=CostaHudLayout.AreaUtil(CostaHudLayout.Atual,recorte,w,h,margem);
            bool compacto=android || seguro.width<seguro.height*1.5f;
            float escala=compacto ? Mathf.Min(seguro.width/650f,seguro.height/(android?558f:482f),3f)
                : Mathf.Min(seguro.width/1010f,seguro.height/570f,2.25f);
            float largura=seguro.width/escala, altura=seguro.height/escala;
            var card=new ConfirmacaoDaDupla(largura,altura,tv);
            float fim=tv?altura-39f:altura;
            Ver(card.X>=12 && card.Y>=12 && card.X+ConfirmacaoDaDupla.Largura<=largura-12 &&
                card.Y+ConfirmacaoDaDupla.Altura<=fim-12,"confirmação não invade bordas nem rodapé da TV");
            Ver(2*ConfirmacaoDaDupla.LarguraBotao+2*ConfirmacaoDaDupla.Margem+ConfirmacaoDaDupla.Intervalo
                <= ConfirmacaoDaDupla.Largura && ConfirmacaoDaDupla.Linha+ConfirmacaoDaDupla.AlturaBotao
                <= ConfirmacaoDaDupla.Altura-16,"alvos de manter e encerrar separados e inteiros");
        }

        var pad=tv?new Gamepad{deviceId=865}:null;
        var key=!tv&&!android?new Keyboard():null;
        Keyboard.current=key;
        Gamepad.current=CostaUi.PreferredPad=pad;
        Event.current.type=EventType.Repaint;
        var antiga=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        GUI.enabled=true;
        Screen.width=1280; Screen.height=720; Screen.safeArea=new(0,0,1280,720);
        Rect manter=new(170,240,ConfirmacaoDaDupla.LarguraBotao,ConfirmacaoDaDupla.AlturaBotao);
        Rect encerrar=new(manter.xMax+ConfirmacaoDaDupla.Intervalo,manter.y,manter.width,manter.height);
        bool aberto=true;
        int quadroDeAbertura=Time.frameCount+1, encerramentos=0, cancelamentos=0;
        void QuadroDeConfirmacao(bool confirma=false,bool navega=false,bool ativa=true,bool acao=true,params Finger[] dedos)
        {
            ++Time.frameCount;
            Time.unscaledTime+=.25f;
            Dedos(dedos);
            if (pad!=null)
            {
                pad.buttonSouth.wasPressedThisFrame=confirma;
                pad.dpad.value=navega?new Vector2(1,0):Vector2.zero;
            }
            if (key!=null)
            {
                key.enterKey.wasPressedThisFrame=confirma;
                key.tabKey.wasPressedThisFrame=navega;
            }
            CostaUi.Update(false,true,scope:868,permitirTeclado:true,lembrarFoco:false);
            var estado=ConfirmacaoDaDupla.Avaliar(ativa,acao,quadroDeAbertura,Time.frameCount);
            if (estado==ConfirmacaoDaDupla.Estado.Invalidada) { aberto=false; return; }
            GUI.enabled=estado==ConfirmacaoDaDupla.Estado.Pronta;
            if (CostaUi.Button(manter,ConfirmacaoDaDupla.Cancelar,estilo,focusId:7863))
            { aberto=false; cancelamentos++; }
            else if (CostaUi.Button(encerrar,ConfirmacaoDaDupla.Confirmar,estilo,focusId:7864))
            { aberto=false; encerramentos++; }
            GUI.enabled=true;
        }
        if (android)
        {
            QuadroDeConfirmacao(dedos:Novo(71,encerrar.center.x,encerrar.center.y,fim:true));
            Ver(aberto && encerramentos==0,"toque de abertura não pode encerrar");
            QuadroDeConfirmacao(dedos:Novo(72,manter.center.x,manter.center.y,fim:true));
            Ver(!aberto && cancelamentos==1 && encerramentos==0,"manter dupla no touch");
        }
        else
        {
            QuadroDeConfirmacao(confirma:true,navega:key!=null);
            Ver(aberto && encerramentos==0 && cancelamentos==0,"A/Enter de abertura não fecha nem encerra");
            QuadroDeConfirmacao();
            QuadroDeConfirmacao();
            QuadroDeConfirmacao(confirma:true);
            Ver(!aberto && cancelamentos==1 && encerramentos==0,"primeira confirmação focada mantém a dupla");
        }

        aberto=true;
        QuadroDeConfirmacao(confirma:true,ativa:false);
        Ver(!aberto && encerramentos==0,"reconexão já encerrada não pode abrir outro P2");
        aberto=true;
        QuadroDeConfirmacao(confirma:true,acao:false);
        Ver(!aberto && encerramentos==0,"sem ação disponível retorna à pausa sem callbacks");
        aberto=true;
        QuadroDeConfirmacao();
        if (android)
            QuadroDeConfirmacao(dedos:Novo(73,encerrar.center.x,encerrar.center.y,fim:true));
        else
        {
            QuadroDeConfirmacao(navega:true);
            QuadroDeConfirmacao();
            QuadroDeConfirmacao(confirma:true);
        }
        Ver(!aberto && encerramentos==1,"confirmar deliberadamente encerra a dupla");
        CostaUi.PreferredPad=null;
        GUI.matrix=antiga;
        Dedos();
    }

    static void DiarioDaCampanha(string perfil)
    {
        var elenco = new CostaInterfaceNativa.Diario();
        elenco.Abrir(PaginaDiario.Contatos);
        int escopoContatos = elenco.Escopo(false);
        elenco.Abrir(PaginaDiario.Elenco);
        Ver(elenco.TemVolta(false) && elenco.Escopo(false) != escopoContatos &&
            !elenco.Voltar(true) && elenco.Voltar(false) && elenco.Pagina == PaginaDiario.Contatos,
            "Elenco isola foco e volta aos contatos, inclusive com controle");

        var diario = new CostaInterfaceNativa.Diario();
        var escopos = new HashSet<int>() { diario.Escopo(false), diario.Escopo(true) };
        foreach (var pagina in new[] { PaginaDiario.Contatos, PaginaDiario.Resumo, PaginaDiario.Filtros })
        {
            diario.Abrir(pagina);
            Ver(escopos.Add(diario.Escopo(false)) && diario.TemVolta(false) && !diario.Voltar(true),
                "tela independente; voltar durante o replay não termina nem troca o replay");
            Ver(diario.Voltar(false) && diario.Pagina==PaginaDiario.Inicio && !diario.Voltar(false),
                "cada subpágina volta ao início antes de sair do diário");
        }
        diario.Abrir(PaginaDiario.Filtros);
        for (diario.Filtro=1; diario.Filtro<3; ++diario.Filtro)
            Ver(escopos.Add(diario.Escopo(false)), "cada categoria tem seus alvos");
        diario.Filtro=0;
        diario.Abrir(PaginaDiario.Repeticoes);
        for (diario.PaginaDeRepeticoes=0; diario.PaginaDeRepeticoes<6; ++diario.PaginaDeRepeticoes)
            Ver(escopos.Add(diario.Escopo(false)),"não confirmar outro replay na mesma linha após paginar");
        CostaText.Language(true);
        Ver(diario.VoltarDasRepeticoes=="Voltar aos filtros" && CostaInterfaceNativa.RotuloVoltar(true)=="Voltar",
            "PT: o rótulo descreve a volta efetiva");
        CostaText.Language(false);
        Ver(diario.VoltarDasRepeticoes=="Back to filters" && CostaInterfaceNativa.RotuloVoltar(true)=="Back" &&
            CostaInterfaceNativa.RotuloVoltar(false)=="Close", "EN: rótulos sem tradução antiga");
        Ver(diario.Voltar(false) && diario.Pagina==PaginaDiario.Filtros && diario.Filtro==0 &&
            diario.Voltar(false),"repetições retorna pelo caminho de filtros");
        diario.Abrir(PaginaDiario.Repeticoes);
        Ver(diario.PaginaDeRepeticoes==0 && diario.VoltarDasRepeticoes=="Back to journal" && diario.Voltar(false) &&
            !diario.Voltar(false),"repetições aberta do início não volta para filtros");
        CostaText.Language(true);

        // IMGUI em bancada: usa CostaUi.Button e os mesmos modos de entrada do
        // diário, sem desenhar a cena nem usar a pilha real de painéis da Unity.
        Rect voltar = new(475,4,131,38);
        Rect primeiro = new(18,54,205,31);
        var antiga = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        Application.isFocused=true;
        GUI.enabled=true;
        CostaUi.EstiloDeServico=estilo;
        Gamepad pad = perfil=="Xbox" ? new() { deviceId=825 } : null;
        Gamepad.current=CostaUi.PreferredPad=pad;
        Keyboard.current=perfil=="Padrao" ? new() : null;
        bool emReplay=false, aberto=true, mapaAnterior=false;
        int saidas=0, jogo=0, mapa=0, ativacoes=0;
        void Voltar()
        {
            if (diario.Voltar(emReplay)) return;
            aberto=false;
            saidas++;
            if (mapaAnterior) mapa++; else jogo++;
        }
        void QuadroDoDiario(bool botaoVoltar=false, bool confirmar=false, bool tab=false, params Finger[] dedos)
        {
            ++Time.frameCount;
            Time.unscaledTime += .23f;
            Dedos(dedos);
            if (pad!=null)
            {
                pad.buttonEast.wasPressedThisFrame=botaoVoltar;
                pad.buttonSouth.wasPressedThisFrame=confirmar;
            }
            if (Keyboard.current is { } key)
            {
                key.escapeKey.wasPressedThisFrame=botaoVoltar;
                key.enterKey.wasPressedThisFrame=confirmar;
                key.tabKey.wasPressedThisFrame=tab;
            }
            bool back=pad?.buttonEast.wasPressedThisFrame==true || Keyboard.current?.escapeKey.wasPressedThisFrame==true;
            if (back && diario.Voltar(emReplay)) back=false;
            CostaUi.Update(false,true,diario.Escopo(emReplay),permitirTeclado:true,permitirPercurso:true);
            if (back) Voltar();
            if (!aberto) return;
            bool voltarNaTela=diario.TemVolta(emReplay) || mapaAnterior;
            if (CostaUi.Button(voltar,CostaInterfaceNativa.RotuloVoltar(voltarNaTela),estilo,focusId:0x3D0000))
            {
                Voltar();
                return;
            }
            if (CostaUi.Button(primeiro,CostaText.L("Open", "Abrir"),estilo,focusId:0x3D0001))
                ativacoes++;
        }

        if (perfil=="Android")
        {
            diario.Abrir(PaginaDiario.Contatos);
            QuadroDoDiario(dedos:Novo(100,20,60));
            diario.Abrir(PaginaDiario.Filtros);
            QuadroDoDiario(dedos:Novo(100,20,60,false,true));
            Ver(ativacoes==0 && diario.Pagina==PaginaDiario.Filtros,"soltura não herda botão de outra página");
            QuadroDoDiario(dedos:Novo(101,488,20));
            Ver(diario.Pagina==PaginaDiario.Filtros,"Voltar no touch só na soltura");
            QuadroDoDiario(dedos:Novo(101,488,20,false,true));
            Ver(diario.Pagina==PaginaDiario.Inicio && aberto && saidas==0,"Voltar volta ao diário no Android");
            QuadroDoDiario(dedos:Novo(102,488,20,fim:true));
            Ver(!aberto && saidas==1 && jogo==1 && mapa==0,"Fechar retorna à partida");
        }
        else
        {
            if (perfil=="Padrao") QuadroDoDiario(tab:true); else QuadroDoDiario();
            QuadroDoDiario();
            diario.Abrir(PaginaDiario.Contatos);
            QuadroDoDiario();
            QuadroDoDiario();
            QuadroDoDiario(botaoVoltar:true,confirmar:true);
            Ver(aberto && ativacoes==0 && saidas==0 && diario.Pagina==PaginaDiario.Inicio,
                "B/Esc tem prioridade sobre A/Enter; não fecha dois níveis no mesmo quadro");
            QuadroDoDiario();
            QuadroDoDiario(botaoVoltar:true);
            Ver(!aberto && jogo==1 && mapa==0,"B/Esc no início fecha para o jogo");
            aberto=true;
            mapaAnterior=true;
            diario.Abrir(PaginaDiario.Resumo);
            QuadroDoDiario();
            QuadroDoDiario(botaoVoltar:true);
            Ver(aberto && diario.Pagina==PaginaDiario.Inicio && mapa==0,
                "diário aberto pelo mapa volta primeiro ao próprio início");
            QuadroDoDiario();
            QuadroDoDiario(botaoVoltar:true);
            Ver(!aberto && jogo==1 && mapa==1,"B/Esc final retoma o mapa");
            aberto=true;
            mapaAnterior=false;
            emReplay=true;
            QuadroDoDiario();
            QuadroDoDiario(botaoVoltar:true);
            Ver(!aberto && emReplay && jogo==2,"sair do diário sem encerrar sessão de replay");
        }

        CostaUi.EstiloDeServico=null;
        CostaUi.PreferredPad=null;
        GUI.matrix=antiga;
    }

    static void SaldoDaPartida()
    {
        var cultura = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        try
        {
            CostaText.Language(true);
            CostaHudSaldo saldo = default;
            saldo.Atualizar(12500,1f);
            Ver(saldo.Texto=="R$ 12.500" && saldo.Restante(1f)==0 && !saldo.Ganhou,
                "carregar o saldo inicial em PT sem notificação, apesar da cultura do SO");
            saldo.Atualizar(20500,2f);
            Ver(saldo.Texto==CostaText.Money(20500) && saldo.Delta=="+R$ 8.000" &&
                saldo.Ganhou && saldo.Restante(2.7f)>.75f,"recompensa no cartão Android e no delta do PC/TV");
            float restante = saldo.Restante(2.7f);
            CostaText.Language(false);
            saldo.Atualizar(20500,2.7f);
            Ver(saldo.Texto=="R$ 20,500" && saldo.Delta=="+R$ 8,000" && saldo.Restante(2.7f)==restante,
                "idioma atualiza saldo e delta sem reiniciar a animação");
            Ver(saldo.Restante(3.56f)<=0,"expiração no mesmo instante");
            saldo.Atualizar(800,4f);
            Ver(saldo.Ganhou==false && saldo.Texto=="R$ 800" && saldo.Delta=="−R$ 19,700",
                "compra usa sinal negativo e real, inclusive em inglês");
            saldo.Atualizar(800,5f);
            Ver(Mathf.Approximately(saldo.Restante(5f),.55f),"repetição não cria outra notificação");
            string texto=saldo.Texto, delta=saldo.Delta;
            for(int i=0;i<250;i++) saldo.Atualizar(800,5f);
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<100000;i++)
            {
                saldo.Atualizar(800,5f);
                if (!ReferenceEquals(texto,saldo.Texto) || !ReferenceEquals(delta,saldo.Delta))
                    throw new Exception("texto de saldo recriado no caminho quente");
            }
            Ver(GC.GetAllocatedBytesForCurrentThread()==bytes,"saldo/delta estáveis sem alocação");
            saldo.Atualizar(-1,6f);
            Ver(ReferenceEquals(saldo.Texto,texto) && saldo.Restante(6f)<=0,"não exibir transação ao ocultar saldo");
            saldo.Atualizar(int.MaxValue,7f);
            Ver(saldo.Texto=="R$ 2,147,483,647" && saldo.Delta=="+R$ 2,147,482,847",
                "valor máximo sem abreviação");
            saldo.Atualizar(0,8f);
            Ver(saldo.Texto=="R$ 0" && saldo.Delta=="−R$ 2,147,483,647","zerar saldo sem overflow");
        }
        finally
        {
            CostaText.Language(true);
            System.Globalization.CultureInfo.CurrentCulture = cultura;
        }
    }

    static void DicasDeConducao()
    {
        var cultura = CultureInfo.CurrentCulture;
        bool idioma = CostaText.Portuguese;
        CostaHudConducao hud = default;
        try
        {
            foreach (string local in new[] { "pt-BR", "en-US", "de-DE" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(local);
                foreach (bool pt in new[] { true, false })
                {
                    CostaText.Language(pt);
                    foreach (string atalho in new[] { "Usar", "[Y]", "Left Shift", "≫", "", null })
                    {
                        foreach (string acao in new[] { "Sair", "Exit", "Entrar no veículo", "Take vehicle" })
                            Ver(hud.Acao(atalho, acao) == $"{atalho} {acao}", "dica segue a ação e o atalho");
                        foreach (float carga in new[] { 0f, -0f, .005f, .415f, .995f, 1f })
                        {
                            Ver(hud.Nitro(false, carga, atalho) == CostaText.L(
                                $"Nitro ready ({carga:P0}) · Hold {atalho}", $"Nitro pronto ({carga:P0}) · Segure {atalho}"),
                                "aviso do nitro mantém símbolo, acento, espaço e tecla");
                            Ver(hud.Nitro(true, carga, null) == CostaText.L(
                                $"NITRO BOOST · {carga:P0}", $"NITRO ATIVO · {carga:P0}"), "nitro ativo sem tecla");
                        }
                    }
                }
            }

            string dica = hud.Acao("F", "Exit"), aviso = hud.Nitro(false, 1f, "LB");
            Ver(ReferenceEquals(aviso, hud.Nitro(false, 1f, new string("LB".ToCharArray()))), "atalho equivalente");
            long antes = GC.GetAllocatedBytesForCurrentThread();
            for (int i=0; i<100000; ++i)
                if (!ReferenceEquals(dica, hud.Acao("F", "Exit")) || !ReferenceEquals(aviso, hud.Nitro(false, 1f, "LB")))
                    throw new Exception("dica estável recriada");
            Ver(GC.GetAllocatedBytesForCurrentThread() == antes, "dica e nitro estáveis sem alocação na bancada");

            CostaText.Language(true);
            Ver(hud.Nitro(false, 1f, "LB") == $"Nitro pronto ({1f:P0}) · Segure LB", "troca só de idioma");
            Ver(hud.Nitro(false, 1f, "RB") == $"Nitro pronto ({1f:P0}) · Segure RB", "troca só de atalho");
            Ver(hud.Acao("E", "Exit") == "E Exit", "remapeamento mantendo o verbo");
            foreach (float carga in new[] { 0f, -0f, .455f, .865f, 1f })
                Ver(hud.Nitro(false, carga, "RB") == $"Nitro pronto ({carga:P0}) · Segure RB", "troca só de carga");
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            Ver(hud.Nitro(false, 1f, "RB") == $"Nitro pronto ({1f:P0}) · Segure RB", "troca só de cultura");
            var editavel = (CultureInfo)CultureInfo.CurrentCulture.Clone();
            CultureInfo.CurrentCulture = editavel;
            foreach (string simbolo in new[] { "pct", "%" })
            {
                editavel.NumberFormat.PercentSymbol = simbolo;
                Ver(hud.Nitro(false, 1f, "RB") == $"Nitro pronto ({1f:P0}) · Segure RB", "formato mutável");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = cultura;
            CostaText.Language(idioma);
        }
    }

    static void TextoDoDeposito()
    {
        var cultura = CultureInfo.CurrentCulture;
        bool idioma = CostaText.Portuguese;
        CostaHudDeposito p1 = default, p2 = default;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
            CostaText.Language(true);
            Ver(p1.Entrada(false, "E") == "E · Começar O Último Depósito em dupla" &&
                p1.Entrada(true, "E") == "E · Entregar o livro-caixa ao contato" &&
                p1.Entrada(true, "X") == "X · Entregar o livro-caixa ao contato", "contato e atalho");
            Ver(p1.Pista(0, -1, false) == "Leia a nota no saguão" && p1.Pista(0, 1, false) == "Selo do original: Sol" &&
                p1.Pista(0, 1, true) == "Selo do original: Sol · A esquerda / B direita. Escolham juntos." &&
                p2.Pista(1, 0, true) == "A: Lua  /  B: Sol · A esquerda / B direita. Escolham juntos.", "pistas independentes");
            Ver(p1.Cofre(0, 1, 2, false, "E") == "←/→: Lua | Parceiro: Sol → Onda · E confirmar" &&
                p1.Cofre(3, 1, 2, false, "E") == "←/→: Estrela | Parceiro: Sol → Onda · E confirmar" &&
                p1.Cofre(3, 4, 2, false, "E") == "←/→: Estrela | Parceiro: Torre → Onda · E confirmar" &&
                p1.Cofre(3, 4, 5, false, "E") == "←/→: Estrela | Parceiro: Torre → Pipa · E confirmar" &&
                p1.Cofre(3, 4, 5, false, "Ç") == "←/→: Estrela | Parceiro: Torre → Pipa · Ç confirmar" &&
                p1.Cofre(3, 4, 5, true, "Ç") == "←/→: Estrela | Parceiro: Torre → Pipa · Aguardando parceiro",
                "cada alteração do cofre invalida o texto");
            void Conferir(int tempo, float valor, string alerta, string etapa, bool saiu, string tecla)
            {
                string relogio = $"{tempo/60}:{tempo%60:00}";
                string esperado = CostaText.L($"THE LAST DEPOSIT  {relogio}  |  Suspicion {valor:0}%",
                    $"O ÚLTIMO DEPÓSITO  {relogio}  |  Suspeita {valor:0}%") + alerta + "\n" + etapa +
                    (saiu ? "" : CostaText.L($" · {tecla} interact", $" · {tecla} interagir"));
                Ver(p1.Painel(tempo, valor, alerta, etapa, saiu, tecla) == esperado, "tempo, aviso, jogador, idioma e suspeita");
            }
            foreach (float valor in new[] { 0f, -0f, .49f, .5f, 1.5f, 99.99f, 100f })
            {
                Conferir(60, valor, "", "Pista", false, "E");
                Conferir(59, valor, "", "Pista", false, "E");
                Conferir(59, valor, "", "Pista", false, "X");
                Conferir(59, valor, "", "Aviso", false, "X");
                Conferir(59, valor, " · ALARME", "Aviso", false, "X");
                Conferir(59, valor, " · ALARME", "Aviso", true, "X");
                Conferir(59, valor, " · ALARME", null, true, null);
            }
            foreach (float valor in new[] { 0f, -0f, .49f, .5f, 1.5f, 99.99f, 100f, 5f })
                Conferir(1, valor, "", "!", false, "X");
            CostaText.Language(false);
            Conferir(1, 5, "", "!", false, "X");
            Ver(p1.Entrada(true, "X") == "X · Deliver ledger to the contact" &&
                p1.Cofre(3, 4, 5, true, "Ç") == "←/→: Star | Partner ring: Tower → Kite · Waiting for partner" &&
                p2.Pista(1, 0, true) == "A: Moon  /  B: Sun · A left / B right. Agree together.", "troca só de idioma");
            string disco = p1.Cofre(1, 2, 3, false, "Y"), pista = p2.Pista(1, 1, true);
            string texto = p1.Painel(300, 0, "", disco, false, "Y"), outro = p2.Painel(300, 7, "", pista, false, "X");
            long antes = GC.GetAllocatedBytesForCurrentThread();
            for (int j=0; j<100000; ++j)
                if (!ReferenceEquals(texto, p1.Painel(300, 0, "", p1.Cofre(1, 2, 3, false, "Y"), false, "Y")) ||
                    !ReferenceEquals(outro, p2.Painel(300, 7, "", p2.Pista(1, 1, true), false, "X")))
                    throw new Exception("texto estável da dupla recriado");
            Ver(GC.GetAllocatedBytesForCurrentThread() == antes, "legendas estáveis da dupla sem alocação na bancada");
            var editavel = (CultureInfo)cultura.Clone();
            CultureInfo.CurrentCulture = editavel;
            foreach (string sinal in new[] { "menos", "-" })
            {
                editavel.NumberFormat.NegativeSign = sinal;
                Conferir(59, -1, "", "!", false, "E");
            }
            foreach (string sinal in new[] { "menos", "-" })
            {
                editavel.NumberFormat.NegativeSign = sinal;
                CultureInfo.CurrentCulture = CultureInfo.ReadOnly((CultureInfo)editavel.Clone());
                Conferir(59, -1, "", "!", false, "E");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = cultura;
            CostaText.Language(idioma);
        }
    }

    static void RotulosDaMochila()
    {
        var bolsa = new CostaBag();
        var painel = new CostaBagPanel(null, null);
        painel.Open();
        Event.current.type = EventType.Repaint;
        GUI.rotulos = new List<string>();
        void Conferir(int saldo)
        {
            GUI.rotulos.Clear();
            painel.Draw(bolsa, saldo, false, null, null);
            int i = 0;
            string ocupacao = bolsa.Count == CostaBag.Capacity
                ? CostaText.L("Backpack full", "Mochila cheia")
                : $"{bolsa.Count} / {CostaBag.Capacity}  {CostaText.L("spaces","espaços")}";
            Ver(GUI.rotulos[++i] == $"{ocupacao}   ·   {CostaText.Money(saldo)}",
                "espaços e saldo da mochila");
            for (int id = 0; id < bolsa.Amounts.Length; id++)
            {
                if (bolsa.Amounts[id] == 0) continue;
                Ver(GUI.rotulos[++i] == $"{bolsa.Amounts[id]}×" && GUI.rotulos[++i] == CostaBag.Catalog[id].Title &&
                    GUI.rotulos[++i] == CostaText.Money(CostaBag.Catalog[id].Price), "linha atual no idioma do jogo");
            }
            Ver(GUI.rotulos[^1] == CostaText.L("Total value  ", "Valor total  ") + CostaText.Money(bolsa.Value),
                "total sem defasagem");
        }
        Conferir(0);
        bolsa.AddLoot(0);
        Conferir(12500);
        bolsa.Sell(1);
        Conferir(13125);
        CostaText.Language(false);
        Conferir(13125);
        bolsa.Clear();
        bolsa.AddLoot(2);
        Conferir(13125);
        CostaText.Language(true);
        Conferir(13125);
        bolsa.Replace(new[]{1,2});
        Conferir(13125);
        bolsa.Replace(new[]{2,1});
        Conferir(13125);
        bolsa.Replace(new[]{1,1,1,1,1,1,1,1,1,1,0});
        Conferir(999999);
        GUI.rotulos = null;
        for (int i = 0; i < 500; i++) painel.Draw(bolsa, 999999, false, null, null);
        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) painel.Draw(bolsa, 999999, false, null, null);
        Ver(GC.GetAllocatedBytesForCurrentThread() == antes,
            "mochila aquecida e estável não realoca a cada desenho na bancada");
        painel.Release();
    }

    static void Icones()
    {
        var icones = new CostaTouchIcons();
        var imagens = new Texture2D[CostaTouchIcons.Conversar + 3];
        imagens[0] = icones.Round;
        imagens[1] = icones.Rim;
        for (int i = 0; i <= CostaTouchIcons.Conversar; i++)
        {
            imagens[i+2] = icones.Icon(i);
            Ver(ReferenceEquals(icones.Icon(i), imagens[i+2]), "reuso do ícone");
        }
        foreach (var t in imagens)
            Ver(t.pixels.Length == 128*128 && t.pixels.Any(p => p.a != 0) && t.pixels.Any(p => p.a == 0),
                "ícone com recorte e cobertura");
        var pedal = icones.Icon(CostaTouchIcons.PedalFreio).pixels;
        Ver(pedal[64*128+64].a > 200 && !Enum.GetNames<CostaTouch.Control>().Contains("Phone"),
            "pedal continua íntegro e o editor não lista celular");
        icones.Release();

        var hud = new CostaTouch();
        Event.current.type = EventType.Repaint;
        GUI.texturas = new();
        foreach (bool dirigindo in new[] { true, false })
        foreach (bool falar in new[] { false, true, false })
        {
            GUI.texturas.Clear();
            hud.Draw(dirigindo, false, conversar: falar);
            Ver(GUI.texturas.Contains($"Control icon {CostaTouchIcons.Conversar}") == falar &&
                GUI.texturas.Contains($"Control icon {CostaTouchIcons.SairDoVeiculo}") == (dirigindo && !falar) &&
                GUI.texturas.Contains($"Control icon {(int)CostaTouch.Control.Use}") == (!dirigindo && !falar),
                "o balão substitui apenas usar e some ao sair da conversa");
        }
        GUI.texturas = null;
        for (int i = 0; i < 500; i++) hud.Draw((i & 1) == 0, false, true, true, conversar: (i & 2) != 0);
        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) hud.Draw((i & 1) == 0, false, true, true, conversar: (i & 2) != 0);
        Ver(GC.GetAllocatedBytesForCurrentThread() == antes,
            "desenho touch aquecido não aloca ao alternar a pé e motorista na bancada");
        hud.Release();
    }

    static void Simultaneos()
    {
        // Gesto de toque e percurso ordenado sobrevivem a amostras ruins sem
        // ativação espúria. Percorrer não depende da taxa de quadros.
        var toque=new CostaInterfaceNativa.Gesto();
        toque.Iniciar(15,0,0);
        toque.Iniciar(16,12,15);
        Ver(!toque.Atualizar(16,0,0,10,false,true) && toque.Dedo==15 && toque.Ativo,"ignorar outro dedo");
        Ver(!toque.Atualizar(15,float.NaN,0,10,false,true),"descartar posição inválida");
        foreach (int fps in new[]{15,30,45,60,90,120})
        {
            var percurso=new CostaInterfaceNativa.Percurso();
            int quantidade=0;
            for (int i=0;i<fps*2;i++)
            {
                int passo=percurso.Ler(-.9f, i/(float)fps, true);
                Ver(passo==0 || passo==1,"sem pular ações");
                quantidade+=passo;
            }
            Ver(quantidade>=9 && quantidade<=13,"repetição controlada");
            Ver(percurso.Ler(.2f,2f,true)==0 && percurso.Ler(.5f,2.1f,true)==0 &&
                percurso.Ler(.9f,2.2f,true)==-1,"zona morta e inversão");
            Ver(percurso.Ler(float.NaN,2.3f,true)==0,"eixo não finito");
        }
    }

    static void Areas()
    {
        var perfil = CostaHudLayout.Atual;
        bool tv = perfil==Plataforma.Xbox, celular = perfil==Plataforma.Android;
        var baixa=new CostaHudLayout(Plataforma.Padrao,new Rect(10,10,620,94),640,360,1f,0);
        Rect cartao=baixa.Saldo(true,1f,133f);
        Rect varAcima=baixa.DeltaDoSaldo(cartao,true,10f);
        Ver(varAcima.width>0 && varAcima.yMax<=cartao.yMin && cartao.yMax<=baixa.Safe.Height,
            "área excepcionalmente baixa leva o delta do touch-PC para cima");
        var recorteMinimo=new CostaHudLayout(Plataforma.Padrao,new Rect(10,10,620,12),640,360,1f,0);
        Ver(recorteMinimo.Saldo(true,1f,133f).width==0,"não desenhar saldo em recorte inválido");
        foreach (var (w,h) in new[] {(640,360),(1024,768),(1280,720),(1920,1080),(2340,1080),(3840,2160),(1080,2340)})
        foreach (int margem in new[] {0,2,4})
        foreach (float escala in new[] {.8f,1,1.1f,1.3f})
        foreach (Rect recorte in new[] {default(Rect),new Rect(0,0,w,h),new Rect(50,23,w-80,h-45),new Rect(-40,-10,w+80,h+20)})
        {
            var layout = new CostaHudLayout(perfil,recorte,w,h,escala,margem);
            var s = layout.Safe.Area;
            Ver(s.xMin>=0 && s.yMin>=0 && s.xMax<=w+.01 && s.yMax<=h+.01 && s.width>0 && s.height>0,"recorte");
            Ver(!tv || s.xMin>=w*.05f-.01 && s.yMin>=h*.05f-.01,"overscan mesmo sem recorte");
            Ver(!celular || recorte.x != 50 || s.xMin==50 && s.yMin==23,"entalhe");
            foreach (int corpo in new[] {102,240,260,270,308,343,345,362,370,398,422,430,434,440,467,468})
            {
                var p = new CostaInterfaceNativa.Painel(s.width,s.height,corpo,celular,tv,corpo==102,escala);
                Ver(p.Escala>0 && p.X>=0 && p.Y>=0 && p.X+616*p.Escala<=s.width+.01 &&
                    p.Y+(corpo+p.Rodape)*p.Escala<=s.height+.01,"corpo e rodapé");
                Ver(corpo!=102 || p.Y>=s.height*.52f-.01,"transmissão preserva câmera");
                Ver((p.Rodape==0)==(celular || corpo==102),"modos");
            }
            foreach (bool toque in new[]{false,true})
            foreach (float mapa in new[]{0f,.4f,1f})
            foreach (float medidores in new[]{0f,50f,133f})
            {
                Rect saldo=layout.Saldo(toque,mapa,medidores);
                Ver(saldo.width>0 && saldo.height==24 && saldo.xMin>=0 && saldo.xMax<=layout.Safe.Width &&
                    saldo.yMin>=0 && saldo.yMax<=layout.Safe.Height,"cartão de saldo em área segura");
                if (celular)
                    Ver(saldo.yMin>=layout.MiniMapa(1f).yMax && saldo.yMax<=CostaHudLayout.FaixaAndroid &&
                        saldo.xMax<layout.LimiteEsquerdoAndroid,"saldo não cruza minimapa, objetivo ou controles");
                foreach (float deslocamento in new[]{0f,4.5f,10f})
                {
                    var variacao=layout.DeltaDoSaldo(saldo,toque,deslocamento);
                    Ver(celular ? variacao.width==0 :
                        variacao.width>0 && variacao.xMin>=saldo.xMin && variacao.xMax<=saldo.xMax+.01f &&
                        variacao.yMin>=0 && variacao.yMax<=layout.Safe.Height && !variacao.Overlaps(saldo),
                        "delta respeita o cartão, margens e movimento reduzido");
                }
            }
            if (celular)
            {
                float faixa = s.height-layout.AreaDosControles.height;
                var e = new CostaInterfaceNativa.Editor(s.width,s.height,faixa,false);
                Ver(e.X>=0 && e.Y>=0 && (e.Y+192)*e.Escala<=faixa+.01 &&
                    (e.X+704)*e.Escala<=s.width+.01,"barra de edição");
                foreach (float x in new[] {.05f,.5f,.95f})
                foreach (float y in new[] {.08f,.45f,.93f})
                {
                    var r = CostaHudLayout.BotaoDeToque(s,layout.AreaDosControles,new(x,y),.34f,h);
                    Ver(r.x>=s.x-.01 && r.xMax<=s.xMax+.01 && r.y>=h-s.yMax+faixa-.01 &&
                        r.yMax<=h-s.yMin+.01,"toque fora do HUD");
                }
            }
        }
    }

    // Atualização seguida de uma passagem Repaint. A régua fica entre os botões
    // na ordem de desenho, mas B não está na mesma linha nem coluna que A.
    static int Quadro(int escopo=123,bool teclado=true,bool lista=true,bool soltar=true,
        bool mostrarB=true,bool capturando=false,float dt=.23f)
    {
        Time.frameCount++;
        Time.unscaledTime+=dt;
        CostaUi.Update(capturando,soltar,escopo,teclado,true,lista);
        int acao = 0;
        if (CostaUi.Button(A,"A",estilo,focusId:100)) acao++;
        valor=CostaUi.Slider(Regua,valor,0,1,true);
        if (mostrarB && CostaUi.Button(B,"B",estilo,focusId:101)) acao+=2;
        return acao;
    }

    static void Desktop()
    {
        Mouse.current=new();
        Keyboard.current=new();
        Quadro();
        Keyboard.current.tabKey.wasPressedThisFrame=true;
        Ver(Quadro()==0 && CostaUi.TabDeMenu && CostaUi.Hovering(A),"Tab inicial");
        Keyboard.current.shiftKey.isPressed=true;
        Ver(Quadro()==0 && CostaUi.Hovering(B),"Shift+Tab circular");
        Keyboard.current=new();
        Keyboard.current.enterKey.wasPressedThisFrame=true;
        Ver(Quadro()==2,"Enter em B");
        Keyboard.current.homeKey.wasPressedThisFrame=true;
        Ver(Quadro()==0 && CostaUi.Hovering(A),"Home não confirma");
        Keyboard.current=new();
        Keyboard.current.endKey.wasPressedThisFrame=true;
        Ver(Quadro()==0 && CostaUi.Hovering(B),"End");
        Keyboard.current=new();
        Keyboard.current.shiftKey.isPressed=Keyboard.current.tabKey.wasPressedThisFrame=true;
        Ver(Quadro()==0 && CostaUi.Hovering(Regua),"Tab alcança slider");
        Keyboard.current=new();
        Keyboard.current.spaceKey.wasPressedThisFrame=true;
        Ver(Quadro()==0 && CostaUi.EditandoSlider,"espaço edita slider");
        Keyboard.current=new();
        Keyboard.current.endKey.wasPressedThisFrame=true;
        Quadro(); Ver(valor==1,"limite superior");
        Keyboard.current=new();
        Keyboard.current.homeKey.wasPressedThisFrame=true;
        Quadro(); Ver(valor==0 && CostaUi.VoltarDoSlider() && !CostaUi.VoltarDoSlider(),"limite inferior e volta");
        Keyboard.current=new();
        Keyboard.current.tabKey.wasPressedThisFrame=true;
        Quadro(); Ver(CostaUi.Hovering(B),"B");
        Keyboard.current=new();
        Quadro(mostrarB:false);
        Keyboard.current.enterKey.wasPressedThisFrame=true;
        Ver(Quadro()==0,"não ativar substituto quando some o alvo");
        Keyboard.current=new();
        Keyboard.current.tabKey.wasPressedThisFrame=true;
        Ver(Quadro(teclado:false)==0 && !CostaUi.TabDeMenu && !CostaUi.PointerActive,"não roubar texto");
        Keyboard.current=new();
        Event.current=new(){type=EventType.ScrollWheel,mousePosition=Regua.center,delta=new(0,-1)};
        Quadro();
        Ver(valor==.05f && Event.current.type==EventType.Used,"roda do mouse");
        Event.current=new(){type=EventType.ScrollWheel,mousePosition=Regua.center,delta=new(0,-1),shift=true};
        Quadro();
        Ver(Math.Abs(valor-.06f)<.0001,"ajuste fino");
        Event.current=new(){type=EventType.ScrollWheel,mousePosition=B.center,delta=new(0,1)};
        Quadro();
        Ver(Math.Abs(valor-.06f)<.0001 && Event.current.type==EventType.ScrollWheel,"fora da régua");
        Event.current=new();
        CostaUi.EstiloDeServico=estilo;
        bool Compra(string titulo,float agora,bool tab,bool enter)
        {
            Keyboard.current=new();
            Keyboard.current.tabKey.wasPressedThisFrame=tab;
            Keyboard.current.enterKey.wasPressedThisFrame=enter;
            Time.frameCount++; Time.unscaledTime=agora;
            CostaUi.Update(false,true,654,true);
            return CostaUi.Button(A,titulo,estilo);
        }
        Ver(!Compra("Comprar",110,false,false) && !Compra("Comprar",111,true,false) &&
            Compra("Comprar",112,false,true) && !Compra("Confirmar",112.04f,false,true) &&
            Compra("Confirmar",112.5f,false,true),"confirmação conserva foco e rejeita clique duplo");
        CostaUi.EstiloDeServico=null;
        // O teclado já tem foco quando um controle entra com A pressionado.
        // O clique de chegada não pode confirmar a opção nem abrir a régua.
        Keyboard.current=new();
        Quadro();
        Keyboard.current.homeKey.wasPressedThisFrame=true;
        Quadro();
        Ver(CostaUi.Hovering(A),"foco do teclado antes de conectar o controle");
        Keyboard.current=new();
        Gamepad.current=new(){buttonSouth=new(){wasPressedThisFrame=true,isPressed=true}};
        Ver(Quadro()==0,"controle novo não confirma escolha do teclado");
        Gamepad.current.buttonSouth=new();
        Quadro();
        Gamepad.current.buttonSouth.wasPressedThisFrame=true;
        Ver(Quadro()==1,"segunda confirmação intencional no controle");
        Gamepad.current=null;
        Keyboard.current.tabKey.wasPressedThisFrame=true;
        Quadro(); Quadro();
        Ver(CostaUi.Hovering(Regua),"teclado volta à régua");
        Keyboard.current=new();
        Keyboard.current.enterKey.wasPressedThisFrame=true;
        Quadro();
        Ver(CostaUi.EditandoSlider,"editando com teclado");
        Keyboard.current=new();
        float valorAnterior=valor;
        Gamepad.current=new();
        Quadro();
        Ver(CostaUi.EditandoSlider && valor==valorAnterior,"controle ocioso preserva edição pelo teclado");
        Gamepad.current=new(){deviceId=2,leftStick=new(){value=new(1,0)}};
        Quadro();
        Ver(!CostaUi.EditandoSlider && valor==valorAnterior,"troca de controle não desloca ajuste do teclado");
    }

    static void Controle()
    {
        var pad=Gamepad.current=new();
        pad.buttonSouth.wasPressedThisFrame=true;
        Ver(Quadro()==0,"conexão com A pressionado");
        pad.buttonSouth.wasPressedThisFrame=false;
        Quadro();
        Ver(CostaUi.Hovering(A) && !CostaTouch.Available && CostaUi.DicasDeControle,"foco inicial TV");
        pad.rightStick.value=new(0,-1);
        Ver(Quadro()==0 && CostaUi.Hovering(Regua),"percurso vertical");
        Quadro(dt:.1f); Ver(CostaUi.Hovering(Regua),"anti-repetição");
        Quadro(dt:.4f); Ver(CostaUi.Hovering(B),"repetição");
        pad.rightStick.value=default;
        pad.buttonSouth.wasPressedThisFrame=true;
        Ver(Quadro()==2,"A no segundo botão");
        pad.buttonSouth.wasPressedThisFrame=false;
        pad.rightStick.value=new(0,1);
        Quadro(); Ver(CostaUi.Hovering(Regua),"analógico direito para cima");
        pad.rightStick.value=default;
        pad.buttonSouth.wasPressedThisFrame=true;
        Ver(Quadro()==0 && CostaUi.EditandoSlider,"A edita");
        pad.buttonSouth.wasPressedThisFrame=false;
        pad.rightStick.value=new(0,-1);
        pad.dpad.value=new(1,0);
        Quadro(); Ver(CostaUi.Hovering(Regua) && valor>.54f && valor<.56f,"ajuste isolado");
        pad.dpad.value=default;
        Ver(CostaUi.VoltarDoSlider(),"B interrompe ajuste");
        Quadro(); Ver(CostaUi.Hovering(Regua),"aguarda soltar eixo");
        pad.rightStick.value=default;
        Quadro();
        pad.rightStick.value=new(0,1);
        Quadro(lista:false); Ver(CostaUi.Hovering(Regua),"mapa não usa eixo para navegar");
        pad.rightStick.value=default;
        Quadro();
        Gamepad.current=new(){deviceId=2,buttonSouth=new(){wasPressedThisFrame=true}};
        Ver(Quadro()==0 && !CostaUi.EditandoSlider,"troca de controle");
        Ver(Quadro(456)==0,"transição sem confirmar");
        Gamepad.current.buttonSouth.wasPressedThisFrame=false;
        Quadro();
        Quadro(); Ver(CostaUi.Hovering(Regua),"lembrar foco por tela");
        CostaUi.PreferredPad=pad;
        Ver(CostaUi.MenuPad==pad,"controle prioritário");
        pad.enabled=false;
        Ver(CostaUi.MenuPad==Gamepad.current,"fallback do controle desabilitado");
        CostaTvSettings.AlternarContraste();
        Ver(CostaTvSettings.ContrasteNaTv,"alto contraste ativo");
        Application.isFocused=false;
        Quadro(); Ver(!CostaUi.PointerActive,"perda de foco");
        Application.isFocused=true;
        Gamepad.current.buttonSouth.wasPressedThisFrame=true;
        Ver(Quadro()==0,"reconectar não confirma");
    }

    static void FocoDaTvEmBotoesDesiguais()
    {
        var anterior = CostaUi.PreferredPad;
        var pad = Gamepad.current = new() { deviceId = 314 };
        CostaUi.PreferredPad = pad;
        GUI.enabled = true;
        Rect origem = new(52, 182, 96, 56);
        Rect proximoMasEmOutraLinha = new(173, 239, 64, 22);
        Rect direito = new(350, 183, 180, 130);
        int QuadroDosAlvos()
        {
            ++Time.frameCount;
            Time.unscaledTime += .1f;
            CostaUi.Update(false, scope: 1570);
            int clicou = 0;
            if (CostaUi.Button(origem, "Origem", estilo, focusId: 1571)) clicou = 1;
            if (CostaUi.Button(proximoMasEmOutraLinha, "Em outra linha", estilo, focusId: 1572)) clicou = 2;
            if (CostaUi.Button(direito, "Na mesma linha", estilo, focusId: 1573)) clicou = 3;
            return clicou;
        }
        QuadroDosAlvos();
        QuadroDosAlvos();
        Ver(CostaUi.Hovering(origem), "controle começa no primeiro botão");
        pad.buttonSouth.wasPressedThisFrame = true;
        pad.dpad.value = new(1, 0);
        Ver(QuadroDosAlvos() == 0 && CostaUi.Hovering(direito) && !CostaUi.Hovering(proximoMasEmOutraLinha),
            "alinha pela faixa do botão; andar e apertar A juntos não confirmam o novo alvo");
        pad.buttonSouth.wasPressedThisFrame = false;
        pad.dpad.value = default;
        QuadroDosAlvos();
        pad.buttonSouth.wasPressedThisFrame = true;
        Ver(QuadroDosAlvos() == 3, "A confirma o alvo em foco");
        CostaUi.PreferredPad = anterior;
        for (int d = 0; d <= 120; d++)
        {
            var tv = CostaInterfaceNativa.PontuarFoco(300, d, 28, 65, 26, true);
            var pc = CostaInterfaceNativa.PontuarFoco(300, d, 28, 65, 26, false);
            Ver(tv.MesmoTrilho == (d <= 70) && tv.Custo <= pc.Custo &&
                !pc.MesmoTrilho && pc.Custo == 300f + 3f * d + d * d / 300f,
                "alinhamento e prioridade de TV, PC preservado");
        }
    }

    static Finger Novo(int id,float x,float y,bool inicio=true,bool fim=false,bool cancelar=false)
    {
        Finger dedo=new();
        dedo.touchId.value=id;
        dedo.position.value=dedo.startPosition.value=new(x,Screen.height-y);
        dedo.press.wasPressedThisFrame=inicio; dedo.press.wasReleasedThisFrame=fim;
        dedo.press.isPressed=!fim;
        dedo.phase.value=cancelar?TouchPhase.Canceled:fim?TouchPhase.Ended:inicio?TouchPhase.Began:TouchPhase.Moved;
        return dedo;
    }
    static void Dedos(params Finger[] amostras)=>Touchscreen.current=new(){touches=new(amostras)};

    static void ControleNoMapa()
    {
        Gamepad pad=Gamepad.current=new(){deviceId=240};
        Application.isFocused=true;
        GUI.enabled=true;
        Dedos();
        ++Time.frameCount;
        CostaUi.Update(false,scope:323);
        var entrada=new CostaEntradaMapa();
        entrada.Abrir();
        var dt=Time.unscaledDeltaTime;
        Time.unscaledDeltaTime=1f/60;
        (Vector2 Passo,float Zoom,bool Marcar) Ler()
        {
            ++Time.frameCount;
            return entrada.LerControle(pad);
        }
        pad.rightStick.value=new(1,0);
        pad.rightTrigger.value=1;
        pad.buttonWest.wasPressedThisFrame=true;
        Ver(entrada.LerControle(pad)==default,"mapa não herda o X remapeado");
        pad.buttonWest.wasPressedThisFrame=false;
        Ver(Ler()==default,"manche da câmera e acelerador em espera");
        pad.leftTrigger.value=1;
        pad.rightStick.value=default;
        Ver(Ler()==default,"dois gatilhos ativos não liberam zoom");
        pad.leftTrigger.value=0;
        pad.rightStick.value=new(1,0);
        var leste=Ler();
        Ver(Mathf.Approximately(leste.Passo.x,3f) && leste.Passo.y==0 && leste.Zoom==0 && !leste.Marcar,
            "leste como a seta de toque sem herdar RT");
        pad.rightTrigger.value=0;
        pad.rightStick.value=new(0,1);
        var norte=Ler();
        Ver(Mathf.Approximately(norte.Passo.y,3f) && norte.Passo.x==0 && norte.Zoom==0 && !norte.Marcar,
            "norte como a seta de toque");
        pad.rightStick.value=default;
        pad.rightTrigger.value=.75f;
        pad.buttonWest.wasPressedThisFrame=true;
        var c=Ler();
        Ver(c.Marcar && c.Zoom>0 && c.Passo==default,"gatilho e X após soltar");
        Ver(entrada.LerControle(pad)==default,"Repaint não repete X nem zoom");
        pad.deviceId++;
        Ver(Ler()==default,"outro controle não herda confirmação nem zoom");
        pad.buttonWest.wasPressedThisFrame=false;
        pad.rightTrigger.value=0;
        Ler();
        pad.leftTrigger.value=1;
        Ver(Ler().Zoom<0,"LT afasta");
        Application.isFocused=false;
        pad.buttonWest.wasPressedThisFrame=true;
        Ver(Ler()==default,"sem ação fora de foco");
        Application.isFocused=true;
        Ver(Ler()==default,"sem ação ao retomar");
        pad.leftTrigger.value=0;
        pad.buttonWest.wasPressedThisFrame=false;
        Ler();
        ++Time.frameCount;
        pad.buttonWest.wasPressedThisFrame=true;
        Ver(Ler()==default,"volta de outro painel não marca GPS");
        pad.enabled=false;
        Ver(Ler()==default,"controle desabilitado");
        pad.enabled=true;
        Ler();
        if (CostaTouch.Available)
        {
            Dedos(Novo(41,90,40));
            ++Time.frameCount;
            CostaUi.Update(false,scope:323);
            Ver(CostaUi.TouchPointer && entrada.LerControle(pad)==default,"o dedo tem prioridade sobre X");
            Dedos();
            ++Time.frameCount;
            CostaUi.Update(false,scope:323);
        }
        pad.buttonWest.wasPressedThisFrame=false;
        pad.rightStick.value=default;
        Ler();
        for (int i=0;i<250;i++) Ler();
        long antes=GC.GetAllocatedBytesForCurrentThread();
        for (int i=0;i<10000;i++) Ler();
        Ver(GC.GetAllocatedBytesForCurrentThread()==antes,"controle do mapa sem alocações na bancada");
        Time.unscaledDeltaTime=dt;
    }

    static void ToqueNoMapa()
    {
        var entrada = new CostaEntradaMapa();
        Screen.width=1280; Screen.height=720; Screen.safeArea=new(0,0,1280,720);
        var matriz = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(24,30,0), Quaternion.identity, new Vector3(2,2,1));
        Rect area = new(0,0,300,200);
        (Vector2 Delta, Vector2? Marcar) Ler(params Finger[] toques)
        {
            Dedos(toques);
            ++Time.frameCount;
            return entrada.LerToque(area,Screen.safeArea);
        }
        Dedos(Novo(1,64,90,fim:true));
        Ver(CostaEntradaMapa.TocouMiniMapa(area),"toque breve no minimapa");
        entrada.Abrir();
        Ver(entrada.LerToque(area,Screen.safeArea)==default,"abrir não marca destino no mesmo quadro");
        var cancelado=Novo(2,64,90,fim:true,cancelar:true);
        Ver(Ler(cancelado)==default && !CostaEntradaMapa.TocouMiniMapa(area),"toque cancelado entre quadros");
        var invasor=Novo(3,22,90);
        invasor.position.value=new(64,Screen.height-90);
        Ver(Ler(invasor)==default && !CostaEntradaMapa.TocouMiniMapa(area),"arrasto da câmera não abre o mapa");
        Ver(Ler(cancelado,Novo(4,64,90,fim:true)).Marcar==new Vector2(20,30),"toque na matriz do grupo");
        Ver(entrada.LerToque(area,Screen.safeArea)==default,"um toque rápido não se repete em Layout");
        Ler(Novo(5,64,90));
        Ver(Ler(Novo(6,110,120,fim:true),Novo(5,104,110,false)).Delta==new Vector2(20,10),
            "segundo dedo não rouba o dono em outro slot");
        Ver(Ler(Novo(5,64,90,false,true))==(new Vector2(-20,-10),(Vector2?)null),"volta após arrasto sem marcar");
        Ler(Novo(7,64,90));
        Ver(Ler(Novo(7,140,90))==default,"ID reciclado não desloca o mapa");
        Ver(Ler(Novo(7,140,90,false,true)).Marcar==new Vector2(58,30),"ID reciclado marca só o ponto novo");
        Ler(Novo(8,64,90));
        Ver(Ler(Novo(8,8,12))==default && Ler(Novo(8,64,90,false,true))==default,
            "ID reciclado fora da área não confirma o gesto anterior");
        Ler(Novo(9,64,90));
        Screen.safeArea=new(14,0,1252,720);
        Ver(Ler(Novo(9,64,90,false,true))==default,"recorte interrompe confirmação");
        Ler(Novo(10,64,90));
        area.width=420;
        Ver(Ler(Novo(10,64,90,false,true))==default,"abrir legenda interrompe confirmação");
        Ler(Novo(11,64,90));
        Application.isFocused=false;
        Ver(Ler(Novo(11,64,90,false))==default && !CostaEntradaMapa.TocouMiniMapa(area),"foco perdido");
        Application.isFocused=true;
        Ver(Ler(Novo(11,64,90,false,true))==default,"foco não restaura toque interrompido");
        Ler(Novo(12,64,90));
        ++Time.frameCount;
        Ver(Ler(Novo(12,64,90,false,true))==default,"voltar do diário não herda o toque");
        Ler(Novo(13,64,90));
        Dedos(Novo(13,64,90,false,true));
        ++Time.frameCount;
        Touchscreen.current.deviceId=42;
        Ver(entrada.LerToque(area,Screen.safeArea)==default,"reconexão da tela");
        Ler(Novo(14,64,90));
        Ver(Ler(Novo(14,float.NaN,90,false))==default && Ler(Novo(14,64,90,false,true))==default,
            "amostra inválida cancela, sem pin fantasma");
        Ler(Novo(15,64,90));
        Ver(Ler(Novo(15,64,90,false,true,true))==default,"cancelamento antes da soltura");
        Ler(Novo(16,64,90));
        Dedos(Novo(16,64,90,false));
        for (int i=0;i<250;i++) { ++Time.frameCount; entrada.LerToque(area,Screen.safeArea); }
        long antes=GC.GetAllocatedBytesForCurrentThread();
        for (int i=0;i<10000;i++) { ++Time.frameCount; entrada.LerToque(area,Screen.safeArea); }
        Ver(GC.GetAllocatedBytesForCurrentThread()==antes,"arrasto estável sem alocações na bancada");
        Ver(Ler(Novo(16,64,90,false,true)).Marcar==new Vector2(20,30),"o dedo ainda pertence ao gesto");
        GUI.matrix=matriz;
        Screen.safeArea=new(0,0,1280,720);
        Dedos();
    }

    static void ReconectarDupla()
    {
        var p1=new Gamepad {deviceId=101,added=false};
        var p2=new Gamepad {deviceId=102};
        var novo=Gamepad.current=new Gamepad {deviceId=103};
        CostaUi.PreferredPad=p1;
        var desligado = new Gamepad { deviceId = 104, enabled = false };
        Gamepad.all = new[] { p1, p2, desligado };
        Ver(!CostaUi.DuplaLocal(out var um, out var dois) && um == null && dois == null,
            "não iniciar 2P com controle desabilitado");
        Gamepad.all = new[] { p1, p2, desligado, novo };
        Ver(CostaUi.DuplaLocal(out um, out dois) && um == p2 && dois == novo, "dois controles ativos em ordem");
        CostaUi.AtribuirControleLocalAusente(ref p1, ref p2);
        Ver(p1.deviceId == 101 && p2.deviceId == 102, "nenhuma troca sem ação clara");
        novo.buttonSouth.wasPressedThisFrame = true;
        CostaUi.AtribuirControleLocalAusente(ref p1, ref p2);
        Ver(p1 == novo && p2.deviceId == 102, "A do controle livre só assume a vaga ausente");
        novo.buttonSouth.wasPressedThisFrame = false;
        p2.enabled = false;
        var substituto = new Gamepad { deviceId = 105 };
        Gamepad.all = new[] { p1, substituto };
        substituto.buttonSouth.wasPressedThisFrame = true;
        Application.isFocused = false;
        CostaUi.AtribuirControleLocalAusente(ref p1, ref p2);
        Ver(!p2.enabled, "não atribuir segundo controle em segundo plano");
        Application.isFocused = true;
        CostaUi.AtribuirControleLocalAusente(ref p1, ref p2);
        Ver(p2 == substituto && p1 == novo, "atribuir segundo controle sem tocar no primeiro");
        p1 = p2 = null;
        novo.buttonSouth.wasPressedThisFrame = true;
        Gamepad.all = new[] { novo };
        CostaUi.AtribuirControleLocalAusente(ref p1, ref p2);
        Ver(p1 == novo && p2 == null, "uma entrada de controle livre não toma duas vagas");
        Gamepad.all = new[] { novo, substituto };
        CostaUi.AtribuirControleLocalAusente(ref p1, ref p2);
        Ver(p1 == novo && p2 == substituto, "repõe as duas vagas com controles exclusivos");
        var sozinho = new Gamepad {deviceId=106};
        Gamepad.all = new[]{sozinho};
        Gamepad.current = sozinho;
        CostaUi.PreferredPad = null;
        CostaUi.ApenasTecladoNoMenuLocal = true;
        Ver(CostaUi.MenuPad == null, "P2 não navega o menu reservado ao P1 no teclado");
        p1 = p2 = null;
        sozinho.buttonSouth.wasPressedThisFrame = true;
        Time.frameCount++;
        CostaUi.AtribuirControleLocalAusente(ref p1, ref p2, primeiroUsaTeclado:true);
        Ver(p1 == null && p2 == sozinho && !CostaUi.Button(A,"Encerrar 2P",estilo), "reconectar único controle no P2 sem trocar P1");
        CostaUi.ApenasTecladoNoMenuLocal = false;
        Gamepad.all=Array.Empty<Gamepad>();
        CostaUi.PreferredPad=Gamepad.current=null;
    }

    static void MochilaDesktopOuTv(bool tv)
    {
        int vendas=0,ultimo=-2,saidas=0;
        var bolsa=new CostaBag();
        bolsa.AddLoot(0);
        var painel=new CostaBagPanel(null,null);
        painel.Open();
        Screen.width=740; Screen.height=525; Screen.safeArea=new(0,0,740,525);
        CostaUi.PreferredPad=null;
        Gamepad.current=tv?new(){deviceId=123}:null;
        Keyboard.current=new();
        Mouse.current=new();
        void QuadroDaLoja(EventType tipo=EventType.Repaint,int x=0,int y=0)
        {
            Event.current=new(){type=tipo,mousePosition=new(x,y),button=0};
            Mouse.current.leftButton.wasPressedThisFrame=tipo==EventType.MouseDown;
            Time.frameCount++; Time.unscaledTime+=.25f;
            CostaUi.Update(false,true,4,permitirTeclado:true,permitirPercurso:false);
            painel.Draw(bolsa,0,true,i=>{vendas++;ultimo=i;bolsa.Sell(i);},()=>saidas++);
        }
        if (tv)
        {
            var pad=Gamepad.current;
            pad.buttonSouth.wasPressedThisFrame=true;
            QuadroDaLoja();
            Ver(saidas==0 && vendas==0,"reconectar na mochila sem fechar");
            pad.buttonSouth.wasPressedThisFrame=false;
            QuadroDaLoja();
            float inicial=CostaItemPreview.Rotacao;
            pad.rightStick.value=new(1,-1);
            QuadroDaLoja();
            Ver(inicial!=CostaItemPreview.Rotacao,"analógico da TV gira o item");
            pad.rightStick.value=default;
            pad.buttonSouth.wasPressedThisFrame=true;
            QuadroDaLoja();
            Ver(saidas==1 && vendas==0,"inspecionar não desloca foco da saída");
        }
        else
        {
            QuadroDaLoja();
            Keyboard.current.endKey.wasPressedThisFrame=true;
            QuadroDaLoja();
            Ver(saidas==0 && vendas==0 && CostaUi.NavigatingWithPad,"End sem controle físico");
            Keyboard.current=new();
            Keyboard.current.enterKey.wasPressedThisFrame=true;
            GUI.rotulos=new List<string>();
            QuadroDaLoja();
            Ver(vendas==1 && ultimo==-1 && bolsa.Value==0,"venda de tudo no teclado");
            Ver(GUI.rotulos[^1]==CostaText.L("Total value  ", "Valor total  ")+CostaText.Money(0),
                "a venda atualiza o total no próprio desenho");
            GUI.rotulos=null;
            bolsa.AddLoot(0);
            Keyboard.current=new();
            QuadroDaLoja(EventType.MouseDown,110,150);
            QuadroDaLoja(EventType.MouseDrag,470,380);
            QuadroDaLoja(EventType.MouseUp,470,380);
            Ver(vendas==2 && ultimo==0,"venda unitária por arrasto do mouse");
            QuadroDaLoja(EventType.MouseDown,110,150);
            Application.isFocused=false;
            QuadroDaLoja();
            Application.isFocused=true;
            QuadroDaLoja(EventType.MouseUp,470,380);
            Ver(vendas==2 && saidas==0,"perda de foco cancela o arrasto do mouse");
        }
        painel.Release();
        Screen.width=1280; Screen.height=720; Screen.safeArea=new(0,0,1280,720);
    }

    static void Mochila()
    {
        int vendas=0,ultimo=-2;
        var bolsa=new CostaBag();
        bolsa.AddLoot(0);
        var painel=new CostaBagPanel(null,null);
        painel.Open();
        // A matriz de 740 × 525 do painel é identidade aqui. Primeira linha
        // em (44,140), área de venda em (411,358), botão tudo em (557,422).
        Screen.width=740; Screen.height=525; Screen.safeArea=new(0,0,740,525);
        void QuadroDaLoja(params Finger[] dedos)
        {
            Dedos(dedos);
            Time.frameCount++; Time.unscaledTime+=.25f;
            CostaUi.Update(false,true,4,permitirTeclado:true);
            painel.Draw(bolsa,0,true,i=>{vendas++;ultimo=i;},()=>throw new Exception("saída inesperada"));
        }
        QuadroDaLoja(Novo(51,110,150));
        QuadroDaLoja(Novo(51,470,380,false,true,true));
        Ver(vendas==0,"cancelar o arrasto no posto não vende");
        QuadroDaLoja(Novo(52,110,150));
        QuadroDaLoja(Novo(53,600,435),Novo(52,115,150,false));
        QuadroDaLoja(Novo(53,470,380,false,true),Novo(52,115,150,false));
        QuadroDaLoja(Novo(52,115,150,false,true));
        Ver(vendas==0,"segundo dedo não vende nem rouba arrasto");
        QuadroDaLoja(Novo(54,110,150));
        QuadroDaLoja(Novo(54,470,380,false));
        QuadroDaLoja(Novo(54,470,380,false,true));
        Ver(vendas==1 && ultimo==0,"soltura válida chama o vendedor uma vez");
        QuadroDaLoja(Novo(55,600,435,fim:true,cancelar:true));
        Ver(vendas==1,"toque cancelado em vender tudo");
        QuadroDaLoja(Novo(56,600,435));
        Ver(vendas==1,"vender tudo só na soltura");
        QuadroDaLoja(Novo(56,600,435,false,true));
        Ver(vendas==2 && ultimo==-1,"confirmar venda de tudo");
        QuadroDaLoja(Novo(57,110,150));
        QuadroDaLoja(Novo(57,460,380,fim:true));
        Ver(vendas==2,"um ID reciclado não finaliza a venda antiga");
        QuadroDaLoja(Novo(58,110,150));
        Screen.safeArea=new(12,0,720,525);
        QuadroDaLoja(Novo(58,480,380,false,true));
        Ver(vendas==2,"rotação ou recorte cancela a venda");
        painel.Release();
        Screen.width=1280; Screen.height=720; Screen.safeArea=new(0,0,1280,720);
    }

    static void RecorteAntesDaLeitura()
    {
        var seguro = Screen.safeArea;
        int escalaAnterior = CostaTvSettings.Hud;
        var hud = new CostaTouch();
        void Quadro(Finger dedo)
        {
            Dedos(dedo);
            hud.Update(true,false,false);
        }
        try
        {
            Quadro(Novo(8,179,590));
            var ativo = Novo(8,240,590,false);
            Screen.LeiturasDeAltura = 0;
            Dedos(ativo);
            hud.Update(true,false,false);
            Ver(Screen.LeiturasDeAltura == 1 && hud.Move.x > .95f,
                "captura do manche reaproveita a altura amostrada com o recorte");
            Event.current.type = EventType.Repaint;
            Screen.LeiturasDeAltura = 0;
            hud.Draw(false,false);
            Ver(Screen.LeiturasDeAltura == 1, "os botões compartilham a altura da mesma geometria no desenho");
            Quadro(ativo);
            Ver(hud.DedoOcupado(8) && hud.Move.x>.95f, "desenho sem alteração não solta o manche");

            // A altura pode mudar sem mexer no retângulo seguro. Atualize o
            // eixo Y no mesmo quadro sem cancelar o dedo dono do manche.
            Screen.height = 768;
            Quadro(Novo(8,240,638,false));
            Ver(hud.DedoOcupado(8) && hud.Move.x>.95f && MathF.Abs(hud.Move.y)<.01f,
                "nova altura com área útil igual realinha o manche sem perder a captura");
            Screen.height = 720;

            Screen.safeArea = new(40,24,1200,680);
            hud.Draw(false,false);
            hud.Draw(false,false);
            Quadro(ativo);
            bool recorteNeutralizou = !hud.DedoOcupado(8) && hud.Move==Vector2.zero;
            float eixoDepoisDoRecorte = hud.Move.x;
            Quadro(Novo(8,240,590,false,true));
            Quadro(Novo(9,207,574));
            Ver(hud.Pressed(CostaTouch.Control.Move) && hud.DedoOcupado(9),
                "novo dedo entra pela hitbox atualizada depois do recorte");

            Screen.safeArea = seguro;
            hud.ResetInput();
            Quadro(Novo(10,179,590));
            CostaTvSettings.MudarHud(3);
            hud.Draw(false,false);
            Quadro(Novo(10,238,590,false));
            bool faixaNeutralizou = !hud.DedoOcupado(10) && hud.Move==Vector2.zero;
            Ver(recorteNeutralizou && faixaNeutralizou,
                $"Draw→Update após recorte/faixa: cancelou {recorteNeutralizou}/{faixaNeutralizou}, eixo do recorte={eixoDepoisDoRecorte:0.###}");
        }
        finally
        {
            Screen.safeArea = seguro;
            CostaTvSettings.MudarHud(escalaAnterior-CostaTvSettings.Hud);
            hud.Release();
            Dedos();
        }
    }

    static void CameraEPedaisMobile()
    {
        var tela = Screen.safeArea;
        var faixa = CostaHudLayout.Current.AreaDosControles;
        for (int i = 0; i < 8; i++)
        {
            float esperado = (i & 4) != 0 || (i & 1) == ((i >> 1) & 1) ? 0f : (i & 1) != 0 ? 1f : -1f;
            Ver(CostaTouch.ResolverPedais((i & 1) != 0, (i & 2) != 0, (i & 4) != 0) == esperado,
                "acelerador, ré e freio nunca entram em conflito");
        }
        Vector2 Ponto(float x, float y) => new(tela.xMin + tela.width * x, tela.yMax - tela.height * y);
        foreach (bool canhoto in new[] { false, true })
        {
            Ver(CostaTouch.AreaLivreDaCamera(tela, faixa, Ponto(.50f, .24f), canhoto), "arrasto na parte alta livre");
            Ver(!CostaTouch.AreaLivreDaCamera(tela, faixa, Ponto(.10f, .24f), canhoto), "não captura o minimapa");
            Ver(!CostaTouch.AreaLivreDaCamera(tela, faixa, Ponto(.50f, .02f), canhoto), "não captura gesto do sistema");
            Ver(!CostaTouch.AreaLivreDaCamera(tela, faixa, Ponto(canhoto ? .714f : .286f, .77f), canhoto),
                "a câmera não rouba a coluna do chat");
        }

        foreach (var dimensao in new[] { (960, 540), (1280, 720), (2340, 1080), (1080, 2340) })
        foreach (float fator in new[] { .8f, 1f, 1.3f })
        {
            int w = dimensao.Item1, h = dimensao.Item2;
            var layout = new CostaHudLayout(Plataforma.Android, new Rect(19, 13, w - 63, h - 40), w, h, fator, 0);
            var segura = layout.Safe.Area;
            var botoes = layout.AreaDosControles;
            Vector2 Local(float x, float y) => new(segura.xMin + segura.width*x, segura.yMax - segura.height*y);
            bool Gira(float x, float y) => CostaTouch.AreaLivreDaCamera(segura, botoes, Local(x,y), false, layout.Safe.Scale);
            float faixaRelativa = (segura.yMax - botoes.yMax) / segura.height;
            float y = faixaRelativa * .80f;
            Ver(!Gira(.50f, .04f) && !Gira(.50f, .995f),
                "não capturar gestos do sistema mesmo em recortes extremos");
            if (y >= .08f)
            {
                Ver(Gira(.50f, y) && !Gira(.10f, y) && !Gira(.90f, y),
                    "manter faixas do mapa e dos medidores");
                Ver(Gira(.29f, y) && Gira(.71f, y), "câmera ganha área sem tomar outras colunas");
            }
        }

        var hud = new CostaTouch();
        void Dirigir(bool passageiro, params Finger[] dedos)
        {
            Dedos(dedos);
            hud.Update(true, true, false, passageiro: passageiro);
        }
        Finger Pegar(int id, float x, float y, bool novo = true)
        {
            var p = Ponto(x, y);
            return Novo(id, p.x, Screen.height - p.y, novo);
        }
        Dirigir(false, Pegar(81,.14f,.82f), Pegar(82,.94f,.88f), Pegar(83,.29f,.24f));
        var camera = Pegar(83,.60f,.24f,false);
        camera.delta.value = new(18, 3);
        Dirigir(false, camera, Pegar(82,.94f,.88f,false), Pegar(81,.20f,.82f,false));
        Ver(hud.Move.x > .5f && hud.Look == new Vector2(18, 3) && hud.EixoDosPedais == 1f,
            "três dedos: volante, acelerador e câmera ao mesmo tempo e em outra ordem");
        Dirigir(false, Pegar(84,.65f,.88f), Pegar(81,.20f,.82f,false), camera);
        Ver(hud.Look.x == 18f && hud.EixoDosPedais == -1f, "soltar aceleração e tocar ré não interrompe a câmera");
        Dirigir(false, Pegar(85,.80f,.88f), Pegar(84,.65f,.88f,false));
        Ver(hud.EixoDosPedais == 0f && hud.Down(CostaTouch.Control.Jump), "freio vence a ré");
        Dirigir(true, Pegar(86,.94f,.88f));
        Ver(!hud.PedalAtivo && !hud.Down(CostaTouch.Control.Move), "passageiro não pilota");
        var preferencias = CostaPreferencias.Dados;
        preferencias["CostaTouchCarroPosX3"] = .90f; // Freio de fábrica antigo
        preferencias["CostaTouchCarroPosY3"] = .84f;
        preferencias["CostaTouchCarroPosX5"] = .48f; // Saída personalizada
        preferencias["CostaTouchCarroPosY5"] = .75f;
        hud = new CostaTouch();
        Dirigir(false, Pegar(87,.80f,.88f), Pegar(88,.94f,.88f), Pegar(89,.48f,.75f));
        Ver(hud.Down(CostaTouch.Control.Jump) && hud.Down(CostaTouch.Control.Accelerate) &&
            hud.Down(CostaTouch.Control.Use), "freio antigo migra; o controle de saída personalizado não muda");
        preferencias.Remove("CostaTouchCarroPosX3");
        preferencias.Remove("CostaTouchCarroPosY3");
        preferencias.Remove("CostaTouchCarroPosX5");
        preferencias.Remove("CostaTouchCarroPosY5");
        Dedos();
    }

    static void DonoDoToqueEmJogo()
    {
        var hud=new CostaTouch();
        var falhas=new List<string>();
        void VerPosse(bool ok,string caso) { if (!ok) falhas.Add(caso); }
        void Jogar(int tela, bool habilitada, bool adicionada, params Finger[] dedos)
        {
            Dedos(dedos);
            Touchscreen.current.deviceId=tela;
            Touchscreen.current.enabled=habilitada;
            Touchscreen.current.added=adicionada;
            hud.Update(true,false,false);
        }
        Jogar(101,true,true,Novo(4,179,590));
        VerPosse(hud.Down(CostaTouch.Control.Move) && hud.Pressed(CostaTouch.Control.Move),"captura inicial do manche");
        Jogar(101,true,true,Novo(4,239,590,false));
        VerPosse(hud.Move.x>.95f,"manche original segue respondendo");
        Jogar(102,true,true,Novo(4,239,590,false));
        VerPosse(!hud.Down(CostaTouch.Control.Move) && hud.Move==Vector2.zero && !hud.DedoOcupado(4),
            "outra tela com ID de contato igual não herda aceleração/movimento");
        Jogar(102,true,true,Novo(4,179,590));
        VerPosse(hud.Pressed(CostaTouch.Control.Move),"novo toque na tela substituta");
        Jogar(102,false,true,Novo(4,239,590,false));
        VerPosse(hud.Move==Vector2.zero && !hud.Down(CostaTouch.Control.Move),"tela desabilitada não segura o manche");
        Jogar(102,true,true,Novo(4,239,590,false));
        VerPosse(!hud.Down(CostaTouch.Control.Move),"reativar a tela não retoma gesto antigo");
        Jogar(102,true,true,Novo(5,179,590));
        Jogar(102,true,false,Novo(5,239,590,false));
        VerPosse(!hud.Down(CostaTouch.Control.Move) && hud.Move==Vector2.zero,"tela removida não move");
        Jogar(103,true,true,Novo(6,179,590));
        Application.isFocused=false;
        Jogar(103,true,true,Novo(6,239,590,false));
        Application.isFocused=true;
        Jogar(103,true,true,Novo(6,239,590,false));
        VerPosse(!hud.Down(CostaTouch.Control.Move) && hud.Move==Vector2.zero,"foco não restaura gesto velho");
        Jogar(103,true,true,Novo(11,179,590),Novo(12,1203,648));
        var um=Novo(11,239,590,false);
        var dois=Novo(12,1203,648,false);
        var extra=Novo(13,1203,648);
        extra.delta.value=new(24,-7);
        Jogar(103,true,true,extra,dois,um);
        VerPosse(hud.Down(CostaTouch.Control.Jump) && !hud.Pressed(CostaTouch.Control.Jump) &&
            hud.Move.x>.95f && hud.Look==Vector2.zero && !hud.DedoOcupado(13),
            "segundo dedo sobre o pulo não rouba câmera nem manche");
        var arrastou=Novo(13,665,422,false);
        arrastou.delta.value=new(-25,6);
        Jogar(103,true,true,um,arrastou,Novo(12,1203,648,false,true));
        VerPosse(hud.Look==Vector2.zero && !hud.Down(CostaTouch.Control.Jump),"arrastar dedo ignorado não vira comando");
        var camera=Novo(14,665,422);
        camera.delta.value=new(7,8);
        Jogar(103,true,true,um,camera,Novo(15,1203,648));
        VerPosse(hud.Pressed(CostaTouch.Control.Jump) && hud.Move.x>.95f && hud.Look==new Vector2(7,8),
            "câmera em área livre continua junto do manche e pulo");
        Jogar(104,true,true,um,Novo(14,700,420,false));
        VerPosse(hud.Look==Vector2.zero && hud.Move==Vector2.zero && !hud.DedoOcupado(14),
            "trocar a tela descarta também o dono da câmera");
        // Preferência antiga sobreposta, aceita pelo editor: os dois
        // comandos continuam utilizáveis e um terceiro dedo não gira a câmera.
        var preferencias=CostaPreferencias.Dados;
        preferencias["CostaTouchPosX8"]=.94f;
        preferencias["CostaTouchPosY8"]=.90f;
        hud=new CostaTouch();
        Jogar(105,true,true,Novo(31,1203,648));
        VerPosse(hud.Pressed(CostaTouch.Control.Reload),"botão por cima no layout legado");
        Jogar(105,true,true,Novo(31,1203,648,false),Novo(32,1203,648));
        VerPosse(hud.Down(CostaTouch.Control.Reload) && hud.Pressed(CostaTouch.Control.Jump),
            "outra ação livre do layout legado mantém o toque");
        var terceiro=Novo(33,1203,648);
        terceiro.delta.value=new(14,12);
        Jogar(105,true,true,Novo(31,1203,648,false),Novo(32,1203,648,false),terceiro);
        VerPosse(hud.Look==Vector2.zero && !hud.DedoOcupado(33),"pilha de botões cheia ainda não aciona câmera");
        preferencias.Remove("CostaTouchPosX8");
        preferencias.Remove("CostaTouchPosY8");
        Dedos();
        Ver(falhas.Count==0,"continuidade de toques: "+string.Join("; ",falhas));
    }

    static void Toque()
    {
        Ver(CostaUi.DicasDeToque,"Android");
        Mochila();
        Dedos(Novo(1,20,20,fim:true));
        Ver(Quadro()==1,"toque completo entre atualizações");
        Dedos(Novo(2,20,20)); Ver(Quadro()==0,"não acionar no início");
        Dedos(Novo(3,400,360),Novo(2,20,20,false)); Quadro();
        Ver(CostaUi.Hovering(A),"segundo dedo não rouba o gesto");
        Dedos(Novo(3,400,360,false,true),Novo(2,20,20,false,true));
        Ver(Quadro()==1,"apenas o dono pode confirmar");
        Dedos(Novo(4,20,20)); Quadro();
        Dedos(Novo(4,250,150,false)); Quadro();
        Dedos(Novo(4,20,20,false,true)); Ver(Quadro()==0,"arrasto de ida e volta");
        Dedos(Novo(5,20,20)); Quadro();
        Dedos(Novo(5,20,20,false,true,true)); Ver(Quadro()==0,"cancelamento");
        Dedos(Novo(6,20,20)); Quadro();
        Dedos(Novo(6,20,20,false,true)); Ver(Quadro(333)==0,"troca de escopo");
        Dedos(Novo(6,20,20)); Quadro();
        Screen.safeArea=new(60,10,1200,690);
        Dedos(Novo(6,20,20,false,true)); Ver(Quadro()==0,"recorte mudou no mesmo tamanho de tela");
        Screen.safeArea=new(0,0,1280,720);
        var interrompido=Novo(7,20,20,fim:true,cancelar:true);
        Dedos(interrompido);
        Ver(Quadro(soltar:false)==0 && CostaUi.TouchPointer && !CostaUi.Hovering(A),"ritmo ignora toque abortado entre quadros");
        Dedos(interrompido,Novo(8,400,360,fim:true));
        Ver(Quadro(soltar:false)==2,"cancelamento não bloqueia novo toque imediato");
        Dedos(Novo(7,20,20)); Ver(Quadro(soltar:false)==1,"ritmo ainda imediato");
        Dedos(Novo(8,118,95)); Quadro();
        Dedos(Novo(8,450,350,false)); Ver(Quadro()==0 && valor==1,"captura de slider fora do alvo");
        Dedos(Novo(8,12,20,false,true)); Ver(Quadro()==0 && valor==0,"não ativar botão ao soltar slider");
        Dedos(Novo(9,20,20)); Quadro();
        Dedos(Novo(9,200,92,false)); Quadro(); Ver(valor==0,"não iniciar slider por arrasto de botão");
        Dedos();
        Quadro();
        var hud=new CostaTouch();
        Dedos(Novo(92,1203,648,fim:true));
        hud.Update(true,false,false);
        Ver(hud.Pressed(CostaTouch.Control.Jump), "o antigo painel não rouba mais o salto");
        Dedos(); hud.Update(true,false,false);
        Dedos(Novo(10,1203,648,fim:true,cancelar:true)); hud.Update(true,false,false);
        Ver(!hud.Pressed(CostaTouch.Control.Jump),"toque cancelado pelo sistema no primeiro quadro");
        Dedos(Novo(10,1203,648,fim:true)); hud.Update(true,false,false);
        Ver(hud.Pressed(CostaTouch.Control.Jump) && !hud.DedoOcupado(10),"tap rápido não prende dedo");
        // A ordem dos slots não é a ordem dos eventos. O novo dono do botão
        // deve ser aceito mesmo se o antigo vier no final ou sumir sem Ended.
        foreach (int caso in new[] {0,1,2,3})
        {
            hud.ResetInput();
            Dedos(Novo(15,1203,648),Novo(16,179,590)); hud.Update(true,false,false);
            var novo=Novo(17,1203,648);
            var antigo=Novo(15,1203,648,false,true,cancelar:caso==2);
            var manche=Novo(16,239,590,false);
            if (caso==0) Dedos(antigo,novo,manche);
            else if (caso==3) Dedos(novo,manche);
            else Dedos(novo,manche,antigo);
            hud.Update(true,false,false);
            Ver(hud.Pressed(CostaTouch.Control.Jump) && !hud.DedoOcupado(15) && hud.DedoOcupado(17)
                && hud.Move.x>.95f,$"troca de dedo no pulo sem soltar o manche: {caso}");
            novo=Novo(17,1263,590,false);
            novo.delta.value=new(60,58);
            Dedos(novo,manche); hud.Update(true,false,false);
            Ver(hud.Down(CostaTouch.Control.Jump) && !hud.Pressed(CostaTouch.Control.Jump)
                && hud.Look==Vector2.zero && hud.Move.x>.95f,"pulo não vira arrasto de câmera");
        }
        hud.ResetInput();
        Dedos(Novo(31,665,422)); hud.Update(true,false,false);
        var olhar=Novo(32,685,422);
        olhar.delta.value=new(4,7);
        Dedos(olhar,Novo(31,665,422,false,true)); hud.Update(true,false,false);
        Ver(hud.Look==new Vector2(4,7) && hud.DedoOcupado(32) && !hud.DedoOcupado(31),
            "troca de dedo da câmera no mesmo quadro");
        Dedos(Novo(32,1203,648),Novo(32,665,422,false,true)); hud.Update(true,false,false);
        Ver(hud.Pressed(CostaTouch.Control.Jump) && hud.Look==Vector2.zero && hud.DedoOcupado(32),
            "slot antigo não desfaz ID reciclado no novo botão");
        Dedos(Novo(32,1203,648,false));
        hud.Update(true,false,false);
        Ver(hud.Down(CostaTouch.Control.Jump) && !hud.Pressed(CostaTouch.Control.Jump),"ID reciclado continua no novo botão");
        Dedos(Novo(32,1203,648,false),Novo(33,238,590,false),Novo(34,630,450,false));
        for(int i=0;i<100;i++) hud.Update(true,false,false);
        long alocado=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<10000;i++) hud.Update(true,false,false);
        Ver(GC.GetAllocatedBytesForCurrentThread()==alocado,"captura em estado estável não aloca na bancada");
        // A captura só precisa do ID uma vez por quadro, e apenas o manche usa
        // a posição corrente. Uma tela maior não pode truncar contatos.
        var muitos=Enumerable.Range(1,70).Select(i=>Novo(i,1203,648)).ToArray();
        muitos[^1]=Novo(70,179,590);
        Dedos(muitos);
        hud.ResetInput(); hud.Update(true,false,false);
        Ver(hud.DedoOcupado(70) && hud.Pressed(CostaTouch.Control.Move),"manche no último slot");
        foreach(var dedo in muitos) dedo.press.wasPressedThisFrame=false;
        hud.Update(true,false,false);
        Ver(muitos.All(d=>d.touchId.leituras==2) && muitos.Take(69).All(d=>d.position.leituras==0) &&
            muitos[^1].position.leituras==2,"uma leitura por ID e posição só no manche");
        alocado=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<1000;i++)hud.Update(true,false,false);
        Ver(GC.GetAllocatedBytesForCurrentThread()==alocado,"sem alocações recorrentes com 70 contatos");
        Dedos(); hud.Update(true,false,false);
        Ver(!hud.DedoOcupado(70) && !hud.Down(CostaTouch.Control.Move) &&
            !hud.Pressed(CostaTouch.Control.Move) && hud.Move==Vector2.zero && hud.Look==Vector2.zero,
            "quadro vazio limpa posse, acionamentos e eixos após muitos contatos");
        hud.ResetInput();
        Dedos(Novo(10,179,590)); hud.Update(true,false,false);
        Ver(hud.Down(CostaTouch.Control.Move),"manche");
        Dedos(Novo(10,239,590,false)); hud.Update(true,false,false);
        Ver(hud.Move.x>.95f,"manche deslocado");
        Screen.safeArea=new(60,10,1200,690);
        hud.Update(true,false,false);
        Ver(hud.Move==Vector2.zero && !hud.Down(CostaTouch.Control.Move),"mudança da área segura");
        Dedos(Novo(11,1268,420)); hud.Update(true,false,false);
        Ver(!hud.DedoOcupado(11),"fora do recorte");
        Dedos();
        Screen.safeArea=new(0,0,1280,720);
        hud.Update(false,false,false);
        // Toca em Canhoto no editor real; cancela, repete e salva.
        bool Editor(float x,float y,int id)
        {
            float faixa=Screen.height-CostaHudLayout.Current.AreaDosControles.height;
            var e=new CostaInterfaceNativa.Editor(Screen.width,Screen.height,faixa,false);
            Dedos(Novo(id,(e.X+x)*e.Escala,(e.Y+y)*e.Escala,fim:true));
            Time.frameCount++; Time.unscaledTime+=.25f;
            CostaUi.Update(false,true,221);
            return hud.DrawEditor();
        }
        bool Arrastar(params Finger[] amostras)
        {
            Dedos(amostras);
            Time.frameCount++; Time.unscaledTime+=.25f;
            CostaUi.Update(false,true,221);
            return hud.DrawEditor();
        }
        Ver(!Arrastar(Novo(20,179,590)) && !Arrastar(Novo(20,1203,648,false)) &&
            !Arrastar(Novo(20,1203,648,false,true)) && !Editor(590,165,21),
            "sobreposição do manche com o pulo impede salvar");
        Ver(Editor(440,165,22) && !hud.AnalogoNaDireita(false),"cancelar desfaz arrasto");
        Ver(!Arrastar(Novo(20,179,590)) && !Arrastar(Novo(20,500,575,false)) &&
            !Arrastar(Novo(20,500,575,false,true)) && Editor(590,165,21),"arrastar para posição livre e salvar");
        var editado=new CostaTouch();
        Dedos(Novo(23,500,575)); editado.Update(true,false,false);
        Ver(editado.Down(CostaTouch.Control.Move),"manche personalizado recuperado");
        Ver(!Editor(85,110,22) && Editor(590,165,23),"restaurar padrão");
        Ver(!Editor(590,110,12) && hud.AnalogoNaDireita(false),"canhoto");
        Ver(Editor(440,165,13) && !hud.AnalogoNaDireita(false),"cancelar restaura");
        Ver(!Editor(590,110,14) && Editor(590,165,15),"salvar");
        Ver(new CostaTouch().AnalogoNaDireita(false),"preferência persistida");
        Ver(!new CostaTouch().AnalogoNaDireita(true),"perfil de direção independente");
        foreach (var (w,h) in new[]{(640,360),(1920,1080),(1024,768),(540,960),(2340,1080)})
        foreach (int preset in new[]{0,1,2,3})
        foreach (bool carro in new[]{false,true})
        foreach (int escala in new[]{0,3})
        {
            Screen.width=w; Screen.height=h;
            Screen.safeArea=new(0,0,w,h);
            CostaTvSettings.MudarHud(escala==0 ? -3 : 3);
            CostaPreferencias.Dados.Clear();
            hud=new CostaTouch();
            if (carro) Ver(!Editor(440,25,16),"motorista");
            Ver(!Editor(85+preset*171,110,17),"selecionar layout");
            Ver(Editor(590,165,18),$"preset {preset} em {w}x{h}, veículo={carro}, escala={escala}");
            var salvo=new CostaTouch();
            Ver(salvo.AnalogoNaDireita(carro)==(preset==3) && !salvo.AnalogoNaDireita(!carro),
                "canhoto sem contaminar modo adjacente");
            if (preset==1 && !carro)
            {
                Dedos(Novo(62,w*.40f,h*.48f),
                    Novo(63,w*.14f,h*.82f),Novo(64,w*.81f,h*.48f));
                salvo.Update(true,false,false,reinicioMissao:true);
                Ver(salvo.Pressed(CostaTouch.Control.Retry) &&
                    salvo.Pressed(CostaTouch.Control.Move) && salvo.Pressed(CostaTouch.Control.Aim),
                    $"garra: repetição, manche e mira independentes em {w}x{h}");
                Dedos();
            }
        }
    }
}
