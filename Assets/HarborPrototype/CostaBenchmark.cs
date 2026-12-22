using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Profiling;

namespace CostaLivre
{
    internal sealed class CostaBenchmark
    {
        internal enum Etapa { Parado, NaFila, Aquecendo, Gravando, Resultado, Interrompido }
        internal Etapa Estado { get; private set; }
        private float[] quadros;
        private int n, gcInicial;
        private CostaAmostraDesempenho.Relogio relogio;
        private double proximaTelemetriaMs, totalCpu, totalGpu;
        private int ultimaJanela;
        private Vector3 posicaoAnterior, posicaoAnteriorP2;
        private Resultado resultado;
        private Resultado anteriorCompleto;
        private string comparacaoCurta;
        private bool comparacaoPt;
        private NumberFormatInfo formatoComparacao;
        private Task<string> exportacao;
        private string retorno;
        private string resumo;
        private string detalhe;
        private bool idiomaDoDetalhe;
        private NumberFormatInfo formatoDoResumo, formatoDoDetalhe;
        private ProfilerRecorder drawCalls, gcBytes, memoriaDoProcesso, memoriaGrafica, heapGerenciado;
        private long totalDesenhos, totalGc;
        private int amostrasDesenhos, amostrasGc;
        internal string UltimoArquivo
        {
            get
            {
                if (exportacao?.IsCompleted == true)
                {
                    retorno = exportacao.Status == TaskStatus.RanToCompletion ? exportacao.Result : "";
                    _ = exportacao.Exception;
                    exportacao = null;
                }
                return retorno;
            }
        }

        [Serializable]
        private struct Ponto
        {
            public Vector3 posicao, posicaoP2;
            public int modeloVeiculoP2;
            public double tempoMs;
            public float chuva, noite, velocidadeMps;
            public int procurado, andares, escala, pressaoGrafica, pressaoMundo, modeloVeiculo, reacoesAtivas;
            public bool poucaMemoria;
        }

        [Serializable]
        private struct Trecho
        {
            public Ponto fim;
            public CostaAmostraDesempenho.Intervalo medicao;
            public int janelasCpu, janelasGpu, amostrasDrawCalls, amostrasGcBytes;
            public double cpuMsSoma, gpuMsSoma;
            public long drawCallsSoma, gcBytesSoma;
        }

        [Serializable]
        private struct MemoriaAmostrada
        {
            public int amostras;
            public double inicioMiB, fimMiB, picoMiB;

            public MemoriaAmostrada(int _)
            {
                amostras = 0;
                inicioMiB = fimMiB = picoMiB = -1d;
            }

            internal void Registrar(ProfilerRecorder contador)
            {
                if (!contador.Valid) return;
                long bytes = contador.CurrentValue;
                if (bytes <= 0) return;
                double mib = bytes / 1048576d;
                if (amostras++ == 0) inicioMiB = mib;
                fimMiB = mib;
                picoMiB = Math.Max(picoMiB, mib);
            }
        }

        [Serializable]
        private sealed class Resultado
        {
            public string versao, momentoUtc, plataforma, gpu, api, cpu, unity, sessao, buildGuid;
            public int formato = 2;
            public bool completa;
            public string estado;
            public double segundosMedidos;
            public int perfilPorTrecho = 2; // inclui contagens de quadros dentro do alvo e de 60 FPS
            public int perfilDeMemoria = 1;
            public int perfilDaDupla = 1;
            // Estimativa da Unity; não mede VRAM física dedicada.
            public MemoriaAmostrada grafica = new(0), heapGerenciado = new(0);
            public int escalaSolicitada, distancia, desfoque;
            public bool telaDividida, extremo, ladoALado;
            public string percursoP1, percursoP2;
            public Ponto pico;
            public CostaAmostraDesempenho.Intervalo atrasos;
            public Trecho[] trechos = new Trecho[CostaAmostraDesempenho.Segundos];
            public Vector3 inicio, fim, inicioP2, fimP2;
            public int amostrasPosicaoP2;
            public float distanciaAmostradaP2;
            public float distanciaAmostrada;
            public int amostrasPosicao, janelasCpu, janelasGpu, quadrosFsr;
            public bool fsrSolicitado, escalaTravada, mundoTravado;
            public double cpuMsMediaDasJanelas = -1, gpuMsMediaDasJanelas = -1;
            public bool editor, adaptativo;
            public int ramSistemaMiB, largura, altura, alvoFps, preset, texturas, sombras, amostras, gcGeracao0;
            public int escalaInicial, escalaMin, escalaMax;
            public int amostrasDrawCalls, amostrasGcBytes;
            // -1 + zero amostras significa que o contador não estava disponível.
            public double drawCallsPorQuadro = -1, gcBytesPorQuadro = -1;
            public int amostrasMemoriaProcesso;
            public double memoriaProcessoPrimeiraMiB = -1, memoriaProcessoUltimaMiB = -1, memoriaProcessoPicoMiB = -1;
            public double mediaMs, p95Ms, p99Ms, fpsMedio, fpsPior1, fpsPior01;
            public double memoriaUnityInicioMiB, memoriaUnityFimMiB, memoriaUnityPicoMiB, cpuMsUltimaJanela, gpuMsUltimaJanela;
        }

#if UNITY_ANDROID && COSTA_ENSAIO_ANDROID && !UNITY_EDITOR
        [Serializable]
        private sealed class RegistroDoPercurso
        {
            public CostaRoteiroAndroid.Medicao percurso;
            public Resultado medicao;
        }

