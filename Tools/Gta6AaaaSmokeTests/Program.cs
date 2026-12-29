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
Assert(bypass.Iniciar(1, false, carroDoJogador: true) == CostaBypassVeicular.Resultado.AbertoSilencioso, "carro proprio abre direto");
Assert(bypass.Iniciar(11, false, carroDoJogador: false) == CostaBypassVeicular.Resultado.EmProgresso, "popular de terceiros exige bypass 0.8s");
var resPop = CostaBypassVeicular.Resultado.EmProgresso;
for (int i = 0; i < 6 && resPop == CostaBypassVeicular.Resultado.EmProgresso; i++)
    resPop = bypass.Avancar(0.16f, true, false, out _);
Assert(resPop == CostaBypassVeicular.Resultado.AbertoSilencioso, "popular de terceiros destrava em ~0.8s");
Assert(bypass.Iniciar(2, true, carroDoJogador: false) == CostaBypassVeicular.Resultado.EmProgresso, "carro de luxo exige bypass 1.6s");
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

// 6. Bolsa Tática Estética (zero penalidade, zero perda ao cair)
var bolsa = new CostaBolsaTatica();
Assert(CostaBolsaTatica.MultiplicadorVelocidade == 1f && !CostaBolsaTatica.PerdeSaqueAoCair, "bolsa sem penalidade nem perda");
bolsa.RegistrarSaque(0.45f);
Assert(bolsa.Visivel && bolsa.GuardarNoPortaMalas() && bolsa.Portador == PortadorBolsa.PortaMalas, "guarda bolsa no porta-malas");
Assert(bolsa.RetirarDoPortaMalas() && bolsa.PassarAoParceiro() && bolsa.Portador == PortadorBolsa.Parceiro, "passa bolsa ao parceiro");
Assert(bolsa.RecuperarDoParceiro() && bolsa.Portador == PortadorBolsa.Jogador, "recupera bolsa do parceiro");

// 7. Interação Social com Qualquer NPC
Assert(CostaInteracaoSocialNpc.Resolver(IntencaoSocialNpc.Acalmar, 1, true, 10) == ReacaoSocialNpc.TestemunhaAcalmada, "acalma testemunha");
Assert(CostaInteracaoSocialNpc.Resolver(IntencaoSocialNpc.Cumprimentar, 0, false, 50) == ReacaoSocialNpc.DicaCidade, "cumprimentar pode render dica");
var rProv = CostaInteracaoSocialNpc.Resolver(IntencaoSocialNpc.Provocar, 2, false, 10);
Assert(rProv == ReacaoSocialNpc.Briga || rProv == ReacaoSocialNpc.Fuga, "provocar gera briga ou fuga");

// 8. Ação Veicular Extrema (360°, salto entre veículos, comboio)
var acaoV = new CostaAcaoVeicularExtrema();
acaoV.AtualizarInclinacao(true, 450f);
Assert(acaoV.InclinadoJanela && MathF.Abs(acaoV.AnguloTiro360 - 90f) < 0.001f, "tiro 360 normalizado");
Assert(CostaAcaoVeicularExtrema.PodeSaltarEntreVeiculos(3.0f, 5.0f, true), "salto seguro permitido");
Assert(!CostaAcaoVeicularExtrema.PodeSaltarEntreVeiculos(6.0f, 5.0f, true), "salto longo bloqueado");
Assert(!CostaAcaoVeicularExtrema.PodeSaltarEntreVeiculos(2.0f, 2.0f, true, anfitriaoAprovou: false), "host bloqueia salto invalido");
bool comboioFim = false;
for (int i = 0; i < 20 && !comboioFim; i++)
    acaoV.AvancarAssaltoComboio(0.25f, true, out comboioFim);
Assert(comboioFim, "assalto ao comboio conclui");

// 9. Vida Noturna & Encontros Virais
var noite = new CostaNoiteViral();
noite.AtualizarBoate(22f, false, 5f);
Assert(noite.VipAtivo && noite.GraveExternoAbafado > 0.3f, "boate viva com grave abafado fora");
noite.AtualizarBoate(22f, true, 0f);
Assert(noite.GraveExternoAbafado == 0f, "dentro da boate sem abafamento externo");
Assert(noite.SortearEvento(23f, 0, out string tag) == EventoNoiteViral.ParedaoPraia && tag == "#ParedaoSantaLuz", "evento noturno paredao");

// 10. Cultura de Rua de Costa Livre
var cultura = new CostaCulturaDeRua();
Assert(cultura.AvaliarTuning(2, 3, 4, 5, 3) > 200, "avaliacao de tuning");
cultura.AtualizarOrla(21f, true);
Assert(cultura.ComboioMotosAtivo, "comboio de motos ativo a noite na orla");
Assert(cultura.RegistrarDriftEspontaneo(1500) && !cultura.RegistrarDriftEspontaneo(1000), "recorde de drift");

Console.WriteLine("Gta6AaaaSmokeTests Lote 2: PASS");

// 11. Animação Procedural & IK Vivo
var ikNpc = new CostaIkProcedural();
ikNpc.Atualizar(false, 0.3f, -0.2f, 1f, 90f, 30f, 10f, 0.5f);
Assert(ikNpc.DeslocamentoPeEsq == 0f && ikNpc.AnguloMaosVolante == 0f && MathF.Abs(ikNpc.OlharYawGraus) > 10f, "NPC recebe apenas olhar da cabeca");
var ikHero = new CostaIkProcedural();
ikHero.Atualizar(true, 0.2f, -0.1f, 0.5f, 45f, 20f, 5f, 0.5f);
Assert(MathF.Abs(ikHero.DeslocamentoPeEsq) > 0.05f && MathF.Abs(ikHero.AnguloMaosVolante) > 10f, "protagonista recebe IK completo");

