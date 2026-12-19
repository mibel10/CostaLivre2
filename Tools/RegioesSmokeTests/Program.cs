using System;
using System.Collections.Generic;
using System.Threading;
using System.Numerics;
using CostaLivre;
using Grade = CostaLivre.CostaRegioesExternas;
using Vista = CostaLivre.CostaRegioesExternas.Vista;
using Janela = CostaLivre.CostaRegioesExternas.Janela;
using Plano = CostaLivre.CostaRegioesExternas.Plano;

RotaEmDupla.Verificar();
if (Array.IndexOf(args, "--medir-dupla") >= 0)
{
    RotaEmDupla.Medir();
    return;
}

int testes = 0;
void Exigir(bool valor, string teste)
{
    if (!valor) throw new Exception(teste);
    testes++;
}
void Aguardar(Plano plano)
{
    Exigir(SpinWait.SpinUntil(() => plano.Pronto, 5000), "Worker não finalizou.");
    if (plano.Falha != null) throw plano.Falha;
}
Exigir(Grade.SetorDe(-.01f) == -1 && Grade.SetorDe(-96) == -1 && Grade.SetorDe(-96.01f) == -2, "Borda negativa");
Exigir(Grade.SetorDe(0) == 0 && Grade.SetorDe(95.99f) == 0 && Grade.SetorDe(96f) == 1, "Borda positiva");
var grade = new Grade(4);
grade.Adicionar(0, 0, 0, 0, 1024);
grade.Adicionar(1, 0, 0, 0, 1024);
grade.Adicionar(1, 0, 400, 0, 1024);
grade.Adicionar(2, 0, 500, 0, 1024);
Exigir(grade.Quantidade == 4, "Distritos na mesma célula têm setores próprios.");
var a = new Vista(0, 0, 0, 0, 80);
var b = new Vista(0, 400, 0, 400, 80);
var plano = new Plano();
void Conferir(float t, long saldo, Vista principal, bool dupla, int entradas, int saidas)
{
    plano.Iniciar(grade, new Janela(principal, b, dupla), t, saldo);
    Aguardar(plano);
    Exigir(plano.Confirmar(grade), "Plano da cena não foi aceito");
    Exigir(plano.Entradas == entradas && plano.Saidas == saidas, $"Fila em {t} = {plano.Entradas}/{plano.Saidas}");
    while (plano.Entradas > 0) grade.Montou(plano.ProximaEntrada(), t);
    while (plano.Saidas > 0) grade.Soltou(plano.ProximaSaida());
}
Conferir(0, 0, a, false, 2, 0);
Conferir(.2f, 0, a, true, 1, 0);
Conferir(.4f, 1024, a, true, 1, 0);
Conferir(.6f, 1024, b, false, 0, 0);
Conferir(3f, -2000, b, false, 0, 2);
Conferir(3.2f, -2000, b, false, 0, 1);
Conferir(3.4f, 0, a, true, 2, 0);
Conferir(7f, 0, a, false, 0, 1);

