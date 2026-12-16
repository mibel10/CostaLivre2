using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private const int FootballPageSize = 5;
        private int footballPage;
        private bool leavingFootball, returnToFootballRoom;
        private bool lobbyDaLiga;
        private float nextFootballInput;
        private CostaFootballMatch.Action footballActions;

        private void OpenFootballLobby() => AbrirFutebol(false);

        private void AbrirFutebol(bool liga)
        {
            if (!session.Online || !enteredOnlineWorld || deathScreen.BlocksGameplay)
                return;
            inMenu = pauseMenu = false;
            menuStage.gameObject.SetActive(false);
            footballPage = 0;
            lobbyDaLiga = liga;
            OpenOverlay(FieldOverlay.Football);
        }

        private bool SyncFootballArena()
        {
            var interrupted = session.TakeInterruptedFootball();
            if (!leavingFootball && interrupted != null && football?.ContinueAgainstBot(interrupted) == true)
            {
                footballRewarded = false;
                footballActions = CostaFootballMatch.Action.None;
                return true;
            }
            CostaFootballMatch.View state = session.Online ? session.Football : null;
            if (state == null)
            {
                if (football?.Networked != true)
                    return false;
                football.Release();
                football = null;
                leavingFootball = false;
                footballActions = CostaFootballMatch.Action.None;
                if (session.Online && !inMenu)
                {
                    PositionCamera(false, true);
                    SetCursor(Application.isFocused);
                }
                return true;
            }
            if (football?.MatchId == state.id)
                return true;

            football?.Release();
            if (overlay != FieldOverlay.None)
                CloseOverlay();
            inMenu = pauseMenu = cityTitleVisible = false;
            menuStage.gameObject.SetActive(false);
            deathScreen.Cancel();
            leavingFootball = false;
            footballActions = CostaFootballMatch.Action.None;
            nextFootballInput = 0;
            SetCursor(false);
            football = new CostaBeachFootball(harbor, followCamera, state, session.FootballSide);
            return true;
        }

        private void UpdateNetworkFootball(Vector2 move, bool sprinting, CostaFootballMatch.Action actions)
        {
            if (football != null) football.PresentNetwork(session.Football, Time.unscaledDeltaTime);
            if (leavingFootball || football.Finished)
                return;

            footballActions = Application.isFocused ? footballActions | actions : CostaFootballMatch.Action.None;
            float now = Time.unscaledTime;
            if (now < nextFootballInput)
                return;
            nextFootballInput = now + .05f;
            Vector2 direction = Vector2.ClampMagnitude(move, 1f);
            if (session.FootballSide == 1)
                direction = -direction;
            session.SendFootballInput(direction, sprinting, footballActions);
            footballActions = CostaFootballMatch.Action.None;
        }

        private string FootballName(int id)
        {
            var roster = session.FootballRoster;
            for (int i = 0; i < roster.Count; i++)
            {
                var entry = roster[i];
                if (entry.id == id)
                    return entry.name;
            }
            return L("Player", "Jogador");
        }

        private void DrawFootballInvitation()
        {
            if (session?.Online != true || session.FootballInviteFrom == 0 || deathScreen.BlocksGameplay)
                return;
            string name = FootballName(session.FootballInviteFrom);
            string shortcut = CostaTouch.Available ? L("Open Pause", "Abra a pausa")
                : gamepad ? padBindings.Name(13) : "TAB";
            Rect safe = Screen.safeArea;
            float width = Mathf.Min(safe.width - 16f, 430f);
            Rect panel = new(safe.center.x - width * .5f, Screen.height - safe.yMax + 17f, width, 34f);
            GUI.Box(panel, name + L(" invited you to beach football · ",
                " convidou você para o futebol de areia · ") + shortcut);
        }

        private void DrawFootballLobby()
        {
            Rect safe = Screen.safeArea;
            float width = Mathf.Min(safe.width - 20f, 372f);
            float height = Mathf.Min(safe.height - 16f, 350f);
            float x = safe.center.x - width * .5f;
            float y = Screen.height - safe.center.y - height * .5f;
            GUI.Box(new Rect(x, y, width, height), lobbyDaLiga
                ? L("Waterfront league · 1v1", "Liga da Orla · 1x1") : L("Beach football · 1v1", "Futebol de areia · 1x1"));
            int from = session.FootballInviteFrom;
            if (from > 0)
            {
                string name = FootballName(from);
                GUI.Label(new Rect(x + 13f, y + 29f, width - 26f, 26f),
                    L("Invitation from ", "Convite de ") + name);
                float buttonWidth = (width - 32f) * .5f;
                if (CostaUi.Button(new Rect(x + 13f, y + 57f, buttonWidth, 33f),
                    L("Accept", "Aceitar"), GUI.skin.button))
                    session.Request("football_accept", from);
                if (CostaUi.Button(new Rect(x + 19f + buttonWidth, y + 57f, buttonWidth, 33f),
                    L("Decline", "Recusar"), GUI.skin.button))
                    session.Request("football_decline", from);
            }
            else
            {
                int invited = session.FootballInvited;
                string title = invited > 0 ? L("Waiting for ", "Aguardando ") + FootballName(invited)
                    : L("Invite someone from this room", "Convide alguém desta sala");
                GUI.Label(new Rect(x + 13f, y + 29f, width - 26f, 26f), title);
                DrawFootballRoster(x, y, width, height);
            }
            string notice = session.CurrentNotice;
            if (!string.IsNullOrEmpty(notice))
                GUI.Label(new Rect(x + 13f, y + height - 67f, width - 26f, 24f), notice);
            if (CostaUi.Button(new Rect(x + 13f, y + height - 39f, width - 26f, 29f),
                L("Back", "Voltar"), GUI.skin.button))
                CloseOverlay();
        }

        private void DrawFootballRoster(float x, float y, float width, float height)
        {
            int pageSize = Mathf.Clamp(Mathf.FloorToInt((height - 154f) / 33f), 1, FootballPageSize);
            var roster = session.FootballRoster;
            int count = Mathf.Max(0, roster.Count - 1);
            int last = Mathf.Max(0, (count - 1) / pageSize);
            footballPage = Mathf.Clamp(footballPage, 0, last);
            int skip = footballPage * pageSize;
            int row = 0;
            for (int i = 0; i < roster.Count && row < pageSize; i++)
            {
                var entry = roster[i];
                if (entry.id == session.Local?.id || skip-- > 0)
                    continue;
                if (CostaUi.Button(new Rect(x + 13f, y + 58f + row * 33f, width - 26f, 29f),
                    L("Invite ", "Convidar ") + entry.name, GUI.skin.button))
                    session.Request(lobbyDaLiga ? "football_liga" : "football_invite", entry.id);
                row++;
            }
            if (count == 0)
                GUI.Label(new Rect(x + 13f, y + 57f, width - 26f, 42f),
                    L("Waiting for another player.", "Aguardando outro jogador."));
            if (last > 0)
            {
                float navY = y + height - 94f;
                if (CostaUi.Button(new Rect(x + 13f, navY, 72f, 23f), "‹", GUI.skin.button))
                    footballPage = Mathf.Max(0, footballPage - 1);
                GUI.Label(new Rect(x + 91f, navY, width - 182f, 23f), $"{footballPage + 1} / {last + 1}");
                if (CostaUi.Button(new Rect(x + width - 85f, navY, 72f, 23f), "›", GUI.skin.button))
                    footballPage = Mathf.Min(last, footballPage + 1);
            }
        }
    }
}
