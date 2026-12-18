using CostaLivre;
using T = CostaLivre.CostaTutorialDaBalsa;
using F = CostaLivre.CostaTutorialDaBalsa.Fase;

int checks = 0;
void Check(bool ok, string c)
{
    if (!ok) throw new InvalidOperationException(c);
    checks++;
}

foreach (int fps in new[] { 10, 15, 30, 60, 90, 120, 144 })
{
    float dt = 1f/fps;
    foreach (bool atrasado in new[] { false, true })
    foreach (bool desvio in new[] { false, true })
    foreach (bool saiDoCarro in new[] { false, true })
    {
        var t = new T();
        t.Avancar(float.NaN, -42, 257, 2, 0, false, true, false);
        Check(t.Etapa == F.Caminhar && t.Tempo == 0, "entrada inválida não avança");
        for (int f = 0; f < fps; f++)
            t.Avancar(dt, -42 + f * dt, 258, dt * 2f, 0, false, false, false);
        Check(t.Etapa == F.Entrar, "caminhou antes de dirigir");
        t.Avancar(dt, -38, 262, 0, 0, false, true, false);
        Check(t.Etapa == F.Entrar, "chegar perto não entra no carro sozinho");
        t.Avancar(dt, -38, 262, 0, 0, true, true, false);
        Check(t.Etapa == F.Dirigir && t.Marco == 0, "embarque real");
        if (atrasado) for (int i = 0; i < 305 * fps; i++) t.Avancar(dt, -38, 262, 0, 0, true, true, false);
        Check(t.Atrasado == atrasado && t.Etapa == F.Dirigir, "perder a balsa não falha");
        if (desvio)
        {
            t.Avancar(dt, 18, 277, 0, 6, true, false, false);
            Check(t.Marco == 0, "atalho longe da rua não conclui");
            t.Avancar(dt, 18, 268, 0, 7, true, false, false);
        }
        else
        {
            t.Avancar(dt, -13, 262, 0, 6, true, false, false);
            Check(t.Marco == 1, "primeiro marco");
            t.Avancar(dt, 12, 262, 0, 7, true, false, false);
        }
        Check(t.Etapa == F.Parar && t.Marco == 2, "a próxima esquina é válida");
        t.Avancar(dt, 35, 262, 0, 6, true, false, false);
        Check(t.Etapa == F.Parar, "não completa em velocidade");
        t.Avancar(dt, 35, 262, 0, 0, true, false, false);
        Check(t.Etapa == F.Encontrar, "estacionamento alcançado");
        if (saiDoCarro) t.Avancar(dt, 36, 258, 0, 0, false, false, false);
        t.Avancar(dt, 36, 258, 0, 0, !saiDoCarro, false, true);
        Check(t.Etapa == F.Concluido, "fala confirma em carro parado ou a pé");
    }
}
// A marca no asfalto e o alcance de conversa não são concêntricos.
// Em x=27,z=262, por exemplo, antes aparecia "Chame" mas Usar saía do carro.
var entrada = new T();
entrada.Avancar(.05f, -38, 262, 1, 0, true, true, false);
entrada.Avancar(.05f, 12, 262, 0, 5, true, true, false);
for (int x = 20; x <= 50; x++)
for (int z = 250; z <= 274; z++)
{
    var t = entrada;
    t.Avancar(.05f, x, z, 0, 0, true, true, false);
    float dx = x - 38.4f, dz = z - 257.75f;
    bool perto = dx*dx + dz*dz <= 81f && Math.Abs(x - 35) < 9 && Math.Abs(z - 262) < 8;
    Check((t.Etapa == F.Encontrar) == perto && t.PodeChamar(x, z, 0, true) == perto, "aviso e botão no mesmo raio");
    var movendo = t;
    movendo.Avancar(.05f, x, z, 0, -1.5f, true, true, true);
    Check(movendo.Etapa == F.Parar && !movendo.PodeChamar(x, z, -1.5f, true), "acelerar de ré retira o aviso");
    t.Avancar(.05f, x, z, 0, 0, true, true, true);
    Check((t.Etapa == F.Concluido) == perto, "apenas um aviso válido conclui a conversa");
}
entrada.Avancar(.05f, 35, 262, 0, 0, true, true, false);
entrada.Avancar(.05f, 35, 262, 0, 0, false, true, true);
Check(entrada.Etapa == F.Encontrar && !entrada.PodeChamar(35, 262, 0, false), "fora do raio a pé");
Check(entrada.PodeChamar(36, 258, 0, false), "ao lado da Duda a pé");
entrada.Avancar(.05f, 36, 258, 0, 0, false, false, true);
Check(entrada.Etapa == F.Concluido, "aproximação a pé continua válida");
// Aproximar a pé antes do estacionamento não aceita a fala nem
// confunde ter passado pela esquina com ter aprendido a parar na marca.
T ComecouAPilotar()
{
    var t = new T();
    t.Avancar(.05f, -38, 262, 0, 0, true, false, false);
    Check(t.Etapa == F.Dirigir, "embarque já confirmado não depende de distância a pé");
    t.Avancar(.05f, 12, 262, 0, 5, true, false, false);
    Check(t.Etapa == F.Parar, "chegou à etapa de frear");
    return t;
}
var abandonou = ComecouAPilotar();
abandonou.Avancar(.05f, 36, 258, 0, 0, false, false, true);
Check(abandonou.Etapa == F.Entrar && !abandonou.PodeChamar(36, 258, 0, false), "sair antes da parada não completa no susto");
abandonou.Avancar(.05f, 35, 262, 0, 0, true, false, false);
Check(abandonou.Etapa == F.Encontrar, "reembarcar e parar resolve");
var aceleraAntesDeDescer = abandonou;
aceleraAntesDeDescer.AmostrarEstacionamento(35, 262, 2);
aceleraAntesDeDescer.Avancar(.05f, 36, 258, 0, 0, false, false, true);
Check(aceleraAntesDeDescer.Etapa == F.Entrar, "descer após voltar a acelerar invalida a parada antiga");
var desceNoMesmoQuadro = ComecouAPilotar();
desceNoMesmoQuadro.AmostrarEstacionamento(35, 262, 0);
desceNoMesmoQuadro.Avancar(.05f, 36, 258, 0, 0, false, false, true);
Check(desceNoMesmoQuadro.Etapa == F.Concluido, "F no instante em que para aceita contato depois a pé");
float tempoDaPane = abandonou.Tempo;
abandonou.ReposicaoDoCarro();
Check(abandonou.Marco == 0 && abandonou.Etapa == F.Entrar && abandonou.Tempo == tempoDaPane &&
    !abandonou.PodeChamar(36, 258, 0, false), "pane volta ao começo da rota sem apagar o relógio");
abandonou.Avancar(.05f, -38, 262, 0, 0, true, true, false);
Check(abandonou.Etapa == F.Dirigir && abandonou.ProximoX == -15, "novo embarque aponta ao primeiro marco");

Console.WriteLine($"{checks} verificações da Última Balsa (sete taxas de quadro).");