// 12. Desgaste & Sujeira Progressiva de Veículos
var desg = new CostaDesgasteVeicular();
desg.AcumularPiso(TipoSujeiraPiso.Lama, 18f, 0.2f);
Assert(desg.Sujeira > 0f && desg.TipoSujeira == TipoSujeiraPiso.Lama, "acumula lama");
desg.Lavar(2f, 0.2f, imediato: true);
Assert(desg.Sujeira == 0f && desg.TipoSujeira == TipoSujeiraPiso.Limpo, "lavagem limpa sujeira");
desg.AtualizarEstrutura(0.10f, 20f, true, 0.1f);
Assert(desg.Fumaca == EstagioFumaca.Fogo && desg.TaxaFaiscaAro > 0.5f && desg.PecaDesprendida, "fogo, faisca e peca solta");

// 13. Micro-Física & Detritos Persistentes
var mfPc = new CostaMicroFisicaMundo(false);
var mfAnd = new CostaMicroFisicaMundo(true);
Assert(mfPc.Capacidade == 64 && mfAnd.Capacidade == 16 && !mfAnd.FolhasNoVacuoAtivas, "pools adaptativos PC/Android");
mfPc.RegistrarCaco(5f, 5f);
Assert(mfPc.RangidoAoPassar(5.4f, 5.2f) && !mfPc.RangidoAoPassar(20f, 20f), "rangido de cacos por distancia");
Assert(CostaMicroFisicaMundo.EspirroPoca(22f, 1f) == 1f, "espirro proporcional em poca");
mfPc.MolharCorpo(2f);
Assert(mfPc.AvancarGotejamento(0.1f), "gotejamento ativo");

// 14. Áudio AAAA
Assert(CostaAudioEspacialAaaa.PerfilReverb(PerfilReverbUrbano.Tunel).MisturaReverb > CostaAudioEspacialAaaa.PerfilReverb(PerfilReverbUrbano.SantaLuzPraia).MisturaReverb, "tunel mais reverberante que praia");
Assert(CostaAudioEspacialAaaa.Doppler(30f) > 1f && CostaAudioEspacialAaaa.Doppler(-30f) < 1f, "doppler correto");
Assert(CostaAudioEspacialAaaa.VazamentoRadioExterno(false, true, 4f) > CostaAudioEspacialAaaa.VazamentoRadioExterno(false, false, 4f), "porta aberta vaza mais radio");
float proxEstalo = 0f;
Assert(CostaAudioEspacialAaaa.EstaloTermicoMotor(0.8f, ref proxEstalo, 1f), "estalo termico do motor");

// 15. Transições Zero-Corte & Câmera Cinematográfica
var camA = new CostaCameraCinematicaAaaa();
camA.AlternarModoCinema(false);
Assert(camA.ModoCinemaAtivo && camA.ProcessarInputCamera(true) && !camA.ModoCinemaAtivo, "camera cinema cede controle ao input");
camA.AlternarModoCinema(true);
Assert(!camA.ModoCinemaAtivo, "reduzir movimento bloqueia camera cinema");

Console.WriteLine("Gta6AaaaSmokeTests Lote 3: PASS");

// 16. Direção de Arte URP Tropical & Eye Adaptation (Solar Ultra-Vibrante)
var pDia = CostaArteUrpTropical.Para(12f, 0f, 4);
var pDourada = CostaArteUrpTropical.Para(17.5f, 0f, 4);
var pNoite = CostaArteUrpTropical.Para(22f, 0.9f, 2);
var pNan = CostaArteUrpTropical.Para(float.NaN, float.NaN, 0);
Assert(pDia.Saturacao >= 20f && pDia.Contraste >= 10f, "dia solar ultra-vibrante");
Assert(pDourada.Temperatura > pDia.Temperatura && pDourada.Bloom > pDia.Bloom, "hora dourada mais quente e brilhante");
Assert(pNoite.ReflexoMolhado > pDia.ReflexoMolhado && pNoite.Bloom > pDia.Bloom, "noite chuvosa eleva reflexo molhado e bloom");
Assert(float.IsFinite(pNan.Temperatura + pNan.Saturacao + pNan.Contraste + pNan.Bloom + pNan.ReflexoMolhado), "paleta NaN-safe");
float ev = CostaArteUrpTropical.AdaptacaoOcular(0f, true, 0.2f);
Assert(ev > 0f && ev < 0.35f, "eye adaptation suave entrando em tunel");

// 17. Combate & Balística Tátil
var cabeca = CostaBalisticaTatil.AvaliarAcerto(ZonaAcerto.Cabeca, true);
var colete = CostaBalisticaTatil.AvaliarAcerto(ZonaAcerto.Tronco, true);
var perna = CostaBalisticaTatil.AvaliarAcerto(ZonaAcerto.Perna, false);
Assert(cabeca.Reacao == ReacaoAcerto.Fatal && cabeca.MultiplicadorDano > 2f, "tiro na cabeca fatal");
Assert(colete.Reacao == ReacaoAcerto.RecuoColete && colete.MultiplicadorDano < 1f, "colete absorve impacto");
Assert(perna.Reacao == ReacaoAcerto.Mancar, "tiro na perna faz mancar");
Assert(CostaBalisticaTatil.RespostaMaterial(MaterialImpacto.MetalRicochete).Ricochete, "metal gera ricochete");
Assert(CostaBalisticaTatil.MultiplicadorRecarga(1) < CostaBalisticaTatil.MultiplicadorRecarga(0), "recarga tatica mais rapida");