        [Serializable]
        private sealed class RegistroParcialDoPercurso
        {
            public CostaRoteiroAndroid.Medicao percurso;
            public string estado = "interrompido", motivo;
            public double segundosMedidos;
            public CostaAmostraDesempenho.Intervalo atrasos;
        }

        internal double SegundoDoPercurso => Estado == Etapa.Gravando ? relogio.TempoMs * .001 : 0d;

        // Não entra na lista de resultados completos nem fornece um FPS de
        // 30 s quando o teste sequer chegou a gravar os primeiros quadros.
        internal static string RegistroAndroidParcial(CostaRoteiroAndroid.Medicao percurso, string motivo, CostaBenchmark janela)
        {
            var atrasos = janela?.resultado?.atrasos ?? default;
            return JsonUtility.ToJson(new RegistroParcialDoPercurso
            {
                percurso = percurso, motivo = motivo, atrasos = atrasos,
                segundosMedidos = atrasos.tempoMs * .001
            });
        }

        internal string RegistroAndroid(CostaRoteiroAndroid.Medicao percurso)
        {
            if (Estado != Etapa.Resultado || resultado == null)
                throw new InvalidOperationException("Janela incompleta.");
            return JsonUtility.ToJson(new RegistroDoPercurso { percurso = percurso, medicao = resultado });
        }
#endif

        internal string ResultadoCurto
        {
            get
            {
                if (Estado != Etapa.Resultado || resultado == null) return "";
                // O resultado é imutável até Armar. Não formatar de novo a cada
                // evento IMGUI, exceto se a cultura mudou ou permite alteração.
                var formato = NumberFormatInfo.CurrentInfo;
                if (resumo == null || !ReferenceEquals(formatoDoResumo, formato))
                {
                    resumo = $"{resultado.fpsMedio:0.0} FPS · P99 {resultado.p99Ms:0.0} ms · n={resultado.amostras}";
                    formatoDoResumo = formato.IsReadOnly ? formato : null;
                }
                return resumo;
            }
        }
        internal string DetalheDaMedicao(bool portugues)
        {
            if (resultado == null || Estado is not (Etapa.Resultado or Etapa.Interrompido)) return "";
            var formato = NumberFormatInfo.CurrentInfo;
            if (detalhe == null || idiomaDoDetalhe != portugues || !ReferenceEquals(formatoDoDetalhe, formato))
            {
                idiomaDoDetalhe = portugues;
                var atrasos = resultado.atrasos;
                string janela = resultado.completa ? $"{resultado.fpsMedio:0.0} FPS · P99 {resultado.p99Ms:0.#} ms" :
                    portugues ? $"Parcial {resultado.segundosMedidos:0.0}s" : $"Partial {resultado.segundosMedidos:0.0}s";
                detalhe = portugues
                    ? $"{janela} · ≥50 ms: {atrasos.acima50ms} · pico {atrasos.picoMs:0.#} ms"
                    : $"{janela} · ≥50 ms: {atrasos.acima50ms} · peak {atrasos.picoMs:0.#} ms";
                formatoDoDetalhe = formato.IsReadOnly ? formato : null;
            }
            return detalhe;
        }

