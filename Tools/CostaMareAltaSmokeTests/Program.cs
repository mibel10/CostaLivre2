using System;
using System.Collections.Generic;
using CostaLivre;
using static CostaLivre.CostaMareAlta;
using static CostaLivre.CostaMareAltaAcao;
using static CostaLivre.CostaMareAltaFase;

int total = 0;
var presente = new CostaMareAltaAmostra(true, false, false);
var alvoPiloto = new CostaMareAltaAmostra(true, true, false);
var painelNavegador = new CostaMareAltaAmostra(true, false, true);
var ausenteComAlvoInvalido = new CostaMareAltaAmostra(false, true, true);

void Verifica(bool ok, string caso)
{
    total++;
    if (!ok) throw new InvalidOperationException(caso);
}

CostaMareAltaAcao Sinal(CostaMareAlta c, int desvio = 0) =>
    (CostaMareAltaAcao)(((c.Etapa.Padrao + desvio) % 4) + (int)LerSinal0);

bool Comando(CostaMareAlta c, int papel, CostaMareAltaAcao acao, CostaMareAltaAmostra amostra) =>
    c.Agir(papel, c.Revisao, acao, amostra);

CostaMareAlta Dupla(int id, int missao = 0)
{
    var c = new CostaMareAlta(id, false, missao);
    Verifica(!c.Entrar(-1) && !c.Entrar(2) && !c.Entrar(Navegador), "a vaga do navegador não precede a do piloto");
    Verifica(c.Entrar(Piloto) && c.Fase == Convite && c.Inscrito(Piloto) && !c.Inscrito(Navegador), "convite inicial");
    c.Avancar(1000f, alvoPiloto, painelNavegador);
    Verifica(c.Fase == Convite && c.SegundosRestantes == 0 && !c.Entrar(Piloto), "convite não avança ou aceita piloto duplicado");
    Verifica(c.Entrar(Navegador) && c.Fase == EmCurso && c.Inscritos == 3 && !c.Entrar(Navegador), "dupla completa só inicia uma vez");
    Verifica(!Comando(c, Navegador, Sinal(c), painelNavegador), "ação antes de amostrar todos os participantes não é aceita");
    c.Avancar(0f, presente, presente);
    return c;
}

void TerminarEtapa(CostaMareAlta c, bool solo, bool navegaPrimeiro)
{
    var fase = c.Fase;
    int rev = c.Revisao;
    Verifica(fase == EmCurso && c.Missao.Get(c.EtapaIndice) == c.Etapa, "etapa ativa canônica");
    Verifica(!Comando(c, Piloto, Sinal(c), painelNavegador), "piloto não pode responder como navegador");
    Verifica(!Comando(c, Navegador, Sinal(c), presente), "ausência no terminal impede resposta");
    Verifica(!Comando(c, -1, Sinal(c), painelNavegador), "observador fora da dupla não responde");
    Verifica(!Comando(c, Piloto, Operar, presente), "ferramenta não opera longe");
    Verifica(!Comando(c, Navegador, Operar, alvoPiloto), "navegador não pode operar como piloto");

    if (c.Etapa.Modo == CostaMareAltaModo.Tool)
    {
        if (!solo && navegaPrimeiro)
            Verifica(Comando(c, Navegador, Sinal(c), painelNavegador), "operador e navegador podem agir na mesma revisão");
        c.Avancar(.05f, alvoPiloto, painelNavegador);
        Verifica(!c.PilotoConfirmou && c.Revisao == rev, "estação de ferramenta exige ação, não só atravessar");
        Verifica(c.Agir(Piloto, rev, Operar, alvoPiloto), "opera ferramenta no destino");
    }
    else
        Verifica(!Comando(c, Piloto, Operar, alvoPiloto), "trajeto não aceita confirmação de ferramenta");

    if (solo)
    {
        Verifica(!c.Inscrito(Navegador) && !c.Entrar(Navegador), "solo não reserva vaga de navegador humano");
        c.Avancar(TempoDoRadioSolo / 2, alvoPiloto, default);
        Verifica(c.Revisao == rev && !c.NavegadorConfirmou, "rádio solo espera sua cadência");
        c.Avancar(TempoDoRadioSolo, presente, default);
        if (c.Revisao == rev)
        {
            Verifica(c.NavegadorConfirmou && !c.PilotoConfirmou, "rádio nunca teleporta nem confirma destino do piloto");
            c.Avancar(.05f, alvoPiloto, default);
        }
    }
    else
    {
        if (!c.NavegadorConfirmou && (c.Etapa.DescobrirRota || !navegaPrimeiro))
        {
            c.Avancar(.05f, alvoPiloto, painelNavegador);
            if (c.Etapa.DescobrirRota)
                Verifica(c.Revisao == rev && !c.PilotoConfirmou, "destino oculto não registra passagem por acaso");
        }
        if (!c.NavegadorConfirmou)
            Verifica(Comando(c, Navegador, Sinal(c), painelNavegador), "navegador sinaliza de seu posto válido");
        Verifica(!Comando(c, Navegador, Sinal(c), painelNavegador), "um sinal não conta duas vezes");
        c.Avancar(.05f, alvoPiloto, painelNavegador);
    }

    Verifica(c.Revisao != rev &&
        !c.Agir(Navegador, rev, LerSinal0, painelNavegador) &&
        !c.Agir(Piloto, rev, Operar, alvoPiloto), "mudança de etapa invalida comandos antigos");
}