// Oráculo independente: a consulta espacial deve equivaler à visita linear,
// inclusive após viagens rápidas, pressão, câmera dividida e salto de região.
const int n = 4096;
var dados = new (float x, float z, float raio, int bytes)[n];
var usos = new float[n]; Array.Fill(usos, float.NegativeInfinity);
var mundo = new Grade(n);
var rnd = new Random(493);
for (int i = 0; i < n; i++)
{
    var p = dados[i] = (rnd.Next(-190, 191), rnd.Next(-60, 825), rnd.Next(2, 53), rnd.Next(100, 2000));
    mundo.Adicionar(i % 5, p.x, p.z, p.raio, p.bytes);
}
var pendentes = new HashSet<int>();
var saidas = new HashSet<int>();
int montados = 0, descarregados = 0, menor = int.MaxValue;
for (int viagem = 0; viagem < 250; viagem++)
{
    float hora = viagem * .17f;
    bool dupla = viagem % 11 < 4;
    int saldo = viagem % 50 is > 27 and < 48 ? -1 : viagem % 7 * 500;
    float z = viagem < 110 ? viagem * 7.4f : 800 - (viagem - 110) * 5.6f;
    var v1 = new Vista(-30, z, -30, z + (viagem < 110 ? 48 : -48), 115);
    var v2 = new Vista(42, 132, 52, 122, 95);
    plano.Iniciar(mundo, new Janela(v1, v2, dupla), hora, saldo);
    pendentes.Clear(); saidas.Clear();
    for (int i = 0; i < n; ++i)
    {
        var p = dados[i];
        bool residente = !float.IsNegativeInfinity(usos[i]);
        bool Perto(float x, float z2, float distancia)
        {
            float dx = p.x - x, dz = p.z - z2;
            return dx*dx + dz*dz <= (distancia + p.raio) * (distancia + p.raio);
        }
        bool Entra(Vista vista) => Perto(vista.X, vista.Z, vista.Alcance + (residente ? 64 : 32)) ||
            Perto(vista.FuturoX, vista.FuturoZ, vista.Alcance + (residente ? 64 : 32));
        bool quer = Entra(v1) || dupla && Entra(v2);
        bool perto = Perto(v1.X, v1.Z, 65) || dupla && Perto(v2.X, v2.Z, 65);
        if (residente)
        {
            if (perto || quer && saldo >= 0) usos[i] = hora;
            else if (hora - usos[i] >= 2.5f) saidas.Add(i);
        }
        else if (quer && (perto || saldo >= p.bytes)) pendentes.Add(i);
    }
    Aguardar(plano);
    Exigir(plano.Confirmar(mundo), "Worker da mesma cena");
    menor = Math.Min(menor, plano.SetoresVisitados);
    while (plano.Saidas > 0)
    {
        int id = plano.ProximaSaida();
        Exigir(saidas.Remove(id), "Saída incorreta ou duplicada");
        mundo.Soltou(id); usos[id] = float.NegativeInfinity; descarregados++;
    }
    while (plano.Entradas > 0)
    {
        int id = plano.ProximaEntrada();
        Exigir(pendentes.Remove(id), "Entrada incorreta ou duplicada");
        mundo.Montou(id, hora); usos[id] = hora; montados++;
    }
    Exigir(pendentes.Count == 0 && saidas.Count == 0, "Índice espacial omitiu peça.");
}
Exigir(menor < mundo.Quantidade && montados > 0 && descarregados > 0, "Poda e viagens");
var janela = new Janela(a, b, true);
for (int i = 0; i < 64; i++)
{
    plano.Iniciar(mundo, janela, 50+i, 10000);
    plano.Cancelar();
    Aguardar(plano);
    Exigir(!plano.Confirmar(mundo), "Resultado cancelado aceito");
    plano.Iniciar(mundo, janela, 50+i, 10000);
    Aguardar(plano);
    Exigir(!plano.Confirmar(grade), "Resultado de outra cena aceito");
}
// Duas câmeras em áreas densas: sem memória, lotes visuais próximos não podem
// ultrapassar o teto nem ficar protegidos pela retenção normal de 2,5 segundos.
const int lotesEmEmergencia = 600;
const long bytesPorLote = 65536;
long limiteDeEmergencia = CostaOrcamentoExterior.Limite(true, 4, true);
var emergencias = new Grade(lotesEmEmergencia + 1);
long residentes = lotesEmEmergencia * bytesPorLote;
for (int i = 0; i < lotesEmEmergencia; ++i)
{
    float x = (i % 300) * .18f;
    float z = i < 300 ? 0f : 400f;
    emergencias.Adicionar(i / 300, x, z, 0f, bytesPorLote);
    emergencias.Montou(i, 120f);
}
emergencias.Adicionar(0, 0f, 0f, 0f, bytesPorLote);
plano.Iniciar(emergencias, janela, 120.1f, limiteDeEmergencia - residentes, limiteEstrito: true);
Aguardar(plano);
Exigir(plano.Confirmar(emergencias) && plano.Saidas == lotesEmEmergencia && plano.Entradas == 0,
    "Pressão ignora proteção imediata para recuperação e impede novas admissões.");
int esperados = (int)((residentes - limiteDeEmergencia) / bytesPorLote);
var liberados = new HashSet<int>();
while (residentes > limiteDeEmergencia)
{
    int id = plano.ProximaSaida();
    Exigir(liberados.Add(id) && id % 300 >= 208, "Menos relevantes das duas câmeras saem primeiro.");
    emergencias.Soltou(id);
    residentes -= bytesPorLote;
}
Exigir(liberados.Count == esperados && residentes == limiteDeEmergencia, "Chega ao teto sem remover detalhes próximos.");
plano.Iniciar(emergencias, janela, 120.3f, limiteDeEmergencia - residentes, limiteEstrito: true);
Aguardar(plano);
Exigir(plano.Confirmar(emergencias) && plano.Entradas == 0 && plano.Saidas == 0, "Não volta a montar em cima do teto.");
Exigir(CostaOrcamentoExterior.PodeMontar(bytesPorLote, bytesPorLote, true, true) &&
    !CostaOrcamentoExterior.PodeMontar(bytesPorLote, bytesPorLote - 1, true, true) &&
    CostaOrcamentoExterior.PodeMontar(bytesPorLote, 0, true, false), "Teto estrito só em emergência.");