        private static bool MesmoPerfil(Resultado a,Resultado b)=>
            a!=null&&b!=null&&a.buildGuid==b.buildGuid&&a.versao==b.versao&&
            a.cpu==b.cpu&&a.gpu==b.gpu&&a.api==b.api&&a.plataforma==b.plataforma&&a.sessao==b.sessao&&
            a.largura==b.largura&&a.altura==b.altura&&a.preset==b.preset&&a.texturas==b.texturas&&a.sombras==b.sombras&&
            a.alvoFps==b.alvoFps&&a.escalaSolicitada==b.escalaSolicitada&&a.adaptativo==b.adaptativo&&
            a.escalaTravada==b.escalaTravada&&a.mundoTravado==b.mundoTravado&&a.extremo==b.extremo&&
            a.fsrSolicitado==b.fsrSolicitado&&a.distancia==b.distancia&&a.desfoque==b.desfoque&&
            a.telaDividida==b.telaDividida&&a.ladoALado==b.ladoALado&&
            a.escalaMin==b.escalaMin&&a.escalaMax==b.escalaMax&&
            a.percursoP1==b.percursoP1&&a.percursoP2==b.percursoP2;

        private string CompararUltimas(bool pt,bool longa)
        {
            if(Estado!=Etapa.Resultado||resultado?.completa!=true||anteriorCompleto?.completa!=true)return "";
            return CostaExportacaoBenchmark.Comparacao(pt,anteriorCompleto.fpsMedio,resultado.fpsMedio,
                MesmoPerfil(anteriorCompleto,resultado),longa);
        }
        internal string ComparacaoDasMedicoes(bool pt)
        {
            var formato=NumberFormatInfo.CurrentInfo;
            if(comparacaoCurta==null||comparacaoPt!=pt||!ReferenceEquals(formatoComparacao,formato))
            {
                comparacaoPt=pt;formatoComparacao=formato.IsReadOnly?formato:null;
                comparacaoCurta=CompararUltimas(pt,false);
            }
            return comparacaoCurta;
        }

        internal string CaminhoUltimoArquivo => UltimoArquivo is string nome && nome.Length > 0
            ? Path.Combine(Application.persistentDataPath, "Benchmarks", nome) : null;

        internal bool PodeCopiarResumo=>resultado!=null&&resultado.amostras>0&&
            (Estado==Etapa.Resultado||Estado==Etapa.Interrompido&&
                CostaAmostraDesempenho.ParcialExportavel(resultado.amostras,resultado.atrasos));
        internal bool PodeExportar=>PodeCopiarResumo&&exportacao==null;
        internal string ResumoCompartilhavel(bool pt)
        {
            if(!PodeCopiarResumo)return null;
            string dados=CostaExportacaoBenchmark.Resumo(pt,resultado.completa,resultado.amostras,resultado.segundosMedidos,
                resultado.fpsMedio,resultado.fpsPior1,resultado.p95Ms,resultado.p99Ms,resultado.atrasos.acima50ms,
                resultado.atrasos.picoMs,resultado.versao,resultado.plataforma,resultado.cpu,resultado.gpu,
                resultado.largura,resultado.altura,resultado.preset,resultado.escalaMin,resultado.escalaMax,
                resultado.alvoFps,resultado.atrasos.dentroDoAlvo,resultado.atrasos.dentroDe60);
            string diferenca=CompararUltimas(pt,true);
            if(string.IsNullOrEmpty(dados))return dados;
            if(resultado.completa)
            {
                double pior=double.PositiveInfinity;int trecho=-1;
                for(int i=0;i<resultado.trechos.Length;i++)
                {
                    var janela=resultado.trechos[i].medicao;
                    // Não eleger um fragmento curto como pior trecho.
                    if(janela.tempoMs<750d)continue;
                    double fps=CostaAmostraDesempenho.FpsDaJanela(janela);
                    if(fps>0d&&fps<pior){pior=fps;trecho=i;}
                }
                if(trecho>=0)
                    dados+="\n"+(pt?$"Pior janela iniciada aos {trecho}s: {pior:0.0} FPS":
                        $"Worst window starting at {trecho}s: {pior:0.0} FPS");
            }
            return diferenca.Length>0?dados+"\n"+diferenca:dados;
        }

