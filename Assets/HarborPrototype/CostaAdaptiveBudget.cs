using System;

namespace CostaLivre
{
    internal sealed class CostaAdaptiveBudget
    {
        internal enum Pressure { None, Gpu, Cpu, Memory, Mixed, Unknown }
        private int slow, fast, paced, memorySamples;
        private double lastSampleAt = double.NegativeInfinity;
        private double cooldown, nextPacedProbe;
        private double frame, cpu, gpu;
        private double cpuAt = double.NegativeInfinity, gpuAt = double.NegativeInfinity;
        internal Pressure Bottleneck { get; private set; }
        internal int GpuTier { get; private set; }
        internal int CpuTier { get; private set; }
        internal double FrameMs => frame;

        // Diagnóstico conserva todos os frames; somente o controlador descarta
        // um outlier isolado de carga de cena. As janelas não se sobrepõem.
        internal static double CustoDaJanela(float[] anel, int cursor, int novos, int alvo)
        {
            if (anel == null || anel.Length == 0 || novos <= 0) return 0;
            int n = Math.Min(novos, anel.Length);
            double soma = 0, pico = 0, segundo = 0;
            int validos = 0;
            int i = (cursor % anel.Length + anel.Length) % anel.Length;
            for (int j = 0; j < n; j++)
            {
                if (--i < 0) i = anel.Length - 1;
                double custo = anel[i];
                if (!double.IsFinite(custo) || custo <= 0) continue;
                soma += custo;
                validos++;
                if (custo > pico) { segundo = pico; pico = custo; }
                else if (custo > segundo) segundo = custo;
            }
            double orcamento = 1000d / Math.Max(1, alvo);
            if (validos >= 12 && pico > orcamento * 4 && pico > segundo * 3)
                return (soma - pico) / (validos - 1);
            return validos == 0 ? 0 : soma / validos;
        }

        internal static bool PressaoDeMemoria(bool anterior, double alocados, int memoria, bool alerta)
        {
            if (alerta) return true;
            if (memoria <= 0 || !double.IsFinite(alocados)) return false;
            return alocados > memoria * (anterior ? .50d : .56d);
        }

        internal bool Sample(double now,int target,double frameMs,double cpuMs,double gpuMs,bool memory)
        {
            if (!double.IsFinite(now) || !double.IsFinite(frameMs) || frameMs <= 0 || target <= 0 || now <= lastSampleAt)
                return false;
            if (now - lastSampleAt > 2)
            {
                // A menu/pause or suspend is not a run of either fast or slow frames.
                slow = fast = paced = memorySamples = 0;
                frame = cpu = gpu = 0;
            }
            lastSampleAt = now;
            static double Smooth(double old,double next) => old == 0 ? next : old*.75 + next*.25;
            frame = Smooth(frame, frameMs);
            if (now - cpuAt > 1.7) cpu = 0;
            if (now - gpuAt > 1.7) gpu = 0;
            if (double.IsFinite(cpuMs) && cpuMs > 0) { cpu = Smooth(cpu,cpuMs); cpuAt = now; }
            if (double.IsFinite(gpuMs) && gpuMs > 0) { gpu = Smooth(gpu,gpuMs); gpuAt = now; }
            double budget = target > 0 ? 1000d / target : 1000d;
            double work=Math.Max(cpu,gpu);
            Pressure carga = gpu>budget*.8 && gpu>cpu*1.12 ? Pressure.Gpu
                : cpu>budget*.8 && cpu>gpu*1.10 ? Pressure.Cpu
                : cpu > budget*.85 && gpu > budget*.85 ? Pressure.Mixed
                : frame>budget*1.13 ? Pressure.Unknown : Pressure.None;
            Bottleneck = memory ? Pressure.Memory : carga;
            bool constrained=frame>budget*1.10 && carga!=Pressure.None;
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
            GpuTier=CpuTier=slow=fast=paced=memorySamples=0;
            cooldown=nextPacedProbe=frame=cpu=gpu=0;
            cpuAt = gpuAt = lastSampleAt = double.NegativeInfinity;
            Bottleneck=Pressure.None;
            return changed;
        }
    }
}
