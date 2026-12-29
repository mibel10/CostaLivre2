using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaEncontros.Tema temaDoEncontro;
        private CostaEncontros.Avaliacao? julgamentoDoEncontro;
        private int carroJulgadoNoEncontro, rivalEmExibicao, expositorEmExibicao, eventoEmExibicao, carroEmExibicao;
        private long preparoEmExibicao;
        private bool quadroPendenteDoEncontro;
        private float proximoQuadroDoEncontro, ultimoQuadroDoEncontro;
        private string chaveRecordeDoEncontro;

        private void ConstruirPatioDoEncontro()
        {
            PlacaDomingoDaMare();
            Vector3 ponto = CostaEncontros.Ponto;
            var verde = new Color(.25f, .91f, .74f);
            var fundo = new Color(.07f, .13f, .17f);
            // Bordas planas e placa sem colisão: o pátio carrega com a oficina
            // e não ocupa a boca da avenida, nem bloqueia o guincho ou pedestres.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                harbor.BatchDecoration(ponto + new Vector3(0, .072f, lado * 1.62f), new(1.95f, .014f, .09f), verde);
                harbor.BatchDecoration(ponto + new Vector3(lado * .975f, .072f, 0), new(.09f, .014f, 3.25f), verde);
            }
            Vector3 placa = ponto + new Vector3(-.61f, 2.06f, -1.84f);
            harbor.Box("Placa do Pátio Costeiro", placa, new(.11f, .64f, 2.75f), fundo, false, bake: false);
            harbor.Sign("PÁTIO COSTEIRO", placa + Vector3.right * .065f, .126f, verde, -90f);
            harbor.NeonTrim(placa + new Vector3(.062f, .278f, 0), new(.04f, .042f, 2.63f), verde);
        }

        private bool PodeAbrirEncontro(Vector3 pos) =>
            !CenaLocalIsolada && session != null && !session.UsesChaosRounds && !vehicleMotion.Active &&
            CurrentLift < 0 && CurrentSeat < 0 && CostaEncontros.NoPatio(pos) &&
            (session.Online ? session.EncontroDisponivel && session.Local is { playing: true, held: <= 0 }
                : IsSinglePlayer) &&
            (car == null || CanUseDrivingControls && car.Speed <= .5f);

        private bool UsarEncontroAutomotivo()
        {
            if (AbrirDomingoDaMare()) return true;
            if (!PodeAbrirEncontro(player.transform.position)) return false;
            painelDomingo = false;
            julgamentoDoEncontro = null;
            chaveRecordeDoEncontro = ChaveRecordeDoEncontro();
            rivalEmExibicao = expositorEmExibicao = carroEmExibicao = -1;
            eventoEmExibicao = 0;
            OpenOverlay(FieldOverlay.Encontros);
            return true;
        }

        private int CarroInscritoEmPotencial()
        {
            if (!CanUseDrivingControls || cars == null) return -1;
            int id = Array.IndexOf(cars, car);
            return CostaEncontros.Admite(id, (int)(CurrentOwnedVehicles & ((1L << CostaVehicle.NetworkGarageSize) - 1L)), car.SignedSpeed, car.Wrecked || car.FuelBurning)
                ? id : -1;
        }

        private void ExibirCarroDoEncontro(int id, long preparo)
        {
            if (id == carroEmExibicao && (id < 0 || preparoEmExibicao == preparo)) return;
            carroEmExibicao = id;
            preparoEmExibicao = preparo;
            quadroPendenteDoEncontro = id >= 0;
            proximoQuadroDoEncontro = 0f;
            ultimoQuadroDoEncontro = Time.unscaledTime;
            SetupVehiclePreview(id, preparo);
        }

        private void AtualizarCameraDoEncontro()
        {
            if (painelDomingo ? !PertoDomingo || !DomingoAberto : !PodeAbrirEncontro(player.transform.position))
            {
                CloseOverlay();
                return;
            }

            if (workshopCamera == null || workshopImage == null) return;
            bool recuperarImagem = !workshopImage.IsCreated();
            if (recuperarImagem)
            {
                float agora = Time.unscaledTime;
                if (!Application.isFocused || agora < proximaRecuperacaoDaOficina)
                {
                    workshopCamera.enabled = false;
                    return;
                }
                if (!workshopImage.Create())
                {
                    proximaRecuperacaoDaOficina = agora + .5f;
                    workshopCamera.enabled = false;
                    return;
                }
                proximaRecuperacaoDaOficina = 0f;
            }
            bool animar = !Application.isMobilePlatform && !menu.ReduzirMovimento;
            if (recuperarImagem || quadroPendenteDoEncontro || animar && Time.unscaledTime >= proximoQuadroDoEncontro)
            {
                quadroPendenteDoEncontro = false;
                float agora = Time.unscaledTime;
                if (animar) previewSpin = Mathf.Repeat(previewSpin + Mathf.Clamp(agora - ultimoQuadroDoEncontro, 0f, .1f) * 22f, 360f);
                ultimoQuadroDoEncontro = agora;
                proximoQuadroDoEncontro = agora + .05f;
                UpdateShowroomCamera(animar: false);
            }
            else workshopCamera.enabled = false;
        }

        private static string NomeTemaDoEncontro(CostaEncontros.Tema tema) => tema switch
        {
            CostaEncontros.Tema.Original => L("Original", "Original"),
            CostaEncontros.Tema.Noite => L("Neon night", "Noite de neon"),
            _ => L("Custom", "Personalizado")
        };

        private static string DicaTemaDoEncontro(CostaEncontros.Tema tema) => tema switch
        {
            CostaEncontros.Tema.Original => L("Factory color, no neon or wrap. Matte finish can earn detail points.",
                "Cor de fábrica, sem neon ou vinil. Acabamento fosco vale pontos de detalhe."),
            CostaEncontros.Tema.Noite => L("Earn points for neon, lights, gloss and a coordinated wrap.",
                "Some pontos no neon, nos faróis, no brilho e no envelopamento."),
            _ => L("Combine custom color, wheels, wrap, lights and finish.",
                "Combine cor própria, rodas, vinil, faróis e acabamento.")
        };

        private static string NomeCarroDoEncontro(int id) => CostaDealership.FindListing(id, out var item)
            ? item.Name : L("Vehicle", "Veículo");

        private void DesenharEncontroAutomotivo()
        {
            DrawServiceFrame(painelDomingo ? L("SUNDAY CAR MEET · MARÉ", "ENCONTRO DE DOMINGO · MARÉ") :
                L("COASTAL YARD · CAR MEET", "PÁTIO COSTEIRO · ENCONTRO AUTOMOTIVO"), 468, rodape: true);
            if (overlay == FieldOverlay.Encontros)
            {
                if (painelDomingo) DesenharDomingoDaMare();
                else if (session.Online) DesenharEncontroEmSala();
                else DesenharEncontroComJuri();
            }
            EndServiceFrame();
        }

        private string ChaveRecordeDoEncontro() =>
            CostaSlots.ChaveProgresso("CostaRecordeDoEncontro" + (int)temaDoEncontro);

        private void DesenharEncontroComJuri()
        {
            int id = CarroInscritoEmPotencial();
            int recorde = Mathf.Clamp(CostaPreferencias.GetInt(chaveRecordeDoEncontro), 0, CostaEncontros.NotaMaxima);
            for (int i = 0; i < CostaEncontros.TotalTemas; i++)
            {
                var tema = (CostaEncontros.Tema)i;
                if (CostaUi.Button(new Rect(14 + 198 * i, 51, 191, 34),
                    (tema == temaDoEncontro ? "● " : "") + NomeTemaDoEncontro(tema), serviceButton,
                    focusId: 0x3D5100 + i) && tema != temaDoEncontro)
                {
                    temaDoEncontro = tema;
                    julgamentoDoEncontro = null;
                    chaveRecordeDoEncontro = ChaveRecordeDoEncontro();
                    recorde = Mathf.Clamp(CostaPreferencias.GetInt(chaveRecordeDoEncontro), 0, CostaEncontros.NotaMaxima);
                }
            }

            GUI.Label(new Rect(14, 88, 587, 46), DicaTemaDoEncontro(temaDoEncontro), serviceButton);
            if (CostaUi.Button(new Rect(14, 141, 207, 36), (rivalEmExibicao < 0 ? "✓ " : "") +
                (id >= 0 ? NomeCarroDoEncontro(id) : L("My vehicle", "Meu veículo")), serviceButton, focusId: 0x3D5110))
                rivalEmExibicao = -1;
            for (int i = 0; i < CostaEncontros.Vitrine.Length; i++)
            {
                var rival = CostaEncontros.Vitrine[i];
                int nota = CostaEncontros.NotaDaVitrine(temaDoEncontro, i).Total;
                if (CostaUi.Button(new Rect(14, 181 + 42 * i, 207, 36),
                    (rivalEmExibicao == i ? "✓ " : "") + $"{rival.Nome} · {nota}", serviceButton,
                    focusId: 0x3D5111 + i))
                    rivalEmExibicao = i;
            }
            if (rivalEmExibicao >= 0)
            {
                var rival = CostaEncontros.Vitrine[rivalEmExibicao];
                ExibirCarroDoEncontro(rival.Carro, rival.Preparo);
                GUI.Label(new Rect(234, 315, 364, 25),
                    L($"Judge's reference · {NomeCarroDoEncontro(rival.Carro)}",
                        $"Referência do júri · {NomeCarroDoEncontro(rival.Carro)}"), serviceButton);
            }
            else
                ExibirCarroDoEncontro(id, id >= 0 ? car.Build : 0);

            if (workshopImage != null)
                GUI.DrawTexture(new Rect(231, 134, 370, 180), workshopImage, ScaleMode.ScaleToFit);
            else if (id < 0)
                GUI.Label(new Rect(231, 149, 370, 90),
                    L("Bring a vehicle from your own garage and park on the marked outline.",
                        "Traga um veículo da sua garagem e pare dentro da marcação."), serviceButton);

            bool ativo = GUI.enabled;
            GUI.enabled = ativo && id >= 0 && jobs.Ledger.Disponivel;
            if (CostaUi.Button(new Rect(14, 325, 207, 44), L("Enter for judging", "Inscrever e julgar"),
                serviceButton, focusId: 0x3D5120))
            {
                Vector2 dano = car.Damage;
                var avaliacao = CostaEncontros.Julgar(temaDoEncontro, car.Build, dano.x, dano.y, car.TireMask, car.GlassMask);
                julgamentoDoEncontro = avaliacao;
                carroJulgadoNoEncontro = id;
                rivalEmExibicao = -1;
                if (avaliacao.Total > recorde)
                {
                    recorde = avaliacao.Total;
                    CostaPreferencias.SetInt(chaveRecordeDoEncontro, recorde);
                    CostaPreferencias.Save();
                }
            }
            GUI.enabled = ativo;
            if (julgamentoDoEncontro is { } placar)
            {
                int posicao = CostaEncontros.Classificacao(temaDoEncontro, placar.Total);
                GUI.Label(new Rect(225, 349, 377, 30),
                    L($"#{posicao} · {NomeCarroDoEncontro(carroJulgadoNoEncontro)} · {placar.Total}/100",
                        $"{posicao}º · {NomeCarroDoEncontro(carroJulgadoNoEncontro)} · {placar.Total}/100"), serviceButton);
                GUI.Label(new Rect(225, 382, 377, 60),
                    L($"Identity {placar.Identidade}/40 · Details {placar.Detalhes}/30 · Condition {placar.Estado}/30",
                        $"Identidade {placar.Identidade}/40 · Detalhes {placar.Detalhes}/30 · Estado {placar.Estado}/30"), serviceButton);
            }
            GUI.Label(new Rect(14, 378, 207, 50), L($"Personal best: {recorde}/100", $"Seu recorde: {recorde}/100"), serviceButton);
            if (CostaPreferencias.SomenteNestaSessao)
                GUI.Label(new Rect(14, 426, 207, 31), L("Record for this session only", "Recorde só nesta sessão"), serviceButton);
        }

        private void DesenharEncontroEmSala()
        {
            var vista = session.EncontroAtual;
            var local = session.Local;
            if (local == null) return;
            if (vista == null)
            {
                ExibirCarroDoEncontro(-1, 0);
                bool publico = local.id == session.IdAnfitriao;
                bool equipe = local.squad > 0 && Array.Exists(session.SquadRoster, p =>
                    p?.id == local.id && p.liderEsquadrao == local.id);
                GUI.Label(new Rect(20, 70, 576, 78),
                    L("Open a meet. Two owners must register before voting starts. Only players at the yard can vote.",
                        "Abra um encontro. A votação começa com pelo menos dois donos inscritos. Só quem está no pátio pode votar."), serviceButton);
                bool ativo = GUI.enabled;
                GUI.enabled = ativo && publico;
                if (CostaUi.Button(new Rect(30, 185, 270, 49), L("Open public meet", "Abrir encontro público"),
                    serviceButton, focusId: 0x3D5130))
                    session.AbrirEncontro(false);
                GUI.enabled = ativo && equipe;
                if (CostaUi.Button(new Rect(316, 185, 270, 49), L("Squad-only meet", "Só para o esquadrão"),
                    serviceButton, focusId: 0x3D5131))
                    session.AbrirEncontro(true);
                GUI.enabled = ativo;
                GUI.Label(new Rect(20, 259, 575, 69),
                    L("The host or a squad leader can open a meet. Park your own vehicle to register it.",
                        "O anfitrião ou líder do esquadrão pode abrir um encontro. Pare um veículo seu para inscrevê-lo."), serviceButton);
                return;
            }
            if (vista.id != eventoEmExibicao)
            {
                eventoEmExibicao = vista.id;
                expositorEmExibicao = -1;
            }
            string fase = vista.fase == 0 ? L("Registration", "Inscrições") : vista.fase == 1
                ? L("Voting", "Votação") : L("Results", "Resultado");
            GUI.Label(new Rect(14, 49, 586, 34), $"{fase} · {vista.segundos}s · {vista.expositores.Length}/{CostaSession.LimiteExposicao}", serviceButton);
            int maior = 0;
            CostaSession.Expositor escolhido = null;
            foreach (var item in vista.expositores)
                if (item != null && item.carro >= 0 && item.carro < CostaVehicle.NetworkGarageSize &&
                    CostaDealership.FindListing(item.carro, out _))
                {
                    maior = Math.Max(maior, item.votos);
                    if (escolhido == null || item.id == expositorEmExibicao) escolhido = item;
                }
            if (escolhido != null)
                expositorEmExibicao = escolhido.id;
            for (int i = 0; i < vista.expositores.Length; i++)
            {
                var item = vista.expositores[i];
                if (item == null || !CostaDealership.FindListing(item.carro, out _)) continue;
                bool venceu = vista.fase == 2 && maior > 0 && item.votos == maior;
                string marca = venceu ? "★ " : item.id == expositorEmExibicao ? "✓ " : "";
                string votos = vista.fase == 2 ? $" · {item.votos}" : "";
                if (CostaUi.Button(new Rect(14, 93 + 40 * i, 211, 35), marca + item.nome + votos, serviceButton,
                    focusId: 0x3D5140 + i))
                {
                    expositorEmExibicao = item.id;
                    escolhido = item;
                }
            }
            if (escolhido != null)
            {
                ExibirCarroDoEncontro(escolhido.carro, escolhido.preparo);
                GUI.Label(new Rect(234, 289, 366, 47), NomeCarroDoEncontro(escolhido.carro), serviceButton);
            }
            else
            {
                ExibirCarroDoEncontro(-1, 0);
                GUI.Label(new Rect(231, 139, 368, 109), L("Waiting for the first exhibit", "Aguardando o primeiro expositor"), serviceButton);
            }
            if (workshopImage != null)
                GUI.DrawTexture(new Rect(233, 93, 366, 192), workshopImage, ScaleMode.ScaleToFit);

            bool enabled = GUI.enabled;
            if (vista.fase == 0)
            {
                GUI.enabled = enabled && !vista.inscrito && CarroInscritoEmPotencial() >= 0;
                if (CostaUi.Button(new Rect(234, 348, 366, 42), vista.inscrito
                    ? L("Registered", "Inscrito") : L("Register parked vehicle", "Inscrever veículo estacionado"),
                    serviceButton, focusId: 0x3D5150))
                    session.InscreverNoEncontro(vista.id);
                GUI.enabled = enabled;
                GUI.Label(new Rect(231, 398, 369, 46),
                    L("Own the vehicle, stop and stay in the driver's seat.", "O veículo deve ser seu. Pare e fique no banco do motorista."), serviceButton);
            }
            else if (vista.fase == 1)
            {
                GUI.enabled = enabled && !vista.votou && escolhido != null && escolhido.id != local.id;
                if (CostaUi.Button(new Rect(234, 348, 366, 42), vista.votou ? L("Vote cast", "Voto registrado") :
                    L("Vote for selected vehicle", "Votar no veículo selecionado"), serviceButton, focusId: 0x3D5151))
                    session.VotarNoEncontro(vista.id, escolhido.id);
                GUI.enabled = enabled;
                string dicaVoto = vista.votou ? L("Vote saved. Wait for the results.", "Voto registrado. Aguarde o resultado.")
                    : escolhido == null ? L("Select a vehicle to vote.", "Selecione um veículo para votar.")
                    : escolhido.id == local.id ? L("This one is yours. Pick another vehicle.", "Este é seu. Escolha outro veículo.")
                    : L("One vote per player.", "Um voto por jogador.");
                GUI.Label(new Rect(231, 398, 369, 46), dicaVoto, serviceButton);
            }
            else
                GUI.Label(new Rect(234, 347, 366, 55), maior > 0
                    ? L("★ Most voted", "★ Mais votados") : L("No votes this round", "A rodada terminou sem votos"), serviceButton);
        }
    }
}
