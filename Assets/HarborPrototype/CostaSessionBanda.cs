namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private CostaBanda bandaHost = new();
        internal CostaBanda.Vista BandaRecebida { get; private set; }

        internal void EnviarNota(int id, int nota) => Send(new Frame { type = "banda_nota", index = id, amount = nota });

        private bool PodeTocar(Peer peer, float agora) => !HostUsesChaosRounds && PodeCompetir(peer, agora) &&
            peer.MesaDoBairro == null && peer.Pose.vehicle < 0 && peer.Pose.parkourRace == 0 &&
            !peer.Pose.mergulhando && !barcoHost.ABordo(peer.Pose.id) && agora >= peer.DoorUntil;

        private bool ComandoDeBanda(Peer peer, Frame msg, float agora)
        {
            if (!msg.type.StartsWith("banda_", System.StringComparison.Ordinal))
                return false;
            if (msg.type == "banda_sair")
                bandaHost.Sair(peer.Pose.id);
            else if (PodeTocar(peer, agora))
            {
                int local = CostaBanda.Perto(peer.Pose.pos);
                if (local < 0 || !Supported(peer.Pose.pos))
                    return true;
                if (msg.type == "banda_inscrever" && msg.index / CostaBanda.Instrumentos == local && msg.index >= 0)
                    bandaHost.Inscrever(peer.Pose.id, local, msg.index % CostaBanda.Instrumentos, agora);
                else if (bandaHost.Para(agora)?.local == local)
                {
                    if (msg.type == "banda_iniciar")
                        bandaHost.Iniciar(peer.Pose.id, msg.index, agora);
                    else if (msg.type == "banda_nota")
                        bandaHost.Tocar(peer.Pose.id, msg.index, msg.amount, agora);
                }
            }
            return true;
        }

        private void AtualizarBandaHost(float agora)
        {
            var vista = bandaHost.Para(agora);
            if (vista == null)
                return;
            for (int i = 0; i < CostaBanda.Instrumentos; i++)
            {
                int id = vista.musicos[i];
                if (id == 0)
                    continue;
                Peer peer = peers.Find(p => p.Ready && p.Pose.id == id);
                if (peer == null || !PodeTocar(peer, agora) || CostaBanda.Perto(peer.Pose.pos) != vista.local)
                    bandaHost.Sair(id);
            }
            if (bandaHost.Atualizar(agora))
            {
                Peer lider = peers.Find(p => p.Ready && p.Pose.id == vista.lider);
                if (lider != null)
                    RegistrarNoticia(5, lider.Pose.name);
            }
        }
    }
}
