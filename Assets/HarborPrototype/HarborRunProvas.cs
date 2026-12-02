using UnityEngine;
using static CostaLivre.CostaText;
using Modo = CostaLivre.CostaProvas.Modo;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaProvas.Criador criadorSolo = new();
        private int colegaDaProva;
        private CostaProvas.Vista vistaProvaSolo;
        private CostaWorldBeacon farolDaProva;
        private int quadroDaVista = -1;
        private CostaProvas.Vista VistaProva
        {
            get
            {
                if (session.Online)
                    return session.ProvaRecebida;
                if (quadroDaVista != Time.frameCount)
                {
                    vistaProvaSolo = criadorSolo.Para(1, Time.unscaledTime);
                    quadroDaVista = Time.frameCount;
                }
                return vistaProvaSolo;
            }
        }
        private Vector3? CheckpointDaProva => VistaProva is { inscrito: true, acabou: false, expirou: false } vista ? vista.alvo : null;

        private void MostrarCheckpointDaProva()
        {
            Vector3? checkpoint = CheckpointDaTemporada ?? CheckpointDaProva;
            if (checkpoint.HasValue)
                farolDaProva ??= new CostaWorldBeacon(transform);
            farolDaProva?.Set(checkpoint);
            farolDaProva?.Update(Time.unscaledTime);
        }

        private bool EmModoLocal(Modo modo) => modo switch
        {
            Modo.Lancha => EstouNaLancha && (!session.Online || Lancha.piloto == session.Local.id),
            Modo.Carro => CanUseDrivingControls,
            _ => car == null && !EstouNaLancha && !Mergulhando && CurrentSeat < 0 && CurrentLift < 0
        };

        private void AtualizarProvaLocal()
        {
            if (!session.Online && criadorSolo.Publicado is { } prova && EmModoLocal(prova.modo) &&
                !inMenu && overlay == FieldOverlay.None && !pausedForFocus && !deathScreen.BlocksGameplay)
                criadorSolo.Atualizar(1, PosicaoDeProva(prova.modo), Time.unscaledTime);
        }

        private Vector3 PosicaoDeProva(Modo modo) => modo switch
        {
            Modo.Carro when car != null => car.Root.position,
            Modo.Lancha when EstouNaLancha => Lancha.pos,
            _ => player.transform.position
        };

        private void AcaoDaProva(string acao, int opcao = 0)
        {
            if (session.Online)
                session.Request("prova_" + acao, opcao);
            else
                switch (acao)
                {
                    case "nova": criadorSolo.Novo(1, (Modo)opcao); break;
                    case "ponto": criadorSolo.Editar(1, PosicaoDeProva(criadorSolo.Tipo), false); break;
                    case "apagar": criadorSolo.Editar(1, default, true); break;
                    case "publicar": criadorSolo.Publicar(1); break;
                    case "iniciar" when !temporadaSolo.Estado(PilotoSolo).ativo:
                        criadorSolo.Iniciar(1, Time.unscaledTime); break;
                }
        }

        private void DesenharProvas()
        {
            var vista = VistaProva;
            int eu = session.Online ? session.Local.id : 1;
            DrawServiceFrame(L("COURSE CREATOR", "CRIADOR DE PROVAS"), 343);
            if (vista == null || session.UsesChaosRounds)
            {
                EndServiceFrame();
                return;
            }
            if (vista.criador == eu || vista.criador == 0)
            {
                for (int i = 0; i < 3; i++)
                    if (CostaUi.Button(new Rect(22 + i * 188, 57, 180, 37), L("New · ", "Nova · ") + CostaProvas.Nome((Modo)i), serviceButton))
                        AcaoDaProva("nova", i);
            }
            if (!vista.publicado && vista.criador == eu)
            {
                GUI.Label(new Rect(22, 111, 568, 25), CostaProvas.Nome(vista.modo) + $" · {vista.gravados}/{CostaProvas.Maximo}");
                GUI.Label(new Rect(22, 194, 570, 25), L("Travel to each point and reopen Map › Courses.", "Vá até cada ponto e volte pelo Mapa › Provas."));
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && EmModoLocal(vista.modo) && vista.gravados < CostaProvas.Maximo;
                if (CostaUi.Button(new Rect(22, 144, 200, 38), L("Record here", "Gravar aqui"), serviceButton))
                {
                    AcaoDaProva("ponto");
                    CloseOverlay();
                }
                GUI.enabled = enabled && vista.gravados > 0;
                if (CostaUi.Button(new Rect(232, 144, 172, 38), L("Undo last", "Remover último"), serviceButton))
                    AcaoDaProva("apagar");
                GUI.enabled = enabled && vista.gravados >= 3;
                if (CostaUi.Button(new Rect(414, 144, 169, 38), L("Publish", "Publicar"), serviceButton))
                    AcaoDaProva("publicar");
                GUI.enabled = enabled;
            }
            if (vista.publicado)
            {
                GUI.Label(new Rect(22, 114, 570, 25), CostaProvas.Nome(vista.modo) + $" · {vista.quantidade} checkpoints");
                if ((vista.criador == eu || vista.convite || vista.inscrito) &&
                    CostaUi.Button(new Rect(22, 154, 255, 39), vista.inscrito ? L("Retry", "Tentar de novo") :
                        vista.convite ? L("Accept invitation", "Aceitar convite") : L("Test course", "Testar prova"), serviceButton))
                {
                    AcaoDaProva("iniciar", vista.criador);
                    cityMap.ClearWaypoint();
                    CloseOverlay();
                }
                if (vista.inscrito && !vista.acabou && !vista.expirou &&
                    CostaUi.Button(new Rect(298, 154, 285, 39), L("Follow checkpoints", "Seguir checkpoints"), serviceButton))
                {
                    cityMap.ClearWaypoint();
                    CloseOverlay();
                }
                if (vista.acabou || vista.outroTempo > 0)
                    GUI.Label(new Rect(22, 208, 570, 28), L($"Your time {vista.tempo:F2}s · Partner {vista.outroTempo:F2}s",
                        $"Seu tempo {vista.tempo:F2}s · Dupla {vista.outroTempo:F2}s"));
                if (session.Online && vista.criador == eu)
                    DesenharConviteDaProva();
            }
            if (CostaUi.Button(new Rect(22, 304, 560, 31), L("Coastal Championship", "Campeonato da Orla"), serviceButton))
                OpenOverlay(FieldOverlay.Temporada);
            EndServiceFrame();
        }

        private void DesenharConviteDaProva()
        {
            int primeiro = 0, seguinte = 0;
            string nome = "";
            foreach (var avatar in session.Players)
            {
                if (avatar.id == session.Local.id)
                    continue;
                if (primeiro == 0 || avatar.id < primeiro)
                    primeiro = avatar.id;
                if (avatar.id > colegaDaProva && (seguinte == 0 || avatar.id < seguinte))
                    seguinte = avatar.id;
                if (avatar.id == colegaDaProva)
                    nome = avatar.name;
            }
            if (primeiro == 0)
                return;
            if (CostaUi.Button(new Rect(22, 255, 276, 42), nome.Length == 0 ? L("Choose a friend", "Escolher amigo") : nome, serviceButton))
                colegaDaProva = seguinte == 0 ? primeiro : seguinte;
            if (nome.Length > 0 && CostaUi.Button(new Rect(312, 255, 270, 42), L("Invite to test", "Convidar para teste"), serviceButton))
                AcaoDaProva("convidar", colegaDaProva);
        }

        private string StatusDaProva()
        {
            var vista = VistaProva;
            if (vista == null)
                return "";
            if (vista.convite)
                return L("Course invite · open the map", "Convite de prova · abra o mapa");
            if (vista.inscrito && !vista.expirou && !vista.acabou)
                return L($"Checkpoint {vista.proximo + 1}/{vista.quantidade} · {vista.tempo:F1}s",
                    $"Checkpoint {vista.proximo + 1}/{vista.quantidade} · {vista.tempo:F1}s");
            return "";
        }
    }
}
