#if COSTA_VIVOX
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;

namespace CostaLivre
{
    /// <summary>
    /// Vivox v16 voice chat manager (proximity positional channel).
    /// Resilient: retry/backoff, rejoin, lifecycle guards, mute controls, status for UI.
    /// </summary>
    internal sealed class CostaVivoxVoice : MonoBehaviour
    {
        internal enum VoiceState { Disabled, Initializing, Ready, Joining, InChannel, Reconnecting, Failed }

        private const float PosUpdateInterval = 0.25f;
        private const float RetryBaseSeconds = 2f;
        private const float RetryMaxSeconds = 30f;
        private const float JoinTimeoutSeconds = 12f;

        private bool destroyed;
        private bool initializing;
        private bool initialized;
        private bool loggedIn;
        private bool joining;
        private bool pendingJoin;
        private bool inputMuted;
        private bool outputMuted;
        private float nextPosUpdate;
        private float joinStartedAt;
        private float nextRetryAt;
        private int retryCount;
        private string currentChannel;
        private string desiredRoomCode;
        private string desiredChannel;
        private string displayName = "Player";
        private Transform localListener;

        internal bool Available => !destroyed && initialized && loggedIn;
        internal bool IsInChannel => !destroyed && !string.IsNullOrEmpty(currentChannel);
        internal bool InputMuted => inputMuted;
        internal bool OutputMuted => outputMuted;
        internal VoiceState State { get; private set; } = VoiceState.Disabled;
        internal string Status { get; private set; } = "Vivox disabled";
        internal string CurrentChannel => currentChannel ?? "";
        internal string DesiredRoom => desiredRoomCode ?? "";

        internal void SetListener(Transform listener)
        {
            if (listener != null) localListener = listener;
        }

        internal void SetDisplayName(string playerName)
        {
            if (!string.IsNullOrWhiteSpace(playerName))
                displayName = playerName.Trim();
        }

        internal void Begin(string playerName, Transform listener)
        {
            if (destroyed) return;
            SetDisplayName(playerName);
            SetListener(listener);
            if (initialized || initializing) return;
            _ = BeginAsync();
        }

