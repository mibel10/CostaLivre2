using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void PrenderParaFuga(Laboratorio l)
        {
            var host = l.Host;
            host.Request("police");
            l.Esperar(() => host.Local.police, "patrulha antes da fuga");
            l.Posicionar(0, new Vector3(-4, 0, -20));
            l.Posicionar(1, new Vector3(-3, 0, -20));
            host.Request("arrest", l.Id(1));
            l.Esperar(() => l.salas[1].Local.held > 0 && l.salas[1].SalaTemFugaPrisao,
                "detenção existente e suporte a fuga");
        }

        private static void TestarFugaDaPrisaoCoop(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            PrenderParaFuga(l);
            var preso = l.salas[1];
            var parceiro = l.salas[2];
            float penaOriginal = l.Par(1).HeldUntil;
            int saldo = preso.Cash, saldoDoParceiro = parceiro.Cash;
            preso.AcaoFugaPrisao(PedirFugaCoop);
            l.Esperar(() => parceiro.FugaPrisao?.etapa == FugaCoopConvite, "padrão cooperativo oferecido");
            Verificar(preso.Local.pos == Holding && l.Par(1).HeldUntil > penaOriginal &&
                l.Host.FugaPrisao == null && preso.FugaPrisao?.preso == true,
                "pena estendida por opção; preso fica na cela; policial não recebe convite");

            parceiro.AcaoFugaPrisao(AjudarFugaCoop);
            l.Esperar(() => l.Par(2).ProximaAcaoFugaPrisao > 0f, "host recebeu ajuda fora da área");
            Verificar(l.Host.fugaEmCurso?.Etapa == FugaCoopConvite, "ajuda longe do relé não começa");
            l.Esperar(() => l.Agora > l.Par(2).ProximaAcaoFugaPrisao, "terminou o intervalo do primeiro toque");
            l.Posicionar(2, TerminalParceiroFuga);
            parceiro.AcaoFugaPrisao(AjudarFugaCoop);
            l.Esperar(() => preso.FugaPrisao?.etapa == FugaCoopReles &&
                parceiro.FugaPrisao?.etapa == FugaCoopReles, "aceitar no relé");
            int rodada = preso.FugaPrisao.rodada;
            preso.AcaoFugaPrisao(ConfirmarFugaCoop);
            l.Esperar(() => preso.FugaPrisao?.confirmou == true, "prisioneiro confirma");
            preso.AcaoFugaPrisao(ConfirmarFugaCoop);
            for (int i = 0; i < 8; ++i) l.Passo(.05f);
            Verificar(preso.Local.held > 0 && preso.Local.pos == Holding &&
                l.Host.fugaEmCurso?.Etapa == FugaCoopReles,
                "confirmação repetida não substitui parceiro");
            parceiro.AcaoFugaPrisao(ConfirmarFugaCoop);
            l.Esperar(() => preso.Local.held == 0 && preso.FugaPrisao?.etapa == FugaCoopSaida, "host liberou o movimento");
            Verificar(preso.Local.pos == Holding && preso.Local.arrestProtected && preso.Cash == saldo,
                "sem teleporte, sem pagamento e com proteção de soltura");
            l.Esperar(() => preso.Local.wantedLevel == 1 && parceiro.Local.wantedLevel == 1 &&
                preso.FugaPrisao?.confirmou == true && parceiro.FugaPrisao?.confirmou == true,
                "perseguição única confirmada pelo anfitrião para a dupla");
            l.Posicionar(1, EncontroFugaCoop);
            for (int i = 0; i < 16; ++i) l.Passo(.05f);
            Verificar(l.Host.fugaEmCurso?.Etapa == FugaCoopSaida, "um jogador não encerra a fuga");
            l.Posicionar(2, EncontroFugaCoop + Vector3.right);
            for (int i = 0; i < 18; ++i) l.Passo(.05f);
            Verificar(l.Host.fugaEmCurso is { Etapa: FugaCoopSaida, JuntosDesde: < 0f },
                "estar na saída enquanto procurados não começa o reencontro");
            l.Esperar(() => preso.Local.wantedLevel == 0 && parceiro.Local.wantedLevel == 0 &&
                preso.FugaPrisao?.confirmou == false && parceiro.FugaPrisao?.confirmou == false,
                "o relógio da patrulha libera o reencontro dos dois", 350, .10f);
            string concluida = FormatNotice(AvisoFugaConcluida);
            l.Esperar(() => preso.FugaPrisao == null && parceiro.FugaPrisao == null &&
                preso.CurrentNotice == concluida && parceiro.CurrentNotice == concluida, "reencontro da dupla");
            parceiro.Send(new Frame { type = "fuga_prisao", index = ConfirmarFugaCoop, amount = rodada });
            for (int i = 0; i < 10; i++) l.Passo();
            Verificar(l.Host.fugaEmCurso == null && preso.Cash == saldo && parceiro.Cash == saldoDoParceiro,
                "mensagem atrasada não repete missão nem muda economias");
        }

        private enum FimDoConvite { Imediato, Tardio, Expirado, Queda }

        private static void TestarFugaSemAceite(FimDoConvite fim, RedeKcp rede = null)
        {
            // Um civil disponível não responde. O policial não participa da tentativa.
            using var l = new Laboratorio(3, rede: rede);
            PrenderParaFuga(l);
            var preso = l.salas[1];
            float pena = l.Par(1).HeldUntil, protecao = l.Par(1).ArrestAfter;
            int saldo = preso.Cash;
            preso.AcaoFugaPrisao(PedirFugaCoop);
            l.Esperar(() => preso.FugaPrisao?.etapa == FugaCoopConvite, "espera do convite", 400, .01f);
            float prazo = l.Par(1).HeldUntil;
            Verificar(prazo > protecao && preso.FugaPrisao.preso, "convite estendeu o relógio da cela");
            if (fim == FimDoConvite.Imediato)
                preso.AcaoFugaPrisao(CancelarFugaCoop);
            else
            {
                l.Esperar(() => l.Agora > protecao + 1, "passou a proteção original", 480);
                Verificar(preso.Local.held > 0 && l.salas[2].FugaPrisao?.etapa == FugaCoopConvite,
                    "convite pendente sem aceite do terceiro");
                if (fim == FimDoConvite.Tardio)
                    preso.AcaoFugaPrisao(CancelarFugaCoop);
                else if (fim == FimDoConvite.Queda)
                {
                    l.Cair(1);
                    l.Voltar(1);
                }
            }
            l.Esperar(() => l.Host.fugaEmCurso == null && preso.FugaPrisao == null &&
                l.salas[2].FugaPrisao == null, "convite removido das três pontas",
                fim == FimDoConvite.Expirado ? 750 : 100);
            Verificar(l.Par(1).HeldUntil == pena && (fim != FimDoConvite.Expirado || l.Agora >= prazo),
                "pena original e expiração só no prazo");
            l.Esperar(() => preso.Local.held == 0, "fim da detenção original");
            Verificar(l.Agora >= pena && preso.Local.arrestProtected && l.Par(1).ArrestAfter >= protecao &&
                preso.Cash == saldo && preso.Local.pos == Holding, "saída protegida sem crédito ou teleporte");
            Vector3 destino = Holding + Vector3.forward * .26f;
            l.Esperar(() => l.Par(1).Pose.pos == destino && preso.Local.pos == destino, "pode sair andando",
                80, .05f, (i, pose) => { if (i == 1) pose.pos = destino; });
        }

        private static void ComecarFugaSolo(Laboratorio l)
        {
            PrenderParaFuga(l);
            var preso = l.salas[1];
            float original = l.Par(1).HeldUntil;
            Verificar(preso.SalaTemFugaSolo, "sala anuncia suporte solo");
            preso.AcaoFugaSolo(IniciarFugaSolo);
            l.Esperar(() => preso.FugaSolo?.etapa == FugaSoloCela, "painel solo");
            Verificar(preso.Local.pos == Holding && l.Par(1).HeldUntil > original &&
                l.Host.FugaSolo == null && l.Host.fugaEmCurso == null, "a fuga é privada e não ocupa o modo em dupla");
        }

        private static void LiberarCelaSolo(Laboratorio l)
        {
            var preso = l.salas[1];
            for (int passo = 0; passo < 3; passo++)
            {
                Verificar(preso.FugaSolo.passo == passo && preso.Local.held > 0, "preso até o terceiro sinal");
                int entrada = preso.FugaSolo.entrada;
                preso.AcaoFugaSolo(preso.FugaSolo.sinal);
                l.Esperar(() => preso.FugaSolo?.entrada == entrada + 1, "host confirmou o sinal");
            }
            l.Esperar(() => preso.FugaSolo?.etapa == FugaSoloPatio && preso.Local.held == 0, "painel abriu a cela");
            Verificar(preso.Local.pos == Holding, "o movimento é liberado sem transporte");
        }

        private static void TestarFugaSolo(RedeKcp rede = null)
        {
            using var l = new Laboratorio(2, rede: rede); // Somente o policial e o detento, sem possível parceiro.
            ComecarFugaSolo(l);
            var preso = l.salas[1];
            int saldo = preso.Cash;
            preso.AcaoFugaSolo(preso.FugaSolo.sinal == SinalSoloUsar ? SinalSoloPular : SinalSoloUsar);
            l.Esperar(() => preso.FugaSolo?.entrada == 1 && preso.FugaSolo.passo == 0, "sinal errado não abre a cela");
            LiberarCelaSolo(l);
            l.Posicionar(1, EncontroFugaCoop);
            for (int i = 0; i < 8; i++) l.Passo();
            Verificar(preso.FugaSolo?.etapa == FugaSoloPatio, "saída só conta após o relé do pátio");
            l.Posicionar(1, TerminalParceiroFuga);
            preso.AcaoFugaSolo(SinalSoloUsar);
            l.Esperar(() => preso.FugaSolo?.etapa == FugaSoloSaida, "usa o relé a pé");
            l.Posicionar(1, EncontroFugaCoop);
            l.Esperar(() => preso.FugaSolo == null && preso.CurrentNotice == FormatNotice(AvisoFugaSoloGanha), "fuga sem parceiro");
            Verificar(preso.Local.held == 0 && preso.Cash == saldo, "sem novo encarceramento ou pagamento");
        }

        private static void TestarSaidaFugaSolo(int modo)
        {
            using var l = new Laboratorio(2);
            ComecarFugaSolo(l);
            var preso = l.salas[1];
            float original = l.Par(1).FugaSolo.PenaOriginal;
            if (modo == 0)
                preso.AcaoFugaSolo(CancelarFugaSolo);
            if (modo == 2)
            {
                l.Cair(1);
                l.Voltar(1);
            }
            if (modo == 3)
            {
                LiberarCelaSolo(l);
                l.Cair(1);
                l.Voltar(1);
            }
            l.Esperar(() => preso.FugaSolo == null && l.Par(1).FugaSolo == null, "tentativa descartada", 500);
            if (modo != 3) Verificar(l.Par(1).HeldUntil == original, "recoloca o prazo original em vez de reiniciar a pena");
            l.Esperar(() => preso.Local.held == 0, "detento sai normalmente");
            Verificar(preso.Local.arrestProtected && l.Host.fugaEmCurso == null, "proteção normal e sem tentativa fantasma");
        }

        private static void TestarCancelamentoFugaPrisao()
        {
            using (var l = new Laboratorio(3))
            {
                PrenderParaFuga(l);
                var preso = l.salas[1];
                var parceiro = l.salas[2];
                float original = l.Par(1).HeldUntil;
                preso.AcaoFugaPrisao(PedirFugaCoop);
                l.Esperar(() => parceiro.FugaPrisao?.etapa == FugaCoopConvite, "convite");
                l.Posicionar(2, TerminalParceiroFuga);
                parceiro.AcaoFugaPrisao(AjudarFugaCoop);
                l.Esperar(() => preso.FugaPrisao?.etapa == FugaCoopReles, "sinal dos relés");
                l.Cair(2);
                l.Esperar(() => preso.FugaPrisao == null, "fuga cancelada, sem parceiro");
                Verificar(l.Par(1).HeldUntil == original, "restaurar a pena exata");
                l.Voltar(2);
                l.Esperar(() => preso.Local.held == 0, "pena normal conclui");
                Verificar(parceiro.FugaPrisao == null && l.Host.fugaEmCurso == null, "queda não recria sessão antiga");
            }
            using (var l = new Laboratorio(3))
            {
                PrenderParaFuga(l);
                var preso = l.salas[1];
                var parceiro = l.salas[2];
                float original = l.Par(1).HeldUntil;
                preso.AcaoFugaPrisao(PedirFugaCoop);
                l.Esperar(() => parceiro.FugaPrisao?.etapa == FugaCoopConvite, "convite aceito no pátio");
                l.Posicionar(2, TerminalParceiroFuga);
                parceiro.AcaoFugaPrisao(AjudarFugaCoop);
                l.Esperar(() => parceiro.FugaPrisao?.etapa == FugaCoopReles, "parceiro pode desistir antes de abrir");
                parceiro.AcaoFugaPrisao(CancelarFugaCoop);
                l.Esperar(() => l.Host.fugaEmCurso == null && preso.FugaPrisao == null &&
                    parceiro.FugaPrisao == null, "desistência durante os relés confirmada para ambos");
                Verificar(l.Par(1).HeldUntil == original && parceiro.Local.wantedLevel == 0,
                    "desistência não alonga a pena nem cria perseguição");
            }
            using (var l = new Laboratorio(2))
            {
                PrenderParaFuga(l);
                var preso = l.salas[1];
                float original = l.Par(1).HeldUntil;
                preso.AcaoFugaPrisao(PedirFugaCoop);
                l.Esperar(() => preso.FugaPrisao?.etapa == FugaCoopConvite, "aguardando ajuda");
                l.Cair(1);
                l.Voltar(1);
                Verificar(l.Par(1).HeldUntil == original && preso.FugaPrisao == null,
                    "retomada do preso não conserva extensão do convite");
                l.Esperar(() => preso.Local.held == 0, "volta ao regime normal");
            }
            using (var l = new Laboratorio(2))
            {
                PrenderParaFuga(l);
                var preso = l.salas[1];
                preso.AcaoFugaPrisao(PedirFugaCoop);
                l.Esperar(() => preso.FugaPrisao?.etapa == FugaCoopConvite, "prazo da tentativa confirmado");
                float novoPrazo = l.Agora + 7f;
                // Uma nova sentença vem da autoridade de detenção, não do convite anterior.
                l.Par(1).HeldUntil = novoPrazo;
                l.Esperar(() => l.Host.fugaEmCurso == null && preso.FugaPrisao == null, "prazo do convite perde a autoridade");
                Verificar(l.Par(1).HeldUntil == novoPrazo && preso.Local.held > 0,
                    "cancelar a tentativa antiga não substitui uma nova detenção");
            }
        }
    }
}
