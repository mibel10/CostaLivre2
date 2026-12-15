using CostaLivre;
using UnityEngine;

var caminhos = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "DirectionalGait.controller"))
    .Select(x => x.Trim()).Where(x => x.StartsWith("path: skeleton", StringComparison.Ordinal))
    .Select(x => x[6..]).Distinct().OrderBy(x => x.Length).ToArray();
int n = 0;
void Exigir(bool ok, string msg)
{
    n++;
    if (!ok) throw new Exception(msg);
}
void Perto(Vector3 a, Vector3 b, string msg) => Exigir((a - b).V.Length() < .0005f, msg);

(Transform raiz, Transform modelo, Dictionary<string, Transform> juntas) Ator()
{
    var raiz = new Transform("Root");
    var modelo = new Transform("Walker", raiz);
    var porNome = new Dictionary<string, Transform>();
    foreach (string caminho in caminhos)
    {
        Transform t = modelo;
        foreach (string nome in caminho.Split('/'))
        {
            if (!t.filhos.TryGetValue(nome, out var filho))
            {
                filho = new Transform(nome, t);
                t.filhos.Add(nome, filho);
                porNome.Add(nome, filho);
                // Posições artificiais, inclusive uma escala de armature diferente.
                filho.localPosition = nome.StartsWith("toe") ? new(0,0,-12) : new(.2f,2f,.05f);
                if (nome == "skeleton") filho.localScale = new(.01f,.01f,.01f);
            }
            t = filho;
        }
    }
    return (raiz, modelo, porNome);
}

Exigir(caminhos.Length == 56, "esqueleto + 55 juntas do controller");
var jogador = Ator();
var outro = Ator();
var fonte = Ator();
jogador.modelo.filhos.Add("hand_L", new("hand_L", jogador.modelo));
CostaRigReborn.Molde molde = null;
var rig = new CostaRigReborn(jogador.modelo, jogador.raiz, ref molde);
Exigir((rig["toe_L"].position - rig["foot_L"].position).V.Z > 0, "corrigir frente da malha");
Exigir(jogador.raiz.forward.V.Z == 1, "não inverter a raiz de gameplay");
var b = new CostaRigReborn(outro.modelo, outro.raiz, ref molde);
foreach (var (nome, osso) in jogador.juntas)
{
    Exigir(rig[nome] == osso && b[nome] == outro.juntas[nome] && rig[nome] != b[nome], "instâncias " + nome);
    Perto(osso.position, rig.Origem(osso), "bind " + nome);
}
var ossos = fonte.juntas.Values.Reverse().ToArray();
Exigir(rig.Retarget(fonte.modelo, fonte.juntas["hips"], ossos, out var topo, out var pele)
    && topo == jogador.juntas["hips"], "raiz da pele");
for (int i = 0; i < ossos.Length; i++)
    Exigir(pele[i] == jogador.juntas[ossos[i].name], "índice da pele " + i);
ossos[^1] = outro.juntas["jaw"];
Exigir(!rig.Retarget(fonte.modelo, fonte.modelo, ossos, out topo, out pele)
    && topo == null && pele == null, "recusar pele com um vínculo externo");
ossos[^1] = null;
Exigir(!rig.Retarget(fonte.modelo, fonte.modelo, ossos, out _, out _), "nulo");
try { rig.Encaixe(b["head"]); throw new Exception("aceitou cabeça de outro ator"); }
catch (ArgumentException) { n++; }
var parcial = Ator();
parcial.juntas["head"].filhos.Remove("jaw");
parcial.juntas["hand_R"].filhos.Remove("middle_01_R");
CostaRigReborn.Molde alternativo = null;
var sem = new CostaRigReborn(parcial.modelo, parcial.raiz, ref alternativo);
Exigir(sem["jaw"] == null && sem["middle_02_R"] == null, "cadeia opcional");
parcial.juntas["calf_L"].filhos.Remove("foot_L");
try { _ = new CostaRigReborn(parcial.modelo, parcial.raiz, ref alternativo); throw new Exception("pé inválido aceito"); }
catch (InvalidOperationException) { n++; }

