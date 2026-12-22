using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Friends;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Notifications;
using Unity.Services.Friends.Options;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    /// <summary>
    /// Fachada client-side para UGS Friends. Amizades, presença e convites passam pelo UGS;
    /// a validação da partida continua autoritativa no anfitrião via CostaWire.
    /// </summary>
    internal static class CostaFriends
    {
        private const long InviteLifetimeMs = CostaInviteLedger.LifetimeMs;
        private const long MaxInviteClockSkewMs = 30 * 1000;
        [Serializable]
        internal sealed class RoomInviteMessage
        {
            public RoomInviteMessage() { }

            public string type;
            public string code;
            public string roomName;
            public string eventId;
            public long sentUtcMs;
        }

        [Serializable]
        private sealed class PresenceActivity
        {
            public PresenceActivity() { }

            public string status;
            public int version, slots, roomPlayers, roomMax, roomProtocol;
            public string roomCode, roomTitle, roomHost;
            public long roomUtcMs;
            public bool roomLocked;
        }

        internal readonly struct VisibleRoom
        {
            internal readonly string Code, Title;
            internal readonly int Players, MaxPlayers, Protocol;
            internal readonly long ExpiresUtcMs;
            internal readonly bool Locked;
            internal bool Full => MaxPlayers > 0 && Players >= MaxPlayers;
            internal bool Compatible => Protocol == CostaSession.Protocol;
            internal bool TemVagas(long agora)=>!string.IsNullOrEmpty(Code)&&ExpiresUtcMs>agora&&Compatible&&
                MaxPlayers>=2&&MaxPlayers<=CostaSession.MaxPlayers&&Players>0&&Players<MaxPlayers;
            internal VisibleRoom(string code, string title, int players, int max, int protocol, long expires, bool locked) =>
                (Code, Title, Players, MaxPlayers, Protocol, ExpiresUtcMs, Locked) =
                (code, title, players, max, protocol, expires, locked);
        }

        internal sealed class Person
        {
            internal string Id;
            internal string Name;
            internal string Availability;
            internal bool Online, EmPartida;
            internal VisibleRoom FriendsRoom;
        }

        internal sealed class RoomInvite
        {
            internal string SenderId;
            internal string SenderName;
            internal string Code;
            internal string RoomName;
            internal string EventId;
            internal long ExpiresUtcMs, WithdrawnUtcMs;
            internal bool ActiveAt(long now) => WithdrawnUtcMs == 0 && ExpiresUtcMs > now;
            internal string StatusAt(long now) => WithdrawnUtcMs != 0 ? L("Withdrawn", "Retirado") :
                ActiveAt(now) ? "" : L("Expired", "Expirado");
        }

        private static readonly object InviteLock = new();
        private static readonly List<RoomInvite> IncomingInvites = new();
        private static readonly Dictionary<string, long> SeenInviteIds = new(StringComparer.Ordinal);
        private static readonly List<string> ExpiredInviteIds = new();
        private static readonly Queue<string> ToastQueue = new();
        private static readonly CostaInviteLedger sent = new();
        private static IFriendsService service;
        private static Task initializeTask;
        private static bool busy;
        private static bool initializeAttempted;
        // Callers and the UGS continuation are on Unity's main thread.
        private static Availability desiredAvailability = Availability.Online;
        private static string desiredActivity = "Menu";
        private const long VisibleRoomLifetimeMs = 45000;
        private const float VisibleRoomRefreshSeconds = 24f;
        private static int desiredSlots = -1, friendsRoomPlayers, friendsRoomMax;
        private static bool friendsRoomLocked;
        private static string friendsRoomCode = "", friendsRoomTitle = "", friendsRoomOwner = "";
        private static bool publishingPresence;
        private static bool presencePending;
        private static int presenceRevision;
        private static string serviceOwner;
        private static float refreshPresenceAt;
        private static string mode = "auto";
        internal static bool PresencePending => presencePending;
        internal static string PresenceMode => mode;
        internal static bool LauncherReady => Ready && PlayerId == serviceOwner &&
            AuthenticationService.Instance.IsAuthorized;

        internal static string Status { get; private set; } = "";
        private static string recadoDoConvite = "";
        private static double recadoDoConviteAte;
        internal static string RoomInviteStatus => Ready && Time.unscaledTimeAsDouble < recadoDoConviteAte ? recadoDoConvite : "";
        internal static bool Ready => service != null && !string.IsNullOrEmpty(serviceOwner) && PlayerId == serviceOwner;
        internal static bool Loading => initializeTask is { IsCompleted: false };
        internal static bool Busy => busy;
        internal static string PlayerName => CostaMpsRooms.PlayerDisplayName;
        internal static int IncomingRequestCount => service?.IncomingFriendRequests?.Count ?? 0;
        internal static int IncomingInviteCount
        {
            get
            {
                if (!Ready) return 0;
                lock (InviteLock)
                {
                    long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    PruneRoomInvites(now);
                    int count = 0;
                    foreach (var invite in IncomingInvites)
                        if (invite.ActiveAt(now)) count++;
                    return count;
                }
            }
        }
        internal static string PlayerId
        {
            get
            {
                try
                {
                    return AuthenticationService.Instance.IsSignedIn
                        ? AuthenticationService.Instance.PlayerId : "";
                }
                catch (Exception) { return ""; }
            }
        }

        internal static void BeginInitialize()
        {
            _ = EnsureInitializationAsync();
        }

        internal static void RetryInitialize()
        {
            if (Ready || (initializeTask != null && !initializeTask.IsCompleted))
                return;
            if (service != null)
            {
                service.MessageReceived -= OnMessageReceived;
                service.RelationshipAdded -= OnRelationshipAdded;
                service.RelationshipDeleted -= OnRelationshipDeleted;
                service = null;
                presenceRevision++;
            }
            lock (InviteLock)
            {
                IncomingInvites.Clear();
                SeenInviteIds.Clear();
                ExpiredInviteIds.Clear();
                ToastQueue.Clear();
            }
            sent.Clear();
            friendsRoomCode = friendsRoomTitle = friendsRoomOwner = "";
            friendsRoomPlayers = friendsRoomMax = 0;
            friendsRoomLocked = false;
            desiredSlots = -1;
            recadoDoConvite = "";
            recadoDoConviteAte = 0d;
            initializeTask = null;
            initializeAttempted = false;
            _ = EnsureInitializationAsync();
        }

        private static Task EnsureInitializationAsync()
        {
            if (service != null)
                return Task.CompletedTask;
            if (initializeTask == null || (initializeTask.IsCompleted && !initializeAttempted))
            {
                initializeAttempted = true;
                initializeTask = InitializeAsync();
            }
            return initializeTask;
        }

        private static async Task InitializeAsync()
        {
            try
            {
                Status = L("Connecting to Friends…", "Conectando ao Friends…");
                await CostaMpsRooms.EnsureReady(CancellationToken.None);
                string initializingOwner = PlayerId;
                IFriendsService candidate = FriendsService.Instance;
                await candidate.InitializeAsync(new InitializeOptions()
                    .WithMemberProfile(true)
                    .WithMemberPresence(true)
                    .WithEvents(true));
                if (string.IsNullOrEmpty(initializingOwner) || initializingOwner != PlayerId)
                    throw new InvalidOperationException(L("Player changed.", "A conta mudou."));
                candidate.MessageReceived -= OnMessageReceived;
                candidate.MessageReceived += OnMessageReceived;
                candidate.RelationshipAdded -= OnRelationshipAdded;
                candidate.RelationshipAdded += OnRelationshipAdded;
                candidate.RelationshipDeleted -= OnRelationshipDeleted;
                candidate.RelationshipDeleted += OnRelationshipDeleted;
                serviceOwner = initializingOwner;
                service = candidate;
                presencePending = true;
                refreshPresenceAt = Time.unscaledTime + 75;
                Status = "";
                _ = PublishPresenceAsync();
            }
            catch (Exception ex)
            {
                service = null;
                Status = L("Friends unavailable: ", "Friends indisponível: ") + ex.Message;
            }
        }

        internal static void CopyFriends(List<Person> friends, List<Person> requests, List<Person> outgoing)
        {
            friends.Clear();
            requests.Clear();
            outgoing.Clear();
            if (!Ready)
                return;

            CopyPeople(service.Friends, friends, acceptedFriends: true);
            CopyPeople(service.IncomingFriendRequests, requests);
            CopyPeople(service.OutgoingFriendRequests, outgoing);
        }

        private static void CopyPeople(IReadOnlyList<Relationship> relationships, List<Person> output, bool acceptedFriends = false)
        {
            for (int i = 0; i < (relationships?.Count ?? 0); i++)
            {
                Relationship relationship = relationships[i];
                Member member = relationship?.Member;
                if (member == null || string.IsNullOrEmpty(member.Id))
                    continue;
                string displayName = ResolveMemberName(member);
                var presence = member.Presence;
                var data = ReadActivity(presence);
                var room = acceptedFriends
                    ? ReadFriendsRoom(member.Id, presence, data, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) : default;
                bool anuncioIndisponivel = acceptedFriends && data?.version == 1 &&
                    !string.IsNullOrEmpty(data.roomCode) && string.IsNullOrEmpty(room.Code) &&
                    presence?.Availability is Availability.Online or Availability.Busy;
                bool playing = EmPartidaComPresenca(presence?.Availability == Availability.Busy,
                    data?.version ?? 0, data?.slots ?? -1, data?.status, anuncioIndisponivel);
                output.Add(new Person
                {
                    Id = member.Id, Name = displayName, Availability = anuncioIndisponivel
                        ? L("Room unavailable", "Sala indisponível") : FormatPresence(presence, data, playing, room.Full),
                    Online = presence?.Availability is Availability.Online or Availability.Busy or Availability.Away,
                    EmPartida = playing, FriendsRoom = room
                });
            }
        }

        private static string ResolveMemberName(Member member)
        {
            string profileName = member?.Profile?.Name;
            if (!string.IsNullOrWhiteSpace(profileName))
                return profileName.Trim();
            return ShortId(member?.Id);
        }

        private static PresenceActivity ReadActivity(Presence presence)
        {
            try { return presence?.GetActivity<PresenceActivity>(); }
            catch (Exception) { return null; }
        }

        // O serviço pode conservar a atividade Busy após o anfitrião sumir.
        // Um anúncio explicitamente inválido não sustenta "Amigos em partida".
        // Sessões privadas e visitantes sem anúncio continuam usando a atividade.
        internal static bool EmPartidaComPresenca(bool ocupado, int versao, int vagas, string estado,
            bool anuncioIndisponivel) => ocupado && !anuncioIndisponivel &&
            (versao == 1 ? vagas >= 0 : !string.IsNullOrEmpty(estado) && estado != "Busy");

        private static string FormatPresence(Presence presence, PresenceActivity data, bool playing, bool full) =>
            presence?.Availability switch
            {
                Availability.Online or Availability.Busy when full => L("Room full", "Sala cheia"),
                Availability.Online => data?.status == "Menu" ? L("In menu", "No menu") : L("Online", "Online"),
                Availability.Busy when playing && data?.version == 1 && data.slots == 0 => L("Room full", "Sala cheia"),
                Availability.Busy when playing => L("In a match", "Em partida"),
                Availability.Busy => L("Busy", "Ocupado"),
                Availability.Away => L("Away", "Ausente"),
                Availability.Offline or Availability.Invisible => L("Offline", "Offline"),
                _ => L("Unknown", "Desconhecido")
            };

        private static string SafeRoomLabel(string raw, int max, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            var clean = new System.Text.StringBuilder(max);
            foreach (char c in raw)
            {
                if (char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.Control or System.Globalization.UnicodeCategory.Format)
                    continue;
                clean.Append(c);
                if (clean.Length == max) break;
            }
            string label = clean.ToString().Trim();
            return label.Length == 0 ? fallback : label;
        }

        internal static bool FreshFriendsRoom(string id, string host, int protocol, int players, int max, long stamp, long now) =>
            !string.IsNullOrEmpty(id) && string.Equals(id, host, StringComparison.Ordinal) &&
            protocol is > 0 and < 10000 && max is >= 1 and <= CostaSession.MaxPlayers &&
            players >= 1 && players <= max && stamp > 0 &&
            stamp > now - VisibleRoomLifetimeMs && stamp <= now + MaxInviteClockSkewMs;

        private static VisibleRoom ReadFriendsRoom(string id, Presence presence, PresenceActivity data, long now)
        {
            if (presence?.Availability is not (Availability.Online or Availability.Busy) || data?.version != 1 ||
                !FreshFriendsRoom(id, data.roomHost, data.roomProtocol, data.roomPlayers, data.roomMax, data.roomUtcMs, now) ||
                !TryInviteCode(data.roomCode, out string code)) return default;
            return new VisibleRoom(CostaMpsRooms.InvitePrefix + code, SafeRoomLabel(data.roomTitle, 40, "Costa Livre 2"),
                data.roomPlayers, data.roomMax, data.roomProtocol, data.roomUtcMs + VisibleRoomLifetimeMs, data.roomLocked);
        }

        internal static bool CurrentFriendsRoom(string playerId, string expectedCode, out VisibleRoom room)
        {
            room = default;
            if (!CurrentFriend(playerId) || string.IsNullOrEmpty(expectedCode)) return false;
            foreach (var rel in service.Friends)
            {
                var member = rel?.Member;
                if (member?.Id != playerId) continue;
                room = ReadFriendsRoom(playerId, member.Presence, ReadActivity(member.Presence),
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                return string.Equals(room.Code, expectedCode, StringComparison.Ordinal) && room.Compatible && !room.Full;
            }
            return false;
        }

        internal static void SetFriendsRoom(string code, string title, int players, int maxPlayers, bool locked = false)
        {
            string owner = PlayerId;
            if (owner.Length == 0 || maxPlayers is < 1 or > CostaSession.MaxPlayers ||
                players < 1 || players > maxPlayers || !TryInviteCode(code, out string clean))
            {
                code = title = owner = "";
                players = maxPlayers = 0;
                locked = false;
            }
            else
            {
                code = CostaMpsRooms.InvitePrefix + clean;
                title = SafeRoomLabel(title, 40, "Costa Livre 2");
            }
            if (code == friendsRoomCode && title == friendsRoomTitle && owner == friendsRoomOwner &&
                players == friendsRoomPlayers && maxPlayers == friendsRoomMax && locked == friendsRoomLocked) return;
            (friendsRoomCode, friendsRoomTitle, friendsRoomOwner, friendsRoomPlayers, friendsRoomMax, friendsRoomLocked) =
                (code, title, owner, players, maxPlayers, locked);
            if (mode == "auto") QueuePresence();
        }


        internal static bool TryDequeueToast(out string message)
        {
            lock (InviteLock)
            {
                if (ToastQueue.Count > 0)
                {
                    message = ToastQueue.Dequeue();
                    return true;
                }
            }
            message = null;
            return false;
        }

        private static void EnqueueToast(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;
            lock (InviteLock)
            {
                if (ToastQueue.Contains(message))
                    return;
                if (ToastQueue.Count >= 12)
                    ToastQueue.Dequeue();
                ToastQueue.Enqueue(message);
            }
        }

        internal static void CopyRoomInvites(List<RoomInvite> output, bool includeClosed = false)
        {
            output.Clear();
            if (!Ready) return;
            lock (InviteLock)
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                PruneRoomInvites(now);
                foreach (var invite in IncomingInvites)
                    if (includeClosed || invite.ActiveAt(now)) output.Add(invite);
            }
        }

        private static void PruneRoomInvites(long nowMs)
        {
            for (int i = IncomingInvites.Count - 1; i >= 0; i--)
            {
                var invite = IncomingInvites[i];
                long closed = invite.WithdrawnUtcMs != 0 ? invite.WithdrawnUtcMs : invite.ExpiresUtcMs;
                if (closed <= nowMs - 60000) IncomingInvites.RemoveAt(i);
            }
        }

        internal static bool CurrentInvite(RoomInvite invite)
        {
            if (invite == null || !CurrentFriend(invite.SenderId)) return false;
            lock (InviteLock)
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                PruneRoomInvites(now);
                return invite.ActiveAt(now) && IncomingInvites.Contains(invite);
            }
        }

        internal static bool TryCopyRoomInvite(RoomInvite invite, out string code)
        {
            code = "";
            if (!CurrentInvite(invite) || !TryInviteCode(CostaMpsRooms.InvitePrefix + invite.Code, out string clean))
                return false;
            code = CostaMpsRooms.InvitePrefix + clean;
            return true;
        }

        private static bool CurrentFriend(string playerId)
        {
            if (!LauncherReady || string.IsNullOrEmpty(playerId) || service.Friends == null) return false;
            foreach (var item in service.Friends)
                if (item?.Member?.Id == playerId) return true;
            return false;
        }

        internal static void RemoveRoomInvite(string senderId, string eventId)
        {
            lock (InviteLock)
                IncomingInvites.RemoveAll(invite => invite.SenderId == senderId && invite.EventId == eventId);
        }

        internal static void Refresh() =>
            Run(current => current.ForceRelationshipsRefreshAsync(), L("Friends refreshed.", "Lista de amigos atualizada."));

        internal static void AddFriend(string idOrName)
        {
            string clean = (idOrName ?? "").Trim();
            Run(async current =>
            {
                if (clean.Contains("#"))
                    await current.AddFriendByNameAsync(clean);
                else
                    await current.AddFriendAsync(clean);
            }, L("Friend request sent.", "Pedido de amizade enviado."));
        }

        internal static void AcceptFriend(string playerId) =>
            Run(async current => { await current.AddFriendAsync(playerId); }, L("Friend request accepted.", "Pedido de amizade aceito."));

        internal static void DeclineFriend(string playerId) =>
            Run(async current => { await current.DeleteIncomingFriendRequestAsync(playerId); }, L("Request declined.", "Pedido recusado."));

        internal static void RemoveFriend(string playerId) =>
            Run(async current => { await current.DeleteFriendAsync(playerId); }, L("Friend removed.", "Amigo removido."));

        internal static void CancelFriendRequest(string playerId) =>
            Run(async current => { await current.DeleteOutgoingFriendRequestAsync(playerId); }, L("Request canceled.", "Pedido cancelado."));

        internal static (Availability Disponibilidade, string Atividade, int Vagas) PresencaSemSala(bool ausente) =>
            ausente ? (Availability.Away, "", -1) : (Availability.Online, "Menu", -1);

        internal static void LimparPresencaDaSala(bool ausente)
        {
            var alvo = PresencaSemSala(ausente);
            bool mudou = friendsRoomCode.Length != 0 || friendsRoomOwner.Length != 0 ||
                friendsRoomTitle.Length != 0 || friendsRoomPlayers != 0 || friendsRoomMax != 0 || friendsRoomLocked ||
                desiredAvailability != alvo.Disponibilidade || desiredActivity != alvo.Atividade || desiredSlots != alvo.Vagas;
            if (!mudou) return;
            // Um único envio: não publicar primeiro Busy sem sala e só
            // depois Away, pois o SO pode suspender entre os dois awaits.
            friendsRoomCode = friendsRoomTitle = friendsRoomOwner = "";
            friendsRoomPlayers = friendsRoomMax = 0;
            friendsRoomLocked = false;
            (desiredAvailability, desiredActivity, desiredSlots) = alvo;
            if (mode == "auto") QueuePresence(); // não altera a privacidade manual.
        }

        internal static void SetPresence(Availability availability, string activityText, int livres = -1)
        {
            string clean = (activityText ?? "").Trim();
            if (clean.Length > 48)
                clean = clean.Substring(0, 48);
            desiredAvailability = availability;
            desiredActivity = clean;
            desiredSlots = Math.Clamp(livres, -1, CostaSession.MaxPlayers);
            // Não exponha atividade, vagas ou a sala se o jogador escolheu privacidade.
            if (mode != "auto") return;
            QueuePresence();
        }

        internal static string ChoosePresence(string chosen)
        {
            if (!LauncherReady || chosen is not ("auto" or "online" or "busy" or "away" or "invisible"))
                return "invalid";
            mode = chosen;
            QueuePresence();
            // Ainda pode haver tentativas pendentes; só o snapshot confirma a publicação.
            return "queued";
        }

        internal static void RefreshPresence()
        {
            if (Time.unscaledTime < refreshPresenceAt || publishingPresence || !LauncherReady) return;
            QueuePresence();
        }

        private static void QueuePresence()
        {
            refreshPresenceAt = Time.unscaledTime + 75;
            presenceRevision++;
            presencePending = true;
            _ = PublishPresenceAsync();
        }

        private static async Task PublishPresenceAsync()
        {
            if (service == null || publishingPresence)
                return;
            publishingPresence = true;
            try
            {
                int revision;
                do
                {
                    revision = presenceRevision;
                    if (!LauncherReady) return;
                    Availability availability = mode switch
                    {
                        "online" => Availability.Online,
                        "away" => Availability.Away,
                        "busy" => Availability.Busy,
                        "invisible" => Availability.Invisible,
                        _ => desiredAvailability
                    };
                    string activity = mode switch
                    {
                        "auto" => desiredActivity,
                        "busy" => "Busy",
                        "online" => "Online",
                        _ => ""
                    };
                    // Tentativas limitadas: falha transitória não deixa a presença velha até a próxima transição.
                    for (int tentativa = 1; tentativa <= 3; tentativa++)
                    {
                        try
                        {
                            if (!LauncherReady) return;
                            var data = new PresenceActivity { status = activity, version = 1, slots = mode == "auto" ? desiredSlots : -1 };
                            if (mode == "auto" && friendsRoomOwner == serviceOwner && friendsRoomCode.Length > 0)
                            {
                                data.roomCode = friendsRoomCode;
                                data.roomTitle = friendsRoomTitle;
                                data.roomHost = friendsRoomOwner;
                                data.roomPlayers = friendsRoomPlayers;
                                data.roomMax = friendsRoomMax;
                                data.roomProtocol = CostaSession.Protocol;
                                data.roomUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                data.roomLocked = friendsRoomLocked;
                            }
                            await service.SetPresenceAsync(availability, data);
                            if (revision == presenceRevision)
                                presencePending = false;
                            break;
                        }
                        catch (Exception)
                        {
                            presencePending = true;
                            if (tentativa >= 3 || service == null || revision != presenceRevision)
                                break;
                            await Task.Delay(2000);
                            if (service == null || revision != presenceRevision)
                                break;
                        }
                    }
                } while (revision != presenceRevision && service != null);
            }
            finally
            {
                publishingPresence = false;
                refreshPresenceAt = Time.unscaledTime + (mode == "auto" && friendsRoomCode.Length > 0
                    ? VisibleRoomRefreshSeconds : presencePending ? 25f : 75f);
            }
        }

        internal static void SendRoomInvite(string playerId, string inviteCode, string roomName) =>
            _ = AvisarDaOperacao(playerId, inviteCode, roomName, "");

        internal static void CancelRoomInvite(string playerId, string eventId) =>
            _ = AvisarDaOperacao(playerId, "", "", eventId);

        internal static void MarcarSalaDeConviteFechada(RoomInvite invite)
        {
            if (invite == null) return;
            lock (InviteLock)
                if (IncomingInvites.Contains(invite) && invite.WithdrawnUtcMs == 0)
                    invite.WithdrawnUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        internal static void RetirarConvitesDaSala(string room)
        {
            if(!TryInviteCode(room,out string codigo))return;
            string encerrada=CostaMpsRooms.InvitePrefix+codigo;
            // Um envio assíncrono pode ainda estar aguardando confirmação
            // quando o host fecha. Marque-o antes de retirar os já confirmados.
            sent.MarcarSalaFechada(encerrada);
            if(!LauncherReady)return;
            var pendentes = new List<(string Friend, string Event)>();
            sent.CopyForRoom(encerrada, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), pendentes);
            if (pendentes.Count > 0) _ = RetirarConvitesDaSalaAsync(service, serviceOwner, pendentes);
        }

        private static async Task RetirarConvitesDaSalaAsync(IFriendsService atual, string owner,
            List<(string Friend, string Event)> pendentes)
        {
            foreach (var (friend, evento) in pendentes)
            {
                if (!LauncherReady || service != atual || owner != serviceOwner) return;
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (!CurrentFriend(friend) || sent.Active(friend, now) != evento) continue;
                try
                {
                    await atual.MessageAsync(friend, new RoomInviteMessage
                    {
                        type = "costa_room_cancel", eventId = evento, sentUtcMs = now
                    });
                    if (LauncherReady && service == atual && owner == serviceOwner) sent.Cancel(friend, evento);
                }
                catch (Exception)
                {
                    // Se fechar à força ou o serviço falhar, o código não abre uma sala encerrada.
                    // O destinatário também verifica o prazo e o retorno do serviço ao entrar.
                }
            }
        }

        private static async Task AvisarDaOperacao(string playerId, string code, string roomName, string cancelId)
        {
            string owner = PlayerId;
            string resultado = await OperateRoomInvite(playerId, code, roomName, cancelId);
            if (!Ready || owner != PlayerId) return;
            recadoDoConviteAte = Time.unscaledTimeAsDouble + 5d;
            recadoDoConvite = resultado switch
            {
                "sent" => L("Room invite sent.", "Convite de sala enviado."),
                "cancel_sent" => L("Invite withdrawal sent.", "Cancelamento do convite enviado."),
                "expired" => L("This invite is no longer active.", "Este convite não está mais ativo."),
                "limited" => L("Wait or withdraw the previous invite.", "Aguarde ou retire o convite anterior."),
                "unavailable" => L("This room can't send invites.", "Esta sala não pode enviar convites."),
                "invalid" => L("Friend or account unavailable.", "Amigo ou conta indisponível."),
                _ => L("Could not confirm the invite action.", "Não deu pra confirmar a ação do convite.")
            };
        }

        internal static string OutgoingId(string playerId, long nowMs) => Ready ? sent.Active(playerId, nowMs) : "";

        internal static bool CanSendRoomInvite(string playerId, long nowMs) =>
            Ready && CurrentFriend(playerId) && sent.CanSend(playerId, nowMs);

        internal static async Task<string> OperateRoomInvite(string playerId, string inviteCode, string roomName, string cancelId)
        {
            if (!LauncherReady || busy || !CurrentFriend(playerId)) return "invalid";
            string owner = PlayerId;
            IFriendsService current = service;
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            busy = true;
            RoomInviteMessage emEnvio=null;
            try
            {
                if (!string.IsNullOrEmpty(cancelId))
                {
                    if (sent.Active(playerId, now) != cancelId) return "expired";
                    // Cancela o convite na lista do destinatário, não o código da sala.
                    await current.MessageAsync(playerId, new RoomInviteMessage
                    {
                        type = "costa_room_cancel", eventId = cancelId, sentUtcMs = now
                    });
                    if (!LauncherReady || owner != PlayerId || current != service) return "unconfirmed";
                    sent.Cancel(playerId, cancelId);
                    return "cancel_sent";
                }
                if (!TryInviteCode(inviteCode, out string code)) return "unavailable";
                if (!sent.CanSend(playerId, now)) return "limited";
                var msg = new RoomInviteMessage
                {
                    type = "costa_room_invite", eventId = Guid.NewGuid().ToString("N"), sentUtcMs = now,
                    code = CostaMpsRooms.InvitePrefix + code,
                    roomName = string.IsNullOrWhiteSpace(roomName) ? "Costa Livre 2" : roomName.Trim()
                };
                emEnvio=msg;
                sent.IniciarEnvio(msg.eventId,msg.code);
                await current.MessageAsync(playerId, msg);
                if (!LauncherReady || owner != PlayerId || current != service) return "unconfirmed";
                if(!sent.ConcluirEnvio(msg.eventId,out bool fechada))return "unconfirmed";
                sent.Record(playerId,msg.eventId,now,msg.code);
                if(fechada)
                {
                    await RetirarConvitesDaSalaAsync(current,owner,new(){(playerId,msg.eventId)});
                    return LauncherReady&&owner==PlayerId&&current==service&&
                        sent.Active(playerId,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())!=msg.eventId?"unavailable":"unconfirmed";
                }
                return "sent";
            }
            catch (Exception)
            {
                // Falha de confirmação não prova que o convite não saiu.
                // Se a sala fechou enquanto enviava, tente retirar só aquele
                // evento e só na mesma conta/serviço.
                if(emEnvio!=null&&sent.ConcluirEnvio(emEnvio.eventId,out bool fechou)&&fechou&&
                    LauncherReady&&owner==PlayerId&&current==service)
                {
                    sent.Record(playerId,emEnvio.eventId,now,emEnvio.code);
                    await RetirarConvitesDaSalaAsync(current,owner,new(){(playerId,emEnvio.eventId)});
                }
                return "unconfirmed";
            }
            finally
            {
                if(emEnvio!=null)sent.AbandonarEnvio(emEnvio.eventId);
                busy = false;
                if (presencePending) _ = PublishPresenceAsync();
            }
        }

        private static void Run(Func<IFriendsService, Task> action, string success)
        {
            if (busy)
                return;
            busy = true;
            _ = RunAsync(action, success);
        }

        private static async Task RunAsync(Func<IFriendsService, Task> action, string success)
        {
            try
            {
                await EnsureInitializationAsync();
                if (!LauncherReady)
                    return;
                var current = service;
                string owner = PlayerId;
                await action(current);
                if (!LauncherReady || current != service || owner != PlayerId) return;
                try
                {
                    await current.ForceRelationshipsRefreshAsync();
                }
                catch (Exception refreshEx)
                {
                    // Ação já aplicada no servidor; falha do refresh não vira erro da ação.
                    Debug.LogWarning("[Friends] Refresh após ação falhou: " + refreshEx.Message);
                }
                if (LauncherReady && current == service && owner == PlayerId) Status = success;
            }
            catch (Exception ex)
            {
                if (Ready) Status = "Friends error: " + ex.Message;
            }
            finally
            {
                busy = false;
                if (presencePending)
                    _ = PublishPresenceAsync();
            }
        }

        private static void OnRelationshipAdded(IRelationshipAddedEvent evt)
        {
            try
            {
                Relationship rel = evt?.Relationship;
                if (!Ready || rel == null)
                    return;
                string name = ResolveMemberName(rel.Member);
                if (rel.Type == RelationshipType.FriendRequest)
                {
                    bool isIncoming = false;
                    if (service?.IncomingFriendRequests != null)
                    {
                        for (int i = 0; i < service.IncomingFriendRequests.Count; i++)
                        {
                            if (service.IncomingFriendRequests[i]?.Id == rel.Id)
                            {
                                isIncoming = true;
                                break;
                            }
                        }
                    }
                    if (isIncoming)
                        EnqueueToast(L($"Friend request from {name}", $"Pedido de amizade de {name}"));
                }
                else if (rel.Type == RelationshipType.Friend)
                {
                    EnqueueToast(L($"{name} is now your friend!", $"{name} agora é seu amigo!"));
                }
            }
            catch (Exception) { }
        }

        private static void OnRelationshipDeleted(IRelationshipDeletedEvent evt)
        {
            if (!Ready) return;
            lock (InviteLock)
                IncomingInvites.RemoveAll(invite => !CurrentFriend(invite.SenderId));
        }

        private static void OnMessageReceived(IMessageReceivedEvent evt)
        {
            try
            {
                RoomInviteMessage message = evt.GetAs<RoomInviteMessage>();
                if (message == null || !CurrentFriend(evt.UserId)) return;
                bool cancel = message.type == "costa_room_cancel";
                string code = "";
                if (!cancel && (message.type != "costa_room_invite" || !TryInviteCode(message.code, out code)))
                    return;
                if (cancel && string.IsNullOrEmpty(message.eventId)) return;

                long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                bool legacy = string.IsNullOrEmpty(message.eventId);
                if (!legacy && (!Guid.TryParseExact(message.eventId, "N", out _)
                    || message.sentUtcMs <= nowMs - InviteLifetimeMs
                    || message.sentUtcMs > nowMs + MaxInviteClockSkewMs))
                    return;
                string eventId = legacy ? Guid.NewGuid().ToString("N") : message.eventId.ToLowerInvariant();
                long expiresMs = legacy ? nowMs + InviteLifetimeMs : message.sentUtcMs + InviteLifetimeMs;

                string senderName = ShortId(evt.UserId);
                if (service != null)
                {
                    foreach (Relationship relationship in service.Friends)
                    {
                        if (relationship?.Member?.Id != evt.UserId)
                            continue;
                        if (!string.IsNullOrWhiteSpace(relationship.Member.Profile?.Name))
                            senderName = relationship.Member.Profile.Name;
                        break;
                    }
                }

                string cleanRoom = string.IsNullOrWhiteSpace(message.roomName) ? "Costa Livre 2" : message.roomName.Trim();
                lock (InviteLock)
                {
                    PruneRoomInvites(nowMs);
                    ExpiredInviteIds.Clear();
                    foreach (var seen in SeenInviteIds)
                        if (seen.Value <= nowMs)
                            ExpiredInviteIds.Add(seen.Key);
                    foreach (string expired in ExpiredInviteIds)
                        SeenInviteIds.Remove(expired);
                    string receiptKey = evt.UserId + ":" + eventId;
                    if (cancel)
                    {
                        // O autor vem do evento autenticado, não do conteúdo. Lembrar
                        // cancelamentos recebidos antes do convite evita reaparecimento.
                        foreach (var invite in IncomingInvites)
                            if (invite.SenderId == evt.UserId && invite.EventId == eventId && invite.WithdrawnUtcMs == 0)
                                invite.WithdrawnUtcMs = nowMs;
                        if (SeenInviteIds.Count < 512 && !SeenInviteIds.ContainsKey(receiptKey))
                            SeenInviteIds.Add(receiptKey, expiresMs);
                        return;
                    }
                    if (!legacy && (SeenInviteIds.ContainsKey(receiptKey) || SeenInviteIds.Count >= 512))
                        return;
                    if (!legacy)
                        SeenInviteIds.Add(receiptKey, expiresMs);
                    IncomingInvites.RemoveAll(invite => invite.SenderId == evt.UserId);
                    IncomingInvites.Add(new RoomInvite
                    {
                        SenderId = evt.UserId,
                        SenderName = senderName,
                        Code = code,
                        RoomName = cleanRoom,
                        EventId = eventId,
                        ExpiresUtcMs = expiresMs
                    });
                    if (IncomingInvites.Count > 20)
                        IncomingInvites.RemoveAt(0);
                }
                EnqueueToast(L($"Room invite from {senderName}: {cleanRoom}", $"Convite de {senderName}: {cleanRoom}"));
            }
            catch (Exception)
            {
                // Ignore messages that do not match this game's invite schema.
            }
        }

        private static bool TryInviteCode(string value, out string code)
        {
            code = "";
            if (!CostaMpsRooms.TryCode(value, out string parsed))
                return false;
            foreach (char c in parsed)
                if (c is not (>= 'A' and <= 'Z' or >= '0' and <= '9')) return false;
            code = parsed;
            return true;
        }

        private static string ShortId(string id)
        {
            if (string.IsNullOrEmpty(id))
                return "Player";
            return id.Length <= 10 ? id : id.Substring(0, 8) + "…";
        }
    }
}