        private async Task BeginAsync()
        {
            initializing = true;
            SetState(VoiceState.Initializing, "Vivox initializing");
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (destroyed) return;
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                if (destroyed) return;

                BindEvents();
                await VivoxService.Instance.InitializeAsync();
                if (destroyed) return;
                initialized = true;
                retryCount = 0;
                await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = displayName });
                if (destroyed) return;
                // LoggedIn event usually sets state; if it already fired or not, ensure ready.
                if (!loggedIn)
                {
                    loggedIn = true;
                    SetState(VoiceState.Ready, "Vivox ready");
                }
                ApplyMuteState();
                TryJoinDesired();
            }
            catch (Exception e)
            {
                initialized = false;
                loggedIn = false;
                ScheduleRetry("Vivox unavailable");
                Debug.LogWarning("[Vivox] Init failed: " + e.Message);
            }
            finally
            {
                initializing = false;
            }
        }

        private void BindEvents()
        {
            try
            {
                VivoxService.Instance.LoggedIn += OnLoggedIn;
                VivoxService.Instance.LoggedOut += OnLoggedOut;
                VivoxService.Instance.ChannelJoined += OnChannelJoined;
                VivoxService.Instance.ChannelLeft += OnChannelLeft;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vivox] BindEvents failed: " + e.Message);
            }
        }

        private void UnbindEvents()
        {
            try
            {
                var svc = VivoxService.Instance;
                if (svc == null) return;
                svc.LoggedIn -= OnLoggedIn;
                svc.LoggedOut -= OnLoggedOut;
                svc.ChannelJoined -= OnChannelJoined;
                svc.ChannelLeft -= OnChannelLeft;
            }
            catch { /* ignore during teardown */ }
        }

        private void OnLoggedIn()
        {
            if (destroyed) return;
            loggedIn = true;
            retryCount = 0;
            SetState(VoiceState.Ready, "Vivox ready");
            ApplyMuteState();
            TryJoinDesired();
        }

        private void OnLoggedOut()
        {
            if (destroyed) return;
            loggedIn = false;
            joining = false;
            currentChannel = null;
            if (!string.IsNullOrEmpty(desiredChannel))
            {
                pendingJoin = true;
                ScheduleRetry("Vivox signed out");
            }
            else
            {
                SetState(VoiceState.Ready, "Vivox signed out");
            }
        }

        private void OnChannelJoined(string channelName)
        {
            if (destroyed) return;
            joining = false;
            retryCount = 0;
            currentChannel = channelName;
            SetState(VoiceState.InChannel, "Voice: " + channelName);
            ApplyMuteState();
        }

        private void OnChannelLeft(string channelName)
        {
            if (destroyed) return;
            if (string.IsNullOrEmpty(currentChannel) || currentChannel == channelName)
                currentChannel = null;
            joining = false;
            if (!string.IsNullOrEmpty(desiredChannel) && desiredChannel != channelName)
                return;
            if (!string.IsNullOrEmpty(desiredChannel) && desiredChannel == channelName)
            {
                // Left desired channel - may be intentional or dropped; retry if still desired.
                if (pendingJoin) TryJoinDesired();
                else if (loggedIn) SetState(VoiceState.Ready, "Voice left");
            }
        }

        internal void JoinProximity(string roomCode)
        {
            if (destroyed) return;
            desiredRoomCode = roomCode ?? "";
            desiredChannel = "costa-" + Sanitize(desiredRoomCode);
            pendingJoin = true;
            TryJoinDesired();
        }

        private void TryJoinDesired()
        {
            if (destroyed || !pendingJoin) return;
            if (string.IsNullOrEmpty(desiredChannel)) return;
            if (!Available)
            {
                if (!initializing && !initialized) Begin(displayName, localListener);
                return;
            }
            if (joining) return;
            if (currentChannel == desiredChannel)
            {
                pendingJoin = false;
                SetState(VoiceState.InChannel, "Voice: " + currentChannel);
                return;
            }
            _ = JoinDesiredAsync();
        }

        private async Task JoinDesiredAsync()
        {
            if (destroyed || joining || !Available || string.IsNullOrEmpty(desiredChannel)) return;
            joining = true;
            joinStartedAt = Time.unscaledTime;
            SetState(VoiceState.Joining, "Joining voice...");
            string target = desiredChannel;
            try
            {
                if (!string.IsNullOrEmpty(currentChannel) && currentChannel != target)
                    await VivoxService.Instance.LeaveAllChannelsAsync();
                if (destroyed || !pendingJoin || desiredChannel != target) { joining = false; return; }
                var props = new Channel3DProperties(32, 4, 1.0f, AudioFadeModel.InverseByDistance);
                await VivoxService.Instance.JoinPositionalChannelAsync(target, ChatCapability.TextAndAudio, props);
                if (destroyed) return;
                // ChannelJoined event should fire; set timeout guard in Update.
            }
            catch (Exception e)
            {
                joining = false;
                if (destroyed) return;
                pendingJoin = true;
                ScheduleRetry("Vivox join failed");
                Debug.LogWarning("[Vivox] Join failed: " + e.Message);
            }
        }

        internal void Leave()
        {
            desiredRoomCode = "";
            desiredChannel = null;
            pendingJoin = false;
            joining = false;
            retryCount = 0;
            nextRetryAt = 0f;
            if (!Available) { currentChannel = null; SetState(initialized ? VoiceState.Ready : VoiceState.Disabled, "Voice left"); return; }
            _ = LeaveAsync();
        }

        private async Task LeaveAsync()
        {
            try { await VivoxService.Instance.LeaveAllChannelsAsync(); }
            catch (Exception e) { Debug.LogWarning("[Vivox] Leave failed: " + e.Message); }
            if (destroyed) return;
            currentChannel = null;
            if (loggedIn) SetState(VoiceState.Ready, "Voice left");
        }

        internal void ToggleMicMute()
        {
            inputMuted = !inputMuted;
            ApplyMuteState();
        }

        internal void ToggleOutputMute()
        {
            outputMuted = !outputMuted;
            ApplyMuteState();
        }

        private void ApplyMuteState()
        {
            if (!Available) return;
            try
            {
                if (inputMuted) VivoxService.Instance.MuteInputDevice();
                else VivoxService.Instance.UnmuteInputDevice();
            }
            catch (Exception e) { Debug.LogWarning("[Vivox] Mic mute failed: " + e.Message); }
            try
            {
                if (outputMuted) VivoxService.Instance.MuteOutputDevice();
                else VivoxService.Instance.UnmuteOutputDevice();
            }
            catch (Exception e) { Debug.LogWarning("[Vivox] Output mute failed: " + e.Message); }
        }

        private void ScheduleRetry(string status)
        {
            retryCount = Mathf.Clamp(retryCount + 1, 1, 10);
            float delay = Mathf.Min(RetryMaxSeconds, RetryBaseSeconds * Mathf.Pow(2f, retryCount - 1));
            nextRetryAt = Time.unscaledTime + delay;
            SetState(VoiceState.Reconnecting, status + $" (retry {retryCount})");
        }

        private void Update()
        {
            if (destroyed) return;

            if (joining && Time.unscaledTime - joinStartedAt > JoinTimeoutSeconds)
            {
                joining = false;
                pendingJoin = !string.IsNullOrEmpty(desiredChannel);
                ScheduleRetry("Vivox join timeout");
            }

            if (pendingJoin && !joining && Time.unscaledTime >= nextRetryAt)
            {
                if (!Available && !initializing)
                {
                    Begin(displayName, localListener);
                    return;
                }
                if (Available)
                    TryJoinDesired();
            }

            if (!loggedIn || string.IsNullOrEmpty(currentChannel) || localListener == null) return;
            if (Time.unscaledTime < nextPosUpdate) return;
            nextPosUpdate = Time.unscaledTime + PosUpdateInterval;
            try
            {
                VivoxService.Instance.Set3DPosition(localListener.gameObject, currentChannel);
            }
            catch (Exception e)
            {
                // Positional update failure should not kill voice; log rarely.
                if (retryCount == 0) Debug.LogWarning("[Vivox] Pos update failed: " + e.Message);
            }
        }

        internal void Shutdown()
        {
            if (destroyed) return;
            destroyed = true;
            pendingJoin = false;
            desiredChannel = null;
            desiredRoomCode = "";
            _ = ShutdownAsync();
        }

        private async Task ShutdownAsync()
        {
            try
            {
                if (loggedIn && VivoxService.Instance != null)
                {
                    await VivoxService.Instance.LeaveAllChannelsAsync();
                    await VivoxService.Instance.LogoutAsync();
                }
            }
            catch { /* ignore shutdown errors */ }
            finally
            {
                UnbindEvents();
                loggedIn = false;
                initialized = false;
                initializing = false;
                joining = false;
                currentChannel = null;
                SetState(VoiceState.Disabled, "Vivox disabled");
            }
        }

        private void OnDestroy()
        {
            if (!destroyed) Shutdown();
            else UnbindEvents();
        }

        private void SetState(VoiceState state, string status)
        {
            State = state;
            Status = status ?? "";
        }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "lobby";
            char[] arr = s.Trim().ToLowerInvariant().ToCharArray();
            for (int i = 0; i < arr.Length; i++)
            {
                char c = arr[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (!ok) arr[i] = '-';
            }
            string r = new string(arr);
            return r.Length > 60 ? r.Substring(0, 60) : r;
        }
    }
}
#else
using UnityEngine;

namespace CostaLivre
{
    /// <summary>
    /// Stub de Vivox. Ative o define COSTA_VIVOX em Player Settings > Scripting Define Symbols
    /// após os pacotes Unity Services/Vivox serem resolvidos.
    /// </summary>
    internal sealed class CostaVivoxVoice : MonoBehaviour
    {
        internal enum VoiceState { Disabled, Initializing, Ready, Joining, InChannel, Reconnecting, Failed }
        internal bool Available => false;
        internal bool IsInChannel => false;
        internal bool InputMuted => false;
        internal bool OutputMuted => false;
        internal VoiceState State => VoiceState.Disabled;
        internal string Status { get; private set; } = "Vivox disabled (add COSTA_VIVOX define)";
        internal string CurrentChannel => "";
        internal string DesiredRoom => "";
        internal void SetListener(Transform listener) { }
        internal void SetDisplayName(string playerName) { }
        internal void Begin(string playerName, Transform listener) { }
        internal void JoinProximity(string roomCode) { }
        internal void Leave() { }
        internal void ToggleMicMute() { }
        internal void ToggleOutputMute() { }
        internal void Shutdown() { }
    }
}
#endif
