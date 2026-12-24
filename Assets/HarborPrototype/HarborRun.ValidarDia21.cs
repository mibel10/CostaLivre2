#if UNITY_STANDALONE_LINUX
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Só num Player Linux em batch, com opt-in explícito e perfil de
        // teste isolado. O jogo normal não executa nem aceita este cenário.
        private void AtivarTesteDoDia21()
        {
            if (Application.isEditor || !Application.isBatchMode ||
                Environment.GetEnvironmentVariable("COSTA_VALIDAR_DIA21") != "1" ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-costa-validar-dia21") < 0) return;
            string raiz = Environment.GetEnvironmentVariable("COSTA_PERFIL_TESTE_DIA21");
            if (string.IsNullOrWhiteSpace(raiz) || !System.IO.Path.IsPathFullyQualified(raiz))
            {
                Debug.LogError("COSTA_DIA21_RUNTIME_FAIL: perfil de teste não informado.");
                Application.Quit(1);
                return;
            }
            string prefixo = System.IO.Path.GetFullPath(raiz).TrimEnd(System.IO.Path.DirectorySeparatorChar) +
                System.IO.Path.DirectorySeparatorChar;
            if (prefixo.Length < 10 || !System.IO.Path.GetFullPath(Application.persistentDataPath)
                    .StartsWith(prefixo, StringComparison.Ordinal))
            {
                Debug.LogError("COSTA_DIA21_RUNTIME_FAIL: armazenamento fora do perfil isolado.");
                Application.Quit(1);
                return;
            }
            StartCoroutine(ValidarDia21NoPlayer());
        }

        private IEnumerator ValidarDia21NoPlayer()
        {
            yield return null;
            WithWorld(EntrarNoModoLivre);
            float prazo = Time.realtimeSinceStartup + 185f;
            while (!worldReady && !worldLoadFailed && Time.realtimeSinceStartup < prazo)
                yield return null;
            // Um quadro é necessário para os novos colliders estarem disponíveis.
            yield return null;
            var cenarios = ValidarCenariosDoDia21();
            while (true)
            {
                object espera;
                try
                {
                    if (!cenarios.MoveNext()) break;
                    espera = cenarios.Current;
                }
                catch (Exception erro)
                {
                    Debug.LogError("COSTA_DIA21_RUNTIME_FAIL: " + erro);
                    Application.Quit(1);
                    yield break;
                }
                yield return espera;
            }
        }

        private IEnumerator ValidarCenariosDoDia21()
        {
            Verificar21(worldReady && !worldLoadFailed && CampanhaPrincipalPausada &&
                !inMenu && player != null, "cena HarborRun não entrou no Modo Livre");
            ValidarRemakeDoMapaNoPlayer();
            Verificar21(jobs.Ledger.Disponivel, "perfil isolado sem livro de contas");
            Verificar21(player.GetComponent<CharacterController>() == player && player.enabled,
                "jogador sem controle de colisão");
            Verificar21(TemPisoDeRetomada(CostaSideJobs.DeliveryHub + Vector3.up * .28f, out var posto),
                "central de entregas sem piso");
            Verificar21(CostaSideJobs.AtStand(posto.point) == CostaSideJobs.JobType.Delivery,
                "local físico da central fora da interação");
            Verificar21(TemPisoDeRetomada(CostaSideJobs.TaxiStand + Vector3.up * .28f, out var pontoTaxi) &&
                CostaSideJobs.AtStand(pontoTaxi.point) == CostaSideJobs.JobType.Taxi &&
                TemPisoDeRetomada(CostaSideJobs.PrivateStand + Vector3.up * .28f, out var pontoParticular) &&
                CostaSideJobs.AtStand(pontoParticular.point) == CostaSideJobs.JobType.PrivateDriver,
                "pontos de passageiros não correspondem às interações");

            var conta = jobs.Account;
            var livro = jobs.Ledger;
            int saldoAntes = conta.cash;
            var entrega = new CostaSideJobs();
            Verificar21(entrega.TryStart(posto.point, false) == CostaSideJobs.Notice.DeliveryStarted,
                "central não entregou encomenda");
            Verificar21(entrega.Destination is Vector3, "entrega sem destino");
            var alvo = entrega.Destination.Value;
            // Simule a parada; depois dê quadros reais ao ledger para concluir
            // a gravação pendente. Saldo sozinho não confirma um recibo.
            int premio = 0;
            float prazoPagamento = Time.realtimeSinceStartup + 9f;
            do
            {
                var resultado = entrega.Update(.06f, alvo, false, false, 0f, livro, conta);
                if (resultado.notice == CostaSideJobs.Notice.Paid)
                {
                    premio = resultado.pay;
                    break;
                }
                yield return null;
            } while (entrega.Active && Time.realtimeSinceStartup < prazoPagamento);

            if (premio <= 0)
            {
                var pendente = livro.PagamentoServicoPendente(conta);
                throw new InvalidOperationException(
                    $"entrega sem recibo: pendente={entrega.Current.paymentPending}, " +
                    $"gravando={livro.BankWritePending}, diagnóstico={pendente?.UltimaTentativa.Estado}, " +
                    $"escrita={pendente?.UltimaTentativa.Escrita}");
            }
            Verificar21(conta.cash - saldoAntes == premio && entrega.Current.streak == 1 &&
                livro.PagamentoServicoPendente(conta) == null, "saldo, combo e recibo não confirmam um único prêmio");

            // Pontos das profissões precisam existir no chão físico da cena,
            // e não apenas como coordenadas no mapa ou no arquivo de regras.
            for (int i = 3; i < 7; ++i)
            {
                var ponto = BaseProfissao21(i);
                Verificar21(TemPisoDeRetomada(ponto + Vector3.up * .28f, out var piso) &&
                    Mathf.Abs(piso.point.y - ponto.y) <= 1.15f, "base sem piso: " + NomeProfissao21(i));
            }

            foreach (var modelo in new[] { CostaVehicle.Style.Caminhao, CostaVehicle.Style.Guincho,
                CostaVehicle.Style.Ambulancia })
            {
                int indice = CostaVehicle.IndiceServico21(modelo, false);
                int indiceOnline = CostaVehicle.IndiceServico21(modelo, true);
                Verificar21((uint)indice < (uint)soloFleet.Length && (uint)indiceOnline < (uint)networkFleet.Length,
                    "índice de frota dedicado inválido: " + modelo);
                var veiculo = soloFleet[indice];
                Verificar21(veiculo != null && veiculo.VisualStyle == modelo &&
                    networkFleet[indiceOnline] == veiculo && veiculo.Root.gameObject.activeInHierarchy,
                    "veículo dedicado não registrado nas duas frotas: " + modelo);
                var collider = veiculo.Root.GetComponentInChildren<BoxCollider>(true);
                Verificar21(collider != null && collider.enabled && !collider.isTrigger &&
                    collider.size.z >= 4.9f, "veículo dedicado sem colisão de carroceria: " + modelo);
                Verificar21(Physics.Raycast(veiculo.Root.position + Vector3.up * .4f, Vector3.down, out _, 1.2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                    "veículo sem superfície na base: " + modelo);
            }

            foreach (var postoDaDupla in new[] { CostaDuplaMapa.Central, CostaDuplaMapa.RadioA, CostaDuplaMapa.RadioB,
                CostaDuplaMapa.Comando, CostaDuplaMapa.Despedida, CostaDuplaMapa.InicioVolta, CostaDuplaMapa.InicioEntregas })
                Verificar21(TemPisoDeRetomada(postoDaDupla + Vector3.up * .28f, out _),
                    "Costa em Dupla: posto sem piso navegável " + postoDaDupla);

            var dupla = ValidarTelaDividida07NoPlayer();
            while (dupla.MoveNext()) yield return dupla.Current;

            var lazer = ValidarDia22NoPlayer();
            while (lazer.MoveNext()) yield return lazer.Current;

            ValidarDia24NoPlayer();
            var suspensao = ValidarDia25NoPlayer();
            while (suspensao.MoveNext()) yield return suspensao.Current;
            ValidarDia26NoPlayer();
            ValidarDia27NoPlayer();
            ValidarDia28CoberturaNoPlayer();
            ValidarCircuito31NoPlayer();
            ValidarMissoesEAtividades06NoPlayer();

            Debug.Log("COSTA_DIA21_RUNTIME_OK: HarborRun, Modo Livre, sete localizações, três veículos, entrega paga e tela dividida.");
            Application.Quit(0);
        }

        private IEnumerator ValidarTelaDividida07NoPlayer()
        {
            var teclado = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var pad = InputSystem.AddDevice<Gamepad>();
            bool orientacao = HarborMenu.DuplaLadoALado;
            Rect telaInteira = followCamera.rect;
            float escala = Time.timeScale;
            bool retomou = false;
            try
            {
                duplaP1Teclado = true;
                secondPad = pad;
                IniciarDupla(player.transform.position + Vector3.right * 2f);
                Verificar21(secondPlayer != null && secondPlayer != player &&
                    secondCamera != null && secondCamera != followCamera,
                    "Dia07: P2 sem corpo ou câmera próprios");
                var vinculos = controls.devices;
                Verificar21(vinculos.HasValue && vinculos.Value.Count == 2 &&
                    vinculos.Value[0] is Keyboard && vinculos.Value[1] is Mouse,
                    "Dia07: controle de P2 vazou para as ações do P1");
                foreach (bool ladoALado in new[] { false, true })
                {
                    HarborMenu.DefinirOrientacaoDaDupla(ladoALado);
                    AplicarVistaDaDupla();
                    var p1 = followCamera.rect;
                    var p2 = secondCamera.rect;
                    Verificar21(!p1.Overlaps(p2) &&
                        p1.width * p1.height == .5f && p2.width * p2.height == .5f &&
                        Mathf.Min(p1.xMin, p2.xMin) == 0f && Mathf.Max(p1.xMax, p2.xMax) == 1f &&
                        Mathf.Min(p1.yMin, p2.yMin) == 0f && Mathf.Max(p1.yMax, p2.yMax) == 1f &&
                        (ladoALado ? p1.xMax == p2.xMin : p2.yMax == p1.yMin),
                        "Dia07: divisão incompleta, invertida ou sobreposta");
                }

                var pessoaP2 = secondPlayer;
                InputSystem.DisableDevice(pad);
                AtualizarControlesLocais();
                Verificar21(!entradaP1Suspensa && entradaP2Suspensa && Time.timeScale == escala &&
                    secondPlayer == pessoaP2 && duplaP1Teclado && primeiroPad == null,
                    "Dia07: perda do controle não isolou a dupla corretamente");
                // Exercita o serviço do P2 sem dispositivo depois da
                // perda. O Player anterior lia dpad/face mesmo suspenso.
                Verificar21(ProfissoesDaDuplaDisponiveis,"Dia07: profissões locais não disponíveis no ensaio");
                var tipoAntes=orientacaoP2;
                try
                {
                    secondPad=null;
                    Verificar21(!AtualizarProfissaoP2(.02f,true,false)&&orientacaoP2==tipoAntes,
                        "Dia07: comando de pad ausente alterou profissão do P2");
                }
                finally{secondPad=pad;}
                InputSystem.EnableDevice(pad);
                InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState()
                    .WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.South));
                InputSystem.Update();
                AtualizarControlesLocais();
                Verificar21(!ControleEmRepouso(pad) && !entradaP1Suspensa && entradaP2Suspensa,
                    "Dia07: A pressionado liberou P2");
                InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState());
                InputSystem.Update();
                Verificar21(ControleEmRepouso(pad), "Dia07: controle não voltou a neutro");
                if (Application.isFocused && !aplicativoSuspenso)
                {
                    AtualizarControlesLocais();
                    Verificar21(entradaP2Suspensa && !entradaP1Suspensa, "Dia07: o quadro da soltura acionou P2");
                    yield return null;
                    AtualizarControlesLocais();
                    Verificar21(!entradaP1Suspensa && !entradaP2Suspensa &&
                        secondPlayer == pessoaP2 && secondPad == pad && duplaP1Teclado && Time.timeScale == escala,
                        "Dia07: retomada não preservou dupla ou relógio");
                    retomou = true;
                }
            }
            finally
            {
                if (secondPlayer != null) StopSplitScreen();
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(teclado);
                HarborMenu.DefinirOrientacaoDaDupla(orientacao);
            }
            Verificar21(secondPlayer == null && secondCamera == null && followCamera.rect == telaInteira &&
                !controls.devices.HasValue && !entradaP1Suspensa && !entradaP2Suspensa && Time.timeScale == escala,
                "Dia07: encerramento não restaurou câmera, controles ou relógio");
            var padP1 = InputSystem.AddDevice<Gamepad>();
            var padP2 = InputSystem.AddDevice<Gamepad>();
            try
            {
                primeiroPad = padP1;
                secondPad = padP2;
                IniciarDupla(player.transform.position + Vector3.right * 2f);
                var vinculos = controls.devices;
                Verificar21(vinculos.HasValue && vinculos.Value.Count == 1 && vinculos.Value[0] == padP1,
                    "Dia07: dupla de controles não reservou P1");
                InputSystem.DisableDevice(padP1);
                AtualizarControlesLocais();
                Verificar21(entradaP1Suspensa && !entradaP2Suspensa && secondPad == padP2 &&
                    controls.devices.Value.Count == 0 && Time.timeScale == escala,
                    "Dia07: perda de P1 roubou o controle do P2 ou pausou o mundo");
                InputSystem.EnableDevice(padP1);
                if (Application.isFocused && !aplicativoSuspenso)
                {
                    AtualizarControlesLocais();
                    yield return null;
                    AtualizarControlesLocais();
                    Verificar21(!entradaP1Suspensa && !entradaP2Suspensa &&
                        primeiroPad == padP1 && secondPad == padP2 && Time.timeScale == escala &&
                        controls.devices.Value.Count == 1 && controls.devices.Value[0] == padP1,
                        "Dia07: reconexão de P1 trocou a titularidade dos controles");
                }
            }
            finally
            {
                if (secondPlayer != null) StopSplitScreen();
                InputSystem.RemoveDevice(padP2);
                InputSystem.RemoveDevice(padP1);
            }
            Verificar21(followCamera.rect == telaInteira && !controls.devices.HasValue && Time.timeScale == escala,
                "Dia07: dupla de controles deixou câmera ou entrada em estado residual");
            Debug.Log("COSTA_DIA07_RUNTIME_OK: duas orientações, teclado+controle, dois controles, suspensão individual e desmontagem; retomada com foco=" + retomou);
        }

        private static void ValidarMissoesEAtividades06NoPlayer()
        {
            for (int capitulo = 1; capitulo <= 16; capitulo++)
            {
                var cena = Resources.Load<CostaCinematic>($"Harbor/Cinematics/cl2_{capitulo:00}");
                Verificar21(cena != null && cena.shots is { Length: > 0 } && cena.lines is { Length: > 0 },
                    "Dia06: abertura sem planos ou falas: " + capitulo);
                float duracao = DuracaoDaAberturaColetiva(cena.shots);
                foreach (var fala in cena.lines)
                    Verificar21(fala.start + fala.seconds <= duracao + .02f &&
                        !string.IsNullOrWhiteSpace(fala.portuguese) && !string.IsNullOrWhiteSpace(fala.english),
                        "Dia06: legenda fora da abertura ou vazia: " + capitulo);
            }

            var pista = new CostaCorridasCriadas23.Pista();
            for (int indice = 0; indice < 3; indice++)
                Verificar21(pista.Adicionar(new CostaCorridasCriadas23.Ponto(indice * 12f, 0f, 0f)),
                    "Dia06: pista de ensaio inválida");
            var corrida = new CostaCorridasCriadas23.Corrida(pista);
            void Andar(float x, float dt = .125f) =>
                corrida.Avancar(new CostaCorridasCriadas23.Ponto(x, 0f, 0f), dt);
            Andar(0f);
            Verificar21(corrida.Estado == CostaCorridasCriadas23.Corrida.Resultado.Aguardando,
                "Dia06: posição inicial concedeu largada");
            Andar(-6f); Andar(2f);
            corrida.PausarAmostra();
            Andar(12f); Andar(12f);
            Verificar21(corrida.Indice == 1, "Dia06: a pausa concedeu uma baliza");
            Andar(18f); Andar(12f); Andar(24f);
            Verificar21(corrida.Estado == CostaCorridasCriadas23.Corrida.Resultado.Concluida,
                "Dia06: a corrida não concluiu após travessia real");
            Debug.Log("COSTA_DIA06_RUNTIME_OK: 16 aberturas carregadas e retomada de corrida criada sem baliza fantasma.");
        }

        private static void ValidarRemakeDoMapaNoPlayer()
        {
            var caminho = new NavMeshPath();
            ExisteRota("Santa Luz · chegada e quadra", CostaCity.EntradaMorroDaMare, CostaCity.QuadraDoMorroDaMare);
            ExisteRota("Calado · pátio e entreposto", CostaCity.EntradaTerminalCalado, CostaCity.PassagemTerminalCalado);
            ExisteRota("Vértice · galeria norte–sul", CostaCity.MarcoDoEixoCorporativoVertice,
                CostaVerticeRemake.PortaSul(CostaCity.Districts[1].Center));
            Vector2 conexao = CostaCity.ConexaoParqueResortVice.center;
            ExisteRota("Costa Rosa · resort e saída para o parque", CostaCity.EntradaResortVice,
                new Vector3(conexao.x, 0f, conexao.y));
            for (int cidade = 1; cidade <= CostaCity.Districts.Length; cidade++)
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    var acesso = CostaCity.AcessoPasseioRemake(cidade, lado);
                    ExisteRota($"rodovia · entrada {cidade}, lado {lado}", acesso,
                        new Vector3(CostaCity.EixoPasseioRemake(lado), 0f, acesso.z - 17f));
                }
            int terminais=0;
            for(int i=0;i<CostaCity.MarcosRemakeLigacoes.Length;i++)
            {
                if(!CostaLinhaDosAbrigos.TerminalValido(i))continue;
                Vector3 ponto=CostaCity.MarcosRemakeLigacoes[i].Ponto;
                bool pisoCaminhavel=false;
                // Verifica dados físicos, não somente a coordenada do pin.
                for(int tentativa=0;tentativa<5;tentativa++)
                {
                    Vector3 p=ponto+Vector3.forward*(tentativa==0?0f:tentativa%2==0?tentativa*.45f:-((tentativa+1)/2)*.9f);
                    if(NavMesh.SamplePosition(p,out var navega,.65f,NavMesh.AllAreas)&&
                        TemPisoDeRetomada(navega.position+Vector3.up*.25f,out var piso)&&
                        piso.collider.attachedRigidbody==null&&Mathf.Abs(piso.point.y-ponto.y)<=.65f)
                    {pisoCaminhavel=true;break;}
                }
                Verificar21(pisoCaminhavel,"Linha da Costa: abrigo sem piso navegável "+CostaCity.MarcosRemakeLigacoes[i].Nome);
                terminais++;
            }
            Verificar21(terminais==5,"Linha da Costa: cinco abrigos no atlas");
            Debug.Log("COSTA_LINHA_DA_COSTA_RUNTIME_OK: cinco destinos possuem piso estático e NavMesh.");
            Debug.Log("COSTA_WORLD_REMAKE_RUNTIME_OK: quatro áreas e seis acessos ligados ao NavMesh.");

            void ExisteRota(string nome, Vector3 origem, Vector3 destino)
            {
                if (!NavMesh.SamplePosition(origem, out var inicio, 1.18f, NavMesh.AllAreas) ||
                    !NavMesh.SamplePosition(destino, out var chegada, 1.18f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(inicio.position, chegada.position, NavMesh.AllAreas, caminho) ||
                    caminho.status != NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("nova rota inacessível: " + nome);
            }
        }

        private static void Verificar21(bool ok, string mensagem)
        {
            if (!ok) throw new InvalidOperationException(mensagem);
        }

    }
}
#endif
