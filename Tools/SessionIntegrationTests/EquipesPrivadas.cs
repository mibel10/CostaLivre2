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
            l.Esperar(() => dono.Local.squad == 0, "fundador saiu da equipe");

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
            if (colega.Local.squad != 0)
            {
                colega.RequestSquad(0);
                l.Esperar(() => colega.Local.squad == 0, "último membro saiu da equipe");
            }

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
