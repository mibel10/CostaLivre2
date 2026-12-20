// Exercita Morador isoladamente: operações de IK e olhar já têm prova própria.
// Aqui a fronteira de comparação são os argumentos de cada gesto, o tronco,
// a cabeça, os ombros e a apresentação dos objetos da rua.
using System;
using UnityEngine;
using Q = System.Numerics.Quaternion;

readonly partial record struct Quaternion
{
    internal static Quaternion Euler(float x, float y, float z) =>
        new(Q.CreateFromYawPitchRoll(y * Mathf.Deg2Rad, x * Mathf.Deg2Rad, z * Mathf.Deg2Rad));
}

sealed partial class Transform
{
    internal int pontos, mudancas;
    internal Vector3 forward => rotation * Vector3.forward;
    internal Vector3 TransformPoint(Vector3 p) { pontos++; return Ponto + Giro * (p * escala); }
    internal Transform gameObject => this;
    internal bool activeSelf = true;
    internal void SetActive(bool ativo) { mudancas++; activeSelf = ativo; }
    internal void SetPositionAndRotation(Vector3 p, Quaternion q) { local = p; rotation = q; }
}

sealed partial class HarborBlockout
{
    internal Transform VaraDoCais(Transform _) => new();
    internal Transform TelefoneDeRua(Transform _) => new();
    internal Transform PastaDeRua(Transform _) => new();
}

static class CostaDailyRoutines
{
    internal record struct Profile(bool NightShift);
    internal static readonly Profile[] Profiles = new Profile[64];
    static CostaDailyRoutines()
    {
        for (int i = 48; i < 64; i++) Profiles[i] = new(i % 3 != 0);
    }
}

abstract class Rua
{
    protected enum Interacao { Rotina, Conversa, Alerta }
    protected enum Gesture { PickUp, Reach }
    protected readonly Transform Root = new(), Head, Chest, leftShoulder, leftElbow, leftHand,
        rightShoulder, rightElbow, rightHand;
    protected Transform telefoneDaRua, pastaDaRua, varaDoCais;
    protected bool detalheProximo;
    protected float cicloDeApoio;
    readonly HarborBlockout art = new();
    readonly record struct Gesto(string Tipo, Vector3 Alvo, float Peso = 0f, Vector3 Eixo = default,
        Vector3 Lado = default, float Tempo = 0f);
    readonly Gesto[] gestos = new Gesto[6];
    int n;
    bool amostrar;

    protected Rua()
    {
        Chest = new(Root); Head = new(Chest) { local = new(.02f, 1.65f, .04f) };
        leftShoulder = new(Chest); leftElbow = new(leftShoulder); leftHand = new(leftElbow);
        rightShoulder = new(Chest); rightElbow = new(rightShoulder); rightHand = new(rightElbow);
    }

    protected void ClearExpression() => gestos[n++] = new("limpa", default);
    protected bool AmostrarMorador(float v, float d, bool rendido)
    {
        gestos[n++] = new("amostra", new(v, d, rendido ? 1 : 0));
        return amostrar;
    }
    protected void OlharPara(Vector3 p, float peso) => gestos[n++] = new("olhar", p, peso);
    protected void PlayGesture(Gesture tipo, float t, Vector3 p, float peso) =>
        gestos[n++] = new(tipo == Gesture.Reach ? "alcança" : "pega", p, peso, Tempo: t);
    protected void AlignArm(Transform ombro, Transform dobra, Transform mao, Vector3 p, Vector3 lado) =>
        gestos[n++] = new(mao == rightHand ? "braço D" : "braço E", p, Eixo: lado);
    protected Vector3 Agarrar(bool dir, Vector3 p, Vector3 eixo, Vector3 lado, float peso)
    {
        gestos[n++] = new(dir ? "mão D" : "mão E", p, peso, eixo, lado);
        return p + eixo * .02f;
    }
    internal abstract void Morador(HarborBlockout art, int id, CostaCitizenActivity tarefa, float velocidade,
        float distancia2, float relogio, bool leve, Vector3? ponto, bool conversando, bool pescando);

    (int leituras, int pontos, int escritas) Caso(int id, CostaCitizenActivity tarefa, int i, bool leve)
    {
        n = 0;
        Root.giro = Quaternion.Euler(id * 2, i * 19f, i * 4f);
        Root.local = new(.1f * id, 1f, -i * .2f);
        Root.escala = .88f + (i % 4) * .07f;
        cicloDeApoio = i * .073f;
        amostrar = i != 3;
        float distancia = i switch { 4 => 55f, 5 or 7 => leve ? 18f : 29f, _ => 8f };
        Vector3? alvo = i == 1 || i == 2 ? new Vector3(4, 3, 2) : null;
        Transform.leituras = Transform.escritas = Root.pontos = 0;
        Morador(art, id, tarefa, i % 4 == 0 ? 2f : 0f, distancia * distancia, i * .49f + id,
            leve, alvo, i == 2, i == 9);
        return (Transform.leituras, Root.pontos, Transform.escritas);
    }

