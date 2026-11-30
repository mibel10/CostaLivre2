using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace CostaLivre
{
    internal static class CostaMpsRooms
    {
        internal const string Service = "mps";
        internal const string InvitePrefix = "CL2M-";
        internal const string RelayProperty = "costa_relay";
        internal const string CodeProperty = "costa_room";
        internal const string LockedProperty = "costa_locked";

        private static readonly SemaphoreSlim initialization = new(1, 1);

        internal static bool TryCode(string invite, out string code)
        {
            code = "";
            string value = (invite ?? "").Trim();
            if (!value.StartsWith(InvitePrefix, StringComparison.OrdinalIgnoreCase))
                return false;
            code = value.Substring(InvitePrefix.Length).Trim();
            return code.Length is >= 4 and <= 32;
        }

        internal static async Task EnsureReady(CancellationToken token)
        {
            await initialization.WaitAsync(token);
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                token.ThrowIfCancellationRequested();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                token.ThrowIfCancellationRequested();
            }
            finally
            {
                initialization.Release();
            }
        }

        internal static async Task<IHostSession> Create(string name, bool isPublic, bool locked,
            string relay, string roomCode, CancellationToken token)
        {
            await EnsureReady(token);
            var options = new SessionOptions
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Santa Luz" : name.Trim(),
                MaxPlayers = CostaSession.MaxPlayers,
                IsPrivate = !isPublic
            };
            IHostSession session = await MultiplayerService.Instance.CreateSessionAsync(options, token);
            try
            {
                token.ThrowIfCancellationRequested();
                session.SetProperties(new Dictionary<string, SessionProperty>
                {
                    [RelayProperty] = new SessionProperty(relay, VisibilityPropertyOptions.Public),
                    [CodeProperty] = new SessionProperty(roomCode, VisibilityPropertyOptions.Public),
                    [LockedProperty] = new SessionProperty(locked ? "1" : "0", VisibilityPropertyOptions.Public)
                });
                await session.SavePropertiesAsync();
                token.ThrowIfCancellationRequested();
                return session;
            }
            catch
            {
                try { await session.LeaveAsync(); } catch { }
                throw;
            }
        }

        internal static async Task<ISession> Join(string idOrCode, bool byCode, CancellationToken token)
        {
            await EnsureReady(token);
            ISession session = byCode
                ? await MultiplayerService.Instance.JoinSessionByCodeAsync(idOrCode, null, token)
                : await MultiplayerService.Instance.JoinSessionByIdAsync(idOrCode, null, token);
            try
            {
                token.ThrowIfCancellationRequested();
                return session;
            }
            catch
            {
                await Leave(session);
                throw;
            }
        }

        internal static async Task Leave(ISession session)
        {
            if (session == null)
                return;
            try { await session.LeaveAsync(); }
            catch (Exception) { }
        }

        internal static bool TryGetLegacyTransport(ISession session, out string relay, out string code)
        {
            relay = "";
            code = "";
            if (session?.Properties == null
                || !session.Properties.TryGetValue(RelayProperty, out SessionProperty relayProperty)
                || !session.Properties.TryGetValue(CodeProperty, out SessionProperty codeProperty))
                return false;
            relay = relayProperty?.Value ?? "";
            code = codeProperty?.Value ?? "";
            return CostaInternetRoom.TryEndpoint(relay, out _)
                && CostaInternetRoom.ValidCode(code, 10, CostaInternetRoom.UpperHex);
        }

        internal static async Task<QuerySessionsResults> Query(CancellationToken token)
        {
            await EnsureReady(token);
            return await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions
            {
                Count = 50
            }, token);
        }
    }
}