// 18. HUD Dinâmico + Minimapa 3D (Zero Smartphone)
Assert(!CostaHudDinamico.SmartphoneAtivo, "smartphone removido completamente");
var hud = new CostaHudDinamico();
hud.Atualizar(false, 0.25f);
Assert(hud.MinimapaVisivel && hud.OpacidadeBarras == 1f, "minimapa sempre visivel e barras iniciam cheias");
for (int i = 0; i < 25; i++) hud.Atualizar(false, 0.25f);
Assert(hud.OpacidadeBarras < 0.05f && hud.MinimapaVisivel, "barras recolhem apos 5s mantendo minimapa");
hud.SempreVisivel = true;
hud.Atualizar(false, 0.25f);
Assert(hud.OpacidadeBarras == 1f, "toggle SempreVisivel mantem barras");
Assert(CostaHudDinamico.InclinacaoMinimapa3D(30f) > 25f && CostaHudDinamico.IndicadorAltura(4f) == 1 && CostaHudDinamico.IndicadorAltura(-4f) == -1, "minimapa 3D e seta de altura");

// 19. Memória & Consequências na Cidade
var mem = new CostaMemoriaCidade();
mem.RegistrarCrime(3, "Costa Rosa", "cupê vermelho", 100f, lojaAssaltada: true);
Assert(mem.LojaEstaInterditada(3, 200f), "loja interditada dentro do ciclo");
Assert(mem.UltimaManchete(200f, true).Contains("Costa Rosa"), "manchete cita bairro");
Assert(!mem.LojaEstaInterditada(3, 1300f) && mem.ReabertaComSegurancaExtra(3, 1300f), "loja reabre com seguranca extra apos 1 ciclo");

// 20. Haptics Ricos & Benchmark Visual
Assert(CostaHapticsRicos.Perfil(PerfilHapticoAaaa.CalibrePesado, false).Duracao == 0f, "respeita vibracao desligada");
Assert(CostaHapticsRicos.Perfil(PerfilHapticoAaaa.CalibrePesado, true).BaixaFreq > CostaHapticsRicos.Perfil(PerfilHapticoAaaa.CacoVidro, true).BaixaFreq, "calibre pesado mais grave que caco");
var bench = new CostaBenchmarkVisual();
bench.Iniciar();
int etapas = 0;
while (bench.AvancarEtapa(out _)) etapas++;
Assert(etapas == CostaBenchmarkVisual.TotalEtapas - 1 && !bench.Ativo, "benchmark percorre etapas e finaliza");

Console.WriteLine("Gta6AaaaSmokeTests Lote 4: PASS");

// 21. Integrações conectadas no gameplay (verificações dos contratos puros)
// Bypass: carro próprio imediato; popular ~0.8s; luxo ~1.6s; cancelamento ao afastar
var bInt = new CostaBypassVeicular();
Assert(bInt.Iniciar(0, false, carroDoJogador: true) == CostaBypassVeicular.Resultado.AbertoSilencioso && !bInt.Ativo, "bypass ignorado em carro proprio");
Assert(bInt.Iniciar(12, false, carroDoJogador: false) == CostaBypassVeicular.Resultado.EmProgresso && bInt.DuracaoAtual == CostaBypassVeicular.DuracaoPopular, "bypass popular 0.8s");
bInt.Cancelar();
Assert(!bInt.Ativo && bInt.Razao == 0f, "bypass cancela limpo ao afastar");
Assert(bInt.Iniciar(4, true, carroDoJogador: false) == CostaBypassVeicular.Resultado.EmProgresso && bInt.DuracaoAtual == CostaBypassVeicular.DuracaoLuxo, "bypass luxo 1.6s");
Assert(bInt.Avancar(0.1f, true, true, out bool alarmeInt) == CostaBypassVeicular.Resultado.QuebrouVidro && alarmeInt, "bypass quebra vidro dispara alarme");

// Prone: altura segura (2*0.26+0.02=0.54 <= 0.56), velocidade e estabilidade
Assert(CostaPosturaTatica.AlturaDeitado >= 0.54f && CostaPosturaTatica.VelocidadeRastejo > 0f && CostaPosturaTatica.VelocidadeRastejo < 0.4f, "prone capsula e velocidade");
var pInt = new CostaPosturaTatica();
pInt.Definir(EstadoPosturaTatica.DeitadoProne);
pInt.Atualizar(1f, true);
Assert(MathF.Abs(pInt.AlturaAtual - CostaPosturaTatica.AlturaDeitado) < 0.001f && MathF.Abs(pInt.EstabilidadeMira - 1.45f) < 0.001f, "prone estabilidade 1.45x");

