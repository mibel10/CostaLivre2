using System;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using CostaLivre;
using UnityEngine;
using Floor = CostaLivre.CostaAcousticScene.Floor;
using Surface = CostaLivre.CostaWorldDamage.Surface;
using Random = UnityEngine.Random;

internal static class Program
{
    private sealed record Emissores(Transform Raiz, Action<Vector3, Vector3, Transform> Marca, Action Atualizar,
        Action<Surface, Vector3, Vector3, bool, bool> Impacto, Action<Vector3, bool, bool> Explosao,
        Action<Vector3, Vector3, float, bool> Poeira, Action<Floor, Vector3, Vector3, bool> Passo,
        Action<int> Qualidade, Action Sair)
    {
        internal static Emissores Criar(bool antes, bool celular, bool semShader = false)
        {
            var raiz = new GameObject("Cena").transform;
            Application.isMobilePlatform = celular;
            Resources.semShader = semShader;
            if (antes)
            {
                var a = new CostaImpactParticlesAntes(raiz);
                return new(raiz, a.SpawnBlood, a.UpdateFloorMarks, a.Burst, a.Blast, a.SlideDust,
                    a.Footfall, a.SetMobileBudget, a.Release);
            }
            var b = new CostaImpactParticles(raiz);
            return new(raiz, b.SpawnBlood, b.UpdateFloorMarks, b.Burst, b.Blast, b.SlideDust,
                b.Footfall, b.SetMobileBudget, b.Release);
        }
    }

    private static void Exigir(bool igual, string caso)
    {
        if (!igual) throw new Exception(caso);
    }

    private static void Comparar(Transform a, Transform b, string caso)
    {
        Exigir(a.gameObject.ligado == b.gameObject.ligado && a.filhos.Count == b.filhos.Count, caso + ": raiz ativa/pool");
        for (int i = 0; i < a.filhos.Count; i++)
        {
            Transform ta = a.filhos[i], tb = b.filhos[i];
            GameObject ga = ta.gameObject, gb = tb.gameObject;
            Exigir(ta.position == tb.position && ta.rotation == tb.rotation && ta.localScale == tb.localScale &&
                ga.ligado == gb.ligado && ga.destruido == gb.destruido, caso + ": pose ou uso da marca");
            var pa = ga.GetComponent<ParticleSystem>(); var pb = gb.GetComponent<ParticleSystem>();
            Exigir((pa == null) == (pb == null), caso + ": emissor perdido");
            if (pa != null)
                Exigir(pa.main.maxParticles == pb.main.maxParticles && pa.collision.enabled == pb.collision.enabled &&
                    pa.collision.quality == pb.collision.quality &&
                    pa.collision.maxCollisionShapes == pb.collision.maxCollisionShapes, caso + ": orçamento/colisão");
        }
    }

