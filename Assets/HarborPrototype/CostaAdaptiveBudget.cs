using System;

namespace CostaLivre
{
    // A RAM total do Xbox não mede o orçamento UWP. Guarde os dois valores
    // da mesma amostra e compare em bytes; o fallback do profiler é uma estimativa.
    internal struct CostaMemoriaProcessoXbox
    {
        internal const ulong MiB = 1024UL * 1024;
        internal const ulong LimiteFallback = 1024 * MiB;
        private const ulong ReservaPressao = 160 * MiB, ReservaRetomada = 256 * MiB;
        private ulong usados, limite;
        internal bool Pressionada { get; private set; }
        internal int LimiteMiB => (int)((limite == 0 ? LimiteFallback : limite) / MiB);
        internal bool MedidaPeloSistema { get; private set; }

        internal bool Amostrar(ulong appUsado, ulong appLimite, ulong estimativaUnity, bool alerta)
        {
            MedidaPeloSistema = appUsado > 0 && appLimite is >= 64 * MiB and <= 64 * 1024 * MiB;
            usados = MedidaPeloSistema ? appUsado : estimativaUnity;
            limite = MedidaPeloSistema ? appLimite : LimiteFallback;
            bool antes = Pressionada;
            if (alerta) Pressionada = true;
            else if (usados != 0)
            {
                // Não subtrair unsigned quando o app já passou do limite.
                ulong folga = usados >= limite ? 0UL : limite - usados;
                Pressionada = antes
                    ? usados >= limite * .70 || folga < ReservaRetomada
                    : usados >= limite * .80 || folga < ReservaPressao;
            }
            return Pressionada != antes;
        }

        internal bool PodeIniciarUltra(ulong bytesDoPacoteComPico)
        {
            if (Pressionada || usados == 0 || usados >= limite) return false;
            // O preço inteiro dos mapas é pago só na admissão do pacote.
            // Compare a folga em vez de somar valores potencialmente inválidos.
            ulong folga = limite - usados;
            return folga >= ReservaPressao && bytesDoPacoteComPico <= folga - ReservaPressao &&
                usados + bytesDoPacoteComPico < limite * .80;
        }
    }

    internal sealed class CostaAdaptiveBudget
    {
        internal enum Pressure { None, Gpu, Cpu, Memory, Mixed, Unknown }
        private int slow, fast, paced, memorySamples, saturacaoGpu, ultimoAlvo;
        private double lastSampleAt = double.NegativeInfinity;
        private double cooldown, nextPacedProbe;
        private double frame, cpu, gpu;
        private bool janelaMuitoLenta;
        internal Pressure Bottleneck { get; private set; }
        internal int GpuTier { get; private set; }
        internal int CpuTier { get; private set; }
        internal double FrameMs => frame;

        internal static bool JanelaPronta(float[] anel, int cursor, int novos, float agora, float proxima)
        {
            if (agora < proxima) return false;
            if (novos >= 12) return true;
            // Abaixo de 6 FPS, juntar 12 quadros leva mais de 2 s. Sample interpreta
            // esse intervalo como suspensão e nunca atinge três janelas de sobrecarga.
            // Após o aquecimento, aceite uma janela curta só com atraso repetido.
            // Um engasgo isolado ou o primeiro quadro depois de uma pausa não bastam.
            if (proxima <= 0 || novos < 2 || agora < proxima + .45f) return false;
            int lentos = 0;
            for (int j = 0; j < novos; ++j)
            {
                if (--cursor < 0) cursor = anel.Length - 1;
                if (anel[cursor] >= 150f && ++lentos == 2) return true;
            }
            return false;
        }

        // Diagnóstico conserva todos os frames; somente o controlador descarta
        // um outlier isolado de carga de cena. As janelas não se sobrepõem.
        internal static double CustoDaJanela(float[] anel, int cursor, int novos, int alvo) =>
            CustoDaJanela(anel, cursor, novos, alvo, out _);