// Geometria efetivamente passada ao MeshCollider e ao recorte do NavMesh.
var (pontos, faces) = CostaPrismaDeColisao.Disco();
var arestas = new HashSet<(int, int)>();
Exigir(pontos.Length == 50 && faces.Length == 288, "Disco compartilhado de 96 triângulos");
Vector3 Ponto(int id)
{
    var (x, y, z) = pontos[id];
    return new(x * 6.7f, y * .57f, z * 6.7f);
}
for (int i = 0; i < faces.Length; i += 3)
{
    int u = faces[i], v = faces[i+1], w = faces[i+2];
    var pa = Ponto(u); var pb = Ponto(v); var pc = Ponto(w);
    Exigir(Vector3.Dot(Vector3.Cross(pb - pa, pc - pa), pa + pb + pc) > 0, "Normal externa não degenerada");
    Exigir(arestas.Add((u,v)) && arestas.Add((v,w)) && arestas.Add((w,u)), "Sem faces repetidas");
}
foreach (var (i, j) in arestas) Exigir(arestas.Contains((j,i)), "Casco sem fendas");
for (int i = 0; i < pontos.Length; i++)
{
    var ponto = Ponto(i);
    Exigir(ponto.Y + .285f >= 0 && ponto.Y + .285f <= .57f, "A bacia não levanta muro de 3 m");
    Exigir(ponto.X*ponto.X + ponto.Z*ponto.Z <= 3.35f * 3.35f + .0001f, "Piso livre externamente");
}
// A fila de produção sobrevive a fatias de 30/60/144 FPS, com peças
// frias, reaproveitadas e operações que excedem sozinhas o orçamento.
foreach (bool leve in new[] { true, false })
foreach (int fps in new[] { 30, 60, 144 })
foreach (double custa in new[] { .0002, .001, .007 })
{
    const int total = 96;
    var indice = new Grade(total);
    for (int i = 0; i < total; i++) indice.Adicionar(0, i * .1f, 0f, 0f, 1024);
    var fila = new Plano();
    fila.Iniciar(indice, new Janela(a, default, false), 0f, 1024 * total);
    Aguardar(fila);
    Exigir(fila.Confirmar(indice) && fila.Entradas == total, "Fila de montagem fracionada");
    int realizadas = 0, quadro = 0;
    while (fila.Entradas > 0)
    {
        double inicio = quadro++ / (double)fps, agora = inicio;
        var fatia = new CostaOrcamentoExterior.Fatia(inicio, leve);
        int antes = realizadas, frias = 0;
        while (fila.Entradas > 0 && fatia.PodeContinuar(agora))
        {
            int id = fila.EspiarEntrada();
            bool fria = id % 3 != 2;
            Exigir(id == realizadas && fila.EspiarEntrada() == id, "Espiar não consome nem reordena");
            if (fria && !fatia.PodeMontarFrio)
            {
                Exigir(fila.EspiarEntrada() == id, "Adiar sem retirar a montagem");
                break;
            }
            Exigir(fila.ProximaEntrada() == id, "Consome uma única montagem");
            fatia.Registrar(fria);
            frias += fria ? 1 : 0;
            realizadas++;
            agora += custa;
        }
        Exigir(realizadas > antes && frias <= (leve ? 1 : 2), "Progresso e teto de combinações frias");
        if (custa > .0025) Exigir(realizadas - antes == 1, "Não empilha sobre operação lenta");
    }
    Exigir(realizadas == total && quadro <= total, "Todos os mesmos lotes chegam ao fim");
}
var janelaInvalida = new CostaOrcamentoExterior.Fatia(10d, true);
janelaInvalida.Registrar(false);
Exigir(!janelaInvalida.PodeContinuar(double.NaN) && !janelaInvalida.PodeContinuar(9d),
    "Relógio inválido não libera trabalho adicional");
IndiceCompacto.Testar(Exigir);
StreamingEmRepouso.Testar(Exigir);
ReservaDeSalas.Testar(Exigir);
NavegacaoDeTeste.Testar(Exigir);
Console.WriteLine($"Regiões e navegação: {testes} verificações; 250 janelas × {n} lotes, {montados} entradas e {descarregados} saídas lógicas; sem Unity.");
