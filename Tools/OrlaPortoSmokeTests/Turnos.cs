using CostaLivre;
using static CostaLivre.CostaOrlaPorto;
using static CostaLivre.CostaLinha02;

internal static partial class Program
{
    private static Contexto Situacao(bool solo = true, bool ocupado = false, bool campanha = false, bool gps = false,
        bool pausa = false, int slot = 0, string no = "contato", string curso = "a", int etapa = 0) =>
        new(solo,ocupado,campanha,gps,pausa,slot,no,curso,etapa);

    // Caminhos em metros e relógio injetado no núcleo real. Não há simulação de
    // suspensão, frenagem, câmera de terceira pessoa nem renderização neste teste.
    private sealed class Percurso
    {
        internal CostaLinha02 Rota = new();
        internal Ponto Pos = Mural;
        internal readonly int Hz;
        internal readonly float Noite, Chuva;
        internal int Marcos, Finais;
        internal Resultado Ultimo;
        private readonly Contexto contexto = Situacao();

        internal Percurso(Turno modo, int hz, float noite, float chuva)
        {
            Hz = hz;
            Noite = noite;
            Chuva = chuva;
            Confere(Rota.Iniciar(modo,contexto) && !Rota.Iniciar(modo,contexto), "adesão única");
            Confere(Rota.Destino.Distancia2(Mural.X,Mural.Z) < .001f, "começa no mural da sede");
            Parar(1.2f,y:3.3f);
            Confere(!Rota.Assinado, "não assina por cima do telhado");
            Parar(1.2f);
            Confere(Rota.Assinado && Rota.Etapa == 0 && Ultimo == Resultado.Assinou, "assina na sala");
        }

        internal Resultado Tick(Meio meio = Meio.APe, float y = .04f, float velocidade = 0f, bool quadro = false, int carro = 2)
        {
            var r = Rota.Avancar(contexto,new Amostra(Pos,y,1f/Hz,meio,meio == Meio.Carro ? carro : -1,
                velocidade,Noite,Chuva,quadro));
            if (r == Resultado.Etapa) Marcos++;
            if (r == Resultado.Fim) Finais++;
            if (r != Resultado.Nada) Ultimo = r;
            return r;
        }

        internal void Parar(float tempo, bool quadro = false, float y = .04f, Meio meio = Meio.APe)
        {
            for (int i = 0; i < Math.Ceiling(tempo*Hz); i++) Tick(meio, y, quadro:quadro);
        }
        internal void Ir(Ponto fim, Meio meio = Meio.APe, float velocidade = 3f)
        {
            Ponto inicio = Pos;
            int n = (int)Math.Ceiling(Math.Sqrt(Pos.Distancia2(fim.X,fim.Z))*Hz/velocidade);
            for (int i = 1; i <= n; i++)
            {
                Pos = new(inicio.X + (fim.X-inicio.X)*i/n, inicio.Z + (fim.Z-inicio.Z)*i/n);
                Tick(meio,velocidade:velocidade);
            }
        }
        internal void Caminhar(params Ponto[] alvos)
        {
            foreach (Ponto p in alvos)
            {
                Passa(.36f,1.82f,Pos,p);
                Ir(p);
            }
        }
        internal void Dirigir(float velocidade, params Ponto[] alvos)
        {
            foreach (Ponto p in alvos)
            {
                Passa(1.1f,2.10f,Pos,p);
                Ir(p,Meio.Carro,velocidade);
            }
        }
        internal void Sair() => Caminhar(new(38f,44.02f),Clube.Sul,new(38f,PasseioZ));
        internal void Porto() => Caminhar(new(25.67f,PasseioZ),new(23.8f,FaixaLesteZ),new(FaixaPortoX,FaixaLesteZ),
            new(FaixaPortoX,23.26f));
        internal void Balcao()
        {
            Sair(); Porto();
            Caminhar(new(6.75f,14.38f),Camara.Norte,BalcaoFrio);
            Parar(1f);
            Confere(Rota.ComGelo && Rota.Etapa == 1, "retirou lote dentro da câmara");
        }
        internal void ChegarAoCarro()
        {
            Sair();
            Caminhar(new(25.67f,PasseioZ),new(23.8f,FaixaLesteZ),new(18,FaixaLesteZ),new(18,44));
            Dirigir(6f,new(15.75f,41),CostaVidaDaOrla.Volta[0]);
        }
    }