    static bool Igual(Transform a, Transform b) => a == null ? b == null : b != null &&
        a.giro.Equals(b.giro) && a.local.Equals(b.local) && a.activeSelf == b.activeSelf &&
        a.mudancas == b.mudancas && a.escritasOsso == b.escritasOsso;

    internal static void Comparar(bool exigirReducao = true)
    {
        Rua a = new AntesRua(), b = new DepoisRua();
        int casos = 0, leiturasA = 0, leiturasB = 0, pontosA = 0, pontosB = 0, escritas = 0, comandos = 0;
        var tarefas = Enum.GetValues<CostaCitizenActivity>();
        foreach (bool leve in new[] { false, true })
        for (int id = 1; id <= 64; id++)
        foreach (var tarefa in tarefas)
        for (int i = 0; i < 16; i++)
        {
            var x = a.Caso(id, tarefa, i, leve); var y = b.Caso(id, tarefa, i, leve);
            // Uma consulta a Root.position pode excluir uma microcena desta
            // bancada; fora da zona, pose e comandos permanecem idênticos.
            if (x.leituras + 1 < y.leituras || x.pontos < y.pontos || x.escritas != y.escritas ||
                a.detalheProximo != b.detalheProximo || a.n != b.n ||
                !a.gestos.AsSpan(0, a.n).SequenceEqual(b.gestos.AsSpan(0, b.n)) ||
                !Igual(a.Head,b.Head) || !Igual(a.Chest,b.Chest) || !Igual(a.Root,b.Root) ||
                !Igual(a.leftShoulder,b.leftShoulder) || !Igual(a.rightShoulder,b.rightShoulder) ||
                !Igual(a.telefoneDaRua,b.telefoneDaRua) || !Igual(a.pastaDaRua,b.pastaDaRua) ||
                !Igual(a.varaDoCais,b.varaDoCais)) throw new Exception($"Morador {id}, {tarefa}, {i}, leve {leve}");
            leiturasA += x.leituras; leiturasB += y.leituras; pontosA += x.pontos; pontosB += y.pontos;
            escritas += x.escritas; comandos += a.n; casos++;
        }
        if ((exigirReducao && (leiturasA <= leiturasB || pontosA <= pontosB)) || comandos < casos || a.varaDoCais == null ||
            a.telefoneDaRua == null || a.pastaDaRua == null) throw new Exception("Cobertura insuficiente da rua.");
        Console.WriteLine($"Morador: {casos} casos, {comandos} chamadas, {escritas} escritas idênticas, " +
            $"leituras {leiturasA} -> {leiturasB}, TransformPoint {pontosA} -> {pontosB}.");
        void Exercitar(Rua ator)
        {
            for (int leve = 0; leve < 2; leve++)
            for (int id = 1; id <= 64; id++)
            foreach (var tarefa in tarefas)
            for (int i = 0; i < 16; i++)
                ator.Caso(id, tarefa, i, leve != 0);
        }
        Programa.MedirPares($"{casos} chamadas a Morador", () => Exercitar(a), () => Exercitar(b));
    }

    internal static void Microcenas()
    {
        int provas = 0;
        foreach (bool leve in new[] { false, true })
        foreach (var prova in new (int id, CostaCitizenActivity tarefa, float v, Vector3 local)[]
        {
            (5, CostaCitizenActivity.Leisure, 0, new(41, .07f, 21)),
            (1, CostaCitizenActivity.Working, 0, new(-39.4f, .07f, 50)),
            (4, CostaCitizenActivity.ReturningHome, .8f, new(-95, .07f, -13))
        })
        {
            Rua novo = new DepoisRua();
            novo.Root.local = prova.local;
            novo.amostrar = true;
            // Interior da janela de gesto em cada perfil.
            float relogio = (15f - prova.id * 1.71f) / (.94f + prova.id % 7 * .037f);
            novo.Morador(novo.art, prova.id, prova.tarefa, prova.v, 64, relogio, leve, null, false, false);
            if (novo.n != (leve ? 2 : 3) || novo.gestos[0].Tipo != "amostra" ||
                novo.gestos[1].Tipo != "olhar" || novo.gestos[1].Peso is < .7f or > .82f ||
                !leve && novo.gestos[2].Tipo != "braço D" ||
                novo.telefoneDaRua != null || novo.pastaDaRua != null || novo.varaDoCais != null)
                throw new Exception($"Pose do lugar: {prova.id}, leve {leve}.");
            provas++;
        }
        Console.WriteLine($"Microcenas: {provas} poses; no baixo não escreve braço nem cria objeto.");
    }

}