    private static void SemRegressao(bool celular)
    {
        int capacidade = celular ? 12 : 24;
        Emissores a = Emissores.Criar(true, celular), b = Emissores.Criar(false, celular);
        Exigir(a.Raiz.filhos.Count == capacidade + 3, "Capacidade original");
        for (int emissor = 0; emissor < 3; emissor++)
        {
            var renderer = b.Raiz.filhos[emissor].gameObject.GetComponent<ParticleSystemRenderer>();
            Exigir(renderer.forma == emissor + 1, "Cada emissor copia uma forma distinta.");
            Exigir(ReferenceEquals(renderer.sharedMaterial,
                b.Raiz.filhos[3].gameObject.GetComponent<MeshRenderer>().sharedMaterial), "Único material compartilhado.");
        }
        Exigir(b.Raiz.filhos.Skip(3).All(f => f.gameObject.GetComponent<ParticleSystemRenderer>() == null),
            "Marcas continuam com o perfil antigo do material e sem emissor.");
        uint seed = celular ? 0x6809u : 0x4210u;
        long leiturasA = 0, leiturasB = 0, marcasA = 0, marcasB = 0, tintaA = 0, tintaB = 0, total = 0;
        Transform ator = new GameObject("avatar").transform;
        var dinamico = new GameObject("veiculo").AddComponent<Collider>();
        dinamico.attachedRigidbody = new UnityEngine.Object();
        var membro = new GameObject("roupa");
        membro.transform.SetParent(ator, false);
        Collider membroCol = membro.AddComponent<Collider>();
        var outro = new GameObject("pedestre");
        outro.AddComponent<CostaNpcReactions>();
        var parte = new GameObject("boneco");
        parte.transform.SetParent(outro.transform, false);
        Collider parteCol = parte.AddComponent<Collider>();
        Collider piso = new GameObject("chao").AddComponent<Collider>();
        Collider parede = new GameObject("parede").AddComponent<Collider>();
        RaycastHit plano = new(piso, new(4f, .02f, -3f), new(.2f, .9578f, .21f), .74f);
        Physics.validar = true;
        ParticleSystem.capturar = true;
        var vazios = Array.Empty<RaycastHit>();
        var descartados = new RaycastHit[] {
            new(dinamico, new(4,.40f,-3), Vector3.up, .24f),
            new(parteCol, new(4,.32f,-3), Vector3.up, .32f),
            new(membroCol, new(4,.12f,-3), Vector3.up, .52f),
            new(parede, new(4,.60f,-3), new(.9f,.35f,-.2598f), .04f),
            new(null, new(4,.62f,-3), Vector3.up, .02f)
        };
        var lotados = descartados.Concat(descartados).Concat(new RaycastHit[] {
            plano with { distance = 1.10f },
            plano,
            plano with { distance = .69f } // fora do buffer; não mudar limites
        }).ToArray();
        float agora = 0f;
        for (int i = 0; i < 48000; i++)
        {
            // Ondas de fogo seguidas de repouso: sobreposição de prazos,
            // expiração na ordem do pool, quadro congelado, saturação e buracos.
            int frame = i % 2400;
            if (frame == 0) agora = i / 24f;
            else if (frame is > 120 and < 240) { }
            else if (frame == 240) agora += 12f;
            else if (frame == 2380) agora -= .18f; // relógio volta sem expirar antecipadamente
            else agora += i % 13 == 0 ? 1f / 15f : i % 5 == 0 ? 1f / 144f : 1f / 60f;
            Time.time = agora;
            Physics.origemEsperada = new(i % 31, i % 3 == 0 ? .64f : 1.43f, -3f);
            Vector3 pos = Physics.origemEsperada;
            Vector3 normal = i % 11 == 0 ? default : plano.normal;
            Physics.contatos = i % 13 == 4 ? vazios : i % 13 == 8 ? descartados : lotados;
            int x = frame is < 120 or 500 or > 2380 ? 1 + i % 7 : frame is 180 or 1940 ? 1 : 0;
            if (i % 389 == 0) x = 2 * capacidade + 1;
            bool ocultar = frame is >= 140 and < 181;
            bool forma = i % 3 == 0;
            void Quadro(Emissores fx)
            {
                fx.Raiz.gameObject.SetActive(!ocultar);
                for (int j = 0; j < x; j++)
                    fx.Marca(pos, normal, ator);
                if (i % 7 == 0) fx.Impacto((Surface)(i % 5), pos, normal, forma, celular);
                if (i % 53 == 0) fx.Explosao(pos, celular, forma);
                if (i % 11 == 0) fx.Poeira(pos, normal, (i % 23)/22f, celular);
                if (i % 3 == 0) fx.Passo((Floor)((i/3) % 9), pos, normal, celular);
                if (celular) fx.Qualidade((i/201)%4);
                if (i % 97 != 0) fx.Atualizar(); // um quadro sem varrer não muda o momento do descarte
            }
            long ativos = GameObject.leiturasAtivo, transformacoes = GameObject.leiturasTransform;
            long raycast = Physics.consultas, ativacoes = GameObject.ativacoes;
            long tinta = Color32.conversoes;
            Random.estado = seed;
            Quadro(a);
            tintaA += Color32.conversoes - tinta;
            uint depois = Random.estado;
            leiturasA += GameObject.leiturasAtivo - ativos;
            marcasA += GameObject.leiturasTransform - transformacoes;
            var primeira = ParticleSystem.emissoes.ToArray();
            ParticleSystem.emissoes.Clear();
            long consultasA = Physics.consultas - raycast;
            long ativaA = GameObject.ativacoes - ativacoes;
            ativos = GameObject.leiturasAtivo;
            transformacoes = GameObject.leiturasTransform;
            raycast = Physics.consultas;
            ativacoes = GameObject.ativacoes;
            tinta = Color32.conversoes;
            Random.estado = seed;
            Quadro(b);
            tintaB += Color32.conversoes - tinta;
            Exigir(Random.estado == depois && Physics.consultas - raycast == consultasA &&
                GameObject.ativacoes - ativacoes == ativaA, "RNG, raio ou ativação divergente.");
            Exigir(primeira.AsSpan().SequenceEqual(CollectionsMarshal.AsSpan(ParticleSystem.emissoes)),
                "Quantidade, ordem ou parâmetros das partículas divergentes.");
            total += primeira.Length;
            ParticleSystem.emissoes.Clear();
            leiturasB += GameObject.leiturasAtivo - ativos;
            marcasB += GameObject.leiturasTransform - transformacoes;
            Comparar(a.Raiz, b.Raiz, $"quadro {i}");
            seed = depois;
        }
        Exigir(leiturasB < leiturasA / 2 && marcasB < marcasA, "As consultas Unity não caíram.");
        Exigir(tintaA == total && tintaB < tintaA, "Conversão de cor repetida na rajada.");
        long inicioA = UnityEngine.Object.remocoes;
        a.Sair();
        long fimA = UnityEngine.Object.remocoes;
        b.Sair();
        Exigir(fimA - inicioA == capacidade + 5 && UnityEngine.Object.remocoes - fimA == capacidade + 5,
            "Retirada dos objetos/material/mesh");
        Comparar(a.Raiz, b.Raiz, "Encerrar sessão");
        Console.WriteLine($"{capacidade} vagas, 48.000 quadros: {total:N0} emissões idênticas; activeSelf " +
            $"{leiturasA:N0} → {leiturasB:N0}; transform {marcasA:N0} → {marcasB:N0}; " +
            $"Color→Color32 {tintaA:N0} → {tintaB:N0}.");
    }

