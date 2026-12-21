using CostaLivre.Editor;
using System;
using System.Collections.Generic;
using CostaLivre;

int testes = 0;
void Exigir(bool condicao, string caso)
{
    if (!condicao) throw new Exception(caso);
    testes++;
}

int criadas = 0, texturasLiberadas = 0, cidadeLiberada = 0;
object pedido = new();
IEnumerator<object> Texturas()
{
    try { yield return pedido; }
    finally { texturasLiberadas++; }
}

IEnumerator<float> Mundo(bool falha)
{
    try
    {
        yield return .41f;
        if (falha) throw new InvalidOperationException("Falha na montagem");
        yield return .8f;
    }
    finally { cidadeLiberada++; }
}

CostaPreparacaoDaCidade Montar()
{
    criadas++;
    return new CostaPreparacaoDaCidade(Texturas(), Mundo(false));
}

for (int i = 0; i < 500; i++)
{
    int entradas = 0;
    using var cena = new CostaCicloDeCena();
    cena.Solicitar(null, Montar);
    cena.Solicitar(null, Montar);
    Exigir(cena.Carregando && !cena.Bloqueando && criadas == i + 1, "Pré-carga única");
    Exigir(!cena.Avancar(out _) && cena.Espera == pedido, "Espera preservada");
    Exigir(!cena.Recarregar(() => false) && cena.Espera == pedido && cena.Carregando, "Recusa mantém espera");
    cena.Solicitar(() => entradas++, Montar);
    cena.Solicitar(() => entradas += 10, Montar);
    cena.Solicitar(null, Montar);
    Exigir(cena.Bloqueando && !cena.Recarregar(() => true), "Bloqueio de troca durante entrada");
    Exigir(!cena.Avancar(out _) && cena.Progresso == .41f && cena.Espera == null, "Retomou a montagem");
    Exigir(!cena.Avancar(out _) && cena.Progresso == .8f, "Uma fatia por chamada");
    Exigir(cena.Avancar(out var entrar) && cena.Pronta && !cena.Carregando && !cena.Bloqueando, "Entrega da cidade");
    entrar();
    Exigir(!cena.Avancar(out var repetir) && repetir == null && entradas == 1, "Primeiro comando, uma só vez");
    cena.Solicitar(() => entradas++, Montar);
    Exigir(entradas == 2 && criadas == i + 1, "Reutilização imediata");
    Exigir(cena.Recarregar(() => !cena.Recarregar(() => true)), "Bloqueia recarga reentrante");
    cena.Solicitar(() => entradas++, Montar);
    Exigir(entradas == 2 && cena.Saindo && !cena.Pronta, "Não despacha na saída");
    Exigir(texturasLiberadas == i + 1 && cidadeLiberada == i + 1, "Liberação única das etapas");
}

using (var cena = new CostaCicloDeCena())
{
    cena.Solicitar(() => throw new Exception("Destino inválido"),
        () => new CostaPreparacaoDaCidade(Texturas(), Mundo(true)));
    cena.Avancar(out _);
    cena.Avancar(out _);
    Exigir(cena.Avancar(out var destino) && destino == null && cena.Falhou &&
        cena.Erro is InvalidOperationException, "Falha sem despachar");
    try { cena.Recarregar(() => throw new ArgumentException()); }
    catch (ArgumentException) { }
    Exigir(cena.Falhou && !cena.Saindo, "Recarga pode ser repetida após exceção");
    Exigir(cena.Recarregar(() => true) && !cena.Recarregar(() => true), "Uma recarga por cena");
}

using (var cena = new CostaCicloDeCena())
{
    cena.Solicitar(null, () => throw new InvalidOperationException());
    Exigir(cena.Falhou && !cena.Carregando && !cena.Pronta, "Falha de criação não trava");
}

using (var cena = new CostaCicloDeCena())
{
    cena.Solicitar(null, Montar);
    cena.Avancar(out _);
    int anterior = texturasLiberadas;
    Exigir(cena.Recarregar(() => true) && cena.Espera == null, "Saída cancela pré-carga");
    cena.Dispose();
    cena.Dispose();
    Exigir(!cena.Avancar(out _) && texturasLiberadas == anterior + 1, "Dispose idempotente");
}