        // O percurso automático empresta uma área exclusiva até o fim da janela.
        // Não a guardamos no resultado: Resumir lê apenas as n amostras novas.
        internal void Armar(float[] areaDoPercurso = null)
        {
            if (areaDoPercurso != null && areaDoPercurso.Length != CostaAmostraDesempenho.Capacidade)
                throw new ArgumentException("Capacidade de medição inválida.", nameof(areaDoPercurso));
            if(Estado==Etapa.Resultado&&resultado?.completa==true)anteriorCompleto=resultado;
            comparacaoCurta=null;formatoComparacao=null;
            SoltarContadores();
            Estado = Etapa.NaFila;
            quadros = areaDoPercurso;
            // O JSON anterior ainda pode terminar de gravar, mas não pertence a esta medição.
            exportacao = null;
            retorno = resumo = detalhe = null;
            formatoDoResumo = formatoDoDetalhe = null;
            n = 0;
            resultado = null;
        }

        internal void Cancelar()
        {
            SoltarContadores();
            if (Estado is Etapa.NaFila or Etapa.Aquecendo or Etapa.Gravando)
            {
                if (Estado == Etapa.Gravando && resultado != null && CostaAmostraDesempenho.ParcialExportavel(n, resultado.atrasos))
                {
                    // Interromper após um engasgo conserva as amostras reais,
                    // sem apresentar um FPS médio como se fossem 30 segundos.
                    resultado.estado = "interrompido";
                    resultado.completa = false;
                    resultado.amostras = n;
                    resultado.segundosMedidos = resultado.atrasos.tempoMs * .001;
                    detalhe = resumo = null;
                    formatoDoResumo = formatoDoDetalhe = null;
                }
                else resultado = null;
                Estado = Etapa.Interrompido;
            }
            quadros = null;
        }

        internal void InterromperEmAndamento()
        {
            if (Estado is Etapa.Aquecendo or Etapa.Gravando)
                Cancelar();
        }

