using CostaLivre;

static void Assert(bool cond, string msg)
{
    if (!cond) throw new Exception("FAIL: " + msg);
}

// 1. Movimentação Tática (Prone + Ombro) & Bypass de Luxo
var postura = new CostaPosturaTatica();
postura.Atualizar(0.5f, true);
Assert(postura.Estado == EstadoPosturaTatica.EmPe && postura.AlturaAtual > 1.7f, "postura inicial EmPe");
postura.AlternarDeitado();
postura.Atualizar(1f, true);
Assert(postura.Estado == EstadoPosturaTatica.DeitadoProne && postura.AlturaAtual < 0.7f, "deitado prone baixa altura");
Assert(postura.EstabilidadeMira > 1.4f && postura.MultiplicadorVelocidade < 0.4f, "prone reduz velocidade e melhora mira");
postura.AlternarOmbro();
postura.Atualizar(1f, true);
Assert(postura.LadoOmbro < 0f, "troca de ombro para esquerdo");
postura.Definir(EstadoPosturaTatica.Agachado, emCorridaOuQueda: true);
Assert(postura.Estado == EstadoPosturaTatica.EmPe, "corrida/queda levanta postura");

var bypass = new CostaBypassVeicular();
Assert(bypass.Iniciar(1, false) == CostaBypassVeicular.Resultado.AbertoSilencioso, "carro popular abre direto");
Assert(bypass.Iniciar(2, true) == CostaBypassVeicular.Resultado.EmProgresso, "carro de luxo exige bypass");
Assert(bypass.Avancar(0.15f, true, false, out bool alarme) == CostaBypassVeicular.Resultado.EmProgresso && !alarme, "bypass parcial sem alarme");
var resBypass = CostaBypassVeicular.Resultado.EmProgresso;
for (int i = 0; i < 12 && resBypass == CostaBypassVeicular.Resultado.EmProgresso; i++)
    resBypass = bypass.Avancar(0.15f, true, false, out alarme);
Assert(resBypass == CostaBypassVeicular.Resultado.AbertoSilencioso && !alarme, "bypass completo silencioso");
bypass.Iniciar(3, true);
Assert(bypass.Avancar(0.1f, true, true, out alarme) == CostaBypassVeicular.Resultado.QuebrouVidro && alarme, "quebrar vidro dispara alarme");

// 2. Parceiro IA Ativo (Lúcia & Jason)
var parceiro = new CostaParceiroIa();
Assert(parceiro.Chamar(1, 10f, 20f) && parceiro.Ativo, "parceiro ativa em solo");
Assert(parceiro.AlternarOrdem(15f, 25f) == OrdemParceiroIa.CobrirPosicao, "alterna para CobrirPosicao");
parceiro.AtualizarVeiculo(true, true, false);
Assert(parceiro.NoPassageiro && !parceiro.EmDriveBy, "em cobertura nao atira da janela");
parceiro.DefinirOrdem(OrdemParceiroIa.AtacarRender, 0f, 0f);
parceiro.AtualizarVeiculo(true, true, false);
Assert(parceiro.EmDriveBy, "em AtacarRender faz drive-by");
Assert(!parceiro.SincronizarSessao(2) && !parceiro.Ativo, "2o jogador humano desativa parceiro IA");
Assert(!parceiro.Chamar(2, 0f, 0f), "nao chama parceiro IA em coop");

// 4. Memória Policial de Veículo & Disfarce
var id = new CostaIdentidadeProcurada();
id.RegistrarCrime(modeloCarro: 7, corCarro: 3, placaId: 99, roupaId: 2, comMascara: true);
Assert(id.Avaliar(true, 7, 3, 99, 2, true, out float f1) == StatusIdentidadePolicial.CarroProcurado && MathF.Abs(f1 - 1f) < 0.001f, "mesmo carro 100%");
Assert(id.Avaliar(true, 7, 5, 99, 2, true, out float f2) == StatusIdentidadePolicial.Disfarcado && f2 <= 0.401f, "repintar carro reduz 60%");
Assert(id.Avaliar(false, 0, 0, 0, 2, false, out float f3) == StatusIdentidadePolicial.Disfarcado && f3 <= 0.401f, "tirar mascara disfarca a pe");
Assert(id.Avaliar(false, 0, 0, 0, 2, true, out float f4) == StatusIdentidadePolicial.SuspeitoAPe && MathF.Abs(f4 - 1f) < 0.001f, "mesma roupa+mascara suspeito");

// 5. Polícia Tática (Megafone, Rendição, Cerco, Open Carry)
var pol = new CostaPoliciaTatica();
pol.Atualizar(0.2f, 1, true, false, false);
Assert(pol.MegafoneAtivo, "megafone ativa em 1 estrela");
Assert(!pol.TentarRender(1, 100, out _, out _), "nao rende sem saldo para fianca");
Assert(pol.TentarRender(1, 500, out int fianca, out bool mantemArmas) && fianca == 250 && mantemArmas, "rendicao cobra fianca e mantem armas legais");
pol.Atualizar(0.2f, 2, true, true, true);
Assert(pol.CercoAtivo && pol.NegociacaoRefem, "cerco e negociacao com refem em loja");
for (int i = 0; i < 10; i++)
    Assert(!pol.AvaliarOpenCarry(0.2f, true, false, true, false), "open carry nao alerta antes de 3.5s");
bool alertou = false;
for (int i = 0; i < 10 && !alertou; i++)
    alertou = pol.AvaliarOpenCarry(0.2f, true, false, true, false);
Assert(alertou, "open carry alerta apos 3.5s");
Assert(pol.AvaliarOpenCarry(0.01f, true, true, true, false), "apontar alerta imediato");
Assert(!pol.AvaliarOpenCarry(float.NaN, true, false, true, false), "NaN seguro no open carry");

Console.WriteLine("Gta6AaaaSmokeTests Lote 1: PASS");
