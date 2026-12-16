// A/B do estado visual e de rede no código real com as fronteiras Unity instrumentadas.
using System;
using System.Diagnostics;
using System.Reflection;
using CostaLivre;
using UnityEngine;

internal static class CiclosDeEfeito
{
    private sealed class Poste
    {
        internal readonly GameObject Raiz = new() { layer = 9 };
        internal readonly CostaKnockdownProp Queda;
        internal readonly Action Atualizar, Destruir;
        internal readonly Collider Colisor;
        internal readonly Renderer[] Renderers = new Renderer[4];
        internal readonly Color Tinta;

        internal Poste(int id)
        {
            Tinta = new Color { r = (id + 1) * .01f, g = .6f, b = .3f, a = .8f };
            Colisor = Raiz.AddComponent<Collider>();
            Raiz.transform.localPosition = Vector3.up;
            for (int i = 0; i < Renderers.Length; i++)
            {
                var renderer = Raiz.AddComponent<Renderer>();
                Renderers[i] = renderer;
                renderer.sharedMaterial = new Material(i % 2 == 0 ? 1 : 2);
                if (i != 2)
                {
                    renderer.cores.SetColor(i % 2 == 0 ? 1 : 2, Tinta);
                    renderer.cores.SetFloat(MaterialPropertyBlock.Ventania, i + id + 1);
                }
            }
            Raiz.filhos = Renderers;
            Queda = CostaKnockdownProp.Attach(Raiz, Colisor);
            var tipo = typeof(CostaKnockdownProp);
            const BindingFlags metodos = BindingFlags.NonPublic | BindingFlags.Instance;
            Atualizar = tipo.GetMethod("Update", metodos).CreateDelegate<Action>(Queda);
            Destruir = tipo.GetMethod("OnDestroy", metodos).CreateDelegate<Action>(Queda);
        }
    }

    private static void Exigir(bool condicao, string teste)
    {
        if (!condicao) throw new Exception(teste);
    }