Verifica(CostaMareAltaMissoes.Count == 6 && CostaMareAltaMissoes.Get(-1) == null &&
    CostaMareAltaMissoes.Get(6) == null, "seis missões e índices protegidos");
var ids = new HashSet<string>();
var modos = new HashSet<CostaMareAltaModo>();
int etapasCatalogadas = 0, trechosGuiados = 0;
for (int i = 0; i < CostaMareAltaMissoes.Count; i++)
{
    var m = CostaMareAltaMissoes.Get(i);
    Verifica(m.Count >= 3 && m.Get(-1) == null && m.Get(m.Count) == null && m.PermiteSolo &&
        ids.Add(m.Id) && !string.IsNullOrWhiteSpace(m.Titulo), "missão identificável, completa e com opção solo");
    for (int j = 0; j < m.Count; j++)
    {
        var e = m.Get(j);
        etapasCatalogadas++;
        modos.Add(e.Modo);
        if (e.DescobrirRota) trechosGuiados++;
        string objetivoPt = e.Objetivo, dicaPt = e.DicaNavegador;
        CostaText.Portugues = false;
        Verifica(!string.IsNullOrWhiteSpace(e.Objetivo) && !string.IsNullOrWhiteSpace(e.DicaNavegador) &&
            e.Objetivo != objetivoPt && e.DicaNavegador != dicaPt, "o mesmo catálogo muda de idioma sem recarregar");
        CostaText.Portugues = true;
        Verifica(e.Limite > 10 && float.IsFinite(e.Limite) && e.Padrao is >= 0 and <= 3 &&
            e.Raio > 0 && e.NavegadorRaio > 0 && float.IsFinite(e.X) && float.IsFinite(e.Y) && float.IsFinite(e.Z) &&
            float.IsFinite(e.NavegadorX) && float.IsFinite(e.NavegadorY) && float.IsFinite(e.NavegadorZ) &&
            !string.IsNullOrWhiteSpace(e.Objetivo) && !string.IsNullOrWhiteSpace(e.DicaNavegador) &&
            !string.IsNullOrWhiteSpace(CostaMareAltaMissoes.GetSinal(e.Padrao)), "dados da etapa dentro dos limites");
    }
}
Verifica(modos.Count == 4 && trechosGuiados > 0, "variedade de papéis, marcos e formas de deslocamento");

var campanha = Dupla(17);
for (int i = 0; i < CostaMareAltaMissoes.Count; i++)
{
    for (int j = 0; j < campanha.Missao.Count; j++)
    {
        Verifica(campanha.MissaoIndice == i && campanha.EtapaIndice == j, "progressão em ordem");
        TerminarEtapa(campanha, false, (j & 1) == 0);
    }
    Verifica(campanha.MissoesConcluidas == i + 1 && campanha.SegundosRestantes == 0, "missão registrada uma vez");
    if (i + 1 == CostaMareAltaMissoes.Count) break;
    Verifica(campanha.Fase == Intervalo && !Comando(campanha, Navegador, Continuar, presente),
        "navegador não pula intervalo");
    campanha.Avancar(40f, presente, default);
    Verifica(!Comando(campanha, Piloto, Continuar, presente) && campanha.MissaoIndice == i,
        "não perde intervalo se parceiro cair");
    campanha.Avancar(0f, presente, presente);
    Verifica(Comando(campanha, Piloto, Continuar, presente) && campanha.EtapaIndice == 0, "próxima missão depois de ambos voltarem");
}
Verifica(campanha.Fase == Concluida && campanha.MissoesConcluidas == 6 &&
    !Comando(campanha, Piloto, Continuar, presente), "final de campanha sem repetir ou ultrapassar catálogo");
campanha.Avancar(10000f, alvoPiloto, painelNavegador);
Verifica(campanha.Fase == Concluida && campanha.MissoesConcluidas == 6, "sucesso terminal permanece");

var solo = new CostaMareAlta(21, true);
Verifica(solo.Entrar(Piloto) && solo.Fase == EmCurso && !solo.ParceiroAusente, "entrada solo não espera outro jogador");
solo.Avancar(0f, presente, default);
for (int i = 0; i < CostaMareAltaMissoes.Count; i++)
{
    for (int j = 0; j < solo.Missao.Count; j++)
        TerminarEtapa(solo, true, false);
    if (i + 1 < CostaMareAltaMissoes.Count)
        Verifica(solo.Fase == Intervalo && solo.SoloPodeContinuar && Comando(solo, Piloto, Continuar, presente), "intervalo solo permitido");
}
Verifica(solo.Fase == Concluida && solo.MissoesConcluidas == 6, "rádio solo percorre todos os capítulos");

