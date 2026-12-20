using System;
using CostaLivre;
using UnityEngine;

int checks = 0;
void Exige(bool condicao, string msg)
{
    checks++;
    if (!condicao) throw new InvalidOperationException(msg);
}
Vector3 Soma(Vector3 p, float x, float y, float z) => new Vector3(p.x + x, p.y + y, p.z + z);

int etapas = 0, barcos = 0, carros = 0;
for (int i = 0; i < CostaMareAltaMissoes.Count; i++)
{
    var missao = CostaMareAltaMissoes.Get(i);
    for (int j = 0; j < missao.Count; j++)
    {
        etapas++;
        var e = missao.Get(j);
        var p = CostaMareAltaMundo.Alvo(e, 0);
        var n = CostaMareAltaMundo.Alvo(e, 1);
        bool road = e.Modo == CostaMareAltaModo.Road, boat = e.Modo == CostaMareAltaModo.Boat;
        bool pe = !road && !boat;
        barcos += boat ? 1 : 0;
        carros += road ? 1 : 0;
        var piloto = CostaMareAltaMundo.Amostrar(e, p, true, pe, road, p, 0, boat, p, 0);
        Exige(piloto.Presente && piloto.PilotoNoAlvo, missao.Id + ": condição de piloto por movimento");
        var navegante = CostaMareAltaMundo.Amostrar(e, n, true, true, false, default, 0, false, default, 0);
        Exige(navegante.NavegadorNoAlvo, missao.Id + ": posto de rádio a pé");
        Exige(!CostaMareAltaMundo.Amostrar(e, Soma(n, 0, 5, 0), true, true,
            false, default, 0, false, default, 0).NavegadorNoAlvo, "Rádio não atravessa andares");
        Exige(!CostaMareAltaMundo.Amostrar(e, n, true, false,
            true, n, 0, false, default, 0).NavegadorNoAlvo, "Rádio não opera do carro");
        Exige(!CostaMareAltaMundo.Amostrar(e, p, false, pe, road, p, 0, boat, p, 0).Presente,
            "Controle ausente não conta como presença");
        Exige(!CostaMareAltaMundo.Amostrar(e, p, true, pe, road, Soma(p, 0, 4, 0), 0,
            boat, Soma(p, 0, 4, 0), 0).PilotoNoAlvo || pe, "Veículo acima do piso não chega");
        Exige(!CostaMareAltaMundo.Amostrar(e, Soma(p, e.Raio + .1f, 0, 0), true, pe, road,
            Soma(p, e.Raio + .1f, 0, 0), 0, boat, Soma(p, e.Raio + .1f, 0, 0), 0).PilotoNoAlvo,
            "Raio do objetivo respeitado");
        if (road || boat)
        {
            Exige(!CostaMareAltaMundo.Amostrar(e, p, true, true, false, p, 0, false, p, 0).PilotoNoAlvo,
                "Entrada física exige o veículo correto");
            if (!float.IsPositiveInfinity(e.VelocidadeMaxima))
                foreach (int sentido in new[] { -1, 1 })
                    Exige(!CostaMareAltaMundo.Amostrar(e, p, true, false, road, p,
                        sentido * (e.VelocidadeMaxima + .1f), boat, p, sentido * (e.VelocidadeMaxima + .1f)).PilotoNoAlvo,
                        "Acima da velocidade segura, inclusive ré");
        }
    }
}
Exige(etapas >= 25 && barcos > 4 && carros > 1, "Conteúdo cobre modos de fato");

var campanha = new CostaMareAlta(4, false);
var sala = new CostaMareAltaFonte(campanha);
Exige(!sala.Inscrever(null) && sala.Jogador(null) == -1, "Visitante não recebe vaga");
Exige(sala.Inscrever("primeiro") && !sala.Inscrever("primeiro") && sala.Inscrever("segundo") &&
    !sala.Inscrever("terceiro"), "Vagas exigem duas identidades distintas");
Exige(sala.Jogador("primeiro") == 0 && sala.Jogador("segundo") == 1 &&
    sala.Jogador("terceiro") == -1, "Papel é amarrado à identidade da sala");
var v1 = CostaMareAltaVista.Ler(campanha, sala.Jogador("primeiro"), null);
var v2 = CostaMareAltaVista.Ler(campanha, sala.Jogador("segundo"), null);
Exige(CostaMareAltaVista.Valida(v1) && CostaMareAltaVista.Valida(v2) && v1.jogador == 0 && v2.jogador == 1 &&
    CostaMareAltaVista.Ler(campanha, sala.Jogador("terceiro"), null) == null, "Vistas somente dos inscritos");
Exige(object.ReferenceEquals(v1, CostaMareAltaVista.Ler(campanha, 0, v1)),
    "Sem alocar vista a cada pacote");
Exige(!CostaMareAltaVista.Valida(new CostaMareAltaVista()) &&
    !CostaMareAltaVista.Valida(null), "Objeto vazio não passa como snapshot");
v1.etapa = int.MaxValue;
Exige(!CostaMareAltaVista.Valida(v1), "Índice fora do catálogo não é lido no HUD");
v1 = CostaMareAltaVista.Ler(campanha, 0, v1);
v1.jogador = -1;
Exige(!CostaMareAltaVista.Valida(v1), "Papel inválido descartado");
v1 = CostaMareAltaVista.Ler(campanha, 0, v1);
v1.sinalAguarde = 3;
Exige(!CostaMareAltaVista.Valida(v1), "Espera de rádio fora da faixa");
for (int pedido = -10; pedido <= 20; pedido++)
    Exige(CostaMareAltaFonte.AcaoValida(pedido) ==
        (pedido >= (int)CostaMareAltaAcao.LerSinal0 && pedido <= (int)CostaMareAltaAcao.Sair), "enum limitado");

var pePiloto = new CostaMareAltaAmostra(true, true, false);
var peNavegante = new CostaMareAltaAmostra(true, false, true);
campanha.Avancar(0f, pePiloto, peNavegante);
int antesDaQueda = campanha.Revisao;
Exige(campanha.Agir(0, antesDaQueda, CostaMareAltaAcao.Operar, pePiloto), "Operador pode trabalhar no seu posto");
campanha.Avancar(.25f, pePiloto, default);
var durante = CostaMareAltaVista.Ler(campanha, 0, v1);
Exige(durante.ausente && !durante.piloto && durante.revisao != antesDaQueda,
    "Queda pausa e descarta confirmação parcial");
campanha.Avancar(.25f, pePiloto, peNavegante);
var retomada = CostaMareAltaVista.Ler(campanha, sala.Jogador("segundo"), v2);
Exige(!retomada.ausente && retomada.missao == durante.missao && retomada.etapa == durante.etapa && retomada.jogador == 1,
    "Volta com mesma identidade restaura o checkpoint e o papel");
Exige(!campanha.Agir(0, antesDaQueda, CostaMareAltaAcao.Operar, pePiloto), "Revisão anterior à queda não avança");
Exige(campanha.Agir(0, campanha.Revisao, CostaMareAltaAcao.Sair, pePiloto) &&
    CostaMareAltaVista.Ler(campanha, 0, v1) == null, "Encerrada não deixa HUD preso");
Console.WriteLine($"{checks} verificações por {etapas} etapas ({barcos} de lancha e {carros} de carro), geometria e projeção/reconexão");
