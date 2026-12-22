using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarApresentacao()
        {
            TestarFichas();
            TestarSerras();
            TestarPavimentos();
            TestarFachadasDeTijolo();
            TestarMixagem();
            TestarFiltrosLocais();
            TestarEscutaDaCidade();
            TestarBalcao();
        }

        private static void TestarDesvios(CostaFichas fichas)
        {
            var campanha = fichas.Campanha;
            Verificar(fichas.Total == 18 && campanha.Desvios.Count == 2, "16 capítulos e duas extras descobertas");
            var antigas = new List<string>();
            for (int cap = 1; cap <= 16; cap++)
            {
                var entrada = campanha.Validar(new CostaCampaign.Progress { node = $"cl2_{cap:00}", decisions = antigas.ToArray() });
                var no = campanha.Current(entrada);
                var direta = no.choices.First(c => !c.optional && CostaCampaign.Available(c, entrada));
                if (cap == 2 || cap == 6)
                {
                    string id = cap == 2 ? "cl2_mare_de_tinta" : "cl2_onda_curta";
                    var rota = campanha.Desvios.Single(r => r.Entrada == no);
                    Verificar(rota.Missao.id == id && campanha.ParaReplay(entrada, id) == null &&
                        !campanha.DesvioOmitido(entrada, rota.Missao), "Não antecipa o desvio " + cap);
                    var antiga = campanha.Validar(new CostaCampaign.Progress {
                        node = direta.next, decisions = antigas.Append(direta.id).ToArray() });
                    var replay = campanha.ParaReplay(antiga, id);
                    Verificar(antiga.node == $"cl2_{cap+1:00}" && antiga.decisions.Last() == direta.id &&
                        campanha.ParaRepetir(antiga).Count(r => r.Extra && r.Missao == rota.Missao) == 1 &&
                        replay?.node == id && replay.decisions.SequenceEqual(antigas.Append(rota.Acesso.id)) &&
                        replay.consequences.Length == 0 && replay.execution == null,
                        "Slot pré-atualização preservado e replay sem recompensa: " + cap);
                    int numero = fichas.Atual(replay);
                    Verificar(numero > 16 && fichas.AposCapitulo(numero) == cap &&
                        fichas.Ler(numero, replay).EmCurso && fichas.Concluidas(replay) == cap &&
                        campanha.PorcentagemPrincipal(replay) == cap * 100 / 16, "Ficha e percentual " + cap);
                    foreach (var saida in rota.Missao.choices)
                    {
                        var feito = campanha.Validar(new CostaCampaign.Progress {
                            node = saida.next, decisions = replay.decisions.Append(saida.id).ToArray() });
                        Verificar(feito.node == antiga.node && fichas.Ler(numero, feito).Concluida &&
                            fichas.Concluidas(feito) == cap && campanha.PorcentagemPrincipal(feito) == campanha.PorcentagemPrincipal(antiga) &&
                            campanha.ParaRepetir(feito).Count(r => r.Missao == rota.Missao) == 1 &&
                            !campanha.DesvioOmitido(feito, rota.Missao), "Volta sem repetir ficha ou inflar progresso");
                    }
                }
                antigas.Add(direta.id);
            }
            var final = campanha.Validar(new CostaCampaign.Progress { node = "cl2_queda", decisions = antigas.ToArray() });
            Verificar(campanha.ParaRepetir(final).Count(r => r.Extra) == 2 &&
                fichas.Concluidas(final) == 16 && campanha.PorcentagemPrincipal(final) == 100,
                "Save final antigo descobre os dois extras sem perder o final");
        }

        private static void TestarFichas()
        {
            var fichas = new CostaFichas(CostaCampaign.Load());
            TestarDesvios(fichas);
            int lidas = 0, escolhas = 0;
            foreach (bool portugues in new[] { false, true })
            {
                CostaText.Language(portugues);
                var progresso = new CostaCampaign.Progress { decisions = new[] { "decisao_antiga", null } };
                Verificar(fichas.Concluidas(progresso) == 0, "não contar decisões antigas");
                for (int n = 1; n <= 16; n++)
                {
                    progresso.node = $"cl2_{n:00}";
                    var ficha = fichas.Ler(n, progresso);
                    var no = ficha.Missao;
                    Verificar(fichas.Atual(progresso) == n && no.id == progresso.node &&
                        ficha.EmCurso && !ficha.Concluida && ficha.Recebido == -1, "capítulo em curso: " + n);
                    foreach (var etapa in no.stages)
                    {
                        progresso.stage = Array.IndexOf(no.stages, etapa);
                        var atual = fichas.Ler(n, progresso);
                        Verificar(!string.IsNullOrWhiteSpace(etapa.Title) && atual.Descricao.Contains(etapa.Title)
                            && atual.Recompensa.Contains(portugues ? "Recompensa" : "Reward") &&
                            atual.Maximo >= atual.Minimo, "descrição e valores: " + no.id);
                        lidas++;
                    }
                    foreach (var opcao in no.choices.Where(c => !c.optional))
                    {
                        int valor = opcao.pay + 19;
                        var salvo = progresso.Copy();
                        salvo.decisions = salvo.decisions.Append(opcao.id).ToArray();
                        CostaCampaignConsequences.Record(salvo, no.id, opcao, valor);
                        var feito = fichas.Ler(n, salvo);
                        Verificar(feito.Concluida && !feito.EmCurso && feito.Recebido == valor &&
                            feito.Recompensa.Contains(portugues ? "Recebido" : "Received"), "recibo de " + opcao.id);
                        escolhas++;
                    }
                    progresso.decisions = progresso.decisions.Append(no.choices.First(c => !c.optional).id).ToArray();
                    Verificar(fichas.Concluidas(progresso) == n && fichas.Ler(n, progresso).Recebido < 0,
                        "réplica sem recibo: " + no.id);
                    progresso.stage = 0;
                }
            }
            Console.WriteLine($"Fichas: 16 capítulos em PT/EN; {lidas} leituras de etapas e {escolhas} recibos.");
        }

        private static void TestarPavimentos()
        {
            int estados = 0, cantos = 0;
            foreach (var piso in Enum.GetValues<CostaReguaVisual.Piso>())
            foreach (bool android in new[] { true, false })
            foreach (bool detalhe in new[] { true, false })
            foreach (bool mapa in new[] { true, false })
            {
                var anterior = CostaReguaVisual.Filme(piso, Color.white, 0f, mapa, detalhe, android);
                for (int i = 0; i <= 32; i++)
                {
                    var atual = CostaReguaVisual.Filme(piso, Color.white, i / 32f, mapa, detalhe, android);
                    Verificar(atual.Brilho >= anterior.Brilho && atual.Brilho <= 1 &&
                        atual.Relevo <= anterior.Relevo && atual.Relevo > 0 &&
                        atual.Cor.grayscale <= anterior.Cor.grayscale && atual.Cor.a == 1, "filme de chuva: " + piso);
                    anterior = atual;
                    estados++;
                }
            }

            Verificar(CostaReguaVisual.Modulo("CaisMadeiraExposta") == CostaReguaVisual.Modulo("CaisMadeira"),
                "deck e madeira interna partilham as mesmas réguas métricas");
            foreach (bool mascara in new[]{false,true})
            foreach (bool detalhe in new[]{false,true})
            foreach (bool android in new[]{false,true})
            {
                Color tinta = new(.82f,.79f,.74f,1f);
                var seca = CostaReguaVisual.Filme(CostaReguaVisual.Piso.Madeira,tinta,0f,mascara,detalhe,android);
                var molhada = CostaReguaVisual.Filme(CostaReguaVisual.Piso.Madeira,tinta,1f,mascara,detalhe,android);
                Verificar(seca.Cor == tinta && molhada.Cor.grayscale < seca.Cor.grayscale &&
                    molhada.Brilho > seca.Brilho && molhada.Relevo < seca.Relevo &&
                    (!mascara ? molhada.Brilho <= .65f : molhada.Brilho <= 1f),
                    "madeira de deck absorve chuva, limita reflexo e reduz relevo");
            }

            int antigoSetters=0, novosSetters=0;
            foreach (var piso in Enum.GetValues<CostaReguaVisual.Piso>())
            foreach (bool android in new[]{false,true})
            foreach (bool mapa in new[]{false,true})
            {
                var registro = new CostaReguaVisual.RegistroFilme();
                (Color Cor,float Brilho,float Relevo) aplicado=default;
                for (int quadro=0; quadro<500; quadro++)
                {
                    bool forcar = quadro%79==0;
                    var estado = CostaReguaVisual.Filme(piso,new Color(.82f,.79f,.74f,1f),
                        (quadro/4%65 <= 32 ? quadro/4%65 : 64-quadro/4%65)/32f,
                        mapa, (quadro/79%2)==0,android);
                    int bits=registro.Mudancas(estado,forcar);
                    if(forcar) Verificar(bits==7,"troca de perfil reaplica as três propriedades");
                    if((bits&1)!=0) {aplicado.Cor=estado.Cor; novosSetters++;}
                    if((bits&2)!=0) {aplicado.Brilho=estado.Brilho; novosSetters++;}
                    if((bits&4)!=0) {aplicado.Relevo=estado.Relevo; novosSetters++;}
                    antigoSetters+=3;
                    Verificar(aplicado.Cor.Equals(estado.Cor) && aplicado.Brilho==estado.Brilho &&
                        aplicado.Relevo==estado.Relevo,"cache de chuva preserva cada valor exato");
                }
            }
            Verificar(novosSetters<antigoSetters,"evita envios redundantes");
            Console.WriteLine($"Materiais molhados: {antigoSetters} → {novosSetters} setters em simulação.");

            foreach(bool traseira in new[]{false,true})
            for(int noite=0;noite<=16;noite++)
            for(int avaria=0;avaria<=16;avaria++)
            for(int freio=0;freio<=8;freio++)
            {
                var lente=new Color((noite/16f+freio/8f)*(1-avaria/16f),.2f*noite/16f,0f,1f);
                var filete=CostaLuzDetalhe.EmissaoDoFilete(lente,traseira);
                float fator=traseira?.68f:.54f;
                Verificar(filete.Equals(lente*fator)&&filete.grayscale<=lente.grayscale,
                    "filete acompanha o sinal e não amplia intensidade");
            }

            var caminho = new CostaLuzDetalhe.RoteamentoDeLentes();
            int envios = 0, omitidos = 0;
            for (int ciclo=0;ciclo<1000;ciclo++)
            {
                Verificar(caminho.DeveEnviarOriginais(),"lentes de fábrica ativas");
                caminho.AtivarSubstitutas();
                if(ciclo%3==0)
                {
                    Verificar(!caminho.RetirarSubstitutas(),"tirar HD sem mudança não repinta");
                    continue;
                }
                for(int i=0;i<30;i++)
                {
                    if(caminho.DeveEnviarOriginais()) envios++; else omitidos++;
                }
                Verificar(caminho.RetirarSubstitutas()&&caminho.DeveEnviarOriginais(),
                    "retirar HD restaura emissões mesmo sem mudança de hora");
                Verificar(!caminho.RetirarSubstitutas(),"retirada idempotente");
            }
            Verificar(envios==0&&omitidos==19980,"nenhum envio para lente escondida");
            Console.WriteLine($"Ópticas: {omitidos} atualizações de lentes ocultas evitadas na simulação.");

            foreach(bool mobile in new[]{false,true})
            foreach(bool detalhe in new[]{false,true})
            {
                Color areia = new(.87f,.75f,.53f);
                var seca = CostaReguaVisual.Filme(CostaReguaVisual.Piso.Areia, areia, 0f,false,detalhe,mobile);
                var molhada = CostaReguaVisual.Filme(CostaReguaVisual.Piso.Areia, areia, 1f,false,detalhe,mobile);
                Verificar(seca.Cor == areia && molhada.Cor.grayscale < seca.Cor.grayscale &&
                    molhada.Brilho <= .36f && molhada.Brilho > seca.Brilho && molhada.Relevo < seca.Relevo,
                    "areia permanece difusa mesmo molhada");
            }

            // Quatro placas reais, com emendas no porto em x=-25 e z=±22.
            var modulo = CostaReguaVisual.Modulo("Asphalt");
            Verificar(modulo.x == 8 && modulo.y == 8, "escala métrica do asfalto");
            foreach (var (x,z,l,p) in new[] { (0f,0f,50f,44f), (-88.5f,-25f,127f,94f),
                                            (0f,-43f,50f,42f), (-37f,95f,230f,146f) })
            {
                Vector3 origem = new(x,-.25f,z), tamanho = new(l,.5f,p);
                var dados = CostaReguaVisual.Caixa(tamanho, CostaReguaVisual.Fase(origem, modulo), 0);
                Verificar(dados.Indices.Length == 36, "piso sem subdivisões adicionais");
                for (int i = 16; i < 20; i++)
                {
                    var pos = origem + Vector3.Scale(dados.Pontos[i], tamanho);
                    var uv = dados.Uvs[i];
                    float u = (uv.x - pos.x) / modulo.x, v = (uv.y - pos.z) / modulo.y;
                    Verificar(pos.y == 0 && u == MathF.Round(u) && v == MathF.Round(v), "junta deslocada na rua");
                    cantos++;
                }
            }
            Console.WriteLine($"Pavimentos: {estados} estados de chuva e {cantos} cantos em UV métrica.");
        }

        private static void TestarFachadasDeTijolo()
        {
            var modulo = CostaReguaVisual.Modulo("TijoloDaOrla");
            Verificar(modulo.x == .96f && modulo.y == .32f, "fiadas de 24 × 8 cm");
            int faces = 0;
            foreach (var origem in new Vector3[] { new(-96f, 3.8f, -38.2f), new(21f, 1.2f, 4.6f), Vector3.zero })
            foreach (var escala in new Vector3[] { new(5.45f, 2.64f, 3.39f), new(3.50f, 2.06f, 2.91f) })
            foreach (var nome in new[] { "Casa térrea · Morro da Maré", "Puxadinho sobre a laje" })
            {
                var chanfro = CostaReguaVisual.Chanfro(nome, escala);
                Verificar(chanfro > 0 && chanfro <= .038f, "chanfro limita o recorte visual");
                var fase = CostaReguaVisual.Fase(origem, modulo);
                var (v, uv, indices) = CostaReguaVisual.Caixa(escala, fase, chanfro);
                Verificar(v.Length == 48 && indices.Length == 84 &&
                    v.All(p => MathF.Abs(p.x) <= .5f && MathF.Abs(p.y) <= .5f && MathF.Abs(p.z) <= .5f),
                    "sem prolongar a fachada para fora do volume físico");
                var arestas = new HashSet<(Vector3, Vector3)>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i+1], c = indices[i+2];
                    var normal = Vector3.Cross(v[b]-v[a], v[c]-v[a]);
                    var u = uv[b] - uv[a];
                    var w = uv[c] - uv[a];
                    Verificar(Vector3.Dot(normal, v[a] + v[b] + v[c]) > 0 &&
                        MathF.Abs(u.x*w.y - u.y*w.x) > .0001f, "face externa e UV não degenerada");
                    Verificar(arestas.Add((v[a],v[b])) && arestas.Add((v[b],v[c])) && arestas.Add((v[c],v[a])),
                        "triângulos sem sobreposição");
                    faces++;
                }
                foreach (var (a,b) in arestas)
                    Verificar(arestas.Contains((b,a)), "fachada visual fechada");
                for (int i = 0; i < 32; i++)
                {
                    float vGlobal = (uv[i].y - (origem.y + v[i].y * escala.y)) / modulo.y;
                    Verificar(MathF.Abs(vGlobal - MathF.Round(vGlobal)) < .0001f, "continuidade vertical das juntas");
                }
            }
            Console.WriteLine($"Tijolo: {faces} triângulos de fachada com UV métrica e volume fechado.");
        }

        private static void TestarSerras()
        {
            int formas = 0, faces = 0;
            foreach (float comprimento in new[] {32, 96, 100, 130, 154, 205, 235, 242, 272, 274, 320})
            foreach (float passo in new[] {4, 7})
            foreach (bool cabo in new[] {true, false})
            foreach (int fase in Enumerable.Range(0, 12))
            {
                int segmentos = Math.Clamp((int)Math.Ceiling(comprimento / passo), 8, 128);
                var (v, t) = CostaSerra.Gerar(comprimento, 31+fase*7, 6+fase*4, fase*1.17f, segmentos, cabo);
                var arestas = new HashSet<(Vector3,Vector3)>();
                for (int i=0; i<t.Length; i+=3)
                {
                    Vector3 a = v[t[i]], b = v[t[i+1]], c = v[t[i+2]];
                    var normal = Vector3.Cross(b-a,c-a);
                    bool tampa = i >= segmentos * 42;
                    bool correta = tampa ? (i % 6 == 0 ? normal.x < 0 : normal.x > 0)
                        : i % 42 < 12 ? normal.y < 0 : normal.y > 0;
                    Verificar(correta && normal.sqrMagnitude > .000001f, "normal da serra ou face degenerada");
                    Verificar(arestas.Add((a,b)) && arestas.Add((b,c)) && arestas.Add((c,a)), "face duplicada");
                    faces++;
                }
                foreach (var (a,b) in arestas)
                    Verificar(arestas.Contains((b,a)), "fresta ou ponta aberta");
                if (cabo)
                    for (int k=0; k<6; k++)
                        Verificar(v[k].y < -.9f && v[segmentos*6+k].y < -.9f, "extremo fora da água");
                formas++;
            }
            Console.WriteLine($"Serras: {formas} malhas, {faces} faces com normais externas e arestas fechadas.");
        }

        private static void TestarFiltrosLocais()
        {
            int verificacoes=0;
            var rand=new System.Random(721);
            foreach(bool chuva in new[]{false,true})
            foreach(int fps in new[]{15,30,60,120,240})
            {
                float corte=5000f; bool ligado=false;
                var estado=new CostaAudioMix.FiltroLocal();
                estado.Ler(corte,ligado);
                for(int i=0;i<6000;i++)
                {
                    float intensidade=(float)rand.NextDouble();
                    float alvo=Mathf.Lerp(20000f,2450f,intensidade);
                    float blend=1f-Mathf.Exp(-6f/fps);
                    bool ativo=i%79<45;
                    int esperado=0;
                    if(chuva)
                    {
                        if(ativo)
                        {
                            float novo=ligado?Mathf.Lerp(corte,alvo,blend):alvo;
                            if(!ligado||novo!=corte){corte=novo;esperado|=1;}
                        }
                        if(ligado!=ativo){ligado=ativo;esperado|=2;}
                    }
                    else
                    {
                        float novo=Mathf.Lerp(corte,alvo,blend);
                        if(Mathf.Abs(corte-novo)>1f){corte=novo;esperado|=1;}
                        bool filtrar=intensidade>.025f||novo<19400f;
                        if(ligado!=filtrar){ligado=filtrar;esperado|=2;}
                    }
                    int obtido=chuva?estado.Chuva(ativo,alvo,blend):estado.Rua(alvo,intensidade,blend);
                    Verificar(obtido==esperado&&estado.Corte==corte&&estado.Ligado==ligado,
                        "cache reproduz filtro anterior exatamente");
                    if(i%211==0){estado.Invalidar();Verificar(!estado.Valido,"suspensão invalida leitura");estado.Ler(corte,ligado);}
                    verificacoes++;
                }
            }
            Console.WriteLine($"Filtros: {verificacoes} quadros de mixagem idêntica sem consultar o filtro a cada quadro.");
        }

        private static void TestarMixagem()
        {
            var vozes = new CostaConversasAmbientes();
            Verificar(vozes.Reservar(1, 1, 8, 1) && !vozes.Reservar(2, 2, 8, 1) &&
                vozes.Reservar(2, 3, 8, 1) && vozes.Reservar(3, 5, 8, .5f), "três conversas espaçadas");
            Verificar(!vozes.Reservar(4, 7, 8, 1) && !vozes.Reservar(1, 7, 2, 1) &&
                !vozes.Reservar(3, 16, 3, 1) && vozes.Reservar(3, 24, 3, 1), "limite por amostra, tom e intervalo");
            foreach (int fps in new[] {30, 60, 90, 120})
            {
                float ganho = 1;
                for (int i=0; i<fps; i++)
                {
                    float novo = CostaAudioMix.Transicao(ganho, true, 1f/fps);
                    Verificar(novo <= ganho && novo >= .279f, "ataque sem salto");
                    ganho = novo;
                }
                Verificar(ganho == .28f, "redução de fundo");
                foreach (CostaAudioMix.Canal canal in Enum.GetValues<CostaAudioMix.Canal>())
                {
                    float resultado = CostaAudioMix.ComFoco(canal,.5f,ganho);
                    float esperado = canal switch
                    {
                        CostaAudioMix.Canal.Musica or CostaAudioMix.Canal.Radio => .14f,
                        CostaAudioMix.Canal.Ambiente => .212f,
                        CostaAudioMix.Canal.Veiculos => .3308f,
                        CostaAudioMix.Canal.Efeitos => .4172f,
                        _ => .5f
                    };
                    Verificar(Math.Abs(esperado - resultado) < .00001f &&
                        CostaAudioMix.ComFoco(canal,0,ganho) == 0 &&
                        Math.Abs(CostaAudioMix.ComFoco(canal,.5f,1f) - .5f) < .00001f,
                        "ganho da fala, volume zero e retorno de " + canal);
                }
                for (int i=0; i<fps*3; i++)
                {
                    float novo = CostaAudioMix.Transicao(ganho, false, 1f/fps);
                    Verificar(novo >= ganho && novo <= 1f, "retorno progressivo");
                    ganho = novo;
                }
                Verificar(ganho == 1f, "restauração completa");
            }
            Console.WriteLine("Mixagem: 9 canais, 30/60/90/120 Hz, 3 conversas, sem início duplicado.");
        }

        private static void TestarBalcao()
        {
            const string antiga = "{\"lojas\":1,\"niveis\":2,\"clientes\":6,\"vendas\":490,\"proximoAtendimento\":95}";
            var conta = JsonUtility.FromJson<CostaComercio.Conta>(antiga);
            Verificar(conta.proximoLanche == 0 && conta.niveis == 2 && conta.vendas == 490, "conta sem proximoLanche");
            int saldo = 20;
            Verificar(CostaComercio.Aplicar(ref conta,ref saldo,0,3,90) && saldo == 12 &&
                conta.proximoAtendimento == 95, "consumo não reinicia o expediente");
            conta = JsonUtility.FromJson<CostaComercio.Conta>(JsonUtility.ToJson(conta));
            Verificar(!CostaComercio.Aplicar(ref conta,ref saldo,0,4,94) &&
                !CostaComercio.Aplicar(ref conta,ref saldo,1,3,95) &&
                CostaComercio.Aplicar(ref conta,ref saldo,0,4,95) && saldo == 7 &&
                !CostaComercio.Aplicar(ref conta,ref saldo,0,3,101), "intervalo, local e saldo");
            Vector3 ponto = CostaComercio.Pontos[0];
            Verificar(CostaComercio.Perto(ponto + Vector3.up*2) < 0 &&
                CostaComercio.Perto(ponto + Vector3.right*2) < 0 &&
                CostaComercio.Perto(ponto - Vector3.forward*2) == 0, "área de atendimento");
            Verificar(!CostaComercio.PrecisaLanche(100,100,100,100) &&
                !CostaComercio.PrecisaLanche(0,100,10,100) &&
                CostaComercio.PrecisaLanche(100,100,10,100), "elegibilidade");
            using var lab = new Laboratorio(2);
            var par = lab.Par(1);
            var pessoa = lab.salas[1];
            par.Account.cash = 100;
            par.Pose.health = 53;
            lab.Posicionar(1, ponto + Vector3.forward*2);
            void Pedir(int acao, int exibido, int aviso, long ultimoPedido = 0)
            {
                pessoa.PedirLanche(acao, exibido, ultimoPedido);
                lab.Esperar(() => pessoa.NoticeEvent == aviso, $"resposta da lanchonete: {acao}/{aviso}");
            }
            Pedir(3, 100, 35);
            lab.Posicionar(1, ponto);
            Pedir(4, 101, 35);
            Verificar(par.Account.cash == 100 && par.Pose.health == 53, "fora da área ou saldo desatualizado");
            lab.gravacoesRestantes = 0;
            Pedir(4, 100, 35);
            Verificar(lab.errosDeDisco > 0 && par.Account.cash == 100 && par.Pose.health == 53 &&
                par.Account.comercio.proximoLanche == 0, "falha de gravação antes do benefício");
            lab.gravacoesRestantes = int.MaxValue;
            Pedir(3, 100, 34);
            lab.Esperar(() => pessoa.Cash == 92 && pessoa.Local.health == 68 &&
                pessoa.ComercioRecebido.proximoLanche > 0, "pedido replicado");
            Pedir(3, 100, 35);
            Pedir(4, 92, 35, pessoa.ComercioRecebido.proximoLanche);
            Verificar(par.Pose.health == 68 && par.Account.cash == 92, "pedido duplicado ou cedo demais");
            // A conta recuperou o saldo anterior e o intervalo já acabou.
            // O mesmo pedido antigo segue inválido, mas um novo é aceito.
            par.Account.cash = 100;
            par.Account.comercio.proximoLanche = 1;
            lab.Esperar(() => pessoa.Cash == 100 && pessoa.ComercioRecebido.proximoLanche == 1, "novo saldo");
            Pedir(3, 100, 35);
            Pedir(4, 100, 34, 1);
            lab.Esperar(() => pessoa.Cash == 95 && pessoa.Local.health == Math.Min(76, CostaEncounter.VidaPadrao), "suco após intervalo");
            Console.WriteLine("Balcão: conta legada, preço, local, débito único, intervalo, repetição tardia e gravação com falha.");
        }
    }
}