// Recarga tática e balística por zona
Assert(MathF.Abs(CostaBalisticaTatil.MultiplicadorRecarga(1) - 0.78f) < 0.1f && CostaBalisticaTatil.MultiplicadorRecarga(0) == 1f, "recarga tatica menor que seca");
Assert(CostaBalisticaTatil.AvaliarAcerto(ZonaAcerto.Cabeca, false).MultiplicadorDano > CostaBalisticaTatil.AvaliarAcerto(ZonaAcerto.Tronco, false).MultiplicadorDano, "cabeca > tronco");
Assert(CostaBalisticaTatil.AvaliarAcerto(ZonaAcerto.TroncoColete, true).Reacao == ReacaoAcerto.RecuoColete, "colete absorve");

// Pool de cacos zero-GC + wrap circular + cooldown/alcance
var cacosInt = new CostaMicroFisicaMundo(android: false);
for (int i = 0; i < 70; i++) cacosInt.RegistrarCaco(i * 10f, 0f);
Assert(cacosInt.Ativos == CostaMicroFisicaMundo.CapacidadeDesktop, "pool cacos limitado sem crescer");
Assert(cacosInt.RangidoAoPassar(690f, 0.2f) && !cacosInt.RangidoAoPassar(0f, 0f), "pool cacos sobrescreve mais antigo");

// HUD dinâmico: atividade reinicia opacidade, compra/combate seguram 1.0 e minimapa permanece sempre visivel
var hudInt = new CostaHudDinamico();
for (int i = 0; i < 30; i++) hudInt.Atualizar(false, 0.25f);
Assert(hudInt.OpacidadeBarras < 0.05f && hudInt.MinimapaVisivel, "hud dinamico recolhe fora de combate");
hudInt.Atualizar(true, 0.05f);
Assert(hudInt.OpacidadeBarras == 1f && hudInt.MinimapaVisivel, "hud dinamico reabre instantaneo em combate/compra");

// Câmera cinema + Over-the-Shoulder social
var camInt = new CostaCameraCinematicaAaaa();
camInt.AlternarModoCinema(false);
for (int i = 0; i < 10; i++) camInt.Atualizar(false, true, false, 0.1f);
Assert(camInt.ModoCinemaAtivo && camInt.PesoOverShoulder > 0.8f, "camera cinema e over-the-shoulder ativos");
Assert(camInt.ProcessarInputCamera(true) && !camInt.ModoCinemaAtivo, "analogico/mouse cede controle");

// Volumetria atmosférica (PC/Xbox alto vs reduzido/mobile)
var vol = new CostaVolumetriaAtmosferica();
vol.Atualizar(17.5f, 0f, 0.2f, altaQualidade: true);
Assert(vol.IntensidadeRaiosSol > 0f, "volumetria ativa no crepusculo em alta qualidade");
vol.Atualizar(22f, 0.6f, 0.4f, altaQualidade: true);
Assert(vol.DensidadeConesNoturnos > 0f, "cones noturnos ativos em alta qualidade");
vol.Atualizar(17.5f, 0f, 0.2f, altaQualidade: false);
Assert(vol.IntensidadeRaiosSol == 0f && vol.DensidadeConesNoturnos == 0f, "volumetria zerada em perfil reduzido/mobile");

// Estágios de fumaça e avaria visual
Assert(CostaAvariaVisual.EstagioDeFumaca(1f) == 0 && CostaAvariaVisual.EstagioDeFumaca(0.6f) == 1 &&
    CostaAvariaVisual.EstagioDeFumaca(0.4f) == 2 && CostaAvariaVisual.EstagioDeFumaca(0.2f) == 3 &&
    CostaAvariaVisual.EstagioDeFumaca(0.05f) == 4 && CostaAvariaVisual.EstagioDeFumaca(float.NaN) == 0,
    "estagios de fumaca coerentes e NaN-safe");

// Inclinação 3D do minimapa proporcional à velocidade real
Assert(CostaRadar.Inclinacao3D(0f) == 0f && CostaRadar.Inclinacao3D(30f) > CostaRadar.Inclinacao3D(10f) &&
    CostaRadar.Inclinacao3D(float.NaN) == 0f, "inclinacao 3D proporcional a velocidade");

// Rolamento de queda física e amortecimento
var rec = new CostaRecuperacaoFisica();
Assert(rec.AvaliarQueda(3.5f) && rec.RolamentoAtivo && rec.FatorAmortecimentoQueda < 1f, "rolamento de queda media amortece dano");
Assert(!rec.AvaliarQueda(1.0f), "queda curta nao aciona rolamento");

// Jato de hidrante
var jato = new CostaJatoHidrante();
jato.Romper();
Assert(jato.Ativo && jato.Pressao > 0f && CostaJatoHidrante.MolhaVeiculo(2f, jato.Pressao), "jato hidrante molha veiculo proximo");
for (int i = 0; i < 100; i++) jato.Avancar(0.1f);
Assert(!jato.Ativo && jato.Pressao == 0f, "jato hidrante encerra ao fim da duracao");

Console.WriteLine("Gta6AaaaSmokeTests Integracoes: PASS");

// 21. Trilha Sonora Dinâmica, Rádio Policial Vivo (Protocolo 62) & Controle Xbox
TestarTrilhaDespachoXbox();
Console.WriteLine("Gta6AaaaSmokeTests Trilha/Despacho/Xbox: PASS");

// 22. Mundo Aberto Vivo & Contratos Emergentes (Protocolo 63)
TestarContratosEmergentes();
Console.WriteLine("Gta6AaaaSmokeTests ContratosEmergentes: PASS");

