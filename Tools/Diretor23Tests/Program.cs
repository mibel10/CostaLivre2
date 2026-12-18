using System;
using CostaLivre;
var trilho = new CostaDiretor23();
int feitos = 0;
void Check(bool ok, string erro)
{
    if (!ok) throw new InvalidOperationException(erro);
    feitos++;
}
Check(!trilho.Iniciar(), "prévia vazia");
Check(!trilho.Adicionar(float.NaN) && !trilho.Adicionar(float.PositiveInfinity), "duração não finita");
Check(!trilho.Remover(), "remoção vazia");
Check(trilho.Adicionar(.2f) && !trilho.Iniciar(), "prévia com uma marca");
Check(trilho.Adicionar(2f) && trilho.Adicionar(40f), "armazenar três marcas");
Check(trilho.Iniciar() && trilho.Trecho == 0, "inicia da primeira marca");
Check(!trilho.Iniciar() && !trilho.Adicionar(1f) && !trilho.Remover(), "trilho mutável durante reprodução");
Check(!trilho.Avancar(float.NaN) && !trilho.Avancar(-1f) && trilho.Progresso == 0f, "passos inválidos");
for (int i = 0; i < 5; ++i) trilho.Avancar(.1f);
Check(Math.Abs(trilho.Progresso - .5f) < .0001f, "ease aos 50%");
for (int i = 0; i < 5; ++i) Check(!trilho.Avancar(88f), "limite de delta e preservação de trechos");
Check(trilho.Trecho == 1 && trilho.Progresso < .0001f, "duração mínima de 1s");
for (int i = 0; i < 20 && trilho.Rodando; ++i) trilho.Avancar(.05f);
Check(trilho.Trecho == 1 && Math.Abs(trilho.Progresso - .5f) < .0001f, "tempo de cada trecho é independente");
bool fim = false;
for (int i = 0; i < 60 && trilho.Rodando; ++i) fim |= trilho.Avancar(.05f);
Check(!trilho.Rodando && fim && trilho.Trecho == 2, "entrega da marca final uma vez");
Check(!trilho.Avancar(.1f), "fim não repete");
Check(trilho.Iniciar(), "reprodução repetível");
trilho.Pausar();
Check(!trilho.Rodando && trilho.Remover(), "pausa e edição");
for (int i = 2; i < CostaDiretor23.Limite; ++i) Check(trilho.Adicionar(1), "aceita até 8 marcas");
Check(!trilho.Adicionar(1), "limite máximo");
trilho.Limpar();
Check(trilho.Total == 0 && !trilho.Iniciar(), "limpeza de sessão");
Console.WriteLine($"DIRETOR23_OK: {feitos} verificações do relógio e limites.");
