using CostaLivre;
using C = CostaLivre.CostaCircuitoDoMorro31;
using R = CostaLivre.CostaCircuitoDoMorro31.Resultado;

int verificacoes = 0, totalRecebido = 0, tentativasDeGravacao = 0;
var circuito = new C();
void Exigir(bool ok, string erro)
{
    if (!ok) throw new InvalidOperationException(erro);
    verificacoes++;
}
R Usar(int indice, bool arquivoDisponivel = true, float dx = 0, float dy = 0)
{
    var p = C.Ponto(indice);
    return circuito.Usar(p.x + dx, p.y + dy, p.z, () =>
    {
        tentativasDeGravacao++;
        if (!arquivoDisponivel) return false;
        totalRecebido += C.Recompensa;
        return true;
    });
}

for (int i = 0; i < 100; i++)
{
    Exigir(Usar(3) == R.Nenhum && !circuito.Ativo, "final não começa o passeio");
    Exigir(Usar(0) == R.Iniciou && circuito.Proximo == 1, "início voluntário");
    Exigir(Usar(3) == R.Nenhum && circuito.Proximo == 1, "não pula etapas");
    Exigir(Usar(1, dy: .56f) == R.Nenhum, "não carimba fora da altura");
    Exigir(Usar(1, dx: 1.81f) == R.Nenhum, "não carimba fora da distância");
    Exigir(Usar(1) == R.Carimbou && circuito.Proximo == 2, "primeira parada");
    Exigir(Usar(1) == R.Nenhum && circuito.Proximo == 2, "não repete carimbo anterior");
    Exigir(Usar(2) == R.Carimbou && circuito.Proximo == 3, "segunda parada");
    Exigir(tentativasDeGravacao == 2 * i, "etapas intermediárias nunca pagam");
    Exigir(Usar(3, false) == R.FalhaAoSalvar && circuito.Proximo == 3, "falha de gravação pode ser tentada de novo");
    Exigir(totalRecebido == i * C.Recompensa, "falha não paga");
    Exigir(Usar(3) == R.Concluiu && !circuito.Ativo, "só conclui ao gravar");
    Exigir(Usar(3) == R.Nenhum && totalRecebido == (i+1) * C.Recompensa, "sem crédito duplo");
    Exigir(Usar(0) == R.Iniciou && Usar(0) == R.Cancelou && !circuito.Ativo, "abandono no portal");
    Exigir(Usar(0) == R.Iniciou, "reabre após desistir");
    circuito.Cancelar();
    Exigir(Usar(1) == R.Nenhum && !circuito.Ativo, "troca de contexto limpa carimbos");
}
Exigir(!C.Perto(0, float.NaN, 0, 4.15f), "posição inválida");
Console.WriteLine($"Circuito do Morro: {verificacoes} verificações, {tentativasDeGravacao} tentativas de pagamento.");