var reconexao = Dupla(29);
TerminarEtapa(reconexao, false, true);
var marco = reconexao.EtapaIndice;
var revisaoMarco = reconexao.Revisao;
var tempo = reconexao.SegundosRestantes;
Verifica(Comando(reconexao, Navegador, Sinal(reconexao), painelNavegador), "sinal concedido antes da queda");
reconexao.Avancar(3f, alvoPiloto, ausenteComAlvoInvalido);
reconexao.Avancar(500f, alvoPiloto, default);
Verifica(reconexao.ParceiroAusente && reconexao.EtapaIndice == marco && reconexao.SegundosRestantes == tempo &&
    !reconexao.NavegadorConfirmou && !reconexao.PilotoConfirmou, "ausência dá prioridade a preservar etapa, tempo e limpar confirmações");
Verifica(!Comando(reconexao, Navegador, Sinal(reconexao), painelNavegador), "comando enquanto aguarda parceiro rejeitado");
reconexao.Avancar(0f, presente, presente);
Verifica(!reconexao.ParceiroAusente && reconexao.EtapaIndice == marco && reconexao.Revisao != revisaoMarco &&
    !reconexao.Agir(Navegador, revisaoMarco, Sinal(reconexao), painelNavegador),
    "retorno de parceiro invalida o pacote anterior e mantém a etapa jogável");
TerminarEtapa(reconexao, false, false);

var prazo = Dupla(31);
var t = prazo.SegundosRestantes;
var revPrazo = prazo.Revisao;
Verifica(Comando(prazo, Navegador, Sinal(prazo, 1), painelNavegador) &&
    prazo.SegundosRestantes == t - CustoSinalErrado && prazo.EsperaSinalRestante == EsperaSinalErrado &&
    !prazo.NavegadorConfirmou, "sinal errado tem custo e não revela a rota");
Verifica(!Comando(prazo, Navegador, Sinal(prazo), painelNavegador), "não aceita tentativa repetida imediata");
prazo.Avancar(EsperaSinalErrado, presente, presente);
Verifica(prazo.EsperaSinalRestante == 0 && Comando(prazo, Navegador, Sinal(prazo), painelNavegador), "recupera após a penalidade");
prazo.Avancar(prazo.SegundosRestantes, presente, presente);
Verifica(prazo.Fase == Falhou && prazo.EtapaIndice == 0 && prazo.MissaoIndice == 0 && !prazo.NavegadorConfirmou,
    "tempo esgotado mantém checkpoint e não carrega sinal de uma tentativa antiga");
Verifica(!Comando(prazo, Navegador, Retomar, presente) &&
    !prazo.Agir(Piloto, revPrazo, Retomar, presente) &&
    Comando(prazo, Piloto, Retomar, presente) && prazo.Fase == EmCurso && prazo.Retomadas == 1 &&
    prazo.SegundosRestantes == t && prazo.EtapaIndice == 0, "piloto retoma o mesmo checkpoint com prazo renovado");
Verifica(Comando(prazo, Navegador, Sair, presente) && prazo.Fase == Encerrada, "parceiro pode encerrar a atividade");
prazo.Avancar(10f, alvoPiloto, painelNavegador);
Verifica(prazo.Fase == Encerrada && !Comando(prazo, Piloto, Retomar, presente), "encerramento não reativa com ação atrasada");

// Exercita diferentes pontos de abandono; nenhuma entrada inválida deve revelar
// rota, diminuir o prazo, alterar a revisão ou trocar o checkpoint.
for (int i = 0; i < 64; i++)
{
    var c = Dupla(100 + i, i % CostaMareAltaMissoes.Count);
    int delta = c.Revisao, t0 = c.SegundosRestantes;
    c.Avancar(-1f, alvoPiloto, painelNavegador);
    c.Avancar(float.NaN, alvoPiloto, painelNavegador);
    c.Avancar(float.PositiveInfinity, alvoPiloto, painelNavegador);
    Verifica(c.EtapaIndice == 0 && c.Revisao == delta && c.SegundosRestantes == t0,
        "amostragem com delta inválido é descartada");
    for (int j = 0; j < 20; j++)
    {
        Verifica(!c.Agir(Navegador, delta, (CostaMareAltaAcao)(10 + j), painelNavegador) &&
            !c.Agir(Piloto, delta - 1, Operar, alvoPiloto) &&
            !c.Agir(Navegador, delta, Sinal(c), ausenteComAlvoInvalido), "ação inválida, velha ou ausente não progride");
    }
    Verifica(c.Revisao == delta && c.SegundosRestantes == t0, "rejeições não mudam a rodada");
}

Console.WriteLine($"Maré Alta: {total} verificações, {CostaMareAltaMissoes.Count} missões / {etapasCatalogadas} etapas, {trechosGuiados} trechos guiados.");
