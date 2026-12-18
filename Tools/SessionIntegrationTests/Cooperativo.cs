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

        private static void TestarVotacaoDeCena()
        {
            using var l = new Laboratorio(3);
            l.Formar(1, 2);
            l.salas[1].PedirGolpe(3);
            l.Esperar(() => l.salas[1].GolpeAtual?.plano?.alvo == 3, "Mar Negro");
            AcaoConfirmada(l, 1, Acao.Pronto);
            AcaoConfirmada(l, 2, Acao.Pronto);
            AcaoConfirmada(l, 1, Acao.Iniciar);
            l.Esperar(() => l.salas[2].GolpeAtual?.plano?.fase == Fase.Preparacao, "cena no cliente");
            var revisao = l.salas[1].GolpeAtual.plano.revisao;
            l.salas[1].ComandarGolpe(Acao.PularCena);
            l.salas[1].ComandarGolpe(Acao.PularCena);
            l.Esperar(() => l.salas[2].GolpeAtual.votosCena == 1, "voto único do líder");
            l.salas[2].ComandarGolpe(Acao.PularCena);
            l.Esperar(() => l.salas[1].GolpeAtual.votosCena == 3 && l.salas[2].GolpeAtual.votosCena == 3,
                "consenso dos participantes");
            Verificar(l.salas[1].GolpeAtual.plano.revisao == revisao, "voto alterou o progresso");
        }

        private static void TestarEquipe(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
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
            l.Esperar(() => l.salas[1].GolpeAtual?.plano?.fase == Fase.Execucao &&
                l.salas[2].GolpeAtual?.plano?.fase == Fase.Execucao, "retomada da execução nos clientes");
            for (int i = 1; i <= 2; i++)
            {
                var vista = l.salas[i].GolpeAtual;
                Verificar(vista.membro == plano.Indice(l.Par(i).ResumeKey) &&
                    vista.plano.membros.Select(m => m.chave).SequenceEqual(new[] { "p0", "p1" }),
                    "após retomar, a equipe vê aliases e preserva o lugar de cada membro");
            }
            Verificar(l.Host.GolpeAtual == null, "não expor plano a outro esquadrão");
        }

        private static void TestarRecibos()
        {
            using var l = new Laboratorio(4);
            var h = l.Host;
            var inicio = AbrirPlano(l, 0, 1, 2, 3);
            Marcar(l,0,0);
            Marcar(l,0,1);
            Marcar(l,0,0);
            Marcar(l,0,1);
            Marcar(l,0,2);
            var plano = h.golpes[l.Id(0)];
            Verificar(plano.fase == Fase.Fuga, "objetivos da equipe não concluíram a etapa");
            for (int i = 0; i < 4; i++) l.Posicionar(i, PontoDoPlano(plano, 0) + Vector3.right * (i - 1.5f));
            l.Esperar(() => l.salas.All(s => s.Local.wantedLevel == 0), "fim da procura", 300, .2f);
            // Sair depois de confirmar desfaz só aquela marca, sem desautorizar
            // o colega. A volta permite nova confirmação antes do crédito.
            AcaoConfirmada(l, 0, Acao.Extrair);
            AcaoConfirmada(l, 1, Acao.Extrair);
            l.Posicionar(0, PontoDoPlano(plano, 0) + Vector3.right * 7f);
            l.Esperar(() => l.salas[1].GolpeAtual is { feitos: 1 }, "marca de quem saiu revogada");
            var revogado = h.ledger.Assalto(inicio.id);
            Verificar(!revogado.membros[0].extraido && revogado.membros[1].extraido &&
                revogado.fase == Fase.Fuga, "revogação durável e isolada");
            l.Posicionar(0, PontoDoPlano(plano, 0) - Vector3.right * 1.5f);
            AcaoConfirmada(l, 0, Acao.Extrair);
            AcaoConfirmada(l, 2, Acao.Extrair);
            l.Par(0).Account.cash = CostaLedger.Limit;
            var chaves = Enumerable.Range(0,4).Select(i => l.Par(i).ResumeKey).ToArray();
            var saldos = Enumerable.Range(0,4).Select(i => l.Par(i).Credits).ToArray();
            var s = l.salas[3];
            l.Esperar(() => s.GolpeAtual.plano.revisao == h.golpes[l.Id(0)].revisao, "revisão antes da extração");
            l.gravacoesRestantes = 0;
            s.ComandarGolpe(Acao.Extrair);
            l.Esperar(() => l.errosDeDisco > 0, "falha ao salvar extração");
            Verificar(h.ledger.Assalto(inicio.id).fase == Fase.Fuga &&
                chaves.All(c => h.ledger.Recebivel(c) == 0), "extração não gravada não pode gerar créditos");
            // Use uma segunda cópia isolada do último checkpoint. Na versão
            // anterior, a extração podia ter pago o bônus fora do journal.
            var legado = new CostaLedger(l.caminho, _ => true);
            int revisaoLegada = legado.Assalto(inicio.id).revisao;
            l.gravacoesRestantes = 1;
            s.ComandarGolpe(Acao.Extrair);
            s.ComandarGolpe(Acao.Extrair);
            l.Esperar(() => l.errosDeDisco > 1, "interrupção após gravar a extração");
            Verificar(h.ledger.Assalto(inicio.id).fase == Fase.PagamentoPendente, "extração não persistida");
            Verificar(Enumerable.Range(0,4).All(i => l.Par(i).Credits == saldos[i]), "saldo avançou apesar da falha");
            // O host não consegue realizar novas gravações. A próxima instância usa o mesmo journal temporário.
            var livro = new CostaLedger(l.caminho);
            Verificar(livro.ResolverAssalto(inicio.id), "reconciliação do resultado");
            int bonus = CostaHeistCoopRegras.BonusEquipeIntacta(Premio(plano), 4, true, true);
            int cota = Premio(plano) / 4 + bonus;
            var pendente = h.ledger.Assalto(inicio.id);
            Verificar(legado.SalvarAssalto(pendente, revisaoLegada) && legado.ResolverAssalto(inicio.id),
                "conciliação do plano legado sem recibo extra");
            Verificar(chaves.All(c => legado.Recebivel(c) == cota - bonus),
                "não recriar bônus de versões anteriores");
            for (int i = 0; i < 4; i++)
                Verificar(livro.Recebivel(chaves[i]) == cota, $"direito com apoio: esperado {cota}, obtido {livro.Recebivel(chaves[i])}");
            livro.PagarRecebiveis(16);
            Verificar(livro.Recebivel(chaves[0]) == cota, "carteira cheia não pode perder o direito");
            var titular = livro.Get(chaves[0]);
            Verificar(livro.Apply(titular, CostaLedger.Operation.Deposit, cota), "liberar saldo");
            livro = new CostaLedger(l.caminho);
            for (int t = 0; t < 3; t++)
            {
                Verificar(livro.ResolverAssalto(inicio.id), "conciliação idempotente");
                livro.PagarRecebiveis(16);
                livro = new CostaLedger(l.caminho);
            }
            for (int i = 0; i < 4; i++)
            {
                var conta = livro.Get(chaves[i]);
                Verificar(conta.cash + (long)conta.personal == saldos[i] + (long)cota && conta.heists.concluidos == 1 &&
                    conta.heists.furtivos == 1 && livro.Recebivel(chaves[i]) == 0, "valor ou consequência em duplicidade");
            }
        }
    }
}
