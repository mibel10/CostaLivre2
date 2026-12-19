using System;
using System.Reflection;
using CostaLivre;
using Unity.Profiling;
using UnityEngine;

internal static class MemoriaDoProcesso
{
    internal static void Testar(Action<bool> verificar)
    {
        var medidor = new CostaBenchmark();
        var graficos = new HarborGraphics();
        var jogador = new Transform();
        Application.platform = RuntimePlatform.Android;
        Application.targetFrameRate = 60;
        Screen.Hz = 60;
        const long MiB = 1048576;

        void Passo(double t, bool jogando = true)
        {
            ++Time.frameCount;
            Time.unscaledTimeAsDouble = t;
            medidor.Passo(jogando, false, graficos, jogador, 0, 0, 0, null, null, false);
        }
        void Iniciar(double t)
        {
            medidor.Armar();
            Passo(t - 5);
            Passo(t);
        }
        object Campo(string nome)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object r = typeof(CostaBenchmark).GetField("resultado", flags).GetValue(medidor);
            return r.GetType().GetField(nome).GetValue(r);
        }
        void Campos(int amostras, double inicial, double final, double pico)
        {
            verificar(medidor.PodeExportar && (int)Campo("amostrasMemoriaProcesso") == amostras);
            verificar((double)Campo("memoriaProcessoPrimeiraMiB") == inicial);
            verificar((double)Campo("memoriaProcessoUltimaMiB") == final);
            verificar((double)Campo("memoriaProcessoPicoMiB") == pico);
        }

        void CamposExtras(string campo, int n, double inicio, double fim, double pico)
        {
            var item = Campo(campo);
            object Ler(string nome) => item.GetType().GetField(nome).GetValue(item);
            verificar((int)Ler("amostras") == n && (double)Ler("inicioMiB") == inicio &&
                (double)Ler("fimMiB") == fim && (double)Ler("picoMiB") == pico);
        }

        ProfilerRecorder.AberturasExtras = ProfilerRecorder.FechamentosExtras = ProfilerRecorder.LeiturasExtras = 0;
        ProfilerRecorder.GraficaDisponivel = true;
        ProfilerRecorder.HeapDisponivel = true;
        ProfilerRecorder.BytesDaGrafica = 180 * MiB;
        ProfilerRecorder.BytesDoHeap = 32 * MiB;
        ProfilerRecorder.Aberturas = ProfilerRecorder.Encerramentos = ProfilerRecorder.Leituras = 0;
        ProfilerRecorder.MemoriaDisponivel = true;
        ProfilerRecorder.BytesDoProcesso = 340 * MiB;
        medidor.Armar();
        Passo(9, jogando: false);
        verificar(ProfilerRecorder.Aberturas == 0 && ProfilerRecorder.Leituras == 0);
        Passo(10);
        Passo(14.5);
        verificar(ProfilerRecorder.Aberturas == 1 && ProfilerRecorder.Leituras == 0);
        Passo(15);

        for (int i = 1; i <= 120; i++)
        {
            // Pico entre amostras não é o maior ponto observado. Duas
            // respostas vazias não devem aparecer como 0 MiB no relatório.
            ProfilerRecorder.BytesDoProcesso = i % 2 != 0 ? 1200 * MiB :
                i == 4 ? 0 : i == 20 ? -1 : i == 42 ? 520 * MiB : 450 * MiB;
            ProfilerRecorder.BytesDaGrafica = i % 2 != 0 ? 999 * MiB : i == 42 ? 220 * MiB : 200 * MiB;
            ProfilerRecorder.BytesDoHeap = i == 20 ? 0 : 34 * MiB;
            if (i % 4 == 0)
            {
                graficos.JanelaMedida++;
                graficos.CpuMs = i % 8 == 0 ? 5.5 : 4.5;
                graficos.GpuMs = i % 8 == 0 ? 12 : double.NaN;
            }
            Passo(15 + i * .25);
        }
        Campos(59, 340, 450, 520);
        CamposExtras("grafica", 61, 180, 200, 220);
        CamposExtras("heapGerenciado", 60, 32, 34, 34);
        verificar(ProfilerRecorder.AberturasExtras == 2 && ProfilerRecorder.FechamentosExtras == 2 &&
            ProfilerRecorder.LeiturasExtras == 122);
        ProfilerRecorder.GraficaDisponivel = false;
        ProfilerRecorder.HeapDisponivel = false;
        verificar((int)Campo("janelasCpu") == 30 && (double)Campo("cpuMsMediaDasJanelas") == 5);
        verificar((int)Campo("janelasGpu") == 15 && (double)Campo("gpuMsMediaDasJanelas") == 12);
        verificar(ProfilerRecorder.Aberturas == 1 && ProfilerRecorder.Encerramentos == 1 &&
            ProfilerRecorder.Leituras == 61);
        Passo(45.25);
        medidor.Cancelar();
        verificar(ProfilerRecorder.Encerramentos == 1 && ProfilerRecorder.Leituras == 61);

        // Interrupção e nova janela não herdam nem as amostras nem o handle.
        Iniciar(55);
        Passo(55.1, jogando: false);
        verificar(medidor.Estado == CostaBenchmark.Etapa.Interrompido &&
            ProfilerRecorder.Encerramentos == 2 && ProfilerRecorder.Leituras == 62);
        Iniciar(65);
        Iniciar(75);
        verificar(ProfilerRecorder.Aberturas == 4 && ProfilerRecorder.Encerramentos == 3);
        medidor.Cancelar();
        verificar(ProfilerRecorder.Encerramentos == 4);

        ProfilerRecorder.MemoriaDisponivel = false;
        Iniciar(85);
        int leituras = ProfilerRecorder.Leituras;
        Passo(115);
        Campos(0, -1, -1, -1);
        CamposExtras("grafica", 0, -1, -1, -1);
        CamposExtras("heapGerenciado", 0, -1, -1, -1);
        verificar(ProfilerRecorder.Leituras == leituras);

        ProfilerRecorder.FalharAbertura = true;
        Iniciar(125);
        Passo(155);
        Campos(0, -1, -1, -1);
        CamposExtras("grafica", 0, -1, -1, -1);
        CamposExtras("heapGerenciado", 0, -1, -1, -1);
        verificar(ProfilerRecorder.Leituras == leituras);
        ProfilerRecorder.FalharAbertura = false;
        var segundo = new Transform();
        var carro = new CostaVehicle();
        void PassoDupla(double t, CostaVehicle veiculo2 = null)
        {
            ++Time.frameCount;
            Time.unscaledTimeAsDouble = t;
            medidor.Passo(true, false, graficos, jogador, 0, 0, 0, null, null, true, segundo, veiculo2, ladoALado: true);
        }
        medidor.Armar();
        PassoDupla(160);
        PassoDupla(165);
        for (int i = 1; i <= 60; i++)
        {
            jogador.position = new Vector3(0, 0, i);
            segundo.position = new Vector3(3, 0, i);
            PassoDupla(165 + i * .5, i == 5 ? carro : null);
        }
        verificar(medidor.PodeExportar && (bool)Campo("ladoALado") && (bool)Campo("telaDividida"));
        verificar((int)Campo("amostrasPosicaoP2") == 61 && (float)Campo("distanciaAmostradaP2") > 59f);
        verificar((string)Campo("percursoP1") == "a-pe" && (string)Campo("percursoP2") == "misto");
        Console.WriteLine("Memória do processo: 61 pontos simulados, 59 válidos, sem leitura entre pontos; liberação e N/D conferidos.");
    }
}