        internal static double CustoDaJanela(float[] anel, int cursor, int novos, int alvo, out double fracaoLenta)
        {
            fracaoLenta = 0;
            if (anel == null || anel.Length == 0 || novos <= 0) return 0;
            int n = Math.Min(novos, anel.Length);
            double soma = 0, pico = 0, segundo = 0;
            double orcamento = 1000d / Math.Max(1, alvo);
            int validos = 0, lentos = 0;
            int i = (cursor % anel.Length + anel.Length) % anel.Length;
            for (int j = 0; j < n; j++)
            {
                if (--i < 0) i = anel.Length - 1;
                double custo = anel[i];
                if (!double.IsFinite(custo) || custo <= 0) continue;
                soma += custo;
                validos++;
                if (custo > orcamento * 1.20) lentos++;
                if (custo > pico) { segundo = pico; pico = custo; }
                else if (custo > segundo) segundo = custo;
            }
            if (validos >= 12 && pico > orcamento * 4 && pico > segundo * 3)
            {
                soma -= pico;
                validos--;
                lentos--;
            }
            if (validos >= 12) fracaoLenta = (double)lentos / validos;
            return validos == 0 ? 0 : soma / validos;
        }

        internal static bool PressaoDeMemoria(bool anterior, double alocados, int memoria, bool alerta)
        {
            if (alerta) return true;
            if (memoria <= 0 || !double.IsFinite(alocados)) return false;
            return alocados > memoria * (anterior ? .50d : .56d);
        }

        // Uma troca de meta ou retorno do menu encerra a série de medições.
        // Mantém os degraus e o tempo de espera para não oscilar ao pausar.
        internal void InterromperJanela()
        {
            slow = fast = paced = memorySamples = saturacaoGpu = 0;
            frame = cpu = gpu = 0;
            janelaMuitoLenta = false;
        }

        internal static int Escala(int configurada, int nivel, int minimo, bool mobile, bool extremo)
        {
            int teto = Math.Clamp(configurada, minimo, 100);
            // O primeiro degrau mobile alivia os efeitos antes de mexer na imagem.
            int limiteVisual = mobile ? Math.Clamp(teto - 20, 50, 75) : 45;
            int piso = Math.Min(teto, Math.Max(minimo, extremo ? 25 : limiteVisual));
            int passos = Math.Clamp(nivel - (mobile && !extremo ? 1 : 0), 0, 8);
            return Math.Clamp(teto - passos * 5, piso, teto);
        }

