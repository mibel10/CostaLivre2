using System;
using System.Linq;
using CostaLivre;
using UnityEngine;
using UnityEngine.AI;

internal static class NavegacaoDeTeste
{
    internal static void Testar(Action<bool, string> exigir)
    {
        // Uma pessoa a 3 m de um veículo parado que cedeu pode passar na frente com a
        // cápsula física; um carro em movimento ou que não cedeu ainda bloqueia a faixa.
        float alcanceParado = CostaCitizenRules.ProjecaoDeCarro(0, false);
        float distanciaDoCorredor = CostaCitizenRules.SegmentDistanceSquared(0f, 3.18f, 0f, 0f, 0f, alcanceParado);
        exigir(distanciaDoCorredor < 1.48f * 1.48f && CostaCitizenRules.ProjecaoDeCarro(0, true) == 0f,
            "Carro que cede deixa de bloquear o avanço no corredor virtual.");
        exigir(CostaCitizenRules.ProjecaoDeCarro(.14f, true) == 0f && CostaCitizenRules.ProjecaoDeCarro(.15f, true) == 4f &&
            CostaCitizenRules.ProjecaoDeCarro(5f, true) == 7f && alcanceParado == 2.4f,
            "Movimento, outro carro parado e sinais não perdem as margens de espera.");

        var consultas = new CostaCitizenNavigation.Consultas();
        var nav = new CostaCitizenNavigation(consultas);
        var visao = new CostaCitizenVisibility();
        var transito = new CostaTraffic();
        var jogadores = new[]
        {
            new CostaCitizenObserver(new(0,0,1)),
            new CostaCitizenObserver(new(42,0,1), emPerseguicao: true),
            new CostaCitizenObserver(new(45,0,1), emPerseguicao: true)
        };
        exigir(visao.Set(jogadores, 3) && !visao.PerseguicaoProxima(default, out _),
            "Perseguição remota não assusta vizinhos do jogador sem procura");
        exigir(visao.PerseguicaoProxima(new(44,0,1), out var fonte) && fonte == jogadores[2].Feet,
            "Fonte mais próxima em vez da primeira conexão");
        exigir(!visao.PerseguicaoProxima(new(44,6,1), out _),
            "Perseguição em outro piso não alcança o andar de cima");
        exigir(visao.Set(jogadores, 1) && !visao.PerseguicaoProxima(new(44,0,1), out _),
            "Desconexão não deixa influência residual na cauda do buffer");
        visao.Set(null, 0);
        for (int falhas = 0; falhas < 86; falhas++)
        {
            int[] ordem = Enumerable.Range(0,13).Select(i => CostaCitizenNavigation.OrdemDaAmostra(i,falhas)).ToArray();
            exigir(ordem.Distinct().Count() == 13 && ordem[0] == falhas % 13, "Teste de destino não se repete");
        }
        Vector3 p = default;
        foreach (int n in new[] { 2, 47, 48, 49, 96, 180, 383, 384, 385, 700 })
        {
            NavMesh.Cantos = Enumerable.Range(0, n).Select(i => new Vector3(i * .25f,0,0)).ToArray();
            p = default;
            Vector3 alvo = NavMesh.Cantos[^1];
            exigir(nav.Plan(p, alvo), "Rota longa não rejeitada");
            for (int i = 0; i < n && nav.HasPath; i++)
            {
                Vector3 antes = p;
                nav.Step(ref p, 2f, null, false, visao, transito, out _);
                exigir((p - antes).magnitude <= 2.001f, "Velocidade sem salto");
            }
            exigir(!nav.HasPath && nav.Destination == alvo, "Prefixo termina sem perder o objetivo");
            exigir(n < 384 ? (p-alvo).magnitude <= .1f : p.x <= 382 * .25f, "Avanço de prefixo limitado");
        }
        p = default;
        Vector3 fim = new(4,0,0);
        NavMesh.Cantos = new[] { p, fim };
        NavMesh.Parcial = true;
        exigir(!nav.Plan(p,fim) && !nav.HasPath, "Não avançar por rota parcial");
        NavMesh.Parcial = false;
        NavMesh.Correcao = new(.4f,0,0);
        exigir(!nav.Plan(p,fim), "Não puxar cidadão até a malha");
        NavMesh.Correcao = default;
        NavMesh.Cantos[0] = new(float.NaN,0,0);
        exigir(!nav.Plan(p,fim) && !nav.HasPath, "Canto não finito");
        NavMesh.Cantos[0] = p;
        Physics.Lotado = true;
        exigir(!nav.Plan(p,fim), "Overlap saturado nunca libera o destino");
        Physics.Lotado = false;
        exigir(nav.Plan(p,fim), "Rota livre");
        int cursor = nav.Cursor;
        transito.Parado = true;
        exigir(!nav.Step(ref p, 1, null, true, visao, transito, out bool espera) && espera &&
            Physics.Varreduras == 0, "Trânsito impede atalhos");
        transito.Parado = false;
        visao.Solo(new Vector3(.7f,0,0), null);
        exigir(!nav.Step(ref p, 1, null, true, visao, transito, out espera) && espera, "Respeitar jogador");
        visao.Set(null, 0);
        NavMesh.Parede = true;
        exigir(!nav.Step(ref p, 1, null, true, visao, transito, out _), "Não atravessar a borda");
        NavMesh.Parede = false;
        NavMesh.Correcao = new(0,.5f,0);
        exigir(!nav.Step(ref p, 1, null, true, visao, transito, out _), "Não subir paredes");
        NavMesh.Correcao = default;
        Physics.Obstruido = true;
        exigir(!nav.Step(ref p, 1, null, true, visao, transito, out _) &&
            Physics.Varreduras == 5 && p == default, "Saturação segura e quatro desvios no máximo");
        Physics.Obstruido = false;
        Physics.SoFrente = true;
        exigir(nav.Step(ref p,.18f,null,true,visao,transito,out _) && Math.Abs(p.z) > .01f, "Desvio lateral");
        float lado = p.z;
        nav.RecusarPasso(cursor);
        p = default;
        exigir(nav.Cursor == cursor && nav.HasPath, "Recuo também devolve o cursor");
        exigir(nav.Step(ref p,.18f,null,true,visao,transito,out _) && p.z * lado < 0, "Desviar pelo outro lado");
        Physics.SoFrente = false;
        exigir(!nav.Step(ref p,float.NaN,null,true,visao,transito,out _), "Recusar distância inválida");

        foreach (int fps in new[] { 10, 30, 60, 120 })
        foreach (bool leve in new[] { false, true })
        {
            Vector3 origem = new(-4,0,0), destino = new(4,0,0);
            var outro = new CostaCitizenNavigation(consultas);
            NavMesh.Cantos = new[] { origem, destino };
            exigir(nav.Plan(origem, destino), "Primeiro caminho");
            NavMesh.Cantos = new[] { destino, origem };
            exigir(outro.Plan(destino, origem), "Segundo caminho");
            Vector3 a = origem, b = destino, va = default, vb = default;
            float minimo = 10f;
            for (int quadro = 0; quadro < fps * 7 && (nav.HasPath || outro.HasPath); quadro++)
            {
                double agora = (double)quadro / fps;
                Vector3 aa = a, bb = b;
                if (nav.LerFluxo(a, agora, 1.65f, visao, true, leve)) nav.ConsiderarPassagem(b, vb);
                if (outro.LerFluxo(b, agora, 1.65f, visao, true, leve)) outro.ConsiderarPassagem(a, va);
                nav.Step(ref a,1.65f/fps,null,true,visao,transito,out _);
                outro.Step(ref b,1.65f/fps,null,true,visao,transito,out _);
                minimo = Math.Min(minimo, (a-b).magnitude);
                va = (a-aa) * fps; vb = (b-bb) * fps;
                exigir(va.magnitude < 1.651f && vb.magnitude < 1.651f, "Desvio não acelera a dupla");
            }
            exigir(minimo >= .76f && (a-destino).magnitude <= .101f && (b-origem).magnitude <= .101f,
                $"Dupla em contrafluxo: {fps} Hz, leve={leve}, distância {minimo}, finais {a}, {b}");

            a = origem;
            visao.Solo(default, null);
            NavMesh.Cantos = new[] { origem, destino };
            exigir(nav.Plan(origem, destino), "Caminho com pessoa parada");
            for (int quadro = 0; quadro < fps * 8 && nav.HasPath; quadro++)
            {
                nav.LerFluxo(a, (double)quadro / fps, 1.65f, visao, true, leve);
                nav.Step(ref a,1.65f/fps,null,true,visao,transito,out _);
                exigir(a.magnitude >= .84f, "Não atravessar jogador");
            }
            exigir((a-destino).magnitude <= .101f, $"Retoma a rota após contornar o jogador {a}");
            visao.Set(null, 0);
        }
        p = default;
        NavMesh.Cantos = new[] { p, fim };
        exigir(nav.Plan(p, fim), "Faixa em teste");
        nav.LerFluxo(p, 0, 2f, visao, true, false);
        nav.ConsiderarPassagem(new(1.5f,0,0), new(2.1f,0,0));
        nav.ConsiderarPassagem(new(1.5f,3,0), default);
        nav.ConsiderarPassagem(new(-1.5f,0,0), default);
        exigir(!nav.Cedendo, "Fila no mesmo ritmo, outro andar e pedestre atrás não provocam zigue-zague");
        nav.ConsiderarPassagem(new(1.5f,0,1.2f), new(0,0,-1.4f));
        exigir(nav.Cedendo, "Antecipa pedestre em cruzamento");
        transito.Parado = true;
        exigir(!nav.Step(ref p,.18f,null,true,visao,transito,out espera) && espera && p == default,
            "Desvio preditivo não ultrapassa sinal");
        exigir(!nav.LerFluxo(p, .01, 2f, visao, false, false) && !nav.Cedendo,
            "Linha 02 conserva sua faixa mesmo com desvio ainda vigente");
        IntercalarMoradores(exigir);
    }