    private static void PrazoExato(bool celular)
    {
        Emissores a = Emissores.Criar(true, celular), b = Emissores.Criar(false, celular);
        GameObject piso = new("andar");
        Physics.contatos = new RaycastHit[] { new(piso.AddComponent<Collider>(), default, Vector3.up, .75f) };
        Physics.origemEsperada = default;
        Time.time = 10;
        Random.estado = 5;
        a.Marca(default, default, null);
        Random.estado = 5;
        b.Marca(default, default, null);
        foreach (float t in new[] { 10, float.NaN, 16f, MathF.BitDecrement(22f), 22f, 24f })
        {
            Time.time = t;
            a.Atualizar(); b.Atualizar();
            Exigir(b.Raiz.filhos[3].gameObject.ligado == !(t >= 22f), "Alterou o momento exato de sumir.");
            Comparar(a.Raiz, b.Raiz, "Prazo exato");
        }
        ParticleSystem.emissoes.Clear();
        Emissores ausente = Emissores.Criar(false, celular, semShader: true);
        ausente.Marca(default, default, null);
        ausente.Atualizar();
        ausente.Sair();
        Exigir(ausente.Raiz.filhos.Count == 0 && ParticleSystem.emissoes.Count == 0, "Sem shader");
    }

    private static void Cronometro(bool celular)
    {
        Physics.validar = ParticleSystem.capturar = false;
        var a = Emissores.Criar(true, celular); var b = Emissores.Criar(false, celular);
        Physics.contatos = new RaycastHit[] { new(new GameObject("andar").AddComponent<Collider>(), default, Vector3.up, .75f) };
        const int quadros = 432000, pares = 12;
        (long ticks, long bytes) Rodar(Emissores qual)
        {
            Random.estado = 1234;
            long inicio = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp();
            for (int i = 0; i < quadros; i++)
            {
                // Um impacto episódico por 10s e dez consecutivos a cada 30s.
                Time.time = i / 60f;
                if (i % 600 == 0 || i % 1800 < 10) qual.Marca(default, default, null);
                qual.Atualizar();
            }
            Time.time += 20f;
            qual.Atualizar();
            return (Stopwatch.GetTimestamp() - t, GC.GetAllocatedBytesForCurrentThread() - inicio);
        }
        Rodar(a); Rodar(b);
        var medA = new long[pares]; var medB = new long[pares]; int menores = 0;
        for (int i = 0; i < pares; i++)
        {
            bool ab = i % 2 == 0;
            var primeiro = Rodar(ab ? a : b);
            var segundo = Rodar(ab ? b : a);
            Exigir(primeiro.bytes == 0 && segundo.bytes == 0, "Alocação na atualização");
            medA[i] = ab ? primeiro.ticks : segundo.ticks;
            medB[i] = ab ? segundo.ticks : primeiro.ticks;
            if (medB[i] < medA[i]) menores++;
        }
        Comparar(a.Raiz, b.Raiz, "Após benchmark");
        static double Mediana(long[] m)
        {
            Array.Sort(m);
            return (m[5] + m[6]) * 500.0 / Stopwatch.Frequency;
        }
        Console.WriteLine($"AB/BA {(celular ? 12 : 24)} marcas, {pares}×{quadros:N0} quadros, 0 B: " +
            $"{Mediana(medA):F3} → {Mediana(medB):F3} ms ({menores}/{pares} pares menores), bancada .NET.");
    }