using (var cena = new CostaCicloDeCena())
{
    cena.Solicitar(() => throw new Exception("Destino expirado"), Montar);
    cena.Avancar(out _);
    cena.Avancar(out _);
    int anterior = cidadeLiberada;
    cena.Dispose();
    Exigir(!cena.Avancar(out var destino) && destino == null &&
        cidadeLiberada == anterior + 1, "Descarregamento no meio da montagem");
}
// No menu do Xbox, uma partida guardada ou a capa viva não inicia trabalho
// de mundo. Um comando explícito segue acionando as mesmas fatias e destino.
foreach (bool xbox in new[] { false, true })
foreach (bool precisa in new[] { false, true })
foreach (float tempo in new[] { 0f, 1.19f, 1.2f, 1.21f, 60f })
{
    using var cena = new CostaCicloDeCena();
    Exigir(cena.PodeAnteciparNoTitulo(xbox, precisa, tempo) == (!xbox && precisa && tempo > 1.2f),
        "Pré-carga de título mantém comportamento fora do Xbox");
    int entradas = 0;
    cena.Solicitar(() => entradas++, Montar);
    Exigir(cena.Bloqueando && !cena.PodeAnteciparNoTitulo(xbox, true, 60f),
        "A entrada no Xbox permanece explícita, sem segunda montagem");
    Action destino;
    int fatias = 0;
    while (!cena.Avancar(out destino) && ++fatias < 8) { }
    Exigir(entradas == 0 && cena.Pronta && destino != null, "O destino aguarda a cidade pronta");
    destino();
    Exigir(entradas == 1 && !cena.PodeAnteciparNoTitulo(xbox, true, 60f),
        "Cidade pronta entrega o comando e não inicia outra pré-carga");
}

var prazo = new CostaPrazoDaCidade();
var nav = new object();
Exigir(!prazo.Excedeu(nav, 0f, 1d, 75d), "Primeira amostra começa o prazo");
Exigir(!prazo.Excedeu(nav, .5f, 75d, 75d), "Progresso renova o prazo");
Exigir(prazo.Excedeu(nav, .5f, 150d, 75d), "Navegação travada é detectada");
prazo.Reiniciar();
Exigir(!prazo.Excedeu(nav, .5f, 900d, 75d), "Suspensão não conta como trabalho travado");
Exigir(!prazo.Excedeu(new object(), 0f, 995d, 75d), "Pedido novo não herda o prazo");

const string inicial = CostaCenasDoBuild.Inicial;
string[] corretas = CostaCenasDoBuild.Validar(new[] { inicial, "A", "B" }, _ => true);
Exigir(string.Join(";", corretas) == inicial + ";A;B", "Ordem do build");
void Recusar(params string[] caminhos)
{
    try { CostaCenasDoBuild.Validar(caminhos, nome => nome != "ausente"); }
    catch (InvalidOperationException) { testes++; return; }
    throw new Exception("Build aceito indevidamente: " + string.Join(";", caminhos));
}
Recusar();
Recusar("Cenário de autoria", inicial);
Recusar(inicial, "ausente");
Recusar(inicial, " ");
Recusar(inicial, "A", "a");

CostaCenasDoBuild.ExigirCenasDesktop(new[] { inicial });
Exigir(true, "Cena de produção desktop autorizada");
foreach (var casos in new[] { new[] { inicial, "Assets/Scenes/SampleScene.unity" }, Array.Empty<string>() })
{
    bool recusada = false;
    try { CostaCenasDoBuild.ExigirCenasDesktop(casos); }
    catch (InvalidOperationException) { recusada = true; }
    Exigir(recusada, "Desktop recusa cenas fora da lista");
}
foreach (string caminho in new[] { "Assets/Scenes/SampleScene.unity", @"Assets\TutorialInfo\Icons\URP.png",
    "Assets/Readme.asset", "Assets/Editor/Guia.asset", "Assets/_Project/Editor/Demo.prefab" })
    Exigir(CostaCenasDoBuild.SoParaAutoria(caminho), "Asset de autoria impedido");
foreach (string caminho in new[] { inicial, "Assets/HarborPrototype/Resources/Harbor/Walker.fbx",
    "Assets/Settings/Ambientes/SampleSceneProfile.asset", "Assets/Textures/EditorPlaza.png",
    "Packages/com.unity.render-pipelines.core/Runtime/RuntimeResources.asset", null })
    Exigir(!CostaCenasDoBuild.SoParaAutoria(caminho), "Asset usado ou dependência de execução preservado");

HarborRun.TestarAdaptador(Exigir);
Console.WriteLine($"{testes} verificações de ciclo de cena passaram, incluindo 500 ciclos completos (.NET).");