    private static void IntercalarMoradores(Action<bool, string> exigir)
    {
        const int n = 64;
        var visao = new CostaCitizenVisibility();
        var contato = new Collider();
        var posicoes = new Vector3[n];
        var percurso = new Vector3[2];
        NavMesh.Cantos = percurso;
        NavMesh.Planos = NavMesh.Amostras = NavMesh.Raios = 0;
        Physics.Sobreposicoes = Physics.Varreduras = Physics.Leituras = Physics.Linhas = 0;
        long antes = GC.GetAllocatedBytesForCurrentThread();
        var consultas = new CostaCitizenNavigation.Consultas();
        var nav = new CostaCitizenNavigation[n];
        for (int i = 0; i < n; i++) nav[i] = new CostaCitizenNavigation(consultas);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        Console.WriteLine($"Navegação: {n} moradores, {bytes} B na construção (.NET com dublês).");
        exigir(bytes < 900 * n, "Sem alocar as áreas de consulta por morador");
        for (int i = 0; i < n; i++)
        {
            percurso[0] = posicoes[i] = new(0, 0, i);
            percurso[1] = new((i % 2 == 0 ? 1 : -1) * 3, 0, i);
            exigir(nav[i].Plan(percurso[0], percurso[1]), "Trajeto individual");
        }
        // Limpar a consulta de um não pode invalidar os cantos copiados pelos demais.
        NavMesh.Parcial = true;
        exigir(!nav[0].Plan(percurso[0], percurso[1]), "O morador 0 perdeu a rota");
        NavMesh.Parcial = false;
        for (int k = 0; k < 8; k++)
        for (int i = 1; i < n; i++)
        {
            Physics.Contato = (i + k) % 2 == 0 ? contato : null;
            exigir(nav[i].Step(ref posicoes[i], .125f, contato.transform, true, visao, null, out bool espera)
                && !espera && nav[i].Cursor == 1 && nav[i].HasPath && !nav[0].HasPath, "Cursores separados");
            float rumo = i % 2 == 0 ? 1f : -1f;
            exigir(posicoes[i] == new Vector3(rumo * (k + 1) * .125f, 0, i) &&
                nav[i].Destination == new Vector3(rumo * 3, 0, i), "Cantos e destinos por morador");
            exigir(consultas.contatos[0] == null, "Sem reter referências físicas de outro morador");
        }
        int passos = (n - 1) * 8;
        exigir(NavMesh.Planos == n + 1 && NavMesh.Amostras == (n + 1) * 2 + passos &&
            NavMesh.Raios == passos && Physics.Varreduras == passos && Physics.Sobreposicoes == n + 1 + passos,
            "Consultas independentes mesmo com área compartilhada");
        exigir(Physics.Leituras == passos / 2, "Cada impacto de varredura resolve o colisor uma vez");
        visao.Solo(new Vector3(30, 0, 0), null);
        Physics.Contato = contato;
        exigir(visao.CanChange(default, new Transform()) && Physics.Linhas == 8 && Physics.Leituras == passos / 2 + 8,
            "Cobertura testa os oito cantos, com uma resolução por colisão");
        exigir(!visao.CanChange(default, contato.transform) && Physics.Linhas == 9 && Physics.Leituras == passos / 2 + 9,
            "O corpo do próprio cidadão não cobre um reaparecimento");
        Physics.Lotado = true;
        exigir(!nav[0].Free(default, contato.transform) && consultas.contatos[0] == null, "Saturação limpa o buffer");
        Physics.Lotado = false;
        exigir(!nav[1].Free(default, null) && consultas.contatos[0] == null, "Contato alheio ainda bloqueia");
        Physics.Contato = null;
    }
}
