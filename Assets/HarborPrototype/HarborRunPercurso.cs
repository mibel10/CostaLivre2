#if UNITY_ANDROID && COSTA_ENSAIO_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaRoteiroAndroid;
using Aleatorio = UnityEngine.Random;

namespace CostaLivre
{
    internal sealed partial class HarborMenu
    {
        // Mantém o mesmo relógio, contadores e interrupções da medição manual.
        internal CostaBenchmark MedidorDoPercurso => benchmark;
    }

    public sealed partial class HarborRun
    {
        private Plano? roteiroAndroid;

        // Sem extras válidos não há piloto, mudança de hora, gravação de teste ou saída automática.
        private static bool PedidoDoPercurso(out string ensaio, out int ciclos)
        {
            ensaio = null;
            ciclos = 0;
            if (Application.platform != RuntimePlatform.Android || !PacoteDeEnsaio(Application.identifier) ||
                Debug.isDebugBuild || Application.isEditor) return false;
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var atividade = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = atividade?.Call<AndroidJavaObject>("getIntent");
            if (intent == null) return false;
            ensaio = intent.Call<string>("getStringExtra", "costa_ensaio");
            ciclos = intent.Call<int>("getIntExtra", "costa_ciclos", 0);
            return Hexadecimal(ensaio, 32) && CiclosValidos(ciclos);
        }

        private static void GravarPercurso(string caminho, string texto)
        {
            // Após a janela e antes do próximo aquecimento. Não publicar arquivos
            // parciais nem sobrescrever medições ao repetir uma identificação.
            File.WriteAllText(caminho + ".tmp", texto);
            File.Move(caminho + ".tmp", caminho);
        }

        private IEnumerator Start()
        {
            if (!bootReady || !PedidoDoPercurso(out string ensaio, out int ciclos)) yield break;
            string pasta = Path.Combine(Application.persistentDataPath, "Benchmarks", ensaio);
            if (Directory.Exists(pasta)) yield break;
            Directory.CreateDirectory(pasta);
            var aleatorio = Aleatorio.state;
            int suspensao = Screen.sleepTimeout;
            double hora = soloDaySeconds;
            string fim = "interrompido";
            using var sensor = new CostaTemperaturaAndroid();
            var passos = RodarPercurso(ensaio, ciclos, pasta, sensor);
            try
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
                while (true)
                {
                    bool continuar;
                    try { continuar = passos.MoveNext(); }
                    catch (Exception erro)
                    {
                        Debug.LogException(erro);
                        fim = "interrompido: " + erro.Message;
                        break;
                    }
                    if (!continuar)
                    {
                        fim = "completo";
                        break;
                    }
                    yield return passos.Current;
                }
            }
            finally
            {
                roteiroAndroid = null;
                soloDaySeconds = hora;
                Screen.sleepTimeout = suspensao;
                (passos as IDisposable)?.Dispose();
                try
                {
                    menu?.CancelarMedicaoInterrompida();
                    touch?.ResetInput();
                    if (worldReady && IsSinglePlayer && isActiveAndEnabled)
                    {
                        jobs.Select(-1);
                        ResetRun(capturarCursor: false);
                        ShowMenu();
                    }
                }
                finally
                {
                    Aleatorio.state = aleatorio;
                    GravarPercurso(Path.Combine(pasta, "fim.txt"), fim);
                }
            }
            Application.Quit();
        }