        internal bool Sample(double now,int target,double frameMs,double cpuMs,double gpuMs,bool memory,
            double fracaoLenta = 0, bool jogandoSemPausa = false)
        {
            if (!double.IsFinite(now) || !double.IsFinite(frameMs) || frameMs <= 0 || target <= 0 || now <= lastSampleAt)
                return false;
            // Duas janelas consecutivas realmente lentas em jogo ativo não
            // viram uma pausa só porque medir dois quadros levou mais de 2 s.
            // HarborGraphics interrompe explicitamente a série ao pausar/suspender.
            bool muitoLenta = frameMs >= 150d;
            bool lentidaoContinua = jogandoSemPausa && muitoLenta && janelaMuitoLenta;
            if (now - lastSampleAt > 2 && !lentidaoContinua || target != ultimoAlvo)
                InterromperJanela();
            janelaMuitoLenta = muitoLenta;
            ultimoAlvo = target;
            lastSampleAt = now;
            static double Smooth(double old,double next) => old == 0 ? next : old*.75 + next*.25;
            frame = Smooth(frame, frameMs);
            // Sem temporizadores comparáveis, o tempo de quadro ainda informa
            // sobrecarga, mas não há prova para atribuí-la à CPU ou GPU.
            bool pareado = double.IsFinite(cpuMs) && cpuMs > 0 && double.IsFinite(gpuMs) && gpuMs > 0;
            cpu = pareado ? Smooth(cpu, cpuMs) : 0;
            gpu = pareado ? Smooth(gpu, gpuMs) : 0;
            double budget = target > 0 ? 1000d / target : 1000d;
            double work=Math.Max(cpu,gpu);
            Pressure carga = gpu>budget*.8 && gpu>cpu*1.12 ? Pressure.Gpu
                : cpu>budget*.8 && cpu>gpu*1.10 ? Pressure.Cpu
                : cpu > budget*.85 && gpu > budget*.85 ? Pressure.Mixed
                : frame>budget*1.13 ? Pressure.Unknown : Pressure.None;
            Bottleneck = memory ? Pressure.Memory : carga;
            // Só corta dois degraus se houver atraso em muitos quadros e
            // temporizadores recentes comprovarem folga de CPU nas duas janelas.
            // A média suavizada sozinha reage tarde a mudanças bruscas de cena.
            bool gpuSaturada = !memory && fracaoLenta is >= .25 and <= 1 &&
                frameMs > budget * 1.20 && pareado && gpuMs > budget * 1.25 &&
                cpuMs < budget && gpuMs > cpuMs * 1.20;
            saturacaoGpu = gpuSaturada ? Math.Min(saturacaoGpu + 1, 2) : 0;
            // A média antiga não deve apertar mais um degrau quando a
            // janela nova já recuperou o ritmo, por exemplo ao sair de um interior.
            bool constrained = frameMs > budget * 1.10 && frame > budget * 1.10 && carga != Pressure.None;
            slow = constrained ? Math.Min(slow + 1, 6) : 0;
            memorySamples = memory ? Math.Min(memorySamples + 1, 6) : 0;
            // A 60 FPS-vSynced game cannot measure frames faster than the display.
            // Require measured CPU/GPU headroom (or a conservative frametime proxy)
            // across distinct samples to raise resolution without ping-pong.
            bool headroom = work > 0 ? work < budget * .72 : frame < budget * .98;
            fast = !memory && frame < budget * 1.04 && headroom ? Math.Min(fast + 1, 24) : 0;
            // The fallback cannot measure headroom through vsync. Try just one
            // tier after sustained pacing and leave time to observe the result.
            bool pacedSample = !memory && work == 0 && frame <= budget * 1.025;
            paced = pacedSample ? Math.Min(paced + 1, 48) : 0;
            if(now<cooldown) return false;
            if (saturacaoGpu >= 2 && GpuTier < 8)
            {
                GpuTier = Math.Min(8, GpuTier + 2);
                Bottleneck = Pressure.Gpu;
                slow = fast = paced = saturacaoGpu = 0;
                cooldown = now + 3.25;
                nextPacedProbe = Math.Max(nextPacedProbe, now + 15);
                return true;
            }
            // Reduz o orçamento do mundo antes de a pressão de memória virar travamento.
            if (memorySamples >= 3 && CpuTier < 4)
            {
                CpuTier++;
                slow = fast = paced = memorySamples = 0;
                cooldown = now + 3.25;
                nextPacedProbe = Math.Max(nextPacedProbe, now + 15);
                return true;
            }
            if(slow>=3 && (!memory || CpuTier >= 4))
            {
                slow = fast = paced = 0;
                cooldown = now + 3.25;
                nextPacedProbe = Math.Max(nextPacedProbe, now + 15);
                // Sem temporizador confiável, teste o orçamento de simulação a
                // cada dois degraus de renderização em vez de esgotar todos os
                // oito níveis de resolução antes de aliviar a CPU do celular.
                if (carga == Pressure.Unknown && CpuTier < 4 && GpuTier >= (CpuTier + 1) * 2)
                {
                    CpuTier++;
                    return true;
                }
                if (carga == Pressure.Mixed && CpuTier < 4 && (CpuTier <= GpuTier || GpuTier >= 8))
                {
                    CpuTier++;
                    return true;
                }
                if((carga is Pressure.Gpu or Pressure.Mixed or Pressure.Unknown) && GpuTier<8) { GpuTier++; return true; }
                if((carga is Pressure.Cpu or Pressure.Unknown) && CpuTier<4) { CpuTier++; return true; }
            }
            bool pacedProbe = paced >= 32 && now >= nextPacedProbe;
            if ((fast >= 18 || pacedProbe) && (GpuTier > 0 || CpuTier > 0))
            {
                fast = paced = 0;
                cooldown = now + (pacedProbe ? 2.5 : 10);
                if (pacedProbe)
                    nextPacedProbe = now + 18;
                if (CpuTier > 0) CpuTier--; else GpuTier--;
                return true;
            }
            return false;
        }

        internal bool Reset()
        {
            bool changed=GpuTier!=0||CpuTier!=0;
            InterromperJanela();
            Bottleneck = Pressure.None;
            GpuTier=CpuTier=ultimoAlvo=0;
            cooldown=nextPacedProbe=0;
            lastSampleAt = double.NegativeInfinity;
            return changed;
        }
    }
}
