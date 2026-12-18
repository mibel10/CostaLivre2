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
        }

        internal sealed class Person
        {
            internal string Id;
            internal string Name;
            internal string Availability;
            internal bool Online, EmPartida;
        }

        internal sealed class RoomInvite
        {
            internal string SenderId;
            internal string SenderName;
            internal string Code;
            internal string RoomName;
            internal string EventId;
            internal long ExpiresUtcMs;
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
                    PruneRoomInvites(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                    return IncomingInvites.Count;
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

            CopyPeople(service.Friends, friends);
            CopyPeople(service.IncomingFriendRequests, requests);
            CopyPeople(service.OutgoingFriendRequests, outgoing);
        }

        private static void CopyPeople(IReadOnlyList<Relationship> relationships, List<Person> output)
        {
            for (int i = 0; i < (relationships?.Count ?? 0); i++)
            {
                Relationship relationship = relationships[i];
                Member member = relationship?.Member;
                if (member == null || string.IsNullOrEmpty(member.Id))
                    continue;
                string displayName = ResolveMemberName(member);
                string availability = FormatPresence(member.Presence);
                output.Add(new Person
                {
                    Id = member.Id, Name = displayName, Availability = availability,
                    Online = member.Presence?.Availability is Availability.Online or Availability.Busy,
                    EmPartida = member.Presence?.Availability == Availability.Busy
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

        private static string FormatPresence(Presence presence)
        {
            if (presence == null)
                return L("Unknown", "Desconhecido");

            string baseState = presence.Availability switch
            {
                Availability.Online => L("Online", "Online"),
                Availability.Busy => L("In room", "Na sala"),
                Availability.Away => L("Away", "Ausente"),
                Availability.Invisible => L("Offline", "Offline"),
                Availability.Offline => L("Offline", "Offline"),
                _ => L("Unknown", "Desconhecido")
            };

            try
            {
                PresenceActivity activity = presence.GetActivity<PresenceActivity>();
                if (activity != null && !string.IsNullOrWhiteSpace(activity.status)
                    && presence.Availability is Availability.Online or Availability.Busy)
                    return activity.status.Trim();
            }
            catch (Exception)
            {
                // Presença sem objeto de atividade estruturado.
            }

            return baseState;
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

        internal static void CopyRoomInvites(List<RoomInvite> output)
        {
            output.Clear();
            if (!Ready) return;
            lock (InviteLock)
            {
                PruneRoomInvites(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                output.AddRange(IncomingInvites);
            }
        }

        private static void PruneRoomInvites(long nowMs)
        {
            for (int i = IncomingInvites.Count - 1; i >= 0; i--)
                if (IncomingInvites[i].ExpiresUtcMs <= nowMs)
                    IncomingInvites.RemoveAt(i);
        }

        internal static bool CurrentInvite(RoomInvite invite)
        {
            if (invite == null || !CurrentFriend(invite.SenderId)) return false;
            lock (InviteLock)
            {
                PruneRoomInvites(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                return IncomingInvites.Contains(invite);
            }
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

        internal static void SetPresence(Availability availability, string activityText)
        {
            string clean = (activityText ?? "").Trim();
            if (clean.Length > 48)
                clean = clean.Substring(0, 48);
            desiredAvailability = availability;
            desiredActivity = clean;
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
                            await service.SetPresenceAsync(availability, new PresenceActivity { status = activity });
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
                refreshPresenceAt = Time.unscaledTime + (presencePending ? 25 : 75);
            }
        }

        internal static void SendRoomInvite(string playerId, string inviteCode, string roomName) =>
            _ = AvisarDaOperacao(playerId, inviteCode, roomName, "");

        internal static void CancelRoomInvite(string playerId, string eventId) =>
            _ = AvisarDaOperacao(playerId, "", "", eventId);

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
                await current.MessageAsync(playerId, msg);
                if (!LauncherReady || owner != PlayerId || current != service) return "unconfirmed";
                sent.Record(playerId, msg.eventId, now);
                return "sent";
            }
            catch (Exception) { return "unconfirmed"; }
            finally
            {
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
                        IncomingInvites.RemoveAll(invite => invite.SenderId == evt.UserId && invite.EventId == eventId);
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