        private IEnumerator RodarPercurso(string ensaio, int ciclos, string pasta, CostaTemperaturaAndroid sensor)
        {
            bool pronto = false;
            double limite = Time.realtimeSinceStartupAsDouble + 300;
            Aleatorio.InitState(Semente);
            WithWorld(() => pronto = true);
            while (!pronto)
            {
                if (worldLoadFailed || Time.realtimeSinceStartupAsDouble > limite)
                    throw new InvalidOperationException("A cidade não carregou.");
                yield return null;
            }
            if (!PodeAbrirSlot() || !inMenu || menu.CameraInterna || !Application.isFocused || secondPlayer != null)
                throw new InvalidOperationException("É necessário iniciar em solo, com câmera externa e foco.");
            double inicio = Time.realtimeSinceStartupAsDouble;
            var medidor = menu.MedidorDoPercurso;
            // Janelas sequenciais: uma única reserva de 128 KiB para até 120 medições.
            var areaDeQuadros = new float[CostaAmostraDesempenho.Capacidade];
            for (int i = 0; i < ciclos * Rotas; i++)
            {
                var plano = new Plano(i);
                var dados = new Medicao(plano, ciclos)
                {
                    ensaio = ensaio, revisao = Application.identifier.Substring(Prefixo.Length),
                    modelo = SystemInfo.deviceModel, sistema = SystemInfo.operatingSystem,
                    bateria = SystemInfo.batteryStatus.ToString(), cargaInicio = SystemInfo.batteryLevel,
                    fpsPedido = Application.targetFrameRate, vsync = QualitySettings.vSyncCount,
                    telaHz = Screen.currentResolution.refreshRateRatio.value,
                    inicioS = Time.realtimeSinceStartupAsDouble - inicio
                };
                if (!IsSinglePlayer || secondPlayer != null || dados.cargaInicio is >= 0f and <= .10f)
                    throw new InvalidOperationException("Sessão incompatível ou pouca bateria.");
                VerificarTermica(dados, sensor, pasta, inicio);
                PrepararPercurso(plano);
                medidor.Armar(areaDeQuadros);
                double proxima = Time.realtimeSinceStartupAsDouble + 3;
                limite = Time.realtimeSinceStartupAsDouble + 90;
                while (medidor.Estado != CostaBenchmark.Etapa.Resultado)
                {
                    yield return null; // Depois da simulação de Update, antes da coleta em LateUpdate.
                    if (!isActiveAndEnabled || !Application.isFocused || pausedForFocus || aplicativoSuspenso ||
                        inMenu || overlay != FieldOverlay.None || !IsSinglePlayer || secondPlayer != null ||
                        Time.timeScale != 1f || Time.realtimeSinceStartupAsDouble > limite ||
                        medidor.Estado == CostaBenchmark.Etapa.Interrompido ||
                        Touchscreen.current?.primaryTouch.press.isPressed == true || Gamepad.current != null ||
                        Keyboard.current?.anyKey.isPressed == true)
                        throw new InvalidOperationException("Pausa, outra entrada, mudança de sessão ou medição interrompida.");
                    if (Time.realtimeSinceStartupAsDouble >= proxima)
                    {
                        VerificarTermica(dados, sensor, pasta, inicio, medidor);
                        proxima = Time.realtimeSinceStartupAsDouble + 3;
                    }
                    if (plano.Combate)
                    {
                        if (!encounter.Combat || car != null)
                            throw new InvalidOperationException("O confronto não está ativo.");
                        // Exercita o contrato e a reação reais por 30 s, sem concluir
                        // objetivo nem premiar o jogador. A vida é reposta só aqui.
                        encounter.RestoreHealth(encounter.MaximumHealth);
                        yaw = plano.Panoramica(medidor.SegundoDoPercurso);
                    }
                    else if (car != cars[0]) throw new InvalidOperationException("Veículo alterado.");
                    if (medidor.Estado == CostaBenchmark.Etapa.Gravando)
                        dados.Observar(encounter.Combat, encounter.CombatSource.HasValue, car?.DriveObstacle != null);
                }
                dados.fimS = Time.realtimeSinceStartupAsDouble - inicio;
                dados.cargaFim = SystemInfo.batteryLevel;
                VerificarTermica(dados, sensor, pasta, inicio, medidor);
                GravarPercurso(Path.Combine(pasta, i.ToString("D3") + ".json"), medidor.RegistroAndroid(dados));
                roteiroAndroid = null;
            }
        }

        private static void VerificarTermica(Medicao dados, CostaTemperaturaAndroid sensor,
            string pasta, double inicio, CostaBenchmark janela = null)
        {
            if (dados.PodeContinuar(sensor.Ler())) return;
            bool sensorAusente = dados.termicoFinal < 0;
            dados.fimS = Time.realtimeSinceStartupAsDouble - inicio;
            dados.cargaFim = SystemInfo.batteryLevel;
            string pastaParcial = Path.Combine(pasta, "parcial");
            Directory.CreateDirectory(pastaParcial);
            string motivo = sensorAusente ? "sensor_termico_indisponivel" : "termico_severo";
            // Antes de Armar, não usar a coleção de quadros da rota anterior.
            GravarPercurso(Path.Combine(pastaParcial, dados.numero.ToString("D3") + ".json"),
                CostaBenchmark.RegistroAndroidParcial(dados, motivo, janela));
            throw new InvalidOperationException(sensorAusente
                ? "Ensaio longo exige sensor térmico." : "Android em nível térmico severo ou superior.");
        }

        private void PrepararPercurso(Plano plano)
        {
            Aleatorio.InitState(Semente + (int)plano.Cena);
            roteiroAndroid = plano;
            harborJob = false;
            modoLivreEscolhido = enteredRun = true;
            soloDaySeconds = HarborDaylight.CycleSecondsFromHour(plano.Hora) -
                HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour);
            jobs.Select(plano.Combate ? Mercado : -1);
            ResetRun();
            traffic.Reset();
            var partida = new Vector3(plano.XInicial, 0, plano.ZInicial);
            if (plano.Combate)
            {
                if (!encounter.Combat || jobs.Current.Count != 4 ||
                    (jobs.Current.Point + Vector3.forward * 7f - partida).sqrMagnitude > .01f)
                    throw new InvalidOperationException("Contrato do mercado diferente do roteiro.");
                player.enabled = false;
                player.transform.position = partida;
                player.enabled = true;
                playerModel.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                cars[0].RestaurarNaVaga(partida);
                EnterVehicle(cars[0]);
                player.transform.position = car.Root.position;
            }
            yaw = plano.Panoramica(0);
            pitch = 5f;
            Physics.SyncTransforms();
            ResumeRun(restored: true);
        }
    }
}
#endif
