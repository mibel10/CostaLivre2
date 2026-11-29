#if COSTA_EOS && !EOS_DISABLE && (UNITY_ANDROID || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
using System;
using System.Collections.Generic;
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using Epic.OnlineServices.Lobby;
using PlayEveryWare.EpicOnlineServices;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaEosRooms : IDisposable
    {
        private const string ScopeKey = "costa_protocol";
        private const string CodeKey = "costa_relay_code";
        private const string NameKey = "costa_room_name";
        private const string LockKey = "costa_room_locked";
        private static string Scope => $"CostaLivre2-{CostaSession.Protocol}";

        private sealed class Membership
        {
            internal readonly LobbyInterface Api;
            internal readonly ProductUserId User;
            internal readonly string Id;
            internal readonly bool Owned;
            internal Membership(LobbyInterface api, ProductUserId user, string id, bool owned) =>
                (Api, User, Id, Owned) = (api, user, id, owned);
        }

        internal sealed class Room
        {
            internal readonly string Id, Code, Name;
            internal readonly bool Locked;
            internal Room(string id, string code, string name, bool locked) =>
                (Id, Code, Name, Locked) = (id, code, name, locked);
        }
        internal readonly List<Room> Rooms = new();
        internal string Status { get; private set; } = "";
        internal bool Busy { get; private set; }

        private Membership membership;
        private bool disposed;
        private bool relayPending;
        private bool sawRelay;
        private float deadline;
        private string pendingName;
        private bool pendingLock;

        internal void Search(string playerName) => WithLogin(playerName, (api, user) =>
        {
            var create = new CreateLobbySearchOptions { MaxResults = 40 };
            Result result = api.CreateLobbySearch(ref create, out LobbySearch search);
            if (result != Result.Success)
            {
                Finish(result);
                return;
            }

            var parameter = new LobbySearchSetParameterOptions
            {
                Parameter = new AttributeData { Key = ScopeKey, Value = Scope },
                ComparisonOp = ComparisonOp.Equal
            };
            result = search.SetParameter(ref parameter);
            if (result != Result.Success)
            {
                search.Release();
                Finish(result);
                return;
            }

            Status = L("Searching EOS rooms…", "Buscando salas EOS…");
            var find = new LobbySearchFindOptions { LocalUserId = user };
            search.Find(ref find, null, (ref LobbySearchFindCallbackInfo info) =>
            {
                if (info.ResultCode == Result.OperationWillRetry)
                    return;
                try
                {
                    if (disposed)
                        return;
                    Rooms.Clear();
                    if (info.ResultCode == Result.Success)
                    {
                        var count = new LobbySearchGetSearchResultCountOptions();
                        uint limit = search.GetSearchResultCount(ref count);
                        for (uint i = 0; i < limit; i++)
                        {
                            var index = new LobbySearchCopySearchResultByIndexOptions { LobbyIndex = i };
                            if (search.CopySearchResultByIndex(ref index, out LobbyDetails details) != Result.Success)
                                continue;
                            try
                            {
                                var lobby = new LobbyDetailsCopyInfoOptions();
                                if (details.CopyInfo(ref lobby, out LobbyDetailsInfo? infoCopy) != Result.Success ||
                                    infoCopy is not { } room || room.AvailableSlots == 0 ||
                                    !string.Equals((string)room.BucketId, Scope, StringComparison.Ordinal))
                                    continue;
                                string code = ReadAttribute(details, CodeKey);
                                if (!CostaInternetRoom.ValidCode(code, 10, CostaInternetRoom.UpperHex))
                                    continue;
                                string title = ReadAttribute(details, NameKey);
                                if (title.Length is < 2 or > 32)
                                    continue;
                                Rooms.Add(new Room(room.LobbyId, code, title, ReadAttribute(details, LockKey) != "0"));
                            }
                            finally
                            {
                                details.Release();
                            }
                        }
                    }
                    Finish(info.ResultCode, Rooms.Count == 0 ? L("No EOS rooms found.", "Nenhuma sala EOS encontrada.") : "");
                }
                finally
                {
                    search.Release();
                }
            });
        });

        internal void Host(string playerName, string title, bool locked, Action connect) =>
            WithLogin(playerName, (_, _) =>
            {
                ArmRelay();
                pendingName = title;
                pendingLock = locked;
                Finish(Result.Success);
                connect();
            });

        internal void Join(string playerName, Room room, Action connect) => WithLogin(playerName, (api, user) =>
        {
            var options = new JoinLobbyByIdOptions { LobbyId = room.Id, LocalUserId = user };
            api.JoinLobbyById(ref options, null, (ref JoinLobbyByIdCallbackInfo info) =>
            {
                if (info.ResultCode == Result.OperationWillRetry)
                    return;
                var joined = new Membership(api, user, info.LobbyId, false);
                if (disposed)
                {
                    if (info.ResultCode == Result.Success)
                        Close(joined);
                    return;
                }
                Finish(info.ResultCode);
                if (info.ResultCode != Result.Success)
                    return;
                membership = joined;
                ArmRelay();
                connect();
            });
        });

        private void ArmRelay()
        {
            relayPending = true;
            sawRelay = false;
            deadline = Time.realtimeSinceStartup + 120f;
        }

        internal void Tick(CostaSession session)
        {
            if (!relayPending)
                return;
            bool live = session != null && (session.Online || session.Connecting || session.Hosting || session.Migrating);
            sawRelay |= live;
            if (!live && (sawRelay || Time.realtimeSinceStartup >= deadline))
            {
                End();
                return;
            }
            if (pendingName != null && session?.Online == true &&
                CostaInternetRoom.ValidCode(session.RoomCode, 10, CostaInternetRoom.UpperHex))
            {
                string title = pendingName;
                pendingName = null;
                Publish(title, session.RoomCode, pendingLock);
            }
        }

        private void Publish(string title, string code, bool locked)
        {
            var manager = EOSManager.Instance;
            var api = manager.GetEOSLobbyInterface();
            var user = manager.GetProductUserId();
            if (api == null || user == null)
            {
                Finish(Result.InvalidUser);
                return;
            }
            Busy = true;
            var create = new CreateLobbyOptions
            {
                LocalUserId = user, MaxLobbyMembers = CostaSession.MaxPlayers,
                PermissionLevel = LobbyPermissionLevel.Publicadvertised, BucketId = Scope,
                EnableJoinById = true, DisableHostMigration = true
            };
            api.CreateLobby(ref create, null, (ref CreateLobbyCallbackInfo info) =>
            {
                if (info.ResultCode == Result.OperationWillRetry)
                    return;
                if (info.ResultCode != Result.Success)
                {
                    Finish(info.ResultCode);
                    return;
                }
                var created = new Membership(api, user, info.LobbyId, true);
                if (disposed || !relayPending)
                {
                    Close(created);
                    Finish(Result.Success);
                    return;
                }
                membership = created;
                var options = new UpdateLobbyModificationOptions { LocalUserId = user, LobbyId = created.Id };
                Result result = api.UpdateLobbyModification(ref options, out LobbyModification update);
                if (result != Result.Success)
                {
                    PublicationDone(created, result);
                    return;
                }
                try
                {
                    result = AddAttribute(update, ScopeKey, Scope);
                    if (result == Result.Success) result = AddAttribute(update, CodeKey, code);
                    if (result == Result.Success) result = AddAttribute(update, NameKey, title);
                    if (result == Result.Success) result = AddAttribute(update, LockKey, locked ? "1" : "0");
                    if (result != Result.Success)
                    {
                        PublicationDone(created, result);
                        return;
                    }
                    var submit = new UpdateLobbyOptions { LobbyModificationHandle = update };
                    api.UpdateLobby(ref submit, null, (ref UpdateLobbyCallbackInfo updated) =>
                    {
                        if (updated.ResultCode != Result.OperationWillRetry)
                            PublicationDone(created, updated.ResultCode);
                    });
                }
                finally
                {
                    update.Release();
                }
            });
        }

        private void PublicationDone(Membership created, Result result)
        {
            if (result != Result.Success && membership == created)
            {
                membership = null;
                Close(created);
            }
            Finish(result, relayPending ? L("Listed on EOS.", "Sala publicada no EOS.") : "");
        }

        private void WithLogin(string name, Action<LobbyInterface, ProductUserId> operation)
        {
            if (Busy || disposed || relayPending)
                return;
            Busy = true;
            Status = L("Signing in to EOS…", "Entrando no EOS…");
            try
            {
                if (Config.Get<ProductConfig>().ProductId == Guid.Empty)
                {
                    Busy = false;
                    Status = L("Configure the EOS product for this build.", "Configure o produto EOS desta build.");
                    return;
                }
                if (EOSManager.Instance.GetEOSPlatformInterface() == null &&
                    UnityEngine.Object.FindFirstObjectByType<EOSManager>() == null)
                    new GameObject("Costa Livre EOS").AddComponent<EOSManager>();

                var manager = EOSManager.Instance;
                var connect = manager.GetEOSConnectInterface();
                var lobby = manager.GetEOSLobbyInterface();
                if (connect == null || lobby == null)
                {
                    Finish(Result.NotConfigured);
                    return;
                }
                void OnLogin(LoginCallbackInfo info)
                {
                    if (disposed || info.ResultCode == Result.OperationWillRetry)
                        return;
                    if (info.ResultCode == Result.Success)
                        operation(lobby, info.LocalUserId);
                    else if (info.ResultCode == Result.InvalidUser && info.ContinuanceToken != null)
                        manager.CreateConnectUserWithContinuanceToken(info.ContinuanceToken, created =>
                        {
                            if (disposed || created.ResultCode == Result.OperationWillRetry)
                                return;
                            if (created.ResultCode == Result.Success)
                                manager.StartConnectLoginWithDeviceToken(name, loggedIn =>
                                {
                                    if (disposed || loggedIn.ResultCode == Result.OperationWillRetry)
                                        return;
                                    if (loggedIn.ResultCode == Result.Success)
                                        operation(lobby, loggedIn.LocalUserId);
                                    else
                                        Finish(loggedIn.ResultCode);
                                });
                            else
                                Finish(created.ResultCode);
                        });
                    else
                        Finish(info.ResultCode);
                }

                ProductUserId user = manager.GetProductUserId();
                if (user != null && connect.GetLoginStatus(user) == LoginStatus.LoggedIn)
                {
                    operation(lobby, user);
                    return;
                }
                var device = new CreateDeviceIdOptions { DeviceModel = SystemInfo.deviceModel };
                connect.CreateDeviceId(ref device, null, (ref CreateDeviceIdCallbackInfo info) =>
                {
                    if (disposed || info.ResultCode == Result.OperationWillRetry)
                        return;
                    if (info.ResultCode is Result.Success or Result.DuplicateNotAllowed)
                        manager.StartConnectLoginWithDeviceToken(name, OnLogin);
                    else
                        Finish(info.ResultCode);
                });
            }
            catch (Exception)
            {
                Finish(Result.NotConfigured);
            }
        }

        private static Result AddAttribute(LobbyModification update, string key, string value)
        {
            var options = new LobbyModificationAddAttributeOptions
            {
                Attribute = new AttributeData { Key = key, Value = value },
                Visibility = LobbyAttributeVisibility.Public
            };
            return update.AddAttribute(ref options);
        }

        private static string ReadAttribute(LobbyDetails details, string key)
        {
            var options = new LobbyDetailsCopyAttributeByKeyOptions { AttrKey = key };
            if (details.CopyAttributeByKey(ref options, out Epic.OnlineServices.Lobby.Attribute? attribute) != Result.Success ||
                attribute?.Data is not { } data)
                return "";
            return (string)data.Value.AsUtf8 ?? "";
        }

        private void Finish(Result result, string success = "")
        {
            Busy = false;
            if (!disposed)
                Status = result == Result.Success ? success : L($"EOS error: {result}", $"Erro EOS: {result}");
        }

        internal void End()
        {
            if (relayPending)
                Status = "";
            relayPending = sawRelay = false;
            pendingName = null;
            if (membership == null)
                return;
            Close(membership);
            membership = null;
        }

        private static void Close(Membership room)
        {
            if (room.Owned)
            {
                var options = new DestroyLobbyOptions { LobbyId = room.Id, LocalUserId = room.User };
                room.Api.DestroyLobby(ref options, null, (ref DestroyLobbyCallbackInfo _) => { });
            }
            else
            {
                var options = new LeaveLobbyOptions { LobbyId = room.Id, LocalUserId = room.User };
                room.Api.LeaveLobby(ref options, null, (ref LeaveLobbyCallbackInfo _) => { });
            }
        }

        public void Dispose()
        {
            disposed = true;
            End();
        }
    }
}
#endif