    private static void TestarTurnos()
    {
        var livre = Situacao();
        Ponto lanchonete = new(-28,44), clube = new(38,40);
        bool Bloqueio(Ponto p) => p.Distancia2(lanchonete.X,lanchonete.Z) < 68f*68f;
        bool dentroDoRaio = Bloqueio(clube) && Bloqueio(Mural);
        Confere(clube.Distancia2(-28,44) == 4372f && Math.Abs(Math.Sqrt(4372)-66.1211) < .001,
            "66,121 m da lanchonete até a sede (66 m em X e 4 m em Z)");
        Confere(Bloqueio(new(39.999f,44)) && !Bloqueio(new(40,44)) && !Bloqueio(new(40.001f,44)),
            "limite estrito de 68 m da campanha");
        var oferta = new CostaLinha02();
        var antesDoAceite = Situacao(campanha:Contexto.PriorizarCampanha(false,dentroDoRaio,true,true,0));
        var depoisDoAceite = Situacao(ocupado:true,campanha:Contexto.PriorizarCampanha(false,dentroDoRaio,false,true,0));
        Confere(oferta.Iniciar(Turno.Giro,antesDoAceite) && !oferta.Compativel(depoisDoAceite) &&
            oferta.Avancar(depoisDoAceite,default) == Resultado.Interrompido, "aceite interrompe a rota opcional");
        Confere(dentroDoRaio && !Contexto.PriorizarCampanha(false,dentroDoRaio,true,true,0),
            "a primeira oferta ainda não aceita deixa a sede acessível");
        Confere(Contexto.PriorizarCampanha(true,true,true,true,0), "contato próximo tem prioridade");
        Confere(Contexto.PriorizarCampanha(false,true,false,true,0), "frete aceito");
        Confere(Contexto.PriorizarCampanha(false,true,true,false,0), "outra etapa próxima");
        Confere(Contexto.PriorizarCampanha(false,true,true,true,12), "etapa cronometrada");
        Confere(!Contexto.PriorizarCampanha(false,false,false,false,0), "percurso livre sem conflito");
        foreach (var bloqueio in new[] { Situacao(solo:false),Situacao(ocupado:true),Situacao(campanha:true),Situacao(gps:true) })
        {
            var r = new CostaLinha02();
            Confere(!r.Iniciar(Turno.Gelo,bloqueio), "precedência da rede, atividade, campanha ou GPS");
            Confere(r.Iniciar(Turno.Gelo, livre), "contato ainda distante em passeio livre");
            Confere(!r.Compativel(bloqueio) && r.Avancar(bloqueio,default) == Resultado.Interrompido && !r.Ativa,
                "novo objetivo prevalece antes do quadro");
        }
        foreach (var outro in new[] { Situacao(slot:1),Situacao(etapa:1),Situacao(no:"outra"),Situacao(curso:"b") })
        {
            var r = new CostaLinha02();
            r.Iniciar(Turno.Postais,livre);
            Confere(r.Avancar(outro,default) == Resultado.Interrompido && !r.Ativa, "não migra entre etapas, execuções ou saves");
        }
        Confere(!Postal.EmQuadro(.5f,.5f,-1,true) && !Postal.EmQuadro(.5f,.5f,2,false) &&
            !Postal.EmQuadro(.22f,.5f,4,true) && !Postal.EmQuadro(float.NaN,.5f,2,true) &&
            Postal.EmQuadro(.5f,.5f,8,true), "frente, visibilidade e centralização do postal");
        Confere(Limite(.419f) == 36 && Limite(.42f) == 30, "limite de chuva");

        foreach (int hz in new[] { 30,45,60,120 })
        {
            int geloAoSol = 0;
            foreach (var clima in new[] { (0f,0f),(1f,0f),(0f,.8f),(1f,.8f) })
            {
                var gelo = new Percurso(Turno.Gelo,hz,clima.Item1,clima.Item2);
                gelo.Balcao();
                gelo.Caminhar(Camara.Norte,new(6.75f,14.38f),new(FaixaPortoX,23.26f),new(FaixaPortoX,FaixaLesteZ),
                    new(23.8f,FaixaLesteZ),new(25.67f,PasseioZ),Abrigo);
                int antes = gelo.Rota.Gelo;
                if (clima == (0f,0f)) geloAoSol = antes;
                else Confere(antes > geloAoSol,"chuva ou noite preservam mais gelo");
                gelo.Parar(1f);
                Confere(gelo.Rota.Gelo > antes && gelo.Rota.Etapa == 2, "reposição única na sombra");
                gelo.Caminhar(new(59.98f,PasseioZ),new(59.98f,64),Feira);
                gelo.Parar(3f);
                Confere(gelo.Finais == 1 && gelo.Marcos == 2 && !gelo.Rota.Ativa, "entrega única");

                var foto = new Percurso(Turno.Postais,hz,clima.Item1,clima.Item2);
                foto.Sair();
                foto.Caminhar(Album[0].Mirante);
                foto.Parar(.7f,true); foto.Parar(.4f,false); foto.Parar(.7f,true);
                Confere(foto.Rota.Etapa == 0, "quebra de enquadramento reinicia a espera");
                foto.Parar(1f,true);
                foto.Porto();
                foto.Caminhar(Album[1].Mirante); foto.Parar(1.4f,true);
                foto.Caminhar(Album[2].Mirante); foto.Parar(1.4f,false);
                Confere(foto.Rota.Ativa && foto.Rota.Etapa == 2, "sem enquadramento não basta chegar");
                foto.Parar(2.6f,true);
                Confere(foto.Marcos == 2 && foto.Finais == 1, "três postais em ordem");

                var giro = new Percurso(Turno.Giro,hz,clima.Item1,clima.Item2);
                giro.ChegarAoCarro();
                var v = CostaVidaDaOrla.Volta;
                giro.Dirigir(6f,Portoes[0],v[1],Portoes[1],v[2],Portoes[2],v[3],Portoes[3],v[0]);
                giro.Parar(45f,meio:Meio.Carro); // cabe uma parada longa no sinal antes do retorno
                giro.Dirigir(6f,Portoes[4]);
                Confere(giro.Marcos == 4 && giro.Finais == 1 && giro.Rota.Duracao > 78f && giro.Rota.Duracao < 82f,
                    "cinco portões em ordem, com parada no sinal");
            }
        }
        VerificarFalhas();
    }

