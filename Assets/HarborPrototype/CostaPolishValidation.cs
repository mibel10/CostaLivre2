#if UNITY_EDITOR
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        public void ValidatePolish(Action<int> finish) => StartCoroutine(RunPolishChecks(finish));

        private IEnumerator RunPolishChecks(Action<int> finish)
        {
            IEnumerator checks = PolishChecks();
            while (true)
            {
                bool more;
                try
                {
                    more = checks.MoveNext();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    finish(1);
                    yield break;
                }
                if (!more)
                    break;
                yield return checks.Current;
            }
            finish(0);
        }

        private static void TestarStreamingExterior()
        {
            var exterior = new CostaExteriorStreaming();
            var raiz = new GameObject("Validação exterior");
            var a = new GameObject("Vista A").AddComponent<Camera>();
            var b = new GameObject("Vista B").AddComponent<Camera>();
            var malha = new Mesh {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
            };
            malha.RecalculateBounds();
            try
            {
                var fontes = new[] { new CombineInstance { mesh = malha, transform = Matrix4x4.identity } };
                a.farClipPlane = b.farClipPlane = 80f;
                var longe = new Vector3(0f, 0f, 400f);
                b.transform.position = longe;
                exterior.Registrar(raiz.transform, Vector3.zero, null, false,
                    ReflectionProbeUsage.Off, LightProbeUsage.Off, fontes, 0f);
                exterior.Registrar(raiz.transform, longe, null, false,
                    ReflectionProbeUsage.Off, LightProbeUsage.Off, fontes, 0f);
                Require(Contar() == 0, "streaming não monta a região distante na inicialização");
                exterior.Atualizar(a, null, 1f);
                Require(Contar() == 1, "região vista pela câmera principal é montada");
                exterior.Atualizar(a, b, 1.2f);
                Require(Contar() == 2, "segunda câmera carrega sua região sem remover a primeira");
                a.transform.position = longe;
                exterior.Atualizar(a, b, 1.4f);
                Require(Contar() == 2, "passagem rápida mantém reserva temporária");
                exterior.Atualizar(a, b, 4.1f);
                Require(Contar() == 1, "streaming libera a região fora do alcance após retenção");
                Require(exterior.VisuaisEmReserva == 1 && exterior.MalhasRetidas == 1,
                    "despejo guarda um visual vazio e a última malha em reserva limitada");
                a.transform.position = Vector3.zero;
                exterior.Atualizar(a, b, 4.4f);
                Require(Contar() == 2 && exterior.VisuaisCriados == 2 && exterior.VisuaisReutilizados == 1,
                    "retorno à região usa o mesmo renderer");
                Require(exterior.MalhasReutilizadas == 1 && exterior.MalhasRetidas == 0,
                    "retorno reutiliza a malha da própria região sem combinar de novo");
                a.transform.position = longe;
                exterior.Atualizar(a, b, 4.6f);
                exterior.Atualizar(a, b, 7.2f, 3, true);
                Require(Contar() == 1 && exterior.VisuaisEmReserva == 0 && exterior.MalhasRetidas == 0,
                    "pressão de memória esvazia reserva sem apagar visual perto das câmeras");
                exterior.Liberar();
                Require(Contar() == 0, "reset de cena desativa e libera as malhas");
                var temporaria = new GameObject("Raiz temporária de validação");
                temporaria.transform.SetParent(raiz.transform, false);
                exterior.Registrar(temporaria.transform, longe, null, false,
                    ReflectionProbeUsage.Off, LightProbeUsage.Off, fontes, 0f);
                exterior.Atualizar(a, null, 8f);
                Require(exterior.BytesResidentesEstimados > 0, "a malha de validação está residente");
                UnityEngine.Object.DestroyImmediate(temporaria);
                exterior.Atualizar(a, null, 8.4f);
                Require(exterior.BytesResidentesEstimados == 0, "a região removida não conserva malha órfã");
            }
            finally
            {
                exterior.Liberar();
                UnityEngine.Object.Destroy(malha);
                UnityEngine.Object.Destroy(raiz);
                UnityEngine.Object.Destroy(a.gameObject);
                UnityEngine.Object.Destroy(b.gameObject);
            }

            int Contar()
            {
                int count = 0;
                foreach (Transform filho in raiz.transform)
                    if (filho.gameObject.activeSelf && filho.GetComponent<MeshFilter>().sharedMesh != null)
                        count++;
                return count;
            }
        }

        private IEnumerator PolishChecks()
        {
            TestarStreamingExterior();
            var poste = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                poste.transform.position = new Vector3(111, 54, 81);
                int camada = poste.layer;
                var corpo = poste.GetComponent<Collider>();
                CostaKnockdownProp.Attach(poste, corpo);
                var queda = poste.GetComponent<CostaKnockdownProp>();
                Require(!queda.enabled && corpo.enabled, "poste em pé preserva colisão sem Update");
                queda.KnockDown(Vector3.right * 9f, poste.transform.position);
                Require(queda.IsKnocked && queda.enabled && poste.layer == 2, "queda ativa só o poste atingido");
                CostaKnockdownProp.RestoreAll();
                Require(!queda.IsKnocked && !queda.enabled && corpo.enabled && poste.layer == camada,
                    "reinício devolve colisão e aposenta a simulação de queda");
            }
            finally { UnityEngine.Object.Destroy(poste); }
            TestarSaidasDaSala();
            yield return null;
            CostaHudValidacao.Executar(Require);
            Require(CostaVehicle.RollingYaw(120f, 0f, 23f) == 0f &&
                CostaVehicle.SettledYaw(6f, .25f, 0f) == 0f,
                "chassi não gira parado nem com movimento bloqueado");
            Require(Mathf.Approximately(CostaVehicle.RollingYaw(120f, .20f, 23f), 4.6f) &&
                Mathf.Approximately(CostaVehicle.RollingYaw(-120f, .20f, 23f), -4.6f) &&
                Mathf.Approximately(CostaVehicle.SettledYaw(4.6f, .20f, .10f), 2.3f) &&
                CostaVehicle.SettledYaw(4.6f, .20f, .30f) == 4.6f,
                "avanço lento e ré mantêm arco progressivo compatível com o deslocamento");
            Require(Mathf.Approximately(CostaVehicle.TravelYawLimit(.1f, Vector3.up, .12f, 155f, 23f), .1f) &&
                CostaVehicle.TravelYawLimit(4.6f, Vector3.forward * .20f, .12f, 155f, 23f) >= 4.6f,
                "anfitrião limita o esterço ao avanço no plano, sem punir a manobra válida");
            Require(isActiveAndEnabled && bootReady && inMenu && !worldReady && session == null,
                "menu inicial ativo antes de criar o mundo e a sessão");
            CostaCampaign campaign = CostaCampaign.Load();
            var startNode = campaign?.Current(null);
            Require(campaign != null && startNode != null && startNode.id == "m1_mare_baixa", "authored campaign startup");
            string diretorio = Path.Combine(Path.GetTempPath(), $"costa-polish-{Guid.NewGuid():N}");
            Directory.CreateDirectory(diretorio);
            string ledgerFile = Path.Combine(diretorio, "save.json");
            try
            {
                File.WriteAllText(ledgerFile, "{\"version\":1,\"accounts\":[{\"key\":\"test\",\"cash\":4500,\"mods\":[0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0],\"history\":[]}]}");
                // O clique de saída não pode apagar nem multiplicar um crédito já adquirido.
                bool aceitaServico = false;
                var testeServico = new CostaLedger(Path.Combine(diretorio, "servico.json"), _ => aceitaServico);
                var contaServico = testeServico.Get("teste-servico", 100);
                var entregas = new CostaSideJobs();
                Require(entregas.TryStart(CostaSideJobs.DeliveryHub, false) == CostaSideJobs.Notice.DeliveryStarted,
                    "inicia entrega isolada");
                var retornoServico = entregas.Update(0f, entregas.Current.target, false, false, 0f, testeServico, contaServico);
                Require(retornoServico.notice == CostaSideJobs.Notice.SaveFailed && contaServico.cash == 100 &&
                    testeServico.TemPagamentoServico(contaServico), "reverte saldo quando não grava o prêmio");
                entregas.Cancel();
                aceitaServico = true;
                testeServico.ProcessarServicos(Time.unscaledTime + 3f);
                int creditado = contaServico.cash;
                testeServico.ProcessarServicos(Time.unscaledTime + 6f);
                Require(creditado > 100 && contaServico.cash == creditado && !entregas.Active &&
                    !testeServico.TemPagamentoServico(contaServico), "saída preserva o pagamento uma única vez");

                var ledger = new CostaLedger(ledgerFile);
                var account = ledger.Get("test");
                Require(account.cash == 4500 && account.checkpoint == null, "version 1 save without checkpoint");
                CostaCampaign.TryPoint("cais", out Vector3 cais);
                CostaCampaign.TryPoint("oficina", out Vector3 oficina);
                // A validação também precisa passar pela prova da etapa. Sem ela
                // TryAdvance recusa o avanço antes mesmo de avaliar a localização.
                CostaCampaign.CompletionProof ProvaDoCais(CostaLedger.Account conta)
                {
                    if (string.IsNullOrEmpty(conta.campaign?.node))
                        conta.campaign = new CostaCampaign.Progress { node = startNode.id };
                    var execucao = new CostaCampaignExecution(startNode);
                    for (int i = 0; i < startNode.stages.Length; i++)
                        execucao.FinishStage();
                    execucao.Saved();
                    return execucao.Proof(conta.campaign);
                }
                var prova = ProvaDoCais(account);
                Require(prova != null && !campaign.TryAdvance(ledger, account, 0, startNode.id, 1,
                    oficina, false, null, proof: prova), "branch position validation");
                var checkpoint = new CostaCheckpoint { node = "m1_mare_baixa", health = 81, position = cais, stamina = 3, atObjective = true };
                Require(!campaign.TryAdvance(ledger, account, 0, startNode.id, 1, cais, false, null, snapshot: checkpoint)
                    && account.cash == 4500 && account.checkpoint == null, "entrada sem prova não paga nem grava");
                Require(campaign.TryAdvance(ledger, account, 0, startNode.id, 1, cais, false, null, snapshot: checkpoint, proof: prova)
                    && account.campaign.node == "m2_divida_sangue" && account.checkpoint.node == "m2_divida_sangue" && !account.checkpoint.atObjective,
                    "atomic branch and checkpoint");
                int cash = account.cash;
                Require(ledger.Apply(account, CostaLedger.Operation.Reward, 500, relic: 1)
                    && !ledger.Apply(account, CostaLedger.Operation.Reward, 500, relic: 1) && account.cash == cash + 500,
                    "relic reward once");
                var partner = ledger.Get("partner");
                int partnerCash = partner.cash;
                Require(!ledger.RewardGroup(new[] { account, account }, 3000), "duplicate group payout rejected");
                Require(ledger.RewardGroup(new[] { account, partner }, 3000)
                    && account.cash == cash + 2000 && partner.cash == partnerCash + 1500
                    && account.history[^1].id == partner.history[^1].id, "group payout written as one transfer");
                var reloaded = new CostaLedger(ledgerFile).Get("test");
                Require(reloaded.checkpoint?.health == 81 && reloaded.campaign.decisions.Length == 1 && reloaded.relics == 2,
                    "checkpoint, decisions and relic survive reload");

                var livre = new CostaCheckpoint { node = CostaCheckpoint.Livre, health = 100, position = cais, stamina = 2 };
                Require(ledger.IniciarAutosave(account, livre) && account.retomadaLivre == null, "autosave waits for disk acknowledgment");
                ledger.FinishBank(wait: true);
                var autosaved = new CostaLedger(ledgerFile).Get("test");
                Require(autosaved.retomadaLivre?.position == cais && autosaved.cash == account.cash &&
                    autosaved.checkpoint?.node == account.checkpoint.node, "free roam persisted with balance and mission checkpoint");

                // As quatro escritas bem sucedidas acima deixam a revisão mais nova no slot 1.
                File.WriteAllText(ledgerFile + ".1", "incompleto");
                var backup = new CostaLedger(ledgerFile);
                var recovered = backup.Get("test");
                Require(recovered.cash == account.cash && recovered.retomadaLivre == null, "fallback to previous complete slot");
                Directory.CreateDirectory(ledgerFile + ".1.new");
                Require(!backup.Apply(recovered, CostaLedger.Operation.Reward, 123) && recovered.cash == account.cash &&
                    new CostaLedger(ledgerFile).Get("test").cash == account.cash, "failed write preserves the last valid balance");

                string progressoPath = Path.Combine(diretorio, "progresso.json");
                File.Copy(ledgerFile, progressoPath);
                var progresso = new CostaLedger(progressoPath);
                var jogador = progresso.Get("test");
                const int veiculo = 4;
                const long preparacao = -1L; // Todas as opções de oficina no máximo, inclusive o pingente.
                var inicio = new CostaCheckpoint { node = "m1_mare_baixa", health = 81, position = cais, stamina = 3, atObjective = true };
                Require(progresso.BuyVehicle(jogador, veiculo, 900) &&
                    progresso.Apply(jogador, CostaLedger.Operation.Workshop, 200, vehicle: veiculo, build: preparacao) &&
                    !progresso.Apply(jogador, CostaLedger.Operation.Workshop, 200, vehicle: CostaVehicle.GarageSize, build: preparacao) &&
                    jogador.cash == 3400 &&
                    progresso.SalvarUltimoFrete(jogador, 1) &&
                    campaign.TryAdvance(progresso, jogador, 0, startNode.id, 1, cais, false, null, snapshot: inicio,
                        proof: ProvaDoCais(jogador)),
                    "compra, preparação válida, frete e missão gravados no mesmo livro");
                int saldo = jogador.cash;
                Require(progresso.IniciarAutosave(jogador, livre), "autosave junto ao progresso");
                progresso.FinishBank(wait: true);
                var salvo = new CostaLedger(progressoPath).Get("test");
                Require(ProgressoCompleto(salvo) && salvo.retomadaLivre?.position == cais, "progresso completo após recarregar");
                // Same wall-clock timestamp, distinct durable write order.
                salvo.retomadaLivre.gravadoEmUtc = salvo.checkpoint.gravadoEmUtc = salvo.ultimoFreteGravadoEmUtc;
                Require(CostaSlots.Continuacao(salvo).Modo == CostaSlots.Retomada.Livre,
                    "free roam saved last wins a same-second tie against campaign and delivery");
                salvo.ultimoFreteOrdemGravacao = salvo.retomadaLivre.ordemGravacao + 1;
                Require(CostaSlots.Continuacao(salvo).Modo == CostaSlots.Retomada.Frete,
                    "delivery committed last wins regardless of wall-clock tie");
                File.WriteAllText(progressoPath + ".0", "incompleto");
                var restaurado = new CostaLedger(progressoPath).Get("test");
                Require(ProgressoCompleto(restaurado) && restaurado.retomadaLivre == null, "progresso completo recuperado do slot anterior");

                bool ProgressoCompleto(CostaLedger.Account conta) =>
                    conta.cash == saldo && conta.ownedVehicles == (1 << veiculo) && conta.activeGarageVehicle == veiculo &&
                    conta.mods[veiculo] == preparacao && conta.ultimoFrete == 1 && conta.campaign?.node == "m2_divida_sangue" &&
                    conta.checkpoint?.node == conta.campaign.node;
            }
            finally
            {
                Directory.Delete(diretorio, recursive: true);
            }

            WithWorld(null);
            double began = Time.realtimeSinceStartupAsDouble;
            double expires = began + 300;
            double progressReport = began + 20;
            while (!worldReady && !worldLoadFailed && Time.realtimeSinceStartupAsDouble < expires)
            {
                if (Time.realtimeSinceStartupAsDouble >= progressReport)
                {
                    Debug.Log($"COSTA CHECK loading after {Time.realtimeSinceStartupAsDouble - began:F1} seconds. Phase: {loadingPhase}.");
                    progressReport = Time.realtimeSinceStartupAsDouble + 25;
                }
                yield return null;
            }
            Require(worldReady, $"world initialization and NavMesh. Phase: {loadingPhase} (after {Time.realtimeSinceStartupAsDouble - began:F1} seconds).");
            Debug.Log($"COSTA CHECK world ready in {Time.realtimeSinceStartupAsDouble - began:F1} seconds.");

            TestarRetomadasDaMare();
            var testBackdrop = new CostaTitleBackdrop();
            testBackdrop.Begin(capitulo: 1, pontoVisitado: null);
            testBackdrop.Position(followCamera);
            Vector3 initial = followCamera.transform.position;
            float initialHour = testBackdrop.Hour;
            yield return null;
            testBackdrop.Position(followCamera);
            Require(initial != followCamera.transform.position || testBackdrop.Hour > initialHour, "title camera runs on unscaled time");
            Require(menu.HudMode is HarborHud.Mode.Full or HarborHud.Mode.Contextual or HarborHud.Mode.Minimal, "saved HUD mode");
            Require(CostaMirrors.MirrorResolution(0, 0) == 0 && CostaMirrors.MirrorResolution(2, 0) == 256
                && CostaMirrors.MirrorResolution(3, 4) == 512, "mirror presets");
            Vector3 origin = new(5, 2, 1);
            Vector3 point = new(8, 3, 2);
            Matrix4x4 reflection = CostaMirrors.ReflectionMatrix(origin, Vector3.right);
            Require((reflection.MultiplyPoint(point) - new Vector3(2, 3, 2)).sqrMagnitude < .001f &&
                (reflection.MultiplyPoint(reflection.MultiplyPoint(point)) - point).sqrMagnitude < .001f, "planar reflection matrix");

            var controller = Resources.Load<RuntimeAnimatorController>("Harbor/DirectionalGait");
            Require(controller != null && controller.animationClips.Length == 5, "directional Blend Tree with five motions");
            playerBody.Animate(HarborCharacter.Motion.Walk, snap: true);
            var movement = Stopwatch.StartNew();
            for (int i = 0; i < 240; i++)
            {
                playerBody.Animate(HarborCharacter.Motion.Walk);
                playerBody.DirectionalGait(playerModel.right * 2.8f - playerModel.forward, 6, i == 0 ? 174 : 0, .75f);
                playerBody.PlantFeet(player);
            }
            movement.Stop();
            Debug.Log($"COSTA CHECK movement 240 updates CPU {movement.Elapsed.TotalMilliseconds / 240:F3} ms/update.");
            Require(float.IsFinite(playerBody.Head.rotation.w), "directional pivot, braking and foot placement");
            playerBody.Animate(HarborCharacter.Motion.Idle, snap: true);

            CostaCinematic arrival = Resources.Load<CostaCinematic>("Harbor/Cinematics/SantaLuzArrival");
            Require(arrival != null && arrival.shots.Length >= 2 &&
                arrival.lines.All(line => line.voice != null && line.voice.length > .2f && !string.IsNullOrEmpty(line.portuguese)
                    && !string.IsNullOrEmpty(line.english)), "cinematic assets, voiced lines and subtitles");
            Vector3 cameraStart = followCamera.transform.position;
            int completed = 0;
            var cenaInvalida = ScriptableObject.CreateInstance<CostaCinematic>();
            cenaInvalida.shots = arrival.shots;
            cenaInvalida.lines = new[] { new CostaCinematic.Line { seconds = 1f, expression = float.NaN } };
            Require(!cinematics.Play(cenaInvalida, playerBody, player, () => completed++) &&
                completed == 0 && !cinematics.Active && followCamera.transform.position == cameraStart,
                "invalid cinematic rejected before camera ownership");
            UnityEngine.Object.Destroy(cenaInvalida);
            int pulou = 0;
            float fovAntes = followCamera.fieldOfView;
            Quaternion rotacaoAntes = followCamera.transform.rotation;
            Require(cinematics.Play(arrival, playerBody, player, () => pulou++, cartaoInicial: true) &&
                cinematics.CartaoInicialVisivel, "cartão de abertura ativo");
            cinematics.Skip();
            cinematics.Skip();
            cinematics.Finish();
            Require(pulou == 1 && !cinematics.Active && followCamera.transform.position == cameraStart &&
                Quaternion.Angle(followCamera.transform.rotation, rotacaoAntes) < .05f &&
                Mathf.Abs(followCamera.fieldOfView - fovAntes) < .001f,
                "pular o cartão inicial restaura câmera e campo de visão, com um único retorno");
            Require(cinematics.Play(arrival, playerBody, player, () => completed++), "Cinemachine Timeline started");
            expires = Time.realtimeSinceStartupAsDouble + 6;
            while (Vector3.Distance(followCamera.transform.position, cameraStart) < .1f &&
                cinematics.Active && Time.realtimeSinceStartupAsDouble < expires)
                yield return null;
            Require(Vector3.Distance(followCamera.transform.position, cameraStart) >= .1f, "Cinemachine drives the output camera");
            cinematics.Finish();
            cinematics.Finish();
            Require(completed == 1 && !cinematics.Active && Vector3.Distance(followCamera.transform.position, cameraStart) < .001f,
                "cinematic skip restores gameplay only once");
            var cenaInterrompida = UnityEngine.Object.Instantiate(arrival);
            Require(cinematics.Play(cenaInterrompida, playerBody, player, () => completed++),
                "interrupted cinematic started");
            UnityEngine.Object.Destroy(cenaInterrompida);
            yield return null;
            cinematics.Tick();
            cinematics.Finish();
            Require(completed == 2 && !cinematics.Active &&
                Vector3.Distance(followCamera.transform.position, cameraStart) < .001f,
                "lost cutscene asset still returns the camera and callback once");

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Debug.Log("COSTA CHECK no graphics device for mirror capture.");
            else
            {
                var mirrorRoot = new GameObject("Validation mirror");
                mirrorRoot.transform.position = new Vector3(0, 15, -210);
                var mirrors = new CostaMirrors(followCamera);
                try
                {
                    Renderer painel = mirrors.Install(mirrorRoot.transform, Vector3.zero, Vector3.back, new Vector2(2, 1.4f));
                    Require(painel != null, "painel criado com o shader de espelho");
                    yield return null;
                    float mirrorBegin = Time.unscaledTime;
                    double time = 0;
                    while (Time.unscaledTime < mirrorBegin + 1.25f)
                    {
                        followCamera.transform.SetPositionAndRotation(mirrorRoot.transform.position + Vector3.back * 3, Quaternion.identity);
                        var capture = Stopwatch.StartNew();
                        mirrors.Tick(2, 3, true, null);
                        time += capture.Elapsed.TotalMilliseconds;
                        yield return null;
                    }
                    Require(mirrors.Captures >= 2 && mirrors.Captures <= 16, "URP mirror capture budget");
                    Require(mirrors.Uninstall(painel) && !mirrors.Uninstall(painel) && !painel.HasPropertyBlock(),
                        "libera a referência e a captura da sala exatamente uma vez");
                    Renderer outro = mirrors.Install(mirrorRoot.transform, Vector3.zero, Vector3.back, new Vector2(2, 1.4f));
                    mirrors.Tick(0, 1, false, null);
                    Destroy(outro.gameObject);
                    yield return null;
                    Require(mirrors.Uninstall(outro) && !mirrors.Uninstall(outro),
                        "espelho já destruído sai do cadastro mesmo sem capturas");
                    Debug.Log($"COSTA CHECK mirrors {mirrors.Captures} captures at 256 px. CPU including scans {time / mirrors.Captures:F2} ms per capture.");
                }
                finally
                {
                    mirrors.Release();
                    Destroy(mirrorRoot);
                }
            }

            using var guest = new CostaSession(cars) { Campaign = campaign };
            try
            {
                const string identityKey = "CostaResumeIdentity";
                bool hadIdentity = PlayerPrefs.HasKey(identityKey);
                string identity = PlayerPrefs.GetString(identityKey, "");
                int port = 0;
                for (int tentativa = 0; tentativa < 3; tentativa++)
                {
                    // A porta reservada é liberada antes do Start: tenta de novo se for tomada no intervalo.
                    var reserve = new TcpListener(IPAddress.Loopback, 0);
                    reserve.Start();
                    port = ((IPEndPoint)reserve.LocalEndpoint).Port;
                    reserve.Stop();
                    session.Start("PolishHost", "127.0.0.1", port, true);
                    if (session.Hosting)
                        break;
                }
                Require(session.Hosting, "host listener opened on a reserved loopback port");
                using (var guestIdentity = new RSACryptoServiceProvider(2048))
                    PlayerPrefs.SetString(identityKey, guestIdentity.ToXmlString(true));
                try
                {
                    guest.Start("PolishGuest", "127.0.0.1", port, false);
                }
                finally
                {
                    if (hadIdentity)
                        PlayerPrefs.SetString(identityKey, identity);
                    else
                        PlayerPrefs.DeleteKey(identityKey);
                }
                expires = Time.realtimeSinceStartupAsDouble + 20;
                while ((!session.Online || !guest.Online) && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(null);
                    yield return null;
                }
                Require(session.Online && guest.Online && guest.Local.id != session.Local.id, "host and client both online");
                Require(session.Players.Any(player => player.id == guest.Local.id), "guest present on host");
                var pose = new CostaSession.Avatar { playing = true, revision = guest.Local.revision, pos = guest.Local.pos, yaw = guest.Local.yaw };
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (!guest.Local.playing && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.Local.playing, "host accepted guest deployment");
                guest.CampaignRequest("m1_mare_baixa", 0);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.CurrentNotice.Length == 0 && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.CurrentNotice.Length > 0 && guest.Narrative?.node == null, "host rejects campaign from outside checkpoint");
                int squad = session.Local.id;
                session.RequestSquad(squad);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (session.Local.squad != squad && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(session.Local.squad == squad, "host creates squad from lobby");
                guest.RequestSquad(squad);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.Local.squad != squad && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.Local.squad == squad, "guest joins squad through host");

                Require(session.AtividadesDisponiveis && guest.AtividadesDisponiveis, "room activities advertised to current clients");
                int beforeHeist = guest.Cash;
                session.PedirGolpe(0);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.GolpeAtual == null && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.GolpeAtual is { participante: true, equipe: 2, fase: 0 } && guest.Cash == beforeHeist,
                    "heist lobby start is replicated without paying before the escape");
                var planoRecebido = guest.GolpeAtual.plano;
                Require(planoRecebido.VistaValida(guest.GolpeAtual.membro, guest.GolpeAtual.equipe) &&
                    planoRecebido.membros[0].chave == "p0" && planoRecebido.membros[1].chave == "p1",
                    "replicated heist keeps the participant index without broadcasting persistent identities");

                var nextProject = typeof(CostaSession).GetField("proximoProjeto",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Require(nextProject != null, "host session exposes proximoProjeto for validation");
                nextProject.SetValue(session, Time.realtimeSinceStartup);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.ProjetoAtual == null && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.ProjetoAtual is { festa: false, entregas: 0 }, "the host opens and replicates the waterfront project");

                var nextCargo = typeof(CostaSession).GetField("nextCargo",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Require(nextCargo != null, "host session exposes nextCargo for validation");
                nextCargo.SetValue(session, Time.realtimeSinceStartup);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.CargoEvent == null && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.CargoEvent?.seconds > 0 && guest.CargoEvent.point == CostaRobberies.PickupTarget(0),
                    "host starts and replicates cargo event");
                session.Dispose();
                yield return null;
                yield return null;
                Require(!session.Online && !wasOnline, "return to solo after hosting");
                Debug.Log("COSTA CHECK finished.");
            }
            finally
            {
                session?.Dispose();
            }
        }

        private static void TestarSaidasDaSala()
        {
            var sala = new CostaSaidasDaSala(4);
            sala.Begin();
            Require(sala.Add(1, "Local") && sala.Add(2, "Lia"), "roster baseline");
            sala.Commit(1, 2);
            Require(!sala.TryNext(out _), "joining the room does not show a departure");

            sala.Begin();
            Require(sala.Add(1, "Local"), "local player in incomplete roster");
            sala.Commit(1, 2);
            Require(!sala.TryNext(out _), "incomplete roster cannot prove departure");

            sala.Begin();
            Require(sala.Add(1, "Local"), "local player remaining");
            sala.Commit(1, 1);
            Require(sala.TryNext(out string nome) && nome == "Lia" && !sala.TryNext(out _),
                "complete roster reports exactly one departure by name");

            sala.Reset();
            sala.Begin();
            Require(sala.Add(3, "Rui"), "next session baseline");
            sala.Commit(3, 1);
            Require(!sala.TryNext(out _), "switching rooms does not leak old notifications");
        }

        private void TestarRetomadasDaMare()
        {
            var progresso = new CostaCampaign.Progress { node = "mare_15" };
            var campanha = CostaCampaign.Load(mareDeVirada: true);
            var repeticao = new CostaCampaignRunner(harbor, transform, effects, campanha, () => progresso,
                null, null, emReplay: true);
            // Trajetória de controle injetada; não reposiciona nem grava a frota principal.
            repeticao.CurrentVehicle = () => 0;
            var principal = campaignRunner;
            int saldo = jobs.Account.cash, frete = jobs.Account.ultimoFrete;
            var ponto = jobs.Account.checkpoint;
            try
            {
                suspendedCampaign = principal;
                campaignRunner = repeticao;
                CostaCampaign.TryPoint("mare_circuito_a", out var inicio);
                CostaCampaign.TryPoint("mare_circuito_b", out var destino);
                repeticao.Step(inicio, true, 1, false, false, 0, .02f);
                string execucao = repeticao.ExecucaoSolo;
                Require(repeticao.CompletedStages == 1 && execucao != null && repeticao.CaptureState() == null,
                    "replay não produz checkpoint de campanha");
                repeticao.RetomarOperacao(new CostaCheckpoint { node = progresso.node, atObjective = true });
                Require(ReiniciarReplayEmCurso() && repeticao.CompletedStages == 1 &&
                    repeticao.ExecucaoSolo != execucao && repeticao.Objective == inicio && !repeticao.Complete,
                    "reinício do replay ignora save principal e aponta para o portão já cruzado");
                repeticao.Step(destino, false, 0, false, false, 0, 90);
                Require(!repeticao.Failed && repeticao.CompletedStages == 1, "sem cronômetro enquanto procura um carro");
                repeticao.Step(inicio, true, 1, false, false, 0, .02f);
                repeticao.Step(inicio, true, 1, false, false, 0, 56);
                Require(repeticao.Failed && repeticao.MarcoDaRetomada == inicio, "prazo expirado volta à largada");
                repeticao.Retry(avisar: false);
                repeticao.Step(inicio, true, 1, false, false, 0, .02f);
                repeticao.Step(destino, true, 1, false, false, 0, 15);
                Require(repeticao.CompletedStages == 1 && repeticao.Objective != destino,
                    "chegar ao portão sem acompanhar o compacto não serve de prova");
                Vector3 seguidor = inicio;
                for (int i = 0; i < 600 && repeticao.CompletedStages == 1 && repeticao.Objective is Vector3 alvo; i++)
                {
                    seguidor = Vector3.MoveTowards(seguidor, alvo, .6f);
                    repeticao.Step(seguidor, true, 18f, false, false, 0, 1f / 30f);
                }
                Require(repeticao.CompletedStages == 2 && repeticao.FalharAoMorrer(destino, false),
                    "morte fora de combate também volta à etapa do replay, sem hospital");
                repeticao.Retry(avisar: false);
                progresso = new CostaCampaign.Progress { node = CostaMareDeVirada.Primeiro };
                repeticao.Step(inicio, false, 0, false, false, 0, .02f);
                Require(!repeticao.FalharAoMorrer(inicio, true) && repeticao.Active &&
                    repeticao.AtividadeAtualMare == CostaMareDeVirada.Frete, "frete mantém a própria retomada");
                CostaCampaign.TryPoint("mare_lanchonete", out var lanchonete);
                repeticao.AtividadeMare = (_, _) => false;
                Require(!repeticao.Step(lanchonete, false, 0, true, false, 0, .02f),
                    "a interação do frete chega à Kombi");
                progresso = new CostaCampaign.Progress { node = "mare_02" };
                CostaCampaign.TryPoint("mare_quadro", out var quadro);
                CostaCampaign.TryPoint("mare_show", out var palco);
                repeticao.Step(quadro, false, 0, true, false, 0, .02f);
                repeticao.AtividadeMare = (nome, usar) => nome == CostaMareDeVirada.Show && usar;
                Require(repeticao.Step(palco, false, 0, true, false, 0, .02f) && repeticao.CompletedStages == 2,
                    "concluir o show consome a interação antes de falar com Lia ou reabrir o palco");
                progresso = new CostaCampaign.Progress { node = "mare_07" };
                CostaCampaign.TryPoint("mare_dio", out var praca);
                repeticao.AtividadeMare = (nome, usar) => nome == CostaMareDeVirada.Duelo && usar;
                Require(repeticao.Step(praca, false, 0, true, false, 0, .02f) && repeticao.Complete,
                    "a saída do duelo não aciona o desafio livre com o mesmo comando");
                Require(jobs.Account.cash == saldo && jobs.Account.ultimoFrete == frete &&
                    ReferenceEquals(ponto, jobs.Account.checkpoint), "replay não toca no saldo, frete nem checkpoint");
            }
            finally
            {
                campaignRunner = principal;
                suspendedCampaign = null;
                repeticao.Dispose();
            }
        }

        private static void Require(bool result, string label)
        {
            if (!result)
                throw new InvalidOperationException("COSTA CHECK FAILED " + label);
            Debug.Log("COSTA CHECK passed " + label);
        }
    }
}
#endif
