using System;
using System.Linq;
using UnityEngine;
using static CostaLivre.CostaHeistPlan;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static CostaHeistRun AbrirPlano(Laboratorio l, int lider, params int[] equipe)
        {
            l.Formar(lider, equipe);
            l.salas[lider].PedirGolpe(0);
            l.Esperar(() => l.salas[lider].GolpeAtual?.plano is { fase: Fase.Planejamento }, "criação do plano");
            var plano = l.Host.golpes[l.Id(lider)];
            Verificar(plano.membros.Length == equipe.Length + 1, "faltou membro no plano");
            foreach (var m in plano.membros)
                AcaoConfirmada(l, l.Indice(m.chave), Acao.Pronto);
            AcaoConfirmada(l, lider, Acao.Iniciar);
            return l.Host.golpes[l.Id(lider)];
        }

        private static void AcaoConfirmada(Laboratorio l, int i, Acao acao)
        {
            var s = l.salas[i];
            var antes = l.Host.golpes[l.Par(i).Pose.squad];
            l.Esperar(() => s.GolpeAtual?.plano?.revisao == antes.revisao, "revisão atual do cliente");
            s.ComandarGolpe(acao);
            l.Esperar(() => s.GolpeAtual?.plano?.revisao > antes.revisao, "ação confirmada: " + acao);
        }

        private static void Marcar(Laboratorio l, int lider, int ponto)
        {
            var run = l.Host.golpes[l.Id(lider)];
            var papel = PapelDoObjetivo(run, ponto);
            int i = l.Indice(run.membros.Single(m => m.papel == papel).chave);
            l.Posicionar(i, PontoDoPlano(run, ponto), run.fase == Fase.Execucao);
            AcaoConfirmada(l, i, Acao.Objetivo);
        }

        private static void TestarEquipe()
        {
            using var l = new Laboratorio(3);
            var plano = AbrirPlano(l, 1, 2);
            Marcar(l, 1, 0);
            var id = plano.id;
            l.Cair(2);
            l.Cair(1);
            Verificar(l.Host.golpes[l.Id(1)] is { pausa: true, objetivos: 1 }, "deve guardar a primeira etapa");
            l.Voltar(2);
            Verificar(l.salas[2].Local.squad == l.Id(1) && l.salas[2].GolpeAtual?.plano is
                { pausa: true, objetivos: 1, fase: Fase.Preparacao }, "o não líder voltou primeiro e perdeu a equipe/etapa");
            l.Voltar(1);
            l.Esperar(() => l.salas[2].GolpeAtual?.plano is { pausa: false, fase: Fase.Preparacao },
                "retomada em ordem inversa");
            Marcar(l, 1, 1);
            Verificar(l.Host.ledger.Assalto(id).fase == Fase.Execucao, "retomada sem repetir objetivo");
            Verificar(l.Host.GolpeAtual == null, "não expor plano a outro esquadrão");
        }
    }
}