    private static void VerificarFalhas()
    {
        var p = new Percurso(Turno.Gelo,60,0,0);
        p.Balcao();
        float tempo = p.Rota.Duracao;
        var congelado = Situacao(pausa:true);
        for (int i = 0; i < 600; i++) p.Rota.Avancar(congelado,new(p.Pos,.04f,.1f,Meio.APe,-1,0,0,0,false));
        Confere(p.Rota.Duracao == tempo && p.Rota.ComGelo,"pausa congela o relógio");
        p.Caminhar(Camara.Norte,new(6.75f,15.65f));
        p.Parar(70);
        Confere(p.Ultimo == Resultado.Derreteu && p.Rota.Ativa && p.Rota.Assinado && p.Rota.Etapa == 0,
            "derretimento exige novo lote, não repetir a inscrição");
        p.Caminhar(Camara.Norte,BalcaoFrio);
        p.Parar(1f);
        Confere(p.Tick(Meio.Carro) == Resultado.Derreteu && !p.Rota.ComGelo,"sem entrega motorizada");
        p.Pos = Feira;
        Confere(p.Tick() == Resultado.Interrompido && p.Finais == 0,"salto de posição não entrega");
        var carro = new Percurso(Turno.Giro,30,0,.9f);
        carro.ChegarAoCarro();
        carro.Dirigir(9f,new Ponto(35f,26.75f));
        Confere(carro.Ultimo == Resultado.Velocidade && carro.Marcos == 0,"32,4 km/h não valem na chuva");
        carro.Dirigir(6f,new Ponto(24f,26.75f));
        Confere(carro.Ultimo == Resultado.Contramao && carro.Marcos == 0,"portão em direção contrária");
        carro.Ir(new(35f,26.75f),Meio.Moto,6f);
        Confere(carro.Marcos == 0,"moto não substitui o carro");
        carro.Dirigir(6f,new Ponto(24f,26.75f),new(35f,26.75f));
        Confere(carro.Marcos == 1 && carro.Tick(Meio.Carro,carro:3) == Resultado.Repetir,"não trocar de veículo na volta");
        carro.Dirigir(6f,new Ponto(24f,26.75f),new(35f,26.75f));
        carro.Parar(146,meio:Meio.Carro);
        Confere(carro.Rota.Etapa == 0 && carro.Ultimo == Resultado.Repetir && carro.Finais == 0,"prazo expirado");
        carro.Rota.Cancelar();
        Confere(!carro.Rota.Ativa && !carro.Rota.Assinado, "cancelamento limpo");

        var prova = new Percurso(Turno.Postais,60,1,1);
        prova.Pos = new(float.NaN,float.PositiveInfinity);
        Confere(prova.Tick(quadro:true) == Resultado.Nada && prova.Rota.Etapa == 0,"entrada não finita");
        prova.Pos = Mural;
        for (int i = 0; i < 512; i++) prova.Tick();
        long alocado = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) prova.Tick();
        Confere(GC.GetAllocatedBytesForCurrentThread() == alocado,"núcleo sem alocação por tick no .NET");
    }
}
