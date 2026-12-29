using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal static class CostaMpsRooms
    {
        internal const string Service = "mps";
        internal const string InvitePrefix = "CL2M-";
        internal const string RelayProperty = "costa_relay";
        internal const string CodeProperty = "costa_room";
        internal const string LockedProperty = "costa_locked";
        internal const string ProtocolProperty = "costa_protocol";
        internal const string ModeProperty = "costa_mode";
        internal const string HostPulseProperty = "costa_host_pulse";
        internal const float HostPulseIntervalSeconds = 12f;
        private const long HostPulseMaxAgeMs = 28000, HostPulseClockSkewMs = 15000;

        internal static bool TentarLerPulso(string valor, long agora, out long pulso) =>
            long.TryParse(valor, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture,
                out pulso) && PulsoDoAnfitriaoValido(pulso, agora);

        internal static bool PulsoDoAnfitriaoValido(long pulso, long agora) =>
            pulso > 0 && pulso >= agora - HostPulseMaxAgeMs && pulso <= agora + HostPulseClockSkewMs;

        private static SessionProperty PulsoAtual() =>
            new(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture),
                VisibilityPropertyOptions.Public);

        internal static async Task AtualizarPulso(IHostSession session, bool disponivel = true)
        {
            try
            {
                if (session?.IsHost != true) return;
                session.SetProperties(new Dictionary<string, SessionProperty> {
                    [HostPulseProperty] = disponivel ? PulsoAtual() : new SessionProperty("0", VisibilityPropertyOptions.Public) });
                await session.SavePropertiesAsync();
            }
            catch (Exception)
            {
                // A descoberta expira se o serviço não receber novos pulsos; não cancela a partida.
            }
        }

        // Transições rápidas de pause/retomar não deixam o último save do
        // pulso correr na frente de um pedido mais antigo.
        internal static async Task PulsoApos(Task anterior, IHostSession session, bool disponivel)
        {
            if (anterior != null)
                try { await anterior; } catch (Exception) { }
            await AtualizarPulso(session, disponivel);
        }

        internal static Task EncerrarAnfitriao(IHostSession session)=>EncerrarAnfitriao(session,null);

        internal static Task EncerrarAnfitriao(IHostSession session,Task pulso)
        {
            if(session==null)return Task.CompletedTask;
            return CostaPosseDaSala.EncerrarAnuncio(pulso,async()=>
            {
                if(!session.IsHost)return false;
                await session.DeleteAsync();
                return true;
            },()=>AtualizarPulso(session,false),()=>Leave(session));
        }

        internal static void EncerrarAnfitriaoComEspera(IHostSession session, Task pulso, int timeoutMs = 800)
        {
            if (session == null) return;
            Task encerrar = EncerrarAnfitriao(session, pulso);
            if (timeoutMs <= 0 || encerrar.IsCompleted) return;
            try { encerrar.Wait(timeoutMs); }
            catch (Exception) { }
        }

        private static readonly SemaphoreSlim initialization = new(1, 1);
        private static readonly SemaphoreSlim nameSyncLock = new(1, 1);
        private static string lastSyncedName = "";

        internal static string PlayerDisplayName
        {
            get
            {
                try
                {
                    return AuthenticationService.Instance.IsSignedIn
                        ? (AuthenticationService.Instance.PlayerName ?? "")
                        : "";
                }
                catch (Exception)
                {
                    return "";
                }
            }
        }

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
            // Lê PlayerPrefs na main thread antes do primeiro await.
            string savedName = PlayerPrefs.GetString("CostaMultiplayerName", "");
            await initialization.WaitAsync(token);
            try
            {
                await EnsureSignedInCoreAsync(token);
            }
            finally
            {
                initialization.Release();
            }

            if (!string.IsNullOrWhiteSpace(savedName))
                await SyncPlayerNameInternalAsync(savedName, token);
        }

        private static async Task EnsureSignedInCoreAsync(CancellationToken token)
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            token.ThrowIfCancellationRequested();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            token.ThrowIfCancellationRequested();
        }

        internal static void BeginSyncPlayerName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return;
            _ = SyncPlayerNameAsync(rawName, CancellationToken.None);
        }

        internal static async Task<string> SyncPlayerNameAsync(string rawName, CancellationToken token = default)
        {
            await EnsureReady(token);
            return await SyncPlayerNameInternalAsync(rawName, token);
        }

        private static async Task<string> SyncPlayerNameInternalAsync(string rawName, CancellationToken token)
        {
            string clean = SanitizePlayerName(rawName);
            if (string.IsNullOrEmpty(clean))
                return PlayerDisplayName;

            await nameSyncLock.WaitAsync(token);
            try
            {
                string current = PlayerDisplayName;
                if (clean == lastSyncedName && !string.IsNullOrEmpty(current)
                    && current.StartsWith(clean + "#", StringComparison.OrdinalIgnoreCase))
                    return current;

                if (!string.IsNullOrEmpty(current)
                    && current.StartsWith(clean + "#", StringComparison.OrdinalIgnoreCase))
                {
                    lastSyncedName = clean;
                    return current;
                }

                string updated = await AuthenticationService.Instance.UpdatePlayerNameAsync(clean);
                lastSyncedName = clean;
                return updated ?? PlayerDisplayName;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[UGS Auth] Falha ao sincronizar nome do jogador: " + ex.Message);
                return PlayerDisplayName;
            }
            finally
            {
                nameSyncLock.Release();
            }
        }

        internal static string SanitizePlayerName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "";
            char[] buffer = new char[40];
            int length = 0;
            string trimmed = raw.Trim();
            for (int i = 0; i < trimmed.Length && length < buffer.Length; i++)
            {
                char c = trimmed[i];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.')
                    buffer[length++] = c;
                else if (char.IsWhiteSpace(c) && length > 0 && buffer[length - 1] != '_')
                    buffer[length++] = '_';
            }
            while (length > 0 && buffer[length - 1] == '_')
                length--;
            return length >= 2 ? new string(buffer, 0, length) : "";
        }

        internal static async Task<IHostSession> Create(string name, bool isPublic, bool locked,
            string relay, string roomCode, CancellationToken token, int mode)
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
                    [LockedProperty] = new SessionProperty(locked ? "1" : "0", VisibilityPropertyOptions.Public),
                    [ProtocolProperty] = new SessionProperty(CostaSession.Protocol.ToString(System.Globalization.CultureInfo.InvariantCulture), VisibilityPropertyOptions.Public),
                    [ModeProperty] = new SessionProperty(mode.ToString(System.Globalization.CultureInfo.InvariantCulture), VisibilityPropertyOptions.Public),
                    [HostPulseProperty] = PulsoAtual()
                });
                await session.SavePropertiesAsync();
                token.ThrowIfCancellationRequested();
                return session;
            }
            catch
            {
                await EncerrarAnfitriao(session);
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
