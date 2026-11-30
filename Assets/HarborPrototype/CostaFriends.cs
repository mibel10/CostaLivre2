using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Friends;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Options;
using UnityEngine;

namespace CostaLivre
{
    /// <summary>
    /// Small client-side facade for UGS Friends. Friendship changes and invites are sent
    /// through UGS; the host still validates every game connection in CostaWire.
    /// </summary>
    internal static class CostaFriends
    {
        [Serializable]
        internal sealed class RoomInviteMessage
        {
            public RoomInviteMessage() { }

            public string type;
            public string code;
            public string roomName;
        }

        internal sealed class Person
        {
            internal string Id;
            internal string Name;
            internal string Availability;
        }

        internal sealed class RoomInvite
        {
            internal string SenderId;
            internal string SenderName;
            internal string Code;
            internal string RoomName;
        }

        private static readonly object InviteLock = new();
        private static readonly List<RoomInvite> IncomingInvites = new();
        private static IFriendsService service;
        private static Task initializeTask;
        private static bool busy;
        private static bool initializeAttempted;

        internal static string Status { get; private set; } = "";
        internal static bool Ready => service != null;
        internal static bool Busy => busy;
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
            if (service != null || (initializeTask != null && !initializeTask.IsCompleted))
                return;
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
                Status = "Connecting to Friends…";
                await CostaMpsRooms.EnsureReady(CancellationToken.None);
                IFriendsService candidate = FriendsService.Instance;
                await candidate.InitializeAsync(new InitializeOptions()
                    .WithMemberProfile(true)
                    .WithMemberPresence(true)
                    .WithEvents(true));
                candidate.MessageReceived -= OnMessageReceived;
                candidate.MessageReceived += OnMessageReceived;
                service = candidate;
                Status = "";
            }
            catch (Exception ex)
            {
                service = null;
                Status = "Friends unavailable: " + ex.Message;
            }
        }

        internal static void CopyFriends(List<Person> friends, List<Person> requests, List<Person> outgoing)
        {
            friends.Clear();
            requests.Clear();
            outgoing.Clear();
            if (service == null)
                return;

            CopyPeople(service.Friends, friends);
            CopyPeople(service.IncomingFriendRequests, requests);
            CopyPeople(service.OutgoingFriendRequests, outgoing);
        }

        private static void CopyPeople(IReadOnlyList<Relationship> relationships, List<Person> output)
        {
            for (int i = 0; i < relationships.Count; i++)
            {
                Relationship relationship = relationships[i];
                Member member = relationship?.Member;
                if (member == null || string.IsNullOrEmpty(member.Id))
                    continue;
                string displayName = member.Profile?.Name;
                if (string.IsNullOrWhiteSpace(displayName))
                    displayName = ShortId(member.Id);
                string availability = member.Presence == null
                    ? "Unknown" : member.Presence.Availability.ToString();
                output.Add(new Person { Id = member.Id, Name = displayName, Availability = availability });
            }
        }

        internal static void CopyRoomInvites(List<RoomInvite> output)
        {
            lock (InviteLock)
            {
                output.Clear();
                output.AddRange(IncomingInvites);
            }
        }

        internal static void RemoveRoomInvite(string senderId, string code)
        {
            lock (InviteLock)
                IncomingInvites.RemoveAll(invite => invite.SenderId == senderId && invite.Code == code);
        }

        internal static void Refresh() =>
            Run(current => current.ForceRelationshipsRefreshAsync(), "Friends refreshed.");

        internal static void AddFriend(string playerId) =>
            Run(async current => { await current.AddFriendAsync(playerId.Trim()); }, "Friend request sent.");

        internal static void AcceptFriend(string playerId) =>
            Run(async current => { await current.AddFriendAsync(playerId); }, "Friend request accepted.");

        internal static void DeclineFriend(string playerId) =>
            Run(async current => { await current.DeleteIncomingFriendRequestAsync(playerId); }, "Request declined.");

        internal static void RemoveFriend(string playerId) =>
            Run(async current => { await current.DeleteFriendAsync(playerId); }, "Friend removed.");

        internal static void CancelFriendRequest(string playerId) =>
            Run(async current => { await current.DeleteOutgoingFriendRequestAsync(playerId); }, "Request canceled.");

        internal static void SendRoomInvite(string playerId, string inviteCode, string roomName)
        {
            if (!TryInviteCode(inviteCode, out string code))
            {
                Status = "This room does not have an MPS invite code.";
                return;
            }

            Run(async current =>
            {
                await current.MessageAsync(playerId, new RoomInviteMessage
                {
                    type = "costa_room_invite",
                    code = CostaMpsRooms.InvitePrefix + code,
                    roomName = string.IsNullOrWhiteSpace(roomName) ? "Costa Livre 2" : roomName.Trim()
                });
            }, "Room invite sent.");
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
                if (service == null)
                    return;
                await action(service);
                await service.ForceRelationshipsRefreshAsync();
                Status = success;
            }
            catch (Exception ex)
            {
                Status = "Friends error: " + ex.Message;
            }
            finally
            {
                busy = false;
            }
        }

        private static void OnMessageReceived(Unity.Services.Friends.Notifications.IMessageReceivedEvent evt)
        {
            try
            {
                RoomInviteMessage message = evt.GetAs<RoomInviteMessage>();
                if (message == null || message.type != "costa_room_invite"
                    || !TryInviteCode(message.code, out string code))
                    return;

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

                lock (InviteLock)
                {
                    IncomingInvites.RemoveAll(invite => invite.SenderId == evt.UserId);
                    IncomingInvites.Add(new RoomInvite
                    {
                        SenderId = evt.UserId,
                        SenderName = senderName,
                        Code = code,
                        RoomName = string.IsNullOrWhiteSpace(message.roomName) ? "Costa Livre 2" : message.roomName
                    });
                    if (IncomingInvites.Count > 20)
                        IncomingInvites.RemoveAt(0);
                }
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
