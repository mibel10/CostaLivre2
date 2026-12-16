using UnityEngine;
using Pedido = CostaLivre.CostaEntregaOrla.Acao;
using Etapa = CostaLivre.CostaEntregaOrla.Fase;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarEntregaComDuplaAusente(RedeKcp rede = null)
        {
            // O dono da sala não participa. O teste anterior mantinha um dos
            // participantes sempre ativo e, por isso, não exercitava o prazo.
            using var l = new Laboratorio(3, rede: rede);
            var a = l.salas[1];
            var b = l.salas[2];
            l.Posicionar(1, CostaEntregaOrla.Coleta);
            l.Posicionar(2, CostaEntregaOrla.Coleta + Vector3.right);
            a.UsarEntregaOrla(Pedido.Aceitar);
            l.Esperar(() => b.EntregaNaOrla?.inscritos == 1, "primeira entrada na entrega");
            b.UsarEntregaOrla(Pedido.Aceitar);
            l.Esperar(() => a.EntregaNaOrla?.fase == Etapa.Coleta, "dupla inscrita");
            a.UsarEntregaOrla(Pedido.Recolher);
            l.Esperar(() => b.EntregaNaOrla.portador == l.Id(1), "coleta da carga");
            l.Posicionar(1, CostaEntregaOrla.PontosSeguros[1]);
            l.Esperar(() => b.EntregaNaOrla.pontoSeguro == 1, "primeiro ponto salvo");
            int id = b.EntregaNaOrla.id;
            int saldo = a.Cash;
            a.SuspenderConexao(true);
            l.Cair(1);
            b.SuspenderConexao(true);
            l.Cair(2);
            a.SuspenderConexao(false);
            b.SuspenderConexao(false);
            float inicio = l.Agora;
            l.Esperar(() => l.Agora >= inicio + 21f, "retomada tardia", 120, .25f);
            if (rede == null)
            {
                Verificar(l.Host.entregaOrlaHost?.Id != id, "LAN não liberou a atividade após o prazo");
                return;
            }
            Verificar(l.Agora < a.janelaRetomada && l.Host.entregaOrlaHost?.Id == id,
                "entrega liberada antes do fim da janela de retomada pela internet");
            l.Voltar(1);
            l.Voltar(2);
            Verificar(a.EntregaNaOrla is { participante: true, pontoSeguro: 1, portador: 0 } && a.EntregaNaOrla.id == id &&
                b.EntregaNaOrla is { participante: true, pontoSeguro: 1 } && a.Cash == saldo,
                "o ponto salvo não voltou para a dupla original");
            a.UsarEntregaOrla(Pedido.Recolher);
            l.Esperar(() => b.EntregaNaOrla.portador == l.Id(1), "retomada da carga após a queda da dupla");
            l.Cair(1);
            l.Cair(2);
            l.Esperar(() => l.Host.entregaOrlaHost?.Id != id, "liberar atividade abandonada na internet", 110, .25f);
        }
    }
}
