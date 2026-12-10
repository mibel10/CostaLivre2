using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Profiling;

namespace CostaLivre
{
    internal sealed class CostaBenchmark
    {
        private const int Capacidade = 32768;
        private const float DuracaoMs = 30000f, AquecerMs = 5000f;
        internal enum Etapa { Parado, NaFila, Aquecendo, Gravando, Resultado, Interrompido }
        internal Etapa Estado { get; private set; }
        private float[] quadros;
        private int n, gcInicial;
        private float tempo;
        private double proximaTelemetria;
        private Resultado resultado;
        private Task<string> exportacao;
        private string retorno;
        private ProfilerRecorder drawCalls, gcBytes;
        private long totalDesenhos, totalGc;
        private int amostrasDesenhos, amostrasGc;
        internal string UltimoArquivo
        {
            get
            {
                if (exportacao?.IsCompleted == true)
                {
                    retorno = exportacao.Status == TaskStatus.RanToCompletion ? exportacao.Result : "";
                    exportacao = null;
                }
                return retorno;
            }
        }

        [Serializable]
        private sealed class Resultado
        {
            public string versao, momentoUtc, plataforma, gpu, api, cpu, unity, sessao;
            public bool editor, adaptativo;
            public int ramSistemaMiB, largura, altura, alvoFps, preset, texturas, sombras, amostras, gcGeracao0;
            public int escalaInicial, escalaMin, escalaMax;
            public int amostrasDrawCalls, amostrasGcBytes;
            // -1 + zero amostras significa que o contador não estava disponível.
            public double drawCallsPorQuadro = -1, gcBytesPorQuadro = -1;
            public double mediaMs, p95Ms, p99Ms, fpsMedio, fpsPior1, fpsPior01;
            public double memoriaUnityInicioMiB, memoriaUnityFimMiB, memoriaUnityPicoMiB, cpuMsUltimaJanela, gpuMsUltimaJanela;
        }

        internal string ResultadoCurto => Estado == Etapa.Resultado && resultado != null
            ? $"{resultado.fpsMedio:0.0} FPS · P99 {resultado.p99Ms:0.0} ms · n={resultado.amostras}" : "";
        internal bool PodeExportar => Estado == Etapa.Resultado && exportacao == null;

        internal void Armar()
        {
            SoltarContadores();
            Estado = Etapa.NaFila;
            tempo = 0f;
            // O JSON anterior ainda pode terminar de gravar, mas não pertence a esta medição.
            exportacao = null;
            retorno = null;
            n = 0;
            resultado = null;
        }

        internal void Cancelar()
        {
            SoltarContadores();
            if (Estado is Etapa.NaFila or Etapa.Aquecendo or Etapa.Gravando) Estado = Etapa.Interrompido;
            quadros = null;
        }

        internal void InterromperEmAndamento()
        {
            if (Estado is Etapa.Aquecendo or Etapa.Gravando)
                Cancelar();
        }

