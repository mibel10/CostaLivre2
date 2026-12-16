// dotnet run -c Release [ -p:FonteDoMundo=/caminho/versao-anterior.cs -- --sem-pool ]
using System;
using System.Reflection;
using CostaLivre;
using UnityEngine;
using Surface = CostaLivre.CostaWorldDamage.Surface;

static void Exigir(bool ok, string caso)
{
    if (!ok) throw new Exception(caso);
}

bool antes = Array.IndexOf(args, "--antes") >= 0;
var mundo = new CostaWorldDamage();
Collider Marcar(Surface material)
{
    var objeto = new GameObject();
    var colisor = objeto.AddComponent<Collider>();
    objeto.transform.localPosition = Vector3.up;
    mundo.Mark(objeto, material, 12);
    return colisor;
}

var vidro = Marcar(Surface.Glass);
int[] antigo = mundo.Capture();
var madeira = Marcar(Surface.Wood);
var caixa = Marcar(Surface.Wood);
for (int i = 3; i < 320; i++) Marcar(Surface.Glass);
int[] atual = mundo.Capture();
Exigir(atual.Length == 320 && antigo.Length == 1, "registro invalida a captura");
if (!antes)
{
    var retirar = typeof(CostaWorldDamage).GetMethod("RemoverSuperficieTemporaria", BindingFlags.Instance | BindingFlags.NonPublic)
        ?.CreateDelegate<Func<Collider, bool>>(mundo) ?? throw new Exception("liberação ausente");
    for (int i = 0; i < 1000; i++)
    {
        var carroTemporario = new GameObject();
        var casco = carroTemporario.AddComponent<Collider>();
        mundo.Mark(carroTemporario, Surface.Metal, 0);
        Exigir(mundo.Resolve(casco) == Surface.Metal && retirar(casco) &&
            mundo.Resolve(casco) == Surface.Concrete && !retirar(casco), "liberação repetida de metal transitório");
    }
    Exigir(!retirar(null) && !retirar(vidro) && mundo.Resolve(vidro) == Surface.Glass &&
        ReferenceEquals(mundo.Capture(), atual), "superfície persistente e snapshot não mudam");
    Console.WriteLine("1.000 ciclos transitórios limpos sem alterar 320 peças persistentes.");
}
Physics.contatos = new[] { vidro, madeira, vidro };
mundo.BreakGlassAtBumper(default,0,8,4);
mundo.BreakGlassAtBumper(default,0,9,4);
mundo.BreakGlassAtBumper(default,0,9,4);
Exigir(Physics.consultas == 2 && vidro.gameObject.ativacoes == 1 && atual[0] == 12 &&
    atual[1] == 0 && !mundo.Hit(vidro, 12), "contatos idênticos e vidro já quebrado");
var pacote = (int[])atual.Clone();
mundo.Apply(pacote);
Mathf.limites = 0;
long inicio = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 1000; i++) mundo.Apply(pacote);
long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
Console.WriteLine($"1000 pacotes idênticos x 320 peças: {Mathf.limites} Clamp, {bytes} bytes.");
Exigir((antes || Mathf.limites == 0) && bytes == 0, "pacotes não devem alocar ou revalidar valores idênticos");
pacote[0] = -1;
pacote[1] = pacote[2] = int.MaxValue;
mundo.Apply(pacote);
mundo.Apply(null);
mundo.Apply(antigo);
Exigir(vidro.gameObject.activeSelf && atual[0] == 0 && atual[1] == 12 &&
    !madeira.enabled && !caixa.enabled, "mesmo buffer alterado, pacotes extremos, incompletos e nulos");
Time.instante = .2f;
mundo.Animate();
Exigir(madeira.transform.localPosition == caixa.transform.localPosition &&
    caixa.transform.localPosition.z > 0, "duas quedas em curso");
pacote[1] = 0;
mundo.Apply(pacote);
Time.instante = .4f;
mundo.Animate();
Exigir(madeira.enabled && madeira.transform.localPosition == Vector3.up &&
    caixa.transform.localPosition.z == .28f, "restauração no meio da animação");
mundo.Reset();
Exigir(caixa.enabled && caixa.transform.localPosition == Vector3.up, "restauração da caixa");

