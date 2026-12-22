using UnityEngine;
using static CostaLivre.CostaText;
using Acao = CostaLivre.CostaEntregaOrla.Acao;
using Fase = CostaLivre.CostaEntregaOrla.Fase;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private GameObject encomendaDaOrla;

        private CostaSession.EntregaOrlaVista EntregaDaOrla =>
            session?.Online == true && !session.Local.police ? session.EntregaNaOrla : null;

        private static Vector3 PontoDaEncomenda(CostaSession.EntregaOrlaVista entrega) =>
            CostaEntregaOrla.PontosSeguros[Mathf.Clamp(entrega.pontoSeguro, 0, CostaEntregaOrla.PontosSeguros.Length - 1)];

        private Acao? AcaoEntregaOrla(Vector3 posicao)
        {
            var entrega = EntregaDaOrla;
            if (entrega == null || session.Local.held > 0 || CurrentSeat >= 0 || CurrentLift >= 0)
                return null;
            if (entrega.fase == Fase.Convite)
                return !entrega.participante && CostaEntregaOrla.Perto(posicao, CostaEntregaOrla.Coleta) ? Acao.Aceitar : null;
            if (!entrega.participante || entrega.fase == Fase.Concluida)
                return null;
            if (entrega.portador == 0 && CostaEntregaOrla.Perto(posicao, PontoDaEncomenda(entrega)))
                return Acao.Recolher;
            if (entrega.portador == session.Local.id && CostaEntregaOrla.Perto(posicao, CostaEntregaOrla.Destino))
                return Acao.Entregar;
            return null;
        }

        private bool UsarEntregaOrla()
        {
            if (car != null || !grounded || AcaoEntregaOrla(player.transform.position) is not Acao acao)
                return false;
            session.UsarEntregaOrla(acao);
            return true;
        }

        private Vector3? ObjetivoEntregaOrla()
        {
            var entrega = EntregaDaOrla;
            if (entrega?.participante != true || entrega.fase == Fase.Concluida)
                return null;
            if (entrega.temEscolta && entrega.portador > 0 && entrega.portador != session.Local.id &&
                (uint)entrega.pontosEscolta < (uint)CostaEntregaOrla.PontosEscolta.Length)
                return CostaEntregaOrla.PontosEscolta[entrega.pontosEscolta];
            return entrega.portador == 0 ? PontoDaEncomenda(entrega) : CostaEntregaOrla.Destino;
        }

        private string StatusEntregaOrla()
        {
            var entrega = EntregaDaOrla;
            if (entrega?.participante != true)
                return "";
            string etapa = entrega.fase switch
            {
                Fase.Convite => L("Waiting for your partner at pickup", "Aguardando o parceiro na coleta"),
                Fase.Coleta => L("Pick up the parcel", "Recolha a encomenda"),
                Fase.Transporte when entrega.portador == 0 => L("Recover the parcel", "Recupere a encomenda"),
                Fase.Transporte when entrega.portador == session.Local.id =>
                    L("Carry the parcel via the avenue or rooftops", "Leve a encomenda pela avenida ou pelos telhados"),
                Fase.Transporte when !entrega.temEscolta => L("Your partner has the parcel", "Seu parceiro está com a encomenda"),
                Fase.Transporte when entrega.pontosEscolta < CostaEntregaOrla.PontosEscolta.Length =>
                    L($"Escort · checkpoint {entrega.pontosEscolta + 1}/{CostaEntregaOrla.PontosEscolta.Length}",
                        $"Escolta · ponto {entrega.pontosEscolta + 1}/{CostaEntregaOrla.PontosEscolta.Length}"),
                Fase.Transporte => L("Meet your partner at the drop-off for the bonus", "Encontre seu parceiro na entrega para receber o bônus"),
                Fase.Concluida when entrega.bonusEscolta => L("Completed with escort bonus", "Concluída com bônus de escolta"),
                _ => L("Completed", "Concluída")
            };
            return entrega.fase == Fase.Concluida
                ? $"{CostaEntregaOrla.Nome} · {etapa}"
                : $"{CostaEntregaOrla.Nome} · {etapa} · {entrega.segundos}s";
        }

        private string PromptEntregaOrla(string usar, Vector3 posicao)
        {
            var entrega = EntregaDaOrla;
            if (entrega == null)
                return "";
            if (car != null)
            {
                if (entrega.fase == Fase.Convite && !entrega.participante &&
                    CostaEntregaOrla.Perto(posicao, CostaEntregaOrla.Coleta, 6f))
                    return L("Delivery · Step out to accept", "Entrega · Saia do veículo para aceitar");
                if (entrega.portador == session.Local.id && CostaEntregaOrla.Perto(posicao, CostaEntregaOrla.Destino, 6f))
                    return L("Step out to deliver the parcel", "Saia do veículo para entregar");
                return "";
            }
            var acao = AcaoEntregaOrla(posicao);
            if (acao.HasValue && !grounded) return L("Land before interacting", "Pouse no chão para interagir");
            return acao switch
            {
                Acao.Aceitar when entrega.inscritos > 0 => L($"{usar} Join the waterfront delivery", $"{usar} Participar da entrega na orla"),
                Acao.Aceitar => L($"{usar} Accept waterfront delivery", $"{usar} Aceitar entrega na orla"),
                Acao.Recolher when entrega.fase == Fase.Transporte => L($"{usar} Recover the parcel", $"{usar} Recuperar encomenda"),
                Acao.Recolher => L($"{usar} Pick up the parcel", $"{usar} Recolher encomenda"),
                Acao.Entregar => L($"{usar} Hand over the parcel", $"{usar} Entregar encomenda"),
                _ => ""
            };
        }

        private void ApresentarEntregaOrla()
        {
            var entrega = EntregaDaOrla;
            bool mostrar = entrega != null && entrega.fase != Fase.Concluida && entrega.portador == 0;
            if (mostrar)
            {
                if (encomendaDaOrla == null)
                    encomendaDaOrla = harbor.Part(transform, PrimitiveType.Cube, "Encomenda da orla", Vector3.zero,
                        new Vector3(.68f, .48f, .54f), new Color(.76f, .57f, .29f));
                encomendaDaOrla.transform.position = PontoDaEncomenda(entrega) + Vector3.up * .24f;
            }
            if (encomendaDaOrla != null && encomendaDaOrla.activeSelf != mostrar)
                encomendaDaOrla.SetActive(mostrar);
        }
    }
}
