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
            l.Posicionar(1, EncontroFugaCoop);
            for (int i = 0; i < 16; ++i) l.Passo(.05f);
            Verificar(l.Host.fugaEmCurso?.Etapa == FugaCoopSaida, "um jogador não encerra a fuga");
            l.Posicionar(2, EncontroFugaCoop + Vector3.right);
            string concluida = FormatNotice(AvisoFugaConcluida);
            l.Esperar(() => preso.FugaPrisao == null && parceiro.FugaPrisao == null &&
                preso.CurrentNotice == concluida && parceiro.CurrentNotice == concluida, "reencontro da dupla");
            parceiro.Send(new Frame { type = "fuga_prisao", index = ConfirmarFugaCoop, amount = rodada });
            for (int i = 0; i < 10; i++) l.Passo();
            Verificar(l.Host.fugaEmCurso == null && preso.Cash == saldo && parceiro.Cash == saldoDoParceiro,
                "mensagem atrasada não repete missão nem muda economias");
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
        }
    }
}