static void TestarContratosEmergentes()
{
    void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("FAIL [ContratosEmergentes]: " + msg);
    }

    // --- Caça a Recompensas ---
    var caca = new CostaCacaRecompensasCore();
    Check(caca.Iniciar(0, 10f) && caca.Ativo && caca.Estado == EstadoFugitivo.EmFuga, "inicia fugitivo");
    Check(!caca.Iniciar(1, 11f), "bloqueia segundo fugitivo simultaneo");
    caca.AtualizarEstadoCombate(true);
    Check(caca.Estado == EstadoFugitivo.EmCombate, "entra em combate");
    Check(caca.MarcarRendido() && caca.Estado == EstadoFugitivo.Rendido, "marca rendido");
    int baseF0 = caca.Ficha.RecompensaBase;
    Check(caca.Concluir(vivo: true, 20f, out int premioVivo, out int bonusVivo), "conclui captura viva");
    Check(bonusVivo == (int)MathF.Round(baseF0 * 0.20f) && premioVivo == baseF0 + bonusVivo, "vivo paga 100% + 20%");
    Check(!caca.Iniciar(1, 25f), "respeita cooldown apos captura");
    Check(caca.Iniciar(2, 35f), "inicia novo fugitivo apos cooldown");
    int baseF2 = caca.Ficha.RecompensaBase;
    Check(caca.Concluir(vivo: false, 40f, out int premioNeut, out int bonusNeut) && bonusNeut == 0 &&
        premioNeut == (int)MathF.Round(baseF2 * 0.60f), "neutralizado paga 60% sem bonus");
    Check(caca.Iniciar(3, 60f), "inicia para timeout");
    Check(!caca.Atualizar(215f, 275f, out bool expirouCaca) && expirouCaca && !caca.Ativo, "timeout encerra fugitivo");
    caca.Iniciar(4, 300f);
    caca.AtualizarPosicao(float.NaN, float.PositiveInfinity, 100f);
    Check(float.IsFinite(caca.X) && float.IsFinite(caca.Y) && caca.Z == 100f, "fugitivo NaN-safe");

    // --- Exportação Portuária ---
    var exp = new CostaExportacaoPortuariaCore();
    Check(exp.Iniciar(0, 0, 0, 10f) && exp.Ativo && exp.AlvoId == 0, "inicia exportacao 0");
    int baseExp = exp.Ficha.RecompensaBase;
    Check(exp.ConcluirEntrega(0.95f, 50f, out int pImp, out bool imp, out int bImp, out int bCombo) &&
        imp && bImp == (int)MathF.Round(baseExp * 0.25f) && bCombo == 0 && pImp == baseExp + bImp,
        "exportacao impecavel >= 90% paga +25%");
    int p50 = CostaExportacaoPortuariaCore.CalcularPremio(2000, 0.45f, 0, out bool imp50, out int b50, out _);
    Check(!imp50 && b50 == 0 && p50 > 1300 && p50 < 1400, "exportacao 45% paga proporcional");
    int p0 = CostaExportacaoPortuariaCore.CalcularPremio(2000, 0f, 0, out _, out _, out _);
    Check(p0 == 700, "exportacao destruida respeita piso 35%");
    int pComboMax = CostaExportacaoPortuariaCore.CalcularPremio(2000, 1f, 99, out bool impC, out int bImpC, out int bComboMax);
    Check(impC && bImpC == 500 && bComboMax == 1000 && pComboMax == 3500, "combo limitado em +50%");
    Check(exp.Iniciar(0, 1, 1, 70f) && exp.AlvoId == 1, "rotacao pula veiculo ja entregue");
    exp.Falhar(80f);
    Check(!exp.Ativo && exp.ComboAtual == 0, "falha zera combo");

    // --- Save retrocompatível ---
    CostaContratosSave saveLegado = null;
    CostaContratosSave.RegistrarFugitivo(ref saveLegado, true);
    CostaContratosSave.RegistrarFugitivo(ref saveLegado, false);
    for (int i = 0; i < 5; i++)
        CostaContratosSave.RegistrarExportacao(ref saveLegado, i, i == 0);
    CostaContratosSave.RegistrarEncontro(ref saveLegado);
    Check(saveLegado.fugitivosVivos == 1 && saveLegado.fugitivosNeutralizados == 1 &&
        saveLegado.carrosExportados == 5 && saveLegado.exportacoesImpecaveis == 1 &&
        saveLegado.encontrosResolvidos == 1 && saveLegado.sequenciaExportacao == 5 &&
        saveLegado.listaExportacaoMascara == 0 && saveLegado.listaExportacaoSeed == 1,
        "save legado normaliza e rotaciona lista de 5 carros");
    CostaContratosSave.ZerarSequenciaExportacao(ref saveLegado);
    Check(saveLegado.sequenciaExportacao == 0, "reset combo no save");

    // --- Encontros de Rua 2.0 ---
    var enc = new CostaEncontrosRua2Core();
    enc.Inicializar(0f);
    Check(!enc.Tick(10f, 0.1f, 0f, 0f, true, out _), "nao spawna antes de 35s");
    Check(enc.Tick(40f, 0.1f, 5f, 10f, true, out bool surgiu) && surgiu && enc.Ativo, "spawna apos 35s");
    var tipoEnc = enc.Tipo;
    Check(CostaEncontrosRua2Core.Descricao(tipoEnc, true).Length > 0 &&
        CostaEncontrosRua2Core.RotuloAjudar(tipoEnc, true).Length > 0 &&
        CostaEncontrosRua2Core.RotuloConfrontar(tipoEnc, false).Length > 0, "rotulos PT/EN encontro");
    Check(enc.Resolver(EscolhaEncontroRua2.Ajudar, 45f, out int prAj, out int respAj, out int famaAj, out int estAj) &&
        prAj > 0 && respAj == 2 && famaAj == 4 && estAj == 0 && !enc.Ativo, "escolha Ajudar sem procura");
    enc.ForcarSpawn(TipoEncontroRua2.RachaIlegal, 10f, 20f, 130f);
    Check(enc.Resolver(EscolhaEncontroRua2.SaqueOuConfronto, 135f, out int prSq, out _, out int famaSq, out int estSq) &&
        prSq > prAj && famaSq == 10 && estSq == 1, "escolha Saque/Confronto paga mais com 1 estrela");

    // --- Validação CostaMundoVivoNet ---
    var valido = new CostaMundoVivoNet
    {
        sequenciaContrato = 1,
        tipoContrato = (int)TipoContratoEmergente.ExportacaoPortuaria,
        alvoId = 2,
        regiao = 1,
        estadoFugitivo = 0,
        x = 24f,
        y = 0f,
        z = 502f,
        destinoX = CostaContratosEmergentesRegras.CaisEntregaX,
        destinoZ = CostaContratosEmergentesRegras.CaisEntregaZ,
        integridade = 0.92f,
        restante = 180f,
        recompensaBase = 3600,
        comboExportacao = 2,
        sequenciaEncontro = 1,
        tipoEncontro = (int)TipoEncontroRua2.MotoristaParado,
        encontroX = 12f,
        encontroZ = 34f,
        encontroRestante = 60f
    };
    Check(CostaContratosEmergentesRegras.ValidarQuadro(valido), "quadro valido aprovado");
    Check(!CostaContratosEmergentesRegras.ValidarQuadro(null), "rejeita null");
    var nanQ = new CostaMundoVivoNet { x = float.NaN };
    Check(!CostaContratosEmergentesRegras.ValidarQuadro(nanQ), "rejeita NaN");
    Check(!CostaContratosEmergentesRegras.ValidarQuadro(new CostaMundoVivoNet { integridade = 1.5f }), "rejeita integridade > 1");
    Check(!CostaContratosEmergentesRegras.ValidarQuadro(new CostaMundoVivoNet { tipoContrato = 99 }), "rejeita tipo invalido");
    Check(!CostaContratosEmergentesRegras.ValidarQuadro(new CostaMundoVivoNet { recompensaBase = 999999 }), "rejeita recompensa fora faixa");
    Check(!CostaContratosEmergentesRegras.ValidarQuadro(new CostaMundoVivoNet { tipoEncontro = -1 }), "rejeita encontro negativo");

    // --- Zero-GC hot-loop ---
    var cache = new CostaContratosHudCache();
    _ = cache.ObterTexto(TipoContratoEmergente.ExportacaoPortuaria, 0, EstadoFugitivo.Inativo, 0.95f, 2, true);
    long antes = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 1000; i++)
    {
        _ = cache.ObterTexto(TipoContratoEmergente.ExportacaoPortuaria, 0, EstadoFugitivo.Inativo, 0.95f, 2, true);
        _ = CostaContratosEmergentesRegras.ValidarQuadro(valido);
        _ = CostaExportacaoPortuariaCore.CalcularPremio(3000, 0.92f, 2, out _, out _, out _);
    }
    long alocado = GC.GetAllocatedBytesForCurrentThread() - antes;
    Check(alocado == 0, $"hot-loop contratos alocou {alocado} B (esperado 0 B)");
}

