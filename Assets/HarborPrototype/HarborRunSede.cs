using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaSede sedeDaOrla;
        private readonly CostaSede.Configuracao clubeSolo = new();
        private bool editarGaragem;
        private int TelaDaSede(Vector3 pe)
        {
            if (car != null || EstouNaLancha || Mergulhando || session.UsesChaosRounds)
                return 0;
            if (CostaSede.Perto(pe, CostaSede.Clube))
                return 1;
            if (CostaSede.Perto(pe, CostaSede.Casa))
                return 2;
            return CostaSede.Perto(pe, CostaSede.Garagem) ? 3 : 0;
        }

        private bool UsarSede()
        {
            int tela = TelaDaSede(player.transform.position);
            if (tela == 0)
                return false;
            if (tela > 1 && (session.Online ? (session.FashionHomes & 1) == 0 : !jobs.Owned(0)))
                return false;
            editarGaragem = tela == 3;
            OpenOverlay(tela == 1 ? FieldOverlay.Sede : FieldOverlay.Decoracao);
            return true;
        }

        private CostaSede.Configuracao ClubeAtual => session?.Online == true ? session.ClubeDaSessao ?? clubeSolo : clubeSolo;

        private void AtualizarSede() => sedeDaOrla?.Apresentar(ClubeAtual,
            session.Online ? session.EstiloCasa : jobs.Account.estiloCasa,
            session.Online ? session.EstiloGaragem : jobs.Account.estiloGaragem);

        private void AlterarClube(int campo)
        {
            if (session.Online)
            {
                session.Request("sede_config", campo);
                return;
            }
            switch (campo)
            {
                case 0: clubeSolo.nome = (clubeSolo.nome + 1) % 4; break;
                case 1: clubeSolo.cor = (clubeSolo.cor + 1) % 4; break;
                case 2: clubeSolo.agenda = (clubeSolo.agenda + 1) % 3; break;
            }
            PlayerPrefs.SetInt("CostaNomeDoClube", clubeSolo.nome);
            PlayerPrefs.SetInt("CostaCorDoClube", clubeSolo.cor);
            PlayerPrefs.SetInt("CostaAgendaDoClube", clubeSolo.agenda);
            PlayerPrefs.Save();
        }

        private void DesenharSede()
        {
            DrawServiceFrame(CostaSede.Nome(ClubeAtual.nome), 340);
            GUI.Label(new Rect(22, 60, 570, 24), L("Today's plan · ", "Programação · ") + CostaSede.Agenda(ClubeAtual.agenda));
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && (!session.Online || session.AdministraClube);
            if (CostaUi.Button(new Rect(22, 105, 170, 40), L("Change name", "Trocar nome"), serviceButton))
                AlterarClube(0);
            if (CostaUi.Button(new Rect(210, 105, 170, 40), L("Change colors", "Trocar cores"), serviceButton))
                AlterarClube(1);
            if (CostaUi.Button(new Rect(398, 105, 188, 40), L("Change agenda", "Trocar programação"), serviceButton))
                AlterarClube(2);
            GUI.enabled = habilitado;
            EndServiceFrame();
        }

        private void DesenharDecoracao()
        {
            DrawServiceFrame(editarGaragem ? L("GARAGE DECOR", "DECORAÇÃO DA GARAGEM") : L("HOME DECOR", "DECORAÇÃO DA CASA"), 240);
            int escolhido = session.Online ? editarGaragem ? session.EstiloGaragem : session.EstiloCasa
                : editarGaragem ? jobs.Account.estiloGaragem : jobs.Account.estiloCasa;
            string[] estilos = { L("Sea green", "Verde-mar"), L("Terracotta", "Terracota"), L("Sky blue", "Azul-céu"), L("Sand", "Areia") };
            for (int i = 0; i < estilos.Length; i++)
            {
                string rotulo = i == escolhido ? $"✓ {estilos[i]}" : estilos[i];
                if (!CostaUi.Button(new Rect(22 + i * 143, 83, 130, 42), rotulo, serviceButton) || i == escolhido)
                    continue;
                if (session.Online)
                    session.Request(editarGaragem ? "decorar_garagem" : "decorar_casa", i);
                else
                    jobs.Ledger.DecorarImovel(jobs.Account, editarGaragem, i);
            }
            EndServiceFrame();
        }
    }
}
