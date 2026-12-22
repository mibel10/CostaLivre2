using UnityEngine;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaSede sedeDaOrla;
        private readonly CostaSede.Configuracao clubeSolo = new();
        private bool editarGaragem;
        private int imovelDaSalaPendente = -1;
        private float esperarImovelDaSalaAte;

        private int ImovelDaSalaDisponivel(Vector3 ponto)
        {
            var local = session.Local;
            if (!session.Online || session.UsesChaosRounds || local == null || !local.playing ||
                local.wantedLevel > 0 || local.held > 0 || IsPolice || car != null ||
                EstouNaLancha || Mergulhando || CurrentSeat >= 0 || CurrentLift >= 0 ||
                vehicleMotion.Active || !grounded || Sliding || rollClock > 0f || ParkourActive)
                return -1;
            for (int imovel = 0; imovel < CostaCity.Estate.Length; imovel++)
                if ((session.FashionHomes & (1 << imovel)) == 0 && CostaSede.PertoDoImovel(ponto, imovel))
                    return imovel;
            return -1;
        }

        private bool TentarComprarImovelDaSala()
        {
            int imovel = ImovelDaSalaDisponivel(player.transform.position);
            if (imovel < 0) return false;
            if (imovelDaSalaPendente >= 0 && Time.unscaledTime < esperarImovelDaSalaAte) return true;
            int preco = CostaJobs.Prices[imovel];
            if (CurrentCash < preco)
                ShowWorldNotice(L("Insufficient cash", "Saldo insuficiente"));
            else if (!ConfirmarCompraImportante(CompraImportante.Imovel, imovel, 0, false, preco))
                ShowWorldNotice(L($"Vila {imovel + 1:00} · interact again to confirm ${preco:N0}.",
                    $"Vila {imovel + 1:00} · interaja de novo para confirmar ${preco:N0}."));
            else
            {
                imovelDaSalaPendente = imovel;
                esperarImovelDaSalaAte = Time.unscaledTime + 5f;
                session.Request("comprar_imovel", imovel);
                ShowWorldNotice(L("Waiting for the host to save the purchase…", "Aguardando o anfitrião salvar a compra…"));
            }
            return true;
        }

        private void ConfirmarImovelDaSala()
        {
            int imovel = imovelDaSalaPendente;
            if (imovel < 0) return;
            if (!session.Online)
            {
                imovelDaSalaPendente = -1;
                return;
            }
            if ((session.FashionHomes & (1 << imovel)) != 0)
            {
                imovelDaSalaPendente = -1;
                effects.Play(CostaEffects.Cue.Purchase);
                ShowWorldNotice(L($"Vila {imovel + 1:00} purchased", $"Vila {imovel + 1:00} comprada"));
            }
            else if (Time.unscaledTime >= esperarImovelDaSalaAte)
            {
                imovelDaSalaPendente = -1;
                ShowWorldNotice(L("The host did not confirm the purchase.", "O anfitrião não confirmou a compra."));
            }
        }

        private int TelaDaSede(Vector3 pe)
        {
            if (car != null || EstouNaLancha || Mergulhando || session.UsesChaosRounds)
                return 0;
            if (CostaSede.Perto(pe, CostaSede.Clube) ||
                IsSinglePlayer && CostaOrlaPorto.Clube.Dentro(pe.x,pe.y,pe.z,.15f))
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

        private void AtualizarSede()
        {
            ConfirmarImovelDaSala();
            sedeDaOrla?.Apresentar(ClubeAtual,
                session.Online ? session.EstiloCasa : jobs.Account.estiloCasa,
                session.Online ? session.EstiloGaragem : jobs.Account.estiloGaragem);
            if (linha02.Ativa) AtualizarLinha02();
        }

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
            PlayerPrefs.SetInt(CostaSlots.ChaveProgresso("CostaNomeDoClube"), clubeSolo.nome);
            PlayerPrefs.SetInt(CostaSlots.ChaveProgresso("CostaCorDoClube"), clubeSolo.cor);
            PlayerPrefs.SetInt(CostaSlots.ChaveProgresso("CostaAgendaDoClube"), clubeSolo.agenda);
            PlayerPrefs.Save();
        }

        private static int CasaMaisProximaDaSede(Vector3 pos, int propriedades)
        {
            if (!float.IsFinite(pos.x) || !float.IsFinite(pos.y) || !float.IsFinite(pos.z)) return -1;
            int escolhida = -1;
            float melhor = float.PositiveInfinity;
            for (int i = 0; i < CostaCity.Estate.Length; i++)
            {
                if ((propriedades & (1 << i)) == 0) continue;
                float distancia = (pos - CostaSede.EntradaDoImovel(i)).sqrMagnitude;
                if (distancia < melhor)
                {
                    melhor = distancia;
                    escolhida = i;
                }
            }
            return escolhida;
        }

        private int CasaParaMarcarNaSede() =>
            overlay == FieldOverlay.Sede && ContextoCriativo23 && grounded && !inMenu && !worldLoadFailed &&
            !photoActive && !pausedForFocus && !aplicativoSuspenso && Application.isFocused &&
            !pursuit && wantedLevel == 0 && !linha02.Ativa && !BecoAtivo && !EventoSantaLuzAtivo &&
            jobs?.Account != null && cityMap != null && player != null && TelaDaSede(player.transform.position) == 1
            ? CasaMaisProximaDaSede(player.transform.position, jobs.Account.properties) : -1;

        private bool MarcarCasaDaSede()
        {
            int casa = CasaParaMarcarNaSede();
            if (casa < 0 || cityMap.Waypoint.HasValue) return false;
            // Sem mexer no objetivo, no imóvel ou no save: só usa o marcador
            // normal, até o jogador chegar à entrada ou apagar pelo mapa.
            cityMap.Marcar(CostaSede.EntradaDoImovel(casa), L($"Home · Villa {casa + 1:00}", $"Minha casa · Vila {casa + 1:00}"));
            CloseOverlay();
            return true;
        }

        private void DesenharSede()
        {
            DrawServiceFrame(CostaSede.Nome(ClubeAtual.nome), 430);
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
            if (IsSinglePlayer && secondPlayer == null)
                DesenharLinha02();
            if (session.Online && session.LigaRecebida is { } liga)
            {
                string proxima = liga.rodada is >= 0 and < 3 ? CostaLigaDaOrla.Quadra(liga.rodada) :
                    L("Season complete", "Temporada concluída");
                GUI.Label(new Rect(22, 157, 575, 24), L("Waterfront league · ", "Liga da Orla · ") + proxima);
                int[] times = { 0, 1, 2 };
                System.Array.Sort(times, (a, b) =>
                {
                    int pontos = liga.pontos[b].CompareTo(liga.pontos[a]);
                    return pontos != 0 ? pontos : liga.saldo[b].CompareTo(liga.saldo[a]);
                });
                for (int pos = 0; pos < times.Length; pos++)
                {
                    int time = times[pos];
                    GUI.Label(new Rect(22, 185 + pos * 23, 570, 22),
                        $"{pos + 1}. {CostaLigaDaOrla.Bairro(time)}  ·  {liga.pontos[time]} pts  ·  " +
                        L($"{liga.gols[time]} goals", $"{liga.gols[time]} gols"));
                }
                if (!string.IsNullOrEmpty(liga.artilheiro))
                    GUI.Label(new Rect(22, 256, 560, 24), L("Top scorer · ", "Artilharia · ") + $"{liga.artilheiro} · {liga.golsDoArtilheiro}");
                if (liga.rodada < 3 && !liga.emAndamento &&
                    CostaUi.Button(new Rect(22, 288, 260, 36), L("Invite for league match", "Convidar para a rodada"), serviceButton))
                    AbrirFutebol(true);
                if (liga.rodada == 3 && session.AdministraClube &&
                    CostaUi.Button(new Rect(22, 288, 260, 36), L("New season", "Nova temporada"), serviceButton))
                    session.Request("liga_reiniciar");
            }
            if (CostaUi.Button(new Rect(307, 288, 279, 36), L("Play beach football", "Jogar futebol de areia"), serviceButton))
            {
                if (session.Online)
                    AbrirFutebol(false);
                else
                {
                    CloseOverlay();
                    futebolDaSedeSolo = true;
                    StartSoloFootball();
                }
            }
            int casaDaSede = CasaParaMarcarNaSede();
            if (overlay == FieldOverlay.Sede &&
                CostaUi.Button(new Rect(22, 337, casaDaSede < 0 ? 564 : 274, 34), L("Mark the waterfront bar", "Marcar o Boteco da Orla"), serviceButton))
            {
                cityMap.MarcarBoteco();
                CloseOverlay();
            }
            if (overlay == FieldOverlay.Sede && casaDaSede >= 0)
            {
                bool gpsOcupado = cityMap.Waypoint.HasValue;
                GUI.enabled = habilitado && !gpsOcupado;
                if (CostaUi.Button(new Rect(312, 337, 274, 34), gpsOcupado
                    ? L("Clear GPS to route home", "Limpe o GPS para marcar casa")
                    : L($"Mark home · Villa {casaDaSede + 1:00}", $"Marcar casa · Vila {casaDaSede + 1:00}"), serviceButton))
                    MarcarCasaDaSede();
                GUI.enabled = habilitado;
            }
            if (overlay == FieldOverlay.Sede &&
                CostaUi.Button(new Rect(22, 381, 564, 34), L("Band rehearsal and concerts", "Ensaio e shows"), serviceButton))
                AbrirBanda(0);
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