    private static void CronometroEmissao(bool celular)
    {
        Physics.validar = ParticleSystem.capturar = false;
        var a = Emissores.Criar(true, celular); var b = Emissores.Criar(false, celular);
        const int pares = 12, iteracoes = 60000;
        (long ticks, long bytes, long quantas) Rodar(Emissores fx)
        {
            long p0 = ParticleSystem.emitidas;
            var posicao = new Vector3(3f,.54f,7f);
            var normal = new Vector3(.14f,.953f,.269f);
            long m = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp();
            for (int i = 0; i < iteracoes; i++)
            {
                fx.Impacto((Surface)(i % 5), posicao, normal, i % 4 == 0, celular);
                if (i % 7 == 0) fx.Explosao(posicao, celular, i % 3 == 0);
                if (i % 11 == 0) fx.Poeira(posicao, normal, i % 31 / 31f, celular);
                fx.Passo((Floor)(i % 9), posicao, normal, celular);
            }
            return (Stopwatch.GetTimestamp()-t, GC.GetAllocatedBytesForCurrentThread()-m, ParticleSystem.emitidas-p0);
        }
        Rodar(a); Rodar(b);
        var medA = new long[pares]; var medB = new long[pares]; int menores = 0;
        long quantidade = 0;
        for (int i = 0; i < pares; i++)
        {
            bool ab = i % 2 == 0;
            var um = Rodar(ab ? a : b);
            var dois = Rodar(ab ? b : a);
            Exigir(um.bytes == 0 && dois.bytes == 0 && um.quantas == dois.quantas, "Rajada cronometrada divergente.");
            quantidade = um.quantas;
            medA[i] = ab ? um.ticks : dois.ticks;
            medB[i] = ab ? dois.ticks : um.ticks;
            if (medB[i] < medA[i]) menores++;
        }
        Array.Sort(medA); Array.Sort(medB);
        double escala = 500.0 / Stopwatch.Frequency;
        Console.WriteLine($"AB/BA emissão {(celular ? "mobile" : "PC")}: {pares}×{quantidade:N0} partículas, 0 B, " +
            $"{(medA[5] + medA[6]) * escala:F3} → {(medB[5] + medB[6]) * escala:F3} ms, {menores}/{pares} pares menores.");
    }

    internal static void Main(string[] args)
    {
        foreach (bool celular in new[] { false, true })
        {
            SemRegressao(celular);
            PrazoExato(celular);
            if (args.Contains("--medir"))
            {
                Cronometro(celular);
                CronometroEmissao(celular);
            }
        }
    }
}