var poste = new GameObject { layer = 9 };
poste.transform.parent = new Transform { position = new(80,0,0) };
poste.transform.localPosition = new(3,0,0);
var col = poste.AddComponent<Collider>();
var prop = CostaKnockdownProp.Attach(poste, col);
var luzes = new HarborStreetLights();
var lampada = new GameObject().AddComponent<Renderer>();
prop.LigarPoste(luzes, 1, lampada);
var a = poste.AddComponent<Renderer>();
var b = poste.AddComponent<Renderer>();
var c = poste.AddComponent<Renderer>();
a.sharedMaterial = new Material(3);
a.cores.SetColor(1, new Color { a = .5f });
b.sharedMaterial = new Material(2);
c.sharedMaterial = new Material(0);
poste.filhos = new[] { a, b, c, null };
var tick = typeof(CostaKnockdownProp).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance)
    .CreateDelegate<Action>(prop);
Time.instante = 0;
prop.KnockDown(Vector3.forward,default);
prop.KnockDown(Vector3.forward,default);
Exigir(!luzes.ligado && !lampada.enabled && poste.corpo.impulsos == 2, "uma só queda");
Time.acessos = 0;
for (int i = 0; i <= 2610; i++)
{
    Time.instante = i/60f;
    tick();
    Exigir(col.enabled == (i < 210) && poste.corpo.isKinematic == (i >= 210), "tempo de repouso");
}
Exigir(a.cores.GetColor(1).a == .25f && b.cores.GetColor(2).a == .5f && !c.HasPropertyBlock(),
    "fade respeita bloco original, fallback e material sem cor");
Console.WriteLine($"2611 atualizações, 91 com fade: {Time.acessos} leituras de tempo, {Material.consultas} HasProperty.");
Exigir(antes || (Time.acessos == 2611 && Material.consultas == 91*5), "leituras duplicadas");
a.sharedMaterial = new Material(2);
UnityEngine.Object.Destroy(b);
UnityEngine.Object.Destroy(c.sharedMaterial);
Time.instante = 44.25f;
tick();
Exigir(a.cores.GetColor(2).a == .25f && b.cores.GetColor(2).a == .5f && !c.HasPropertyBlock(),
    "troca de material, renderer destruído e material destruído");
Camera.main = new GameObject().AddComponent<Camera>();
Camera.main.transform.position = new(83,0,0);
Time.instante = 45;
tick();
Exigir(prop.IsKnocked, "protege origem");
UnityEngine.Object.Destroy(Camera.main);
Camera.main = new GameObject().AddComponent<Camera>();
Time.instante = 47;
tick();
Exigir(prop.IsKnocked, "nova câmera perto do destroço");
Camera.main.transform.position = new(50,0,0);
Time.instante = 48.99f;
tick();
Exigir(prop.IsKnocked, "intervalo de nova consulta");
Time.instante = 49;
tick();
Exigir(!prop.IsKnocked && col.enabled && poste.layer == 9 && luzes.ligado && lampada.enabled &&
    a.cores.GetColor(1).a == .5f && !a.cores.HasColor(2), "restaura poste, luz e bloco original");
Console.WriteLine("OK: dano, contatos, queda, fade, materiais e troca de câmera.");

// Duas cópias do cais: o host decide o dano, a réplica aplica o estado numérico.
// Cores individuais, materiais e o ciclo de vida da malha são exclusivamente locais.
static (Collider Colisor, Renderer Malha) MontarCais(CostaWorldDamage mundo, Material superficie)
{
    var bloco = new GameObject();
    var colisor = bloco.AddComponent<Collider>();
    var malha = bloco.AddComponent<Renderer>();
    malha.sharedMaterial = superficie;
    bloco.filhos = new[] { malha };
    mundo.Mark(bloco, Surface.Concrete, 80);
    return (colisor, malha);
}

static bool Perto(float valor, float esperado) => MathF.Abs(valor - esperado) < .00001f;
var host = new CostaWorldDamage();
var replica = new CostaWorldDamage();
var tinta = new Material(1) { color = new Color { r = .3f, g = .6f, b = .2f, a = .8f } };
var cais = MontarCais(host, tinta);
var copia = MontarCais(replica, new Material(2) { color = tinta.color });
var local = new Color { r = .9f, g = .5f, b = .2f, a = .4f };
cais.Malha.cores.SetColor(1, local);
cais.Malha.cores.SetColor(2, new Color { g = .75f });
var dados = host.Capture();
Exigir(!host.Hit(cais.Colisor, 20), "primeiro dano parcial");
replica.Apply(dados);
var escuro = cais.Malha.cores.GetColor(1);
Exigir(Perto(escuro.r, local.r * .905f) && Perto(escuro.g, local.g * .905f) &&
    Perto(escuro.b, local.b * .905f) && escuro.a == local.a && cais.Malha.cores.GetColor(2).g == .75f,
    "dano escurece somente o RGB da cor individual");
