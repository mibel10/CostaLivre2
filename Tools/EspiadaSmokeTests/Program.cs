using CostaLivre;
using UnityEngine;

int casos = 0;
void Verificar(bool valido, string nome)
{
    if (!valido) throw new InvalidOperationException(nome);
    casos++;
}
var centro = Vector3.zero;
var normal = -Vector3.horizontal;
var proprio = new CharacterController();
var parede = new Collider();
var sobreposicoes = new Collider[3];
var contatos = new RaycastHit[3];
Physics.Face = new(parede, normal);
Verificar(CostaEspiada.Sondar(centro, -normal, out var detectada) && detectada == normal, "face vertical");
Physics.Face = new(parede, Vector3.up);
Verificar(!CostaEspiada.Sondar(centro, -normal, out _), "chão não é cobertura");
Physics.Face = new(proprio, normal);
Verificar(!CostaEspiada.Sondar(centro, -normal, out _), "personagem não é cobertura");

foreach (var origem in new Collider[][] { [], [proprio], [parede], [parede, proprio], [proprio, proprio, proprio] })
foreach (var varredura in new Collider[][] { [], [proprio], [parede], [parede, proprio], [proprio, proprio, proprio] })
foreach (bool paredeNoDestino in new[] { false, true })
foreach (Collider identificacao in new Collider[] { null, proprio })
foreach (int lado in new[] { -2, -1, 0, 1, 2, 3 })
{
    Physics.Origem = origem;
    Physics.Varredura = varredura;
    Physics.AberturaObstruida = paredeNoDestino;
    Physics.Origens = Physics.Varreduras = Physics.Raios = 0;
    bool inicial = origem.Length < sobreposicoes.Length && origem.All(c => c == identificacao);
    bool caminho = varredura.Length < contatos.Length && varredura.All(c => c == identificacao);
    bool direcao = lado is -1 or 1 or 2;
    bool ok = CostaEspiada.Tentar(centro, normal, lado, contatos, sobreposicoes, identificacao, out var abertura);
    bool esperado = inicial && caminho && direcao && !paredeNoDestino;
    Verificar(ok == esperado && (abertura != Vector3.zero) == esperado, "contrato de abertura cliente/host");
    Verificar(Physics.Origens == 1 && Physics.Varreduras == (inicial && direcao ? 1 : 0) &&
        Physics.Raios == (inicial && caminho && direcao ? 1 : 0), "curto-circuito das consultas");
}

Physics.Origem = [parede];
Physics.Origens = Physics.Varreduras = 0;
Verificar(CostaEspiada.CaminhoLivre(centro, Vector3.zero, contatos, sobreposicoes, proprio) &&
    Physics.Origens == 0 && Physics.Varreduras == 0, "câmera em repouso não consulta colisão");
Verificar(!CostaEspiada.CaminhoLivre(centro, Vector3.up, contatos, sobreposicoes, proprio) &&
    Physics.Origens == 1 && Physics.Varreduras == 0, "rejeita origem obstruída mesmo sem resultado da varredura");
Physics.Origem = [proprio];
Physics.Varredura = [];
Physics.AberturaObstruida = false;
Physics.Origens = Physics.Varreduras = 0;
Verificar(CostaEspiada.OrigemLivre(centro, sobreposicoes, proprio), "origem do personagem local");
foreach (int lado in new[] { -1, 2, 1 })
    Verificar(CostaEspiada.TentarDaOrigemLivre(centro, normal, lado, contatos, proprio, out _),
        "abertura local com origem compartilhada");
Verificar(Physics.Origens == 1 && Physics.Varreduras == 3, "uma consulta de origem por trio local");
Console.WriteLine($"Espiada: {casos} verificações de consulta simulada em .NET.");
