using System;
using System.Linq;
using CostaLivre;
using static CostaLivre.CostaFluxoSantaLuz;

int testes = 0;
void Verificar(bool ok, string caso)
{
    if (!ok) throw new InvalidOperationException(caso);
    testes++;
}

// Mesmos circuitos dirigidos e conexões entre esquinas da frota de Santa Luz.
// Os trajetos longos/rodovia não participam da volta de desvio desta bancada.
var voltas = new (float X, float Z)[][]
{
    Laco(-79,-30,29,76), Laco(-30,18,76,123), Laco(-123,-79,76,123),
    Laco(-123,-79,29,76), Laco(-30,18,29,76),
    CostaVidaDaOrla.Volta.Select(p => (p.X, p.Z)).ToArray()
};
(float X, float Z)[] Laco(float e, float d, float s, float n) =>
    [(e + 2.25f,s + 2.25f),(e + 2.25f,n - 2.25f),(d - 2.25f,n - 2.25f),(d - 2.25f,s + 2.25f)];
var pontos = voltas.SelectMany(v => v).ToArray();
var xs = pontos.Select(p => p.X).ToArray();
var zs = pontos.Select(p => p.Z).ToArray();
var rede = new CostaCaminhoViario(pontos.Length);
void Ligar(int a, int b, float custo = 0f)
{
    float x = xs[a] - xs[b], z = zs[a] - zs[b];
    rede.Ligar(a, b, MathF.Sqrt(x*x + z*z) + custo);
}
for (int a = 0; a < pontos.Length; a++)
{
    Ligar(a, a / 4 * 4 + (a + 1) % 4);
    for (int b = 0; b < pontos.Length; b++)
    {
        if (a / 4 == b / 4) continue;
        float x = xs[a] - xs[b], z = zs[a] - zs[b];
        if (x*x + z*z <= 6.5f*6.5f) Ligar(a,b,3f);
    }
}

var feira = CostaOrlaPorto.Feira;
var eventos = new[]
{
    (Area: new CostaCaminhoViario.Interdicao(feira.X, feira.Z, 11.5f), A: 21, B: 22, Arranque: 20),
    (Area: new CostaCaminhoViario.Interdicao(0, 123, 11f), A: 5, B: 6, Arranque: 4)
};
var caminho = new int[rede.Total];
var destinos = new bool[rede.Total];
foreach (var (area, a, b, arranque) in eventos)
{
    Verificar(area.Cruza(xs[a], zs[a], xs[b], zs[b]), "zona deve afetar uma via real");
    Verificar(!area.Cruza(-450,10,-150,10), "não bloquear outras cidades");
    rede.AtualizarInterdicao(area,xs,zs);
    Verificar(rede.Interditado(a,b), "fechar aresta na mudança do evento");
    Verificar(rede.Buscar(a,b,caminho) == 2, "resgate conserva acesso às arestas");
    for (int i = 0; i < destinos.Length; i++)
    {
        int v = i / 4 * 4;
        bool íntegro = true;
        for (int j = 0; j < 4; j++)
            íntegro &= !rede.Interditado(v + j, v + (j + 1) % 4);
        destinos[i] = íntegro;
    }
    destinos[arranque] = true; // a busca não aceita como saída ficar imóvel no próprio nó
    int n = rede.BuscarSaida(arranque,destinos,caminho);
    Verificar(n >= 2 && caminho[0] == arranque && destinos[caminho[n-1]], "alcançar outro circuito");
    for (int i = 1; i < n; i++)
        Verificar(rede.Ligado(caminho[i-1],caminho[i]) && !rede.Interditado(caminho[i-1],caminho[i]),
            "desvio real, não teleporte nem rua fechada");
    if (rede.Buscar(a,b,caminho,respeitarInterdicao:true) is int alt && alt >= 2)
        for (int i = 1; i < alt; i++)
            Verificar(!rede.Interditado(caminho[i-1], caminho[i]), "novo trajetos também respeitam desvio");
    rede.AtualizarInterdicao(default,xs,zs);
    Verificar(!rede.Interditado(a,b) && rede.Buscar(a,b,caminho,respeitarInterdicao:true) == 2,
        "via reabre sem reiniciar o jogo");
}
Verificar(!new CostaCaminhoViario.Interdicao(float.NaN, 0, 9).Ativa, "entrada inválida");
Verificar(!new CostaCaminhoViario.Interdicao(0, float.PositiveInfinity, 9).Ativa, "coordenada inválida");
Verificar(new CostaCaminhoViario.Interdicao(0,0,99).Raio == 24, "não fechar o bairro inteiro");
Verificar(rede.BuscarSaida(-1,destinos,caminho) == 0 && rede.BuscarSaida(0,new bool[1],caminho) == 0, "entrada inválida");
Verificar(rede.BuscarSaida(0,new bool[rede.Total],caminho) == 0, "sem saída não teleporta");
Verificar(CostaFluxoSantaLuz.LimiteDaInterdicao(eventos[1].Area,-12,121,14,121) == 2.7f, "carro no trecho sai devagar");
Verificar(float.IsPositiveInfinity(LimiteDaInterdicao(eventos[1].Area,-12,121,-21,121)), "sentido de saída não freia");
Verificar(float.IsPositiveInfinity(LimiteDaInterdicao(eventos[1].Area,-30,121,14,121)), "não frear o quarteirão inteiro");
Verificar(Bairro(52,68) == Polo.Orla && Bairro(-100,38) == Polo.Morro && Bairro(-4,103)==Polo.Centro &&
    Bairro(-6,171)==Polo.Neutro, "distribuição só em Santa Luz");
Verificar(Preferir(Polo.Orla,20,0,0) && !Preferir(Polo.Orla,20,.7f,0) && !Preferir(Polo.Orla,20,0,.9f),
    "orla noturna vira polo só com tempo e orçamento adequados");
Verificar(Preferir(Polo.Morro,7,0,0) && !Preferir(Polo.Morro,14,0,0) && Preferir(Polo.Centro,14,.7f,0),
    "movimento de trabalho e centro durante a chuva");

for (int minuto = 0; minuto < 1440; minuto++)
foreach (Polo polo in Enum.GetValues<Polo>())
{
    float hora = minuto / 60f;
    float seco = Velocidade(polo,hora,0f), molhado = Velocidade(polo,hora,1f);
    Verificar(molhado <= seco && molhado > 0f, "chuva nunca acelera a frota");
    for (int lotacao = 3; lotacao <= 38; lotacao++)
    {
        int alvo = AjustarAlvo(lotacao,lotacao,polo,hora,.7f,.15f);
        Verificar(alvo is > 0 && alvo <= lotacao, "orçamento e preferência nunca excedidos");
    }
}

int exercitar()
{
    rede.AtualizarInterdicao(eventos[1].Area,xs,zs);
    return rede.BuscarSaida(eventos[1].Arranque,destinos,caminho);
}
for (int i=0;i<1000;i++) exercitar();
long antes = GC.GetAllocatedBytesForCurrentThread();
int total = 0;
for (int i=0;i<10000;i++) total += exercitar();
long alocado = GC.GetAllocatedBytesForCurrentThread() - antes;
Verificar(total >= 20000 && alocado == 0, "sem alocação gerenciada na mudança/rebusca de rota");
Console.WriteLine($"{testes} verificações de trânsito de Santa Luz; {alocado} B em 10 mil atualizações e desvios (.NET, sem Unity/PhysX).");