static void TestarTrilhaDespachoXbox()
{
    void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("FAIL [Trilha/Despacho/Xbox]: " + msg);
    }

    // --- Trilha Dinâmica ---
    var trilha = new CostaTrilhaDinamicaCore();
    trilha.Atualizar(new EntradaTrilhaDinamica(true, true, true, 0, FaseProcura.Nenhuma, false, false, false, false, false, false, 0.1f));
    for (int i = 0; i < 30; i++)
        trilha.Atualizar(new EntradaTrilhaDinamica(true, true, true, 0, FaseProcura.Nenhuma, false, false, false, false, false, false, 0.1f));
    Check(trilha.EstadoAtual == EstadoTrilhaDinamica.Stealth && trilha.PesoStealth > 0.9f && trilha.CamadaDominante == 0, "camada stealth ativa");

    // Rádio ligado no passeio cede a trilha
    for (int i = 0; i < 30; i++)
        trilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 0, FaseProcura.Nenhuma, false, false, true, true, false, false, 0.1f));
    Check(trilha.GanhoGlobalTrilha < 0.05f && MathF.Abs(trilha.FatorAbafamentoRadio - 1f) < 0.05f, "radio domina fora de perigo critico");

    // Escalar para 3★ aciona AcaoPesada, stinger EscalouPesada e abafa o rádio
    bool stingerEscalou = false;
    for (int i = 0; i < 30; i++)
    {
        trilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 3, FaseProcura.Contato, true, false, false, true, false, false, 0.1f));
        if (trilha.ConsumirStinger() == TipoStingerMusical.EscalouPesada) stingerEscalou = true;
    }
    Check(stingerEscalou && trilha.EstadoAtual == EstadoTrilhaDinamica.AcaoPesada &&
        trilha.PesoAcaoPesada > 0.9f && trilha.FatorAbafamentoRadio < 0.30f, "acao pesada domina radio e toca stinger");

    // Perseguição 1★ em contato
    trilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 1, FaseProcura.Contato, false, false, false, false, false, false, 0.1f));
    Check(trilha.EstadoAtual == EstadoTrilhaDinamica.PerseguicaoLeve, "perseguicao leve 1-2 estrelas");

    // Escapar limpo aciona EscapouLimpo
    trilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 0, FaseProcura.Nenhuma, false, false, false, false, false, false, 0.1f));
    Check(trilha.ConsumirStinger() == TipoStingerMusical.EscapouLimpo, "stinger escapou limpo");

    // MissaoConcluida manual
    trilha.DispararStinger(TipoStingerMusical.MissaoConcluida);
    Check(trilha.ConsumirStinger() == TipoStingerMusical.MissaoConcluida && trilha.ConsumirStinger() == TipoStingerMusical.Nenhum, "stinger missao concluida consumido uma vez");

    // Modo leve Android: no máximo 2 vozes ativas durante crossfade
    var androidTrilha = new CostaTrilhaDinamicaCore();
    androidTrilha.Atualizar(new EntradaTrilhaDinamica(true, true, true, 0, FaseProcura.Nenhuma, false, false, false, false, false, true, 0.1f));
    androidTrilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 1, FaseProcura.Busca, false, false, false, false, false, true, 0.1f));
    androidTrilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 3, FaseProcura.Contato, true, false, false, false, false, true, 0.1f));
    int vozesAtivas = 0;
    for (int i = 0; i < CostaTrilhaDinamicaCore.NumeroCamadas; i++)
        if (androidTrilha.PesoCamada(i) > 0f) vozesAtivas++;
    Check(vozesAtivas <= 2, "android limita a no maximo 2 vozes");

    // Alta velocidade sem rádio
    trilha.Reset();
    trilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 0, FaseProcura.Nenhuma, false, false, true, false, false, false, 0.1f));
    Check(trilha.EstadoAtual == EstadoTrilhaDinamica.AltaVelocidade, "alta velocidade sem radio");

    // NaN safety
    trilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 0, FaseProcura.Nenhuma, false, false, false, false, false, false, float.NaN));
    Check(float.IsFinite(trilha.GanhoGlobalTrilha) && float.IsFinite(trilha.FatorAbafamentoRadio), "trilha NaN-safe");

    // --- Despacho Policial ---
    var dp = new CostaDespachoPolicial();
    Check(dp.Atualizar(1, FaseProcura.Aviso, 1, CategoriaVeiculoDespacho.Esportivo, true, false, false, 1f), "alerta inicial");
    Check(dp.Atual.evento == (int)EventoDespachoPolicial.AlertaInicial && dp.Atual.seq == 1, "evento alerta inicial seq 1");
    string ptAlerta = CostaDespachoPolicial.FormatarTexto(dp.Atual, true);
    string enAlerta = CostaDespachoPolicial.FormatarTexto(dp.Atual, false);
    Check(ptAlerta.Contains("Vértice") && ptAlerta.Contains("esportivo") && ptAlerta.Contains("armado"), "despacho PT completo");
    Check(enAlerta.Contains("Vértice") && enAlerta.Contains("sports car") && enAlerta.Contains("armed"), "despacho EN completo");
    Check(!dp.Atualizar(1, FaseProcura.Contato, 1, CategoriaVeiculoDespacho.Esportivo, true, false, false, 2f), "cooldown anti-spam bloqueia");
    Check(dp.Atualizar(2, FaseProcura.Contato, 2, CategoriaVeiculoDespacho.Moto, false, false, false, 5f), "troca veiculo apos cooldown");
    Check(dp.Atual.evento == (int)EventoDespachoPolicial.TrocaVeiculo && CostaDespachoPolicial.FormatarTexto(dp.Atual, true).Contains("Costa Rosa"), "troca veiculo Costa Rosa");
    Check(dp.Atualizar(4, FaseProcura.Contato, 5, CategoriaVeiculoDespacho.Suv4x4, true, true, false, 6f), "SWAT tem prioridade imediata");
    Check(dp.Atual.evento == (int)EventoDespachoPolicial.ReforcoSwat && CostaDespachoPolicial.FormatarTexto(dp.Atual, true).Contains("Ilha das Garças"), "SWAT Ilha das Garças");
    Check(dp.Atualizar(5, FaseProcura.Contato, 3, CategoriaVeiculoDespacho.Suv4x4, true, true, true, 7f), "helicoptero tem prioridade imediata");
    Check(dp.Atual.evento == (int)EventoDespachoPolicial.Helicoptero && CostaDespachoPolicial.FormatarTexto(dp.Atual, false).Contains("Coastal Highway"), "heli rodovia");
    Check(dp.Atualizar(0, FaseProcura.Nenhuma, 3, CategoriaVeiculoDespacho.APe, false, false, false, 9f), "fuga confirmada");
    Check(dp.Atual.evento == (int)EventoDespachoPolicial.FugaConfirmada && CostaDespachoPolicial.FormatarTexto(dp.Atual, true).Contains("Código 4"), "codigo 4 fuga");
    Check(CostaDespachoPolicial.ValidarDespachoNet(dp.Atual), "despacho valido");
    Check(!CostaDespachoPolicial.ValidarDespachoNet(new CostaDespachoNet { seq = -1 }), "rejeita seq negativo");
    Check(!CostaDespachoPolicial.ValidarDespachoNet(new CostaDespachoNet { evento = 99 }), "rejeita evento invalido");
    Check(!CostaDespachoPolicial.ValidarDespachoNet(new CostaDespachoNet { regiao = 9 }), "rejeita regiao invalida");
    Check(!CostaDespachoPolicial.ValidarDespachoNet(new CostaDespachoNet { categoria = -1 }), "rejeita categoria invalida");
    Check(!CostaDespachoPolicial.ValidarDespachoNet(new CostaDespachoNet { estrelas = 9 }), "rejeita estrelas invalidas");
    Check(!CostaDespachoPolicial.ValidarDespachoNet(new CostaDespachoNet { flags = 255 }), "rejeita flags invalidas");

    // --- Controle Xbox: Curvas + Trava Suave LT (só solo) ---
    var dz = CostaControleXbox.ModelarCamera(0.05f, 0.05f, 0.16f, CurvaCameraControle.Precisa);
    Check(dz.X == 0f && dz.Y == 0f, "zona morta zera entrada");
    var cLin = CostaControleXbox.ModelarCamera(0.5f, 0f, 0.12f, CurvaCameraControle.Linear);
    var cPre = CostaControleXbox.ModelarCamera(0.5f, 0f, 0.12f, CurvaCameraControle.Precisa);
    var cAgi = CostaControleXbox.ModelarCamera(0.5f, 0f, 0.12f, CurvaCameraControle.Agil);
    Check(cPre.X < cAgi.X && cAgi.X < cLin.X && cPre.X > 0f, "ordem das curvas no meio do curso");
    var cNan = CostaControleXbox.ModelarCamera(float.NaN, float.PositiveInfinity, 0.16f, CurvaCameraControle.Agil);
    Check(cNan.X == 0f && cNan.Y == 0f, "curva NaN-safe");
    Check(CostaControleXbox.CurvaValida(99) == CurvaCameraControle.Precisa, "curva padrao Precisa");

    var tOnline = CostaControleXbox.CalcularTravaSuave(4f, 1f, 0.016f, 0.15f, online: true, habilitada: true);
    Check(tOnline.DeltaYaw == 0f && tOnline.DeltaPitch == 0f, "trava LT bloqueada online");
    var tFora = CostaControleXbox.CalcularTravaSuave(12f, 0f, 0.016f, 0.15f, online: false, habilitada: true);
    Check(tFora.DeltaYaw == 0f && tFora.DeltaPitch == 0f, "trava LT ignora fora do cone 9 graus");
    var tSolo = CostaControleXbox.CalcularTravaSuave(5f, -2f, 0.016f, 0.15f, online: false, habilitada: true);
    Check(tSolo.DeltaYaw > 0f && tSolo.DeltaPitch < 0f, "trava LT atua suavemente em solo");

    // --- Desconexão de controle ---
    var dc = new CostaDesconexaoControle();
    dc.AoDesconectar(online: false);
    Check(dc.Ativo && dc.PausaAutomatica && dc.AguardandoNeutro, "desconexao solo pausa");
    Check(!dc.AtualizarReconexao(true, false, true, false) && dc.AguardandoNeutro, "solo nao retoma com botao preso");
    Check(!dc.AtualizarReconexao(true, true, false, false) && !dc.AguardandoNeutro, "solo libera neutro mas exige A");
    Check(dc.AtualizarReconexao(true, true, true, false) && !dc.Ativo, "solo retoma ao confirmar A neutro");
    dc.AoDesconectar(online: true);
    Check(dc.Ativo && !dc.PausaAutomatica, "desconexao online nao pausa sala");
    Check(!dc.AtualizarReconexao(true, false, false, true), "online aguarda neutro");
    Check(dc.AtualizarReconexao(true, true, false, true) && !dc.Ativo, "online retoma automaticamente neutro");

    // --- Zero-GC hot-loop check ---
    for (int i = 0; i < 10; i++)
    {
        trilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 2, FaseProcura.Contato, false, false, false, false, false, false, 0.016f));
        dp.Atualizar(2, FaseProcura.Contato, 0, CategoriaVeiculoDespacho.Seda, false, false, false, 100f + i * 0.016f);
        _ = CostaControleXbox.ModelarCamera(0.4f, -0.3f, 0.15f, CurvaCameraControle.Precisa);
        _ = CostaControleXbox.CalcularTravaSuave(2f, 1f, 0.016f, 0.1f, false, true);
    }
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 1000; i++)
    {
        trilha.Atualizar(new EntradaTrilhaDinamica(true, true, false, 2, FaseProcura.Contato, false, false, false, false, false, false, 0.016f));
        dp.Atualizar(2, FaseProcura.Contato, 0, CategoriaVeiculoDespacho.Seda, false, false, false, 101f + i * 0.005f);
        _ = CostaControleXbox.ModelarCamera(0.4f, -0.3f, 0.15f, CurvaCameraControle.Precisa);
        _ = CostaControleXbox.CalcularTravaSuave(2f, 1f, 0.016f, 0.1f, false, true);
    }
    long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(alloc == 0, $"hot-loop alocou {alloc} B (esperado 0 B)");
}