Exigir(!copia.Malha.cores.HasColor(1) && Perto(copia.Malha.cores.GetColor(2).r, .3f * .905f) &&
    copia.Malha.cores.GetColor(2).a == .8f, "réplica usa a propriedade compatível sem alterar alfa");
host.Hit(cais.Colisor, 20);
replica.Apply(dados);
replica.Apply(dados);
Exigir(Perto(cais.Malha.cores.GetColor(1).r, .9f * .81f) &&
    Perto(copia.Malha.cores.GetColor(2).r, .3f * .81f) && tinta.color.r == .3f, "cor não acumula dano");
Exigir(host.Hit(cais.Colisor, int.MaxValue), "quebrou no limite");
replica.Apply(dados);
Exigir(!cais.Colisor.gameObject.activeSelf && !copia.Colisor.gameObject.activeSelf, "quebra sincronizada");
host.Reset();
replica.Apply(dados);
Exigir(cais.Colisor.gameObject.activeSelf && copia.Colisor.gameObject.activeSelf &&
    cais.Malha.cores.GetColor(1).Equals(local) && cais.Malha.cores.GetColor(2).g == .75f &&
    !copia.Malha.HasPropertyBlock(), "reset restaura o bloco local ou remove a sobrescrita temporária");
cais.Malha.cores.SetColor(1, tinta.color);
host.Hit(cais.Colisor, 40);
Exigir(Perto(cais.Malha.cores.GetColor(1).r, .3f * .81f), "novo ciclo relê a tinta no momento do dano");
cais.Malha.sharedMaterial = null;
host.Reset();
Exigir(cais.Malha.cores.GetColor(1).Equals(tinta.color), "restauração sem o material");
host.Hit(cais.Colisor, 1);
cais.Malha.sharedMaterial = new Material(0);
host.Hit(cais.Colisor, 2);
Exigir(dados[0] == 3 && cais.Malha.cores.GetColor(1).Equals(tinta.color),
    "material ausente ou incompatível não impede sincronização");
Console.WriteLine("OK: concreto, duas cópias, cor e transparência locais, quebra e reset.");

// A segunda câmera não recebe a tag MainCamera. Não restaurar a árvore sob o P2.
var dupla = new GameObject().AddComponent<Camera>();
dupla.transform.position = new(83f, 0, 0);
var vitrine = new GameObject().AddComponent<Camera>();
vitrine.targetTexture = new object();
var reflexo = new GameObject().AddComponent<Camera>();
reflexo.cameraType = CameraType.Reflection;
var editor = new GameObject().AddComponent<Camera>();
editor.cameraType = CameraType.SceneView;
var antiga = new GameObject().AddComponent<Camera>();
antiga.enabled = false;
Camera.outras = new[] { vitrine, reflexo, editor, antiga, dupla };
Time.instante = 100f;
prop.KnockDown(Vector3.forward, default);
Time.instante = 145f;
tick();
Exigir(prop.IsKnocked && !col.enabled, "P2 perto da origem segura o retorno mesmo com P1 longe");
dupla.transform.position = default;
Time.instante = 147f;
tick();
Exigir(prop.IsKnocked, "P2 perto do destroço também segura o retorno");
int consultas = Camera.consultas;
inicio = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 1000; i++)
{
    Time.instante = 148f + i * 2f;
    tick();
    Time.instante += 1f;
    tick();
}
bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
Exigir(Camera.consultas - consultas == 1000 && bytes == 0 && prop.IsKnocked,
    "consulta espaçada, sem alocar por câmera ou mandar o objeto para a posição original");
dupla.transform.position = new(float.NaN, 0, 0);
Time.instante += 2f;
tick();
Exigir(prop.IsKnocked, "não restaurar se a posição de um jogador for incerta");
dupla.transform.position = new(float.PositiveInfinity, 0, 0);
Time.instante += 2f;
tick();
Exigir(prop.IsKnocked, "não liberar com posição infinita");
Camera.main = null;
dupla.transform.position = default;
Time.instante += 2f;
tick();
Exigir(prop.IsKnocked, "espectador ativo mesmo sem a câmera principal");
dupla.enabled = false;
Time.instante += 2f;
tick();
Exigir(!prop.IsKnocked && col.enabled && luzes.ligado, "câmeras auxiliares não bloqueiam o retorno");
Camera.main = null;
Camera.outras = Array.Empty<Camera>();
prop.KnockDown(Vector3.forward, default);
Time.instante += 45f;
tick();
Exigir(!prop.IsKnocked && !prop.enabled, "sem câmera não deixa objeto registrado");
Console.WriteLine($"OK: duas telas, 1.000 consultas de retorno, {bytes} bytes, câmeras auxiliares e sem câmera.");