    private static bool MesmaCor(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

    private static uint Incluir(uint hash, int valor) => unchecked((hash ^ (uint)valor) * 16777619);
    private static uint Incluir(uint hash, Color cor) => Incluir(Incluir(Incluir(Incluir(hash,
        BitConverter.SingleToInt32Bits(cor.r)), BitConverter.SingleToInt32Bits(cor.g)),
        BitConverter.SingleToInt32Bits(cor.b)), BitConverter.SingleToInt32Bits(cor.a));

    internal static void Executar(bool semPool)
    {
        const int Amostras = 5, Ciclos = 1000;
        var host = new CostaWorldDamage();
        var cliente = new CostaWorldDamage();
        var cai = new Poste[8];
        for (int i = 0; i < cai.Length; i++) cai[i] = new Poste(i);
        var frente = MontarConcreto(host, 1);
        var replica = MontarConcreto(cliente, 2);
        int[] estado = host.Capture(), estadoCliente = cliente.Capture();
        Camera.main = null;
        Camera.outras = Array.Empty<Camera>();

        uint Rodar(int ciclos)
        {
            uint saida = 2166136261u;
            for (int ciclo = 0; ciclo < ciclos; ciclo++)
            {
                float comeco = 100f + ciclo * 50f;
                Time.instante = comeco;
                foreach (var poste in cai)
                    poste.Queda.KnockDown(Vector3.forward, default);
                host.Hit(frente.Colisor, 25 + ciclo % 40);
                cliente.Apply(estado);
                saida = Incluir(Incluir(Incluir(Incluir(saida, estado[0]), estadoCliente[0]),
                    frente.Renderer.cores.GetColor(1)), replica.Renderer.cores.GetColor(2));
                for (int passo = 0; passo <= 4; passo++)
                {
                    Time.instante = comeco + 42f + passo * .75f;
                    foreach (var poste in cai)
                    {
                        poste.Atualizar();
                        saida = Incluir(saida, poste.Queda.IsKnocked ? 1 : 0);
                        saida = Incluir(Incluir(saida, poste.Colisor.enabled ? 1 : 0), poste.Raiz.layer);
                        for (int i = 0; i < poste.Renderers.Length; i++)
                        {
                            var bloco = poste.Renderers[i].cores;
                            float resto = 1f - passo * .25f;
                            int prop = i % 2 == 0 ? 1 : 2;
                            var cor = bloco.GetColor(prop);
                            if (passo < 4)
                                Exigir(cor.a == (i == 2 ? resto : poste.Tinta.a * resto),
                                    "o fade conserva o alfa local, sem trocar blocos entre objetos");
                            else
                                Exigir(i == 2 ? bloco.isEmpty : MesmaCor(cor, poste.Tinta), "retorno recupera cor e ausência de bloco");
                            saida = Incluir(Incluir(Incluir(Incluir(saida, bloco.mascara), bloco.GetColor(1)),
                                bloco.GetColor(2)), BitConverter.SingleToInt32Bits(bloco.GetFloat(MaterialPropertyBlock.Ventania)));
                        }
                    }
                }
                host.Reset();
                cliente.Apply(estado);
                Exigir(estado[0] == 0 && frente.Renderer.cores.isEmpty && replica.Renderer.cores.isEmpty,
                    "reset do concreto preserva o estado replicado sem restaurar cor do poste errado");
            }
            return saida;
        }

        Rodar(120);
        long[] tempos = new long[Amostras];
        long ultimoBytes = 0;
        int ultimosBlocos = 0;
        uint assinatura = 0;
        for (int amostra = 0; amostra < Amostras; amostra++)
        {
            long inicial = GC.GetAllocatedBytesForCurrentThread();
            int criados = MaterialPropertyBlock.criados;
            long tempo = Stopwatch.GetTimestamp();
            uint hash = Rodar(Ciclos);
            tempos[amostra] = Stopwatch.GetTimestamp() - tempo;
            ultimoBytes = GC.GetAllocatedBytesForCurrentThread() - inicial;
            ultimosBlocos = MaterialPropertyBlock.criados - criados;
            if (amostra != 0) Exigir(assinatura == hash, "saída visual e de rede estável");
            assinatura = hash;
        }
        Array.Sort(tempos);
        Console.WriteLine($"A/B {Ciclos} ciclos × 8 postes, 2 concretos, hash={assinatura:X8}: " +
            $"{ultimoBytes} B gerenciados, {ultimosBlocos} blocos novos, mediana={tempos[Amostras/2] * 1e3 / Stopwatch.Frequency:F2} ms.");
        if (semPool) return;
        Exigir(ultimosBlocos == 0, "lote habitual reaproveita os blocos aquecidos");

        // Exceder a reserva não limita o número de quedas. A volta deixa o resto elegível
        // para coleta, e bloquear um poste destruído não pode prender blocos em uso.
        var rajada = new Poste[22];
        for (int i = 0; i < rajada.Length; i++) rajada[i] = new Poste(i);
        Time.instante += 1f;
        foreach (var p in rajada) p.Queda.KnockDown(Vector3.forward, default);
        Time.instante += 43.5f;
        foreach (var p in rajada)
        {
            p.Atualizar();
            Exigir(p.Queda.IsKnocked && p.Renderers[0].cores.GetColor(1).a == .4f, "reserva cheia não corta o efeito");
        }
        foreach (var p in rajada)
        {
            p.Destruir();
            UnityEngine.Object.Destroy(p.Queda);
        }
        // A mesma reserva atende concreto. Remover a malha durante o dano não
        // pode prender o bloco, mesmo que nunca mais seja possível restaurar a cor.
        var desmontagem = new CostaWorldDamage();
        var blocos = new (Collider Colisor, Renderer Renderer)[64];
        for (int i = 0; i < blocos.Length; i++) blocos[i] = MontarConcreto(desmontagem, 1);
        int antesDoReset = MaterialPropertyBlock.criados;
        foreach (var bloco in blocos)
        {
            desmontagem.Hit(bloco.Colisor, 25);
            UnityEngine.Object.Destroy(bloco.Renderer);
        }
        Exigir(MaterialPropertyBlock.criados == antesDoReset, "blocos devolvidos pelas árvores servem ao concreto");
        desmontagem.Reset();
        for (int i = 0; i < rajada.Length; i++) rajada[i] = new Poste(i + 25);
        int contador = MaterialPropertyBlock.criados;
        Time.instante += 1f;
        foreach (var p in rajada) p.Queda.KnockDown(Vector3.forward, default);
        Time.instante += 43.5f;
        foreach (var p in rajada) p.Atualizar();
        // 22 scratch + 66 originais: se reutilização > 64 houve retenção acima do teto.
        Exigir(MaterialPropertyBlock.criados - contador == 24, "destruição devolve a reserva, com teto de 64 blocos");
        foreach (var p in rajada) p.Destruir();
        Console.WriteLine("OK: 22 quedas simultâneas, desmontagem durante fade, 64 concretos sem malha e teto da reserva inativa.");
    }

    private static (Collider Colisor, Renderer Renderer) MontarConcreto(CostaWorldDamage mundo, int propriedade)
    {
        var obj = new GameObject();
        var col = obj.AddComponent<Collider>();
        var r = obj.AddComponent<Renderer>();
        r.sharedMaterial = new Material(propriedade) { color = new Color { r = .4f, b = .8f, a = .6f } };
        obj.filhos = new[] { r };
        mundo.Mark(obj, CostaWorldDamage.Surface.Concrete, 100);
        return (col, r);
    }
}