        internal void Passo(bool gameplay, bool online, float ms, HarborGraphics graficos)
        {
            if (Estado is not (Etapa.NaFila or Etapa.Aquecendo or Etapa.Gravando)) return;
            if (!gameplay)
            {
                InterromperEmAndamento();
                return;
            }
            if (!(ms > 0) || !float.IsFinite(ms)) return;
            if (Estado == Etapa.NaFila)
            {
                Estado = Etapa.Aquecendo;
                return;
            }

            tempo += ms;
            if (Estado == Etapa.Aquecendo)
            {
                if (tempo < AquecerMs) return;
                quadros = new float[Capacidade];
                n = 0;
                tempo = 0;
                Estado = Etapa.Gravando;
                gcInicial = GC.CollectionCount(0);
                drawCalls = AbrirContador(ProfilerCategory.Render, "Draw Calls Count");
                gcBytes = AbrirContador(ProfilerCategory.Memory, "GC Allocated In Frame");
                totalDesenhos = totalGc = 0;
                amostrasDesenhos = amostrasGc = 0;
                proximaTelemetria = 0;
                double memoria = MemoriaAtual();
                resultado = new Resultado
                {
                    editor = Application.isEditor, versao = Application.version, unity = Application.unityVersion,
                    plataforma = Application.platform.ToString(), gpu = SystemInfo.graphicsDeviceName,
                    api = SystemInfo.graphicsDeviceType.ToString(), cpu = SystemInfo.processorType,
                    sessao = online ? "multiplayer" : "solo", momentoUtc = DateTime.UtcNow.ToString("O"),
                    ramSistemaMiB = SystemInfo.systemMemorySize, largura = Screen.width, altura = Screen.height,
                    alvoFps = graficos.PracticalTarget, preset = graficos.Preset, sombras = graficos.ShadowQuality,
                    texturas = graficos.TextureQuality, adaptativo = graficos.AdaptiveResolution,
                    escalaInicial = graficos.ActualPercent, escalaMin = graficos.ActualPercent, escalaMax = graficos.ActualPercent,
                    memoriaUnityInicioMiB = memoria, memoriaUnityPicoMiB = memoria
                };
                return;
            }

            if (online != (resultado.sessao == "multiplayer") || resultado.largura != Screen.width ||
                resultado.altura != Screen.height || resultado.alvoFps != graficos.PracticalTarget)
            {
                Cancelar();
                return;
            }
            quadros[n++] = ms;
            // LateUpdate lê o último quadro completo, correspondente ao unscaledDeltaTime.
            Acumular(drawCalls, ref totalDesenhos, ref amostrasDesenhos);
            Acumular(gcBytes, ref totalGc, ref amostrasGc);
            if (Time.realtimeSinceStartupAsDouble >= proximaTelemetria)
            {
                proximaTelemetria = Time.realtimeSinceStartupAsDouble + .5;
                resultado.memoriaUnityPicoMiB = Math.Max(resultado.memoriaUnityPicoMiB, MemoriaAtual());
                resultado.escalaMin = Math.Min(resultado.escalaMin, graficos.ActualPercent);
                resultado.escalaMax = Math.Max(resultado.escalaMax, graficos.ActualPercent);
            }
            if (tempo < DuracaoMs && n < Capacidade) return;
            var m = CostaAmostraDesempenho.Resumir(quadros, n);
            resultado.amostras = n;
            resultado.mediaMs = m.Media;
            resultado.fpsMedio = m.Media > 0 ? 1000 / m.Media : 0;
            resultado.p95Ms = m.P95;
            resultado.p99Ms = m.P99;
            resultado.fpsPior1 = m.Pior1;
            resultado.fpsPior01 = m.Pior01;
            resultado.memoriaUnityFimMiB = MemoriaAtual();
            resultado.memoriaUnityPicoMiB = Math.Max(resultado.memoriaUnityPicoMiB, resultado.memoriaUnityFimMiB);
            resultado.gcGeracao0 = GC.CollectionCount(0) - gcInicial;
            resultado.cpuMsUltimaJanela = graficos.CpuMs;
            resultado.gpuMsUltimaJanela = graficos.GpuMs;
            resultado.amostrasDrawCalls = amostrasDesenhos;
            resultado.amostrasGcBytes = amostrasGc;
            if (amostrasDesenhos > 0) resultado.drawCallsPorQuadro = (double)totalDesenhos / amostrasDesenhos;
            if (amostrasGc > 0) resultado.gcBytesPorQuadro = (double)totalGc / amostrasGc;
            SoltarContadores();
            quadros = null;
            Estado = Etapa.Resultado;
        }

        private static ProfilerRecorder AbrirContador(ProfilerCategory categoria, string nome)
        {
            try
            {
                var contador = ProfilerRecorder.StartNew(categoria, nome, 2);
                if (contador.Valid)
                    return contador;
                contador.Dispose();
            }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return default;
        }

        private static void Acumular(ProfilerRecorder contador, ref long total, ref int amostras)
        {
            if (!contador.Valid || (contador.Count == 0 && !contador.WrappedAround))
                return;
            long valor = contador.LastValue;
            if (valor < 0)
                return;
            total += valor;
            amostras++;
        }

        private void SoltarContadores()
        {
            drawCalls.Dispose();
            gcBytes.Dispose();
            drawCalls = gcBytes = default;
        }

        private static double MemoriaAtual() => UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576d;

        internal void Exportar()
        {
            if (!PodeExportar) return;
            retorno = null;
            string json = JsonUtility.ToJson(resultado, true);
            string pasta = Path.Combine(Application.persistentDataPath, "Benchmarks");
            string nome = $"Costa-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.json";
            exportacao = Task.Run(() =>
            {
                try
                {
                    Directory.CreateDirectory(pasta);
                    File.WriteAllText(Path.Combine(pasta, nome), json);
                    return nome;
                }
                catch (IOException) { return ""; }
                catch (UnauthorizedAccessException) { return ""; }
                catch (NotSupportedException) { return ""; }
            });
        }
    }
}