// Interromper a simulação externa não pode deixar um obstáculo deitado com colisão.
for (int i = 0; i < 2; i++)
{
    Time.instante += 1f;
    prop.KnockDown(Vector3.forward, default);
    if (i == 0) UnityEngine.Object.Destroy(poste.corpo);
    else poste.corpo.isKinematic = true;
    Time.instante += 3.5f;
    tick();
    Exigir(!col.enabled && prop.IsKnocked, "desativa colisor mesmo sem corpo dinâmico no repouso");
    CostaKnockdownProp.RestoreAll();
    Exigir(col.enabled && poste.layer == 9 && !prop.IsKnocked, "recupera colisão depois da interrupção");
}
Console.WriteLine("OK: recuperação do colisor com corpo destruído ou já cinemático.");

CiclosDeEfeito.Executar(Array.IndexOf(args, "--sem-pool") >= 0);

// A desmontagem de objetos pode ocorrer antes de Dispose da sessão.
// Não compactar os índices: o anfitrião define o mesmo vetor durante toda a sessão.
static Collider CriarParaDesmontagem(CostaWorldDamage registro, Surface superficie)
{
    var obj = new GameObject();
    var col = obj.AddComponent<Collider>();
    var r = obj.AddComponent<Renderer>();
    r.sharedMaterial = new Material(1);
    obj.filhos = new[] { r };
    registro.Mark(obj, superficie, 20);
    return col;
}
var setor = new CostaWorldDamage();
var caixaSaiu = CriarParaDesmontagem(setor, Surface.Wood);
var concretoSaiu = CriarParaDesmontagem(setor, Surface.Concrete);
var vidroSaiu = CriarParaDesmontagem(setor, Surface.Glass);
var caixaFicou = CriarParaDesmontagem(setor, Surface.Wood);
var vidroFicou = CriarParaDesmontagem(setor, Surface.Glass);
var painel = setor.Capture();
setor.Apply(new[] { 20, 7, 20, 20, 0 });
Exigir(painel.AsSpan().SequenceEqual(new[] { 20, 7, 20, 20, 0 }), "estado inicial de cada peça");
var caixaSemColisor = caixaFicou.gameObject;
UnityEngine.Object.Destroy(caixaSaiu.gameObject);
UnityEngine.Object.Destroy(concretoSaiu.gameObject);
UnityEngine.Object.Destroy(vidroSaiu.gameObject);
UnityEngine.Object.Destroy(caixaFicou);
Time.instante += .2f;
setor.Animate();
Exigir(caixaSemColisor.transform.localPosition.z > 0f, "queda vizinha continua após desmontar a primeira caixa");
setor.Apply(new[] { 0, 14, 0, 0, 15 });
Exigir(painel.AsSpan().SequenceEqual(new[] { 0, 14, 0, 0, 15 }) &&
    caixaSemColisor.transform.localPosition == default, "pacote mantém índices e restaura a caixa com malha viva");
Exigir(!setor.Hit(null, 20) && !setor.Hit(vidroSaiu, 20), "estado de peças removidas não aceita contato");
Physics.contatos = new[] { null, vidroSaiu, vidroFicou };
setor.BreakGlassAtBumper(default, 0, 9, 4);
Exigir(painel[4] == 20 && !vidroFicou.gameObject.activeSelf, "contatos inválidos não escondem o último vidro válido");
setor.Reset();
setor.Animate();
Exigir(ReferenceEquals(painel, setor.Capture()) && painel.AsSpan().SequenceEqual(new int[5]) &&
    vidroFicou.gameObject.activeSelf, "reset de fim de sessão termina sem deslocar índices");
// O shutdown não necessariamente executa outro Animate ou recebe outro pacote.
setor.Apply(new[] { 0, 20, 0, 20, 20 });
UnityEngine.Object.Destroy(caixaSemColisor);
setor.Reset();
Exigir(painel.AsSpan().SequenceEqual(new int[5]) && vidroFicou.gameObject.activeSelf,
    "reset direto depois da remoção libera a fila e recupera o restante");
Console.WriteLine("OK: descarrega peças no meio da queda, pacote, colisão parcial e reset sem acesso a Unity destruído.");