// Mesmo socket antes e depois de cada gesto; não capturar a pose corrente
// da mão, pé, cabeça ou tronco quando uma peça é criada sob demanda.
foreach (var nome in new[] {"hips","head","chest","forearm_L","hand_R","foot_L","foot_R"})
{
    var osso = rig[nome];
    Vector3 ponto = new(-.06f, 1.31f, .10f);
    var suporte = new Transform("prévia");
    rig.Fixar(suporte, osso, ponto);
    Perto(suporte.position, ponto, "encaixe inicial " + nome);
    Pose pose = new(osso.localPosition, osso.localRotation);
    for (int i = 0; i < 64; i++)
    {
        jogador.raiz.SetLocalPositionAndRotation(new(-100f, 4f, 11f), Quaternion.Euler(0, i, 0));
        osso.SetLocalPositionAndRotation(new(2,7,1), Quaternion.Euler(i, 7, 8));
        var tardio = new Transform("loja");
        rig.Fixar(tardio, osso, ponto);
        Perto(tardio.position, suporte.position, "encaixe tardio " + nome);
        Perto(tardio.forward, suporte.forward, "rotação " + nome);
        rig.Repor();
        Exigir(pose == new Pose(osso.localPosition, osso.localRotation), "limpar " + nome);
        Exigir(jogador.raiz.position.V.X == -100f && outro.raiz.position == default, "não mover raízes");
    }
    jogador.raiz.SetLocalPositionAndRotation(default, Quaternion.Euler(0, 0, 0));
}
bool Mesma(Quaternion a, Quaternion b) => Math.Abs(System.Numerics.Quaternion.Dot(a.Q, b.Q)) > .999999f;
for (int i = -32; i <= 32; i++)
{
    rig.Repor();
    rig["spine1"].localRotation = Quaternion.Euler(9, -20, 3);
    var bacia = rig["hips"].rotation;
    var lombar = rig["spine"].rotation;
    var torax = rig["spine1"].rotation;
    var peito = rig["chest"].rotation;
    var pe = rig["foot_R"].position;
    var giro = Quaternion.Euler(i, 0, -i * .3f);
    rig.Inclinar(giro);
    Exigir(Mesma(giro * peito, rig["chest"].rotation), "ângulo final");
    Exigir(Mesma(bacia, rig["hips"].rotation), "bacia estável");
    var parte = Quaternion.Slerp(Quaternion.identity, giro, .24f);
    Exigir(Mesma(parte * lombar, rig["spine"].rotation), "flexão lombar");
    Exigir(Mesma(parte * parte * torax, rig["spine1"].rotation), "flexão do tórax");
    Perto(pe, rig["foot_R"].position, "pé estável");
}
// Simular a reutilização de vagas com escala da cabine, pose de queda,
// dedos fechados, olhos e mandíbula deslocados; a raiz vem da autoridade.
var cabecaInicial = b["head"].position;
var posicaoInicial = outro.modelo.localPosition;
var anguloInicial = outro.modelo.localRotation;
var escalaInicial = outro.modelo.localScale;
for (int i = 0; i < 256; i++)
{
    outro.modelo.SetLocalPositionAndRotation(new(0,-.53f,.2f), Quaternion.Euler(7, 9, -20));
    outro.modelo.localScale = new(.895f, .895f, .895f);
    foreach (var osso in outro.juntas.Values)
        osso.SetLocalPositionAndRotation(new(0,0,.04f), Quaternion.Euler(90f,-45f,4f));
    b.Repor();
    Exigir(outro.modelo.localPosition == posicaoInicial && outro.modelo.localRotation == anguloInicial &&
        outro.modelo.localScale == escalaInicial, "cabine ou queda vazou");
    Perto(cabecaInicial, b["head"].position, "cabeça do novo ocupante");
    foreach (var osso in outro.juntas.Values)
        Exigir(osso.localRotation == Quaternion.identity, "junta retida");
}
var antes = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 500; i++) b.Repor();
long alocado = GC.GetAllocatedBytesForCurrentThread() - antes;
Console.WriteLine($"500 reposições: {alocado} bytes gerenciados na thread do teste com adaptadores .NET.");
Console.WriteLine($"{n} verificações do rig de produção com hierarquia do controller e adaptadores .NET; sem Unity.");