        internal void Passo(bool gameplay, bool online, HarborGraphics graficos, Transform alvo,
            float chuva, float noite, int procurado, CostaVehicle carro, CostaInteriors interiores, bool telaDividida,
            Transform alvo2 = null, CostaVehicle carro2 = null, bool ladoALado = false)
        {
            if (Estado is not (Etapa.NaFila or Etapa.Aquecendo or Etapa.Gravando)) return;
            if (!gameplay)
            {
                InterromperEmAndamento();
                return;
            }
            double agora = Time.unscaledTimeAsDouble;
            if (!double.IsFinite(agora) || alvo == null || graficos == null)
            {
                Cancelar();
                return;
            }
            if (Estado == Etapa.NaFila)
            {
                // Alocar antes dos 5 s de aquecimento, não na primeira amostra.
                quadros ??= new float[CostaAmostraDesempenho.Capacidade];
                int alvoFps = graficos.PracticalTarget;
                resultado = new Resultado
                {
                    editor = Application.isEditor, versao = Application.version, unity = Application.unityVersion,
                    buildGuid = Application.buildGUID, fsrSolicitado = graficos.FsrEnabled,
                    escalaTravada = graficos.ScaleLocked, mundoTravado = graficos.WorldLocked,
                    plataforma = Application.platform.ToString(), gpu = SystemInfo.graphicsDeviceName,
                    api = SystemInfo.graphicsDeviceType.ToString(), cpu = SystemInfo.processorType,
                    sessao = online ? "multiplayer" : telaDividida ? "dupla-local" : "solo",
                    telaDividida = telaDividida, ladoALado = telaDividida && ladoALado,
                    ramSistemaMiB = SystemInfo.systemMemorySize, largura = Screen.width, altura = Screen.height,
                    alvoFps = alvoFps, preset = graficos.Preset, sombras = graficos.ShadowQuality,
                    texturas = graficos.TextureQuality, adaptativo = graficos.AdaptiveResolution,
                    escalaSolicitada = graficos.ResolutionPercent, distancia = graficos.Distance,
                    desfoque = graficos.DesfoqueDoPerfilPara(alvoFps), extremo = graficos.Extreme
                };
                // Prepare antes do relógio medido, sem colher durante o aquecimento.
                memoriaDoProcesso = AbrirContador(ProfilerCategory.Memory, "System Used Memory", capacidade: 0);
                memoriaGrafica = AbrirContador(ProfilerCategory.Memory, "Gfx Used Memory", capacidade: 0);
                heapGerenciado = AbrirContador(ProfilerCategory.Memory, "GC Used Memory", capacidade: 0);
                relogio.Iniciar(agora);
                Estado = Etapa.Aquecendo;
                return;
            }

            if (online != (resultado.sessao == "multiplayer") || telaDividida != resultado.telaDividida ||
                telaDividida && (alvo2 == null || resultado.ladoALado != ladoALado) ||
                resultado.largura != Screen.width || resultado.altura != Screen.height ||
                resultado.alvoFps != graficos.PracticalTarget || resultado.alvoFps <= 0 ||
                resultado.preset != graficos.Preset || resultado.sombras != graficos.ShadowQuality ||
                resultado.texturas != graficos.TextureQuality || resultado.adaptativo != graficos.AdaptiveResolution ||
                resultado.fsrSolicitado != graficos.FsrEnabled || resultado.escalaTravada != graficos.ScaleLocked ||
                resultado.mundoTravado != graficos.WorldLocked || resultado.escalaSolicitada != graficos.ResolutionPercent ||
                // A meta já foi conferida acima. Evitar consultar a tela e o vSync novamente.
                resultado.distancia != graficos.Distance || resultado.desfoque != graficos.DesfoqueDoPerfilPara(resultado.alvoFps) ||
                resultado.extremo != graficos.Extreme || !relogio.Avancar(agora, out int trecho, out float ms))
            {
                Cancelar();
                return;
            }
            if (Estado == Etapa.Aquecendo)
            {
                if (relogio.TempoMs < CostaAmostraDesempenho.Aquecimento * 1000d) return;
                relogio.Iniciar(agora);
                n = 0;
                Estado = Etapa.Gravando;
                drawCalls = AbrirContador(ProfilerCategory.Render, "Draw Calls Count");
                gcBytes = AbrirContador(ProfilerCategory.Memory, "GC Allocated In Frame");
                totalDesenhos = totalGc = 0;
                amostrasDesenhos = amostrasGc = 0;
                proximaTelemetriaMs = 500d;
                totalCpu = totalGpu = 0;
                ultimaJanela = graficos.JanelaMedida;
                resultado.momentoUtc = DateTime.UtcNow.ToString("O");
                resultado.memoriaUnityInicioMiB = resultado.memoriaUnityPicoMiB = MemoriaAtual();
                AmostrarMemoria();
                resultado.escalaInicial = resultado.escalaMin = resultado.escalaMax = graficos.ActualPercent;
                RegistrarPosicao(alvo.position);
                if (telaDividida) RegistrarPosicaoP2(alvo2.position);
                resultado.percursoP1 = carro != null ? "carro" : "a-pe";
                resultado.percursoP2 = telaDividida ? carro2 != null ? "carro" : "a-pe" : "";
                gcInicial = GC.CollectionCount(0);
                return;
            }

            if (n >= quadros.Length)
            {
                // Sem truncar um relatório de 30 s para parecer uma sessão válida.
                Cancelar();
                return;
            }
            quadros[n++] = ms;
            if ((carro != null ? "carro" : "a-pe") != resultado.percursoP1) resultado.percursoP1 = "misto";
            if (telaDividida && (carro2 != null ? "carro" : "a-pe") != resultado.percursoP2) resultado.percursoP2 = "misto";
            bool maior = ms > resultado.atrasos.picoMs;
            resultado.atrasos.Somar(ms, resultado.alvoFps);
            ref Trecho atual = ref resultado.trechos[trecho];
            atual.medicao.Somar(ms, resultado.alvoFps);
            // Pico, fechamento e telemetria usam a mesma posição deste quadro.
            bool fechou = relogio.TempoMs >= (trecho + 1) * 1000d;
            bool terminou = relogio.Terminou;
            bool medirPosicao = terminou || relogio.TempoMs >= proximaTelemetriaMs;
            bool lerPosicao = maior || fechou || medirPosicao;
            Vector3 posicao = lerPosicao ? alvo.position : default;
            Vector3 posicaoP2 = lerPosicao && telaDividida ? alvo2.position : default;
            if (maior || fechou)
            {
                var ponto = new Ponto
                {
                    tempoMs = relogio.TempoMs, posicao = posicao, posicaoP2 = posicaoP2,
                    modeloVeiculoP2 = carro2 == null ? -1 : (int)carro2.VisualStyle,
                    chuva = chuva, procurado = procurado,
                    noite = noite, modeloVeiculo = carro == null ? -1 : (int)carro.VisualStyle,
                    velocidadeMps = carro?.Speed ?? 0f, andares = interiores?.LoadedFloors ?? -1,
                    reacoesAtivas = CostaNpcReactions.Active.Count,
                    escala = graficos.ActualPercent, poucaMemoria = graficos.MemoriaPressionada,
                    pressaoMundo = graficos.WorldTier, pressaoGrafica = graficos.PressaoGrafica
                };
                if (maior) resultado.pico = ponto;
                if (fechou) atual.fim = ponto;
            }
            if (graficos.FsrAplicado) resultado.quadrosFsr++;
            resultado.escalaMin = Math.Min(resultado.escalaMin, graficos.ActualPercent);
            resultado.escalaMax = Math.Max(resultado.escalaMax, graficos.ActualPercent);
            // Uma janela é contabilizada só uma vez, mesmo com muitos frames.
            if (ultimaJanela != graficos.JanelaMedida)
            {
                ultimaJanela = graficos.JanelaMedida;
                if (graficos.CpuMs > 0 && double.IsFinite(graficos.CpuMs))
                {
                    resultado.janelasCpu++;
                    totalCpu += graficos.CpuMs;
                    atual.janelasCpu++;
                    atual.cpuMsSoma += graficos.CpuMs;
                }
                if (graficos.GpuMs > 0 && double.IsFinite(graficos.GpuMs))
                {
                    resultado.janelasGpu++;
                    totalGpu += graficos.GpuMs;
                    atual.janelasGpu++;
                    atual.gpuMsSoma += graficos.GpuMs;
                }
            }
            // LateUpdate lê o último quadro completo, correspondente ao unscaledDeltaTime.
            if (Acumular(drawCalls, ref totalDesenhos, ref amostrasDesenhos, out long desenhos))
            {
                atual.amostrasDrawCalls++;
                atual.drawCallsSoma += desenhos;
            }
            if (Acumular(gcBytes, ref totalGc, ref amostrasGc, out long alocados))
            {
                atual.amostrasGcBytes++;
                atual.gcBytesSoma += alocados;
            }
            if (!terminou && medirPosicao)
            {
                proximaTelemetriaMs = (Math.Floor(relogio.TempoMs / 500d) + 1) * 500d;
                resultado.memoriaUnityPicoMiB = Math.Max(resultado.memoriaUnityPicoMiB, MemoriaAtual());
                AmostrarMemoria();
                RegistrarPosicao(posicao);
                if (telaDividida) RegistrarPosicaoP2(posicaoP2);
            }
            if (!terminou) return;
            var m = CostaAmostraDesempenho.Resumir(quadros, n);
            resultado.amostras = n;
            resultado.estado = "completo";
            resultado.completa = true;
            resultado.segundosMedidos = resultado.atrasos.tempoMs * .001;
            resultado.mediaMs = m.Media;
            resultado.fpsMedio = m.Media > 0 ? 1000 / m.Media : 0;
            resultado.p95Ms = m.P95;
            resultado.p99Ms = m.P99;
            resultado.fpsPior1 = m.Pior1;
            resultado.fpsPior01 = m.Pior01;
            resultado.memoriaUnityFimMiB = MemoriaAtual();
            AmostrarMemoria();
            resultado.memoriaUnityPicoMiB = Math.Max(resultado.memoriaUnityPicoMiB, resultado.memoriaUnityFimMiB);
            resultado.gcGeracao0 = GC.CollectionCount(0) - gcInicial;
            RegistrarPosicao(posicao);
            if (telaDividida) RegistrarPosicaoP2(posicaoP2);
            if (resultado.janelasCpu > 0) resultado.cpuMsMediaDasJanelas = totalCpu / resultado.janelasCpu;
            if (resultado.janelasGpu > 0) resultado.gpuMsMediaDasJanelas = totalGpu / resultado.janelasGpu;
            resultado.cpuMsUltimaJanela = resultado.janelasCpu > 0 && double.IsFinite(graficos.CpuMs) && graficos.CpuMs > 0 ? graficos.CpuMs : -1;
            resultado.gpuMsUltimaJanela = resultado.janelasGpu > 0 && double.IsFinite(graficos.GpuMs) && graficos.GpuMs > 0 ? graficos.GpuMs : -1;
            resultado.amostrasDrawCalls = amostrasDesenhos;
            resultado.amostrasGcBytes = amostrasGc;
            if (amostrasDesenhos > 0) resultado.drawCallsPorQuadro = (double)totalDesenhos / amostrasDesenhos;
            if (amostrasGc > 0) resultado.gcBytesPorQuadro = (double)totalGc / amostrasGc;
            SoltarContadores();
            quadros = null;
            comparacaoCurta=null;formatoComparacao=null;
            Estado = Etapa.Resultado;
        }

