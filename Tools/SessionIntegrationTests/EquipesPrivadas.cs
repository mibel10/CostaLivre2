using System.Linq;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarRecriacaoDeEquipe()
        {
            using var l = new Laboratorio(3);
            var dono = l.salas[1];
            var colega = l.salas[2];
            int id = l.Id(1);
            l.Formar(1, 2);
            dono.PedirPrivacidadeEsquadrao(true);
            l.Esperar(() => l.Host.politicasEsquadrao.TryGetValue(id, out var regra) && regra.Privado,
                "equipe fechada");
            dono.RequestSquad(0);
            l.Esperar(() => dono.Local.squad == 0 && colega.SquadRoster.Any(p => p.id == l.Id(2) &&
                p.liderEsquadrao == p.id && p.esquadraoPrivado), "liderança após a saída do fundador");

            void PreservarEquipe()
            {
                dono.RequestSquad(id);
                EsperarFilaEconomica(l, dono);
                Verificar(l.Par(1).Pose.squad == 0 && l.Host.politicasEsquadrao[id].Privado,
                    "não reabrir a equipe de outro líder ou com uma retomada pendente");
            }

            PreservarEquipe();
            l.Cair(2);
            PreservarEquipe();
            l.Voltar(2);
            Verificar(colega.Local.squad == id && l.Host.politicasEsquadrao[id].Lider == l.Id(2),
                "o último líder perdeu a própria equipe ao reconectar");
            PreservarEquipe();
            colega.RequestSquad(0);
            l.Esperar(() => colega.Local.squad == 0, "último membro saiu da equipe");

            dono.RequestSquad(id);
            EsperarFilaEconomica(l, dono);
            Verificar(l.Par(1).Pose.squad == id, "fundador impedido de criar equipe após dissolução da anterior");
            colega.RequestSquad(id);
            l.Esperar(() => colega.Local.squad == id, "nova equipe não herda privacidade da anterior");
            dono.PedirPrivacidadeEsquadrao(true);
            dono.RemoverDoEsquadrao(l.Id(2));
            l.Esperar(() => colega.Local.squad == 0, "saída do membro removido");
            dono.RequestSquad(0);
            l.Esperar(() => dono.Local.squad == 0, "último membro saiu voluntariamente");
            l.Formar(1, 2);
        }

        private static int FormarEquipePublicaSemFundador(Laboratorio l)
        {
            int grupo = l.Id(1);
            l.Formar(1, 2);
            l.salas[1].RequestSquad(0);
            l.Esperar(() => l.salas[1].Local.squad == 0 && l.salas[2].SquadRoster.Any(p =>
                p.id == l.Id(2) && p.squad == grupo && p.liderEsquadrao == p.id && !p.esquadraoPrivado),
                "membro restante lidera a equipe pública");
            Verificar(!l.Host.politicasEsquadrao.ContainsKey(grupo), "não há política explícita");
            return grupo;
        }

        private static void TestarLiderPublicoNaRetomada(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            int grupo = FormarEquipePublicaSemFundador(l);
            var ultimo = l.salas[2];

            l.Cair(2);
            Verificar(l.Host.disconnected.Values.Single().State.Pose.squad == grupo, "vínculo gravado pelo anfitrião");
            l.Voltar(2);
            Verificar(ultimo.Local.squad == grupo && l.Par(2).Pose.squad == grupo &&
                ultimo.SquadRoster.Any(p => p.id == l.Id(2) && p.liderEsquadrao == p.id && !p.esquadraoPrivado) &&
                !l.Host.politicasEsquadrao.ContainsKey(grupo), "o único líder da equipe pública perdeu o vínculo");
            ultimo.RequestSquad(0);
            l.Esperar(() => ultimo.Local.squad == 0, "saída voluntária do último membro");
            l.Cair(2);
            l.Voltar(2);
            Verificar(ultimo.Local.squad == 0 && !l.Host.EsquadraoOcupado(grupo),
                "retomada recriou a equipe já dissolvida");
            l.Host.RequestSquad(grupo);
            EsperarFilaEconomica(l, l.Host);
            Verificar(l.Host.Local.squad == 0, "um observador entrou na equipe já dissolvida");
        }

        private static void TestarLimitesDoLiderPublico()
        {
            using (var l = new Laboratorio(5))
            {
                int grupo = FormarEquipePublicaSemFundador(l);
                l.Cair(2);
                l.Formar(1, 0, 3, 4);
                l.Voltar(2);
                Verificar(l.salas[2].Local.squad == 0 && l.Host.SquadRoster.Count(p => p.squad == grupo) == 4,
                    "retomada abriu uma quinta vaga");
            }

            using (var l = new Laboratorio(3))
            {
                int grupo = FormarEquipePublicaSemFundador(l);
                l.Cair(2);
                var dono = l.salas[1];
                l.Formar(1);
                dono.PedirPrivacidadeEsquadrao(true);
                l.Esperar(() => dono.SquadRoster.Any(p => p.squad == grupo && p.esquadraoPrivado), "nova política privada");
                dono.RequestSquad(0);
                l.Esperar(() => dono.Local.squad == 0, "fim da participação do fundador");
                l.Voltar(2);
                Verificar(l.salas[2].Local.squad == 0 && l.Host.politicasEsquadrao[grupo].Privado,
                    "a antiga liderança pública substituiu a política nova");
            }

            using (var l = new Laboratorio(3))
            {
                int grupo = FormarEquipePublicaSemFundador(l);
                l.Cair(2);
                float fim = l.Host.disconnected.Values.Single().Expires;
                l.Esperar(() => l.Agora >= fim && l.Host.disconnected.Count == 0,
                    "expiração da reserva da liderança pública", 700, .5f);
                l.Host.RequestSquad(grupo);
                EsperarFilaEconomica(l, l.Host);
                Verificar(l.Host.Local.squad == 0 && !l.Host.EsquadraoOcupado(grupo),
                    "uma reserva expirada manteve a equipe aberta");
                var expirado = l.salas[2];
                l.Esperar(() =>
                {
                    PlayerPrefs.jogador = 2;
                    expirado.Tick(null);
                    return expirado.Status == CostaText.L("Your seat expired. Return to the same room to start from its spawn.",
                        "Sua vaga expirou. Volte pra mesma sala para entrar pelo ponto inicial.");
                }, "o anfitrião rejeita a tentativa de retomar a própria reserva expirada");
                Verificar(!expirado.Online && !l.Host.EsquadraoOcupado(grupo), "retomada expirada reabriu a equipe");
                l.Formar(1, 0);
            }
        }

        private static void TestarRetomadaConjunta(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            var dono = l.salas[1];
            var colega = l.salas[2];
            int id = l.Id(1);
            l.Formar(1, 2);
            dono.PedirPrivacidadeEsquadrao(true);
            l.Esperar(() => colega.SquadRoster.Any(p => p.squad == id && p.esquadraoPrivado),
                "equipe privada antes da interrupção");

            // Nenhuma campanha nem golpe em andamento. O anfitrião fica na sala, mas fora do grupo.
            l.Cair(2);
            l.Cair(1);
            l.Voltar(2);
            Verificar(colega.Local.squad == id && l.Par(2).Pose.squad == id,
                "o primeiro a reconectar perdeu a equipe enquanto o fundador tinha reserva");
            l.Host.RequestSquad(id);
            EsperarFilaEconomica(l, l.Host);
            Verificar(l.Host.Local.squad == 0 && l.Par(0).Pose.squad == 0,
                "equipe privada reabriu ao retomar");

            l.Voltar(1);
            l.Esperar(() => l.salas.All(s => s.SquadRoster.Count(p => p.squad == id && p.esquadraoPrivado &&
                p.liderEsquadrao == l.Host.politicasEsquadrao[id].Lider) == 2), "dupla e liderança nas três listas");
            Verificar(dono.Local.squad == id && colega.Local.squad == id && l.Host.disconnected.Count == 0,
                "dupla não convergiu após as duas retomadas");
            colega.EnviarSinalDeEquipe(SinalDeEquipe.Entrada);
            l.Esperar(() => dono.UltimoSinal.Tipo == SinalDeEquipe.Entrada, "sinal após a retomada da dupla");
            Verificar(l.Host.UltimoSinal.Expira == 0f, "sinal de equipe chegou ao observador");
        }

        private static void TestarEncontroDeEquipe(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            var dono = l.salas[1];
            var colega = l.salas[2];
            l.Posicionar(1, CostaBuildTuning.CityWorkshop);
            l.Formar(1, 2);
            dono.AbrirEncontro(true);
            l.Esperar(() => dono.EncontroAtual != null && colega.EncontroAtual?.id == dono.EncontroAtual.id,
                "encontro para o esquadrão");
            int primeiro = dono.EncontroAtual.id;
            Verificar(l.Host.EncontroAtual == null, "encontro de equipe apareceu para o anfitrião de fora");

            l.Cair(2);
            l.Cair(1);
            l.Voltar(1);
            l.Voltar(2);
            Verificar(dono.EncontroAtual?.id == primeiro && colega.EncontroAtual?.id == primeiro,
                "a queda temporária da dupla desfez o encontro");
            colega.RequestSquad(0);
            l.Esperar(() => colega.Local.squad == 0 && colega.EncontroAtual == null, "saída do colega");
            Verificar(dono.EncontroAtual?.id == primeiro, "um membro ainda conserva o encontro");

            // O fundador pode recriar a equipe usando o mesmo ID, inclusive no mesmo lote de comandos.
            dono.RequestSquad(0);
            dono.RequestSquad(l.Id(1));
            EsperarFilaEconomica(l, dono);
            l.Host.RequestSquad(l.Id(1));
            l.Esperar(() => l.Host.Local.squad == l.Id(1), "entrada de um novo colega");
            Verificar(l.Host.EncontroAtual == null && dono.EncontroAtual == null && l.Host.encontroHost == null,
                "a nova equipe herdou um encontro privado da anterior");

            dono.AbrirEncontro(true);
            l.Esperar(() => l.Host.EncontroAtual != null && l.Host.EncontroAtual.id != primeiro, "novo encontro privado");
            l.Host.RequestSquad(0);
            l.Esperar(() => l.Host.Local.squad == 0, "saída do novo colega");
            dono.RequestSquad(0);
            l.Esperar(() => dono.Local.squad == 0, "fim da segunda equipe");
            Verificar(l.Host.encontroHost == null, "o encontro de uma equipe dissolvida ocupou a oficina");

            l.Posicionar(0, CostaBuildTuning.CityWorkshop);
            l.Host.AbrirEncontro(false);
            l.Esperar(() => l.salas.All(s => s.EncontroAtual != null), "oficina liberada para encontro público");
            int publico = l.Host.EncontroAtual.id;
            l.Formar(1);
            dono.RequestSquad(0);
            l.Esperar(() => dono.Local.squad == 0, "saída durante encontro público");
            Verificar(l.salas.All(s => s.EncontroAtual?.id == publico), "dissolução cancelou o encontro público");
        }

        private static void TestarTrocaDeSinal(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            l.Formar(1, 2);
            l.Formar(0);
            var colega = l.salas[2];
            l.salas[1].EnviarSinalDeEquipe(SinalDeEquipe.Entrada);
            l.Esperar(() => colega.UltimoSinal.Tipo == SinalDeEquipe.Entrada, "primeiro sinal da equipe");
            float prazo = colega.UltimoSinal.Expira;
            EsperarFilaEconomica(l, colega);
            Verificar(colega.UltimoSinal.Expira == prazo, "o mesmo grupo perdeu o sinal no quadro seguinte");

            colega.RequestSquad(l.Id(0));
            l.Esperar(() => colega.Local.squad == l.Id(0), "troca direta de equipe");
            Verificar(l.Agora < prazo && colega.UltimoSinal.Expira == 0,
                "o marcador da equipe antiga continuou visível na equipe nova");
            l.Host.EnviarSinalDeEquipe(SinalDeEquipe.Espera);
            l.Esperar(() => colega.UltimoSinal.Tipo == SinalDeEquipe.Espera, "novo sinal do segundo grupo");
            l.Host.RemoverDoEsquadrao(l.Id(2));
            l.Esperar(() => colega.Local.squad == 0, "removido da segunda equipe");
            Verificar(colega.UltimoSinal.Expira == 0, "o sinal ficou pendente após remoção da equipe");
        }

        private static void TestarRetomadaDeConvite(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            var lider = l.salas[1];
            var convidado = l.salas[2];
            int id = l.Id(1);
            l.Formar(1, 0);
            lider.PedirPrivacidadeEsquadrao(true);
            l.Esperar(() => l.Host.politicasEsquadrao.TryGetValue(id, out var regra) && regra.Privado,
                "privacidade aplicada");

            float Convidar()
            {
                l.Esperar(() => l.Agora >= l.Par(1).ProximoConviteEquipe, "intervalo entre convites");
                lider.ConvidarParaEsquadrao(l.Id(2));
                l.Esperar(() => convidado.ConviteDeEsquadrao?.id == id, "convite recebido");
                return l.Par(2).ConviteEquipeAte;
            }

            float prazo = Convidar();
            for (int vez = 0; vez < 2; vez++)
            {
                l.Cair(2);
                l.Voltar(2);
                Verificar(l.Agora < prazo && convidado.ConviteDeEsquadrao is { segundos: > 0 }
                    && convidado.ConviteDeEsquadrao.grupo == id && l.Par(2).ConviteEquipeAte == prazo,
                    "o destinatário perdeu o convite válido ao voltar, ou ganhou prazo novo");
            }
            convidado.ResponderConviteEsquadrao(true);
            l.Esperar(() => convidado.Local.squad == id && convidado.ConviteDeEsquadrao == null,
                "entrada na equipe privada com o convite restaurado");
            convidado.RequestSquad(0);
            l.Esperar(() => convidado.Local.squad == 0, "saída voluntária");

            prazo = Convidar();
            l.Cair(2);
            l.Esperar(() => l.Agora >= prazo, "fim do prazo original", 160, .25f);
            l.Voltar(2);
            Verificar(convidado.ConviteDeEsquadrao == null && l.Par(2).ConviteEquipeDe == null,
                "convite expirado foi restaurado");

            void DevolverLideranca()
            {
                l.Host.PedirLiderEsquadrao(id);
                l.Esperar(() => lider.SquadRoster.Any(p => p.squad == id && p.liderEsquadrao == id), "liderança devolvida");
            }

            for (int caso = 0; caso < 2; caso++)
            {
                prazo = Convidar();
                l.Cair(2);
                lider.PedirLiderEsquadrao(l.Id(0));
                l.Esperar(() => l.Host.SquadRoster.Any(p => p.squad == id && p.liderEsquadrao == l.Id(0)),
                    "transferência de liderança durante a queda");
                if (caso == 1) DevolverLideranca();
                l.Voltar(2);
                Verificar(l.Agora < prazo && convidado.ConviteDeEsquadrao == null && l.Par(2).ConviteEquipeDe == null,
                    "convite privado foi restaurado após o autor perder a liderança");
                if (caso == 0) DevolverLideranca();
            }

            prazo = Convidar();
            l.Cair(2);
            l.Host.RequestSquad(0);
            l.Esperar(() => l.Host.Local.squad == 0, "saída do anfitrião da equipe");
            lider.RequestSquad(0);
            l.Esperar(() => lider.Local.squad == 0, "o autor encerrou a equipe");
            l.Formar(1);
            lider.PedirPrivacidadeEsquadrao(true);
            l.Esperar(() => lider.SquadRoster.Any(p => p.squad == id && p.esquadraoPrivado),
                "equipe recriada com o mesmo número");
            l.Voltar(2);
            Verificar(l.Agora < prazo && convidado.ConviteDeEsquadrao == null && l.Par(2).ConviteEquipeDe == null &&
                convidado.Local.squad == 0, "convite de equipe dissolvida foi restaurado");
            Convidar();
            convidado.ResponderConviteEsquadrao(true);
            l.Esperar(() => convidado.Local.squad == id && convidado.ConviteDeEsquadrao == null,
                "o convite novo funciona após recriar a equipe");
        }

        private static void TestarRetomadaSocial()
        {
            using var l = new Laboratorio(3);
            l.Formar(1);
            var dono = l.salas[1];
            dono.ConvidarParaEsquadrao(l.Id(2));
            dono.EnviarSinalDeEquipe(SinalDeEquipe.Espera);
            dono.SendChat("Vamos?");
            l.Esperar(() => l.salas[2].ConviteDeEsquadrao?.id == l.Id(1) && l.Par(1).NextSquadPing > 0
                && l.Par(1).NextChat > 0,
                "entrega do primeiro convite e sinal");
            float novoConvite = l.Par(1).ProximoConviteEquipe;
            float novoSinal = l.Par(1).NextSquadPing;
            float novoChat = l.Par(1).NextChat;
            l.Cair(1);
            l.Voltar(1);
            Verificar(l.Par(1).ProximoConviteEquipe == novoConvite && l.Par(1).NextSquadPing == novoSinal
                && l.Par(1).NextChat == novoChat,
                "a reconexão reiniciou os intervalos sociais");
            dono.ConvidarParaEsquadrao(l.Id(0));
            EsperarFilaEconomica(l, dono);
            Verificar(l.Agora < novoConvite && l.Host.ConviteDeEsquadrao == null &&
                l.Par(0).ConviteEquipeDe == null, "segundo convite antes do fim do intervalo");
            l.Esperar(() => l.Agora > novoConvite, "fim do intervalo");
            dono.ConvidarParaEsquadrao(l.Id(0));
            l.Esperar(() => l.Host.ConviteDeEsquadrao?.id == l.Id(1), "convite após o intervalo");
            l.Host.ResponderConviteEsquadrao(true);
            l.Esperar(() => l.Host.Local.squad == l.Id(1), "entrada após retomada do anfitrião da equipe");
        }
    }
}
