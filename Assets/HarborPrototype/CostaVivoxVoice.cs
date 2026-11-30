#if COSTA_VIVOX
using System;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;

namespace CostaLivre
{
    /// <summary>
    /// Vivox v16 voice chat manager (proximity positional channel).
    /// Fallback: if Vivox/UGS is not configured, stays disabled without breaking gameplay.
    /// </summary>
    internal sealed class CostaVivoxVoice : MonoBehaviour
    {
        private bool initialized;
        private bool loggedIn;
        private bool joining;
        private string currentChannel;
        private float nextPosUpdate;
        private Transform localListener;
        private string displayName = "Player";

        internal bool Available => initialized && loggedIn;
        internal string Status { get; private set; } = "";

        internal async void Begin(string playerName, Transform listener)
        {
            if (initialized) return;
            displayName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
            localListener = listener;
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                BindEvents();
                await VivoxService.Instance.InitializeAsync();
                initialized = true;
                await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = displayName });
            }
            catch (Exception e)
            {
                Status = "Vivox unavailable";
                Debug.LogWarning("[Vivox] Init failed: " + e.Message);
                UnbindEvents();
                initialized = false;
                loggedIn = false;
            }
        }

        private void BindEvents()
        {
            VivoxService.Instance.LoggedIn += OnLoggedIn;
            VivoxService.Instance.LoggedOut += OnLoggedOut;
            VivoxService.Instance.ChannelJoined += OnChannelJoined;
            VivoxService.Instance.ChannelLeft += OnChannelLeft;
        }

        private void UnbindEvents()
        {
            if (VivoxService.Instance == null) return;
            VivoxService.Instance.LoggedIn -= OnLoggedIn;
            VivoxService.Instance.LoggedOut -= OnLoggedOut;
            VivoxService.Instance.ChannelJoined -= OnChannelJoined;
            VivoxService.Instance.ChannelLeft -= OnChannelLeft;
        }

        private void OnLoggedIn() { loggedIn = true; Status = "Vivox ready"; }
        private void OnLoggedOut() { loggedIn = false; currentChannel = null; Status = "Vivox signed out"; }
        private void OnChannelJoined(string channelName) { currentChannel = channelName; joining = false; Status = "Voice: " + channelName; }
        private void OnChannelLeft(string channelName) { if (currentChannel == channelName) currentChannel = null; joining = false; }

        internal async void JoinProximity(string roomCode)
        {
            if (!loggedIn || joining) return;
            string channel = "costa-" + Sanitize(roomCode);
            if (string.IsNullOrEmpty(channel) || currentChannel == channel) return;
            joining = true;
            try
            {
                if (!string.IsNullOrEmpty(currentChannel))
                    await VivoxService.Instance.LeaveAllChannelsAsync();
                var props = new Channel3DProperties(32, 4, 1.0f, AudioFadeModel.InverseByDistance);
                await VivoxService.Instance.JoinPositionalChannelAsync(channel, ChatCapability.TextAndAudio, props);
            }
            catch (Exception e)
            {
                joining = false;
                Status = "Vivox join failed";
                Debug.LogWarning("[Vivox] Join failed: " + e.Message);
            }
        }

        internal async void Leave()
        {
            if (!loggedIn) return;
            try { await VivoxService.Instance.LeaveAllChannelsAsync(); }
            catch { /* ignore */ }
            currentChannel = null;
        }

        private void Update()
        {
            if (!loggedIn || string.IsNullOrEmpty(currentChannel) || localListener == null) return;
            if (Time.unscaledTime < nextPosUpdate) return;
            nextPosUpdate = Time.unscaledTime + 0.3f;
            try
            {
                VivoxService.Instance.Set3DPosition(localListener.gameObject, currentChannel);
            }
            catch { /* ignore */ }
        }

        internal async void Shutdown()
        {
            try
            {
                if (loggedIn)
                {
                    await VivoxService.Instance.LeaveAllChannelsAsync();
                    await VivoxService.Instance.LogoutAsync();
                }
            }
            catch { /* ignore */ }
            finally
            {
                UnbindEvents();
                loggedIn = false;
                initialized = false;
                currentChannel = null;
            }
        }

        private void OnDestroy() => Shutdown();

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
        internal bool Available => false;
        internal string Status { get; private set; } = "Vivox disabled (add COSTA_VIVOX define)";
        internal void Begin(string playerName, Transform listener) { }
        internal void JoinProximity(string roomCode) { }
        internal void Leave() { }
        internal void Shutdown() { }
    }
}
#endif