        private void RegistrarPosicao(Vector3 posicao)
        {
            if (resultado.amostrasPosicao++ == 0) resultado.inicio = posicao;
            else resultado.distanciaAmostrada += (posicao - posicaoAnterior).magnitude;
            posicaoAnterior = resultado.fim = posicao;
        }

        private void RegistrarPosicaoP2(Vector3 posicao)
        {
            if (resultado.amostrasPosicaoP2++ == 0) resultado.inicioP2 = posicao;
            else resultado.distanciaAmostradaP2 += (posicao - posicaoAnteriorP2).magnitude;
            posicaoAnteriorP2 = resultado.fimP2 = posicao;
        }

        internal bool Compartilhar()
        {
            if (!PodeExportar) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Sem permissão de armazenamento e sem URI file://. Só abre o seletor
            // por toque; o Android pede ao jogador que escolha um destino.
            try
            {
                string json = JsonUtility.ToJson(resultado, true);
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var atividade = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                using var tipo = intent.Call<AndroidJavaObject>("setType", "text/plain");
                using var texto = intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", json);
                using var classe = new AndroidJavaClass("android.content.Intent");
                using var seletor = classe.CallStatic<AndroidJavaObject>("createChooser", intent, "Costa Livre 2");
                atividade.Call("startActivity", seletor);
                return true;
            }
            catch (AndroidJavaException) { return false; }
            catch (NullReferenceException) { return false; }
#else
            return false;
#endif
        }

        internal static ProfilerRecorder AbrirContador(ProfilerCategory categoria, string nome, int capacidade = 2)
        {
            try
            {
                // Leitura instantânea do SO: sem histórico nem coleta por quadro.
                var contador = capacidade == 0 ? new ProfilerRecorder(categoria, nome, 0)
                    : ProfilerRecorder.StartNew(categoria, nome, capacidade);
                if (contador.Valid)
                    return contador;
                contador.Dispose();
            }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return default;
        }

        private static bool Acumular(ProfilerRecorder contador, ref long total, ref int amostras, out long valor)
        {
            valor = 0;
            if (!contador.Valid || (contador.Count == 0 && !contador.WrappedAround))
                return false;
            valor = contador.LastValue;
            if (valor < 0)
                return false;
            total += valor;
            amostras++;
            return true;
        }

        private void SoltarContadores()
        {
            drawCalls.Dispose();
            gcBytes.Dispose();
            memoriaDoProcesso.Dispose();
            memoriaGrafica.Dispose();
            heapGerenciado.Dispose();
            drawCalls = gcBytes = memoriaDoProcesso = memoriaGrafica = heapGerenciado = default;
        }

        private void AmostrarMemoria()
        {
            resultado.grafica.Registrar(memoriaGrafica);
            resultado.heapGerenciado.Registrar(heapGerenciado);
            if (!memoriaDoProcesso.Valid) return;
            long bytes = memoriaDoProcesso.CurrentValue;
            // O SO pode não expor a métrica neste Player ou devolver zero.
            if (bytes <= 0) return;
            double mib = bytes / 1048576d;
            if (resultado.amostrasMemoriaProcesso++ == 0)
                resultado.memoriaProcessoPrimeiraMiB = mib;
            resultado.memoriaProcessoUltimaMiB = mib;
            resultado.memoriaProcessoPicoMiB = Math.Max(resultado.memoriaProcessoPicoMiB, mib);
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
                CostaExportacaoBenchmark.Publicar(Path.Combine(pasta, nome), json) ? nome : "");
        }
    }
}
