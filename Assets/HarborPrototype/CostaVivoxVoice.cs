#if COSTA_VIVOX
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    /// <summary>
    /// Gerenciador de voz e chat de texto via Vivox v16 (canal de grupo ou proximidade 3D).
    /// Resiliente: retry/backoff, troca automática de canal da sala, controles de mute e indicadores de fala.
    /// </summary>
    internal sealed class CostaVivoxVoice : MonoBehaviour
    {
        internal enum VoiceState { Disabled, Initializing, Ready, Joining, InChannel, Reconnecting, Failed }

        internal readonly struct IncomingTextMessage
        {
            internal readonly string SenderName;
            internal readonly string SenderId;
            internal readonly string Text;
            internal readonly bool IsDirect;
            internal readonly bool FromSelf;
            internal readonly bool SystemNotice;

            internal IncomingTextMessage(string senderName, string senderId, string text, bool isDirect, bool fromSelf, bool systemNotice = false)
            {
                SenderName = senderName;
                SenderId = senderId;
                Text = text;
                IsDirect = isDirect;
                FromSelf = fromSelf;
                SystemNotice = systemNotice;
            }
        }

        private const float PosUpdateInterval = 0.25f;
        private const float RetryBaseSeconds = 2f;
        private const float RetryMaxSeconds = 30f;
        private const float JoinTimeoutSeconds = 12f;
        private const float TextSendCooldownSeconds = 0.35f;
        private const string PttPrefKey = "CostaVoicePtt";
        private const string PttPadKey = "CostaVoicePttMenu";
        internal bool PttNoControle { get; private set; }
        internal int GeracaoPtt { get; private set; }

        private readonly Dictionary<string, VivoxParticipant> participants = new();
        private readonly Queue<IncomingTextMessage> incomingMessages = new();
        private readonly object messageLock = new();

        private static readonly System.Threading.SemaphoreSlim voiceGate = new(1, 1);
        private static CostaVivoxVoice sdkOwner;
        private int desiredRevision;
        private int joinedRevision = -1;
        private bool joinTimeoutReported;
        private bool destroyed;
        private bool initializing;
        private bool initialized;
        private bool loggedIn;
        private bool joining;
        private bool pendingJoin;
        private bool inputMuted;
        private bool outputMuted;
        private bool pushToTalk = true;
        private bool pttHeld;
        private bool capturaSemFoco,capturaAplicativoPausado,capturaComponenteDesligado;
        private float proximaTentativaDeMudo;
        internal bool CapturaSuspensa=>capturaSemFoco||capturaAplicativoPausado||capturaComponenteDesligado;
        private bool? appliedInputMuted;
        private bool? appliedOutputMuted;
        private bool proximityMode;
        private bool eventsBound;
        private float nextPosUpdate;
        private float joinStartedAt;
        private float nextRetryAt;
        private float nextTextSendAt;
        private int retryCount;
        private int posUpdateFailures;
        private string currentChannel;
        private string desiredRoomCode;
        private string desiredChannel;
        private string displayName = "Player";
        private string loggedInDisplayName;
        private Transform localListener;

        internal bool Available => !destroyed && sdkOwner == this && initialized && loggedIn;
        internal bool IsInChannel => currentChannel != null && !joining && Available &&
            currentChannel == desiredChannel && joinedRevision == desiredRevision;
        internal bool InputMuted => inputMuted;
        internal bool OutputMuted => outputMuted;
        internal bool PushToTalk => pushToTalk;
        internal bool PushToTalkActive => !pushToTalk || pttHeld;
        internal bool IsTransmitting=>IsInChannel&&!inputMuted&&!CapturaSuspensa&&PushToTalkActive&&appliedInputMuted==false;
        internal bool ProximityMode => proximityMode;
        internal int ParticipantCount => participants.Count;
        internal bool FalandoAgora
        {
            get
            {
                if (OutputMuted || participants.Count == 0 || !IsInChannel) return false;
                foreach (var item in participants)
                {
                    var p = item.Value;
                    if (p != null && !p.IsSelf && !p.IsMuted && p.SpeechDetected) return true;
                }
                return false;
            }
        }
        internal VoiceState State { get; private set; } = VoiceState.Disabled;
        internal string Status { get; private set; } = "Voice off";

        private void Awake()
        {
            capturaSemFoco=!Application.isFocused;
            pushToTalk = PlayerPrefs.GetInt(PttPrefKey, 1) != 0;
            PttNoControle = PlayerPrefs.GetInt(PttPadKey, 0) == 1;
            if (State == VoiceState.Disabled)
                Status = L("Voice off", "Voz desligada");
        }
        internal string CurrentChannel => currentChannel ?? "";
        internal string DesiredRoom => desiredRoomCode ?? "";

        internal void SetProximityMode(bool enabled)
        {
            if (proximityMode == enabled)
                return;
            proximityMode = enabled;
            if (string.IsNullOrEmpty(desiredRoomCode)) return;
            desiredRevision++;
            pendingJoin = true;
            ApplyMuteState();
            TryJoinDesired();
        }

        internal void SetListener(Transform listener)
        {
            if (listener != null) localListener = listener;
        }

        internal void SetDisplayName(string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName))
                return;
            string clean = playerName.Trim();
            if (displayName == clean)
                return;
            displayName = clean;
            // Já logado no Vivox: o nome só chega ao SDK no LoginAsync, então força o relogin do BeginAsync.
            if (!destroyed && loggedIn && initialized && sdkOwner == this && !initializing)
                Begin(displayName, localListener);
        }

        internal void Begin(string playerName, Transform listener)
        {
            if (destroyed) return;
            SetDisplayName(playerName);
            SetListener(listener);
            if (initializing) return;
            if (initialized && loggedIn && loggedInDisplayName == displayName) return;
            _ = BeginAsync();
        }

        private async Task BeginAsync()
        {
            initializing = true;
            SetState(VoiceState.Initializing, L("Voice connecting…", "Conectando voz…"));
            try
            {
                RequestMicPermissionIfNeeded();
                await CostaMpsRooms.EnsureReady(System.Threading.CancellationToken.None);
                await voiceGate.WaitAsync();
                try
                {
                    if (destroyed) return;
                    if (sdkOwner != null && sdkOwner != this && VivoxService.Instance.IsLoggedIn)
                    {
                        // Switch ownership only after closing any channel held by the old instance.
                        await VivoxService.Instance.LeaveAllChannelsAsync();
                        if (destroyed) return;
                    }
                    sdkOwner = this;
                    BindEvents();
                    if (!initialized)
                    {
                        try
                        {
                            await VivoxService.Instance.InitializeAsync();
                        }
                        catch (Exception initEx)
                        {
                            // 5041 VxErrorAlreadyInitialized pode ocorrer ao recarregar cena/sessão.
                            if (initEx.Message == null || !initEx.Message.Contains("5041"))
                                throw;
                        }
                    }
                    if (destroyed) return;
                    initialized = true;
                    retryCount = 0;

                    if (!VivoxService.Instance.IsLoggedIn)
                    {
                        string loginName = displayName;
                        await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = loginName });
                        loggedInDisplayName = loginName;
                        if (destroyed) return;
                    }
                    else if (loggedInDisplayName != displayName)
                    {
                        // Nome trocado após o login: o LoginAsync só recebe o nome no login,
                        // então refaz logout+login para o SDK usar o nome atual.
                        string loginName = displayName;
                        await VivoxService.Instance.LeaveAllChannelsAsync();
                        if (destroyed) return;
                        await VivoxService.Instance.LogoutAsync();
                        if (destroyed) return;
                        loggedIn = false;
                        initialized = false;
                        currentChannel = null;
                        joinedRevision = -1;
                        appliedInputMuted = null;
                        appliedOutputMuted = null;
                        ClearParticipants();
                        if (!string.IsNullOrEmpty(desiredChannel))
                            pendingJoin = true;
                        try
                        {
                            await VivoxService.Instance.InitializeAsync();
                        }
                        catch (Exception initEx)
                        {
                            // 5041 VxErrorAlreadyInitialized pode ocorrer ao recarregar cena/sessão.
                            if (initEx.Message == null || !initEx.Message.Contains("5041"))
                                throw;
                        }
                        if (destroyed) return;
                        initialized = true;
                        await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = loginName });
                        loggedInDisplayName = loginName;
                        if (destroyed) return;
                        retryCount = 0;
                        nextRetryAt = 0f;
                    }
                    // O evento LoggedIn normalmente atualiza o estado; garantimos o estado pronto aqui também.
                    if (!loggedIn)
                    {
                        loggedIn = true;
                        SetState(VoiceState.Ready, L("Voice ready", "Voz pronta"));
                    }
                    ApplyMuteState();
                    TryJoinDesired();
                }
                finally { voiceGate.Release(); }
            }
            catch (Exception e)
            {
                if (destroyed) return;
                initialized = false;
                loggedIn = false;
                ScheduleRetry(L("Voice unavailable", "Voz indisponível"));
                Debug.LogWarning("[Vivox] Init failed: " + e.Message);
            }
            finally
            {
                initializing = false;
            }
        }

        private static void RequestMicPermissionIfNeeded()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
                    UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vivox] Mic permission request failed: " + e.Message);
            }
#endif
        }

        private void BindEvents()
        {
            if (eventsBound) return;
            try
            {
                var svc = VivoxService.Instance;
                if (svc == null) return;
                // Remove antes de assinar: retry após falha parcial não duplica handlers já assinados.
                svc.LoggedIn -= OnLoggedIn;
                svc.LoggedOut -= OnLoggedOut;
                svc.ChannelLeft -= OnChannelLeft;
                svc.ChannelMessageReceived -= OnChannelMessageReceived;
                svc.DirectedMessageReceived -= OnDirectedMessageReceived;
                svc.ParticipantAddedToChannel -= OnParticipantAdded;
                svc.ParticipantRemovedFromChannel -= OnParticipantRemoved;
                svc.LoggedIn += OnLoggedIn;
                svc.LoggedOut += OnLoggedOut;
                svc.ChannelLeft += OnChannelLeft;
                svc.ChannelMessageReceived += OnChannelMessageReceived;
                svc.DirectedMessageReceived += OnDirectedMessageReceived;
                svc.ParticipantAddedToChannel += OnParticipantAdded;
                svc.ParticipantRemovedFromChannel += OnParticipantRemoved;
                eventsBound = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vivox] BindEvents failed: " + e.Message);
            }
        }

        private void UnbindEvents()
        {
            eventsBound = false;
            ClearParticipants();
            try
            {
                var svc = VivoxService.Instance;
                if (svc == null) return;
                svc.LoggedIn -= OnLoggedIn;
                svc.LoggedOut -= OnLoggedOut;
                svc.ChannelLeft -= OnChannelLeft;
                svc.ChannelMessageReceived -= OnChannelMessageReceived;
                svc.DirectedMessageReceived -= OnDirectedMessageReceived;
                svc.ParticipantAddedToChannel -= OnParticipantAdded;
                svc.ParticipantRemovedFromChannel -= OnParticipantRemoved;
            }
            catch { /* ignore during teardown */ }
        }

        private void OnLoggedIn()
        {
            if (destroyed || sdkOwner != this) return;
            loggedIn = true;
            retryCount = 0;
            SetState(VoiceState.Ready, L("Voice ready", "Voz pronta"));
            ApplyMuteState();
            TryJoinDesired();
        }

        private void OnLoggedOut()
        {
            if (destroyed || sdkOwner != this) return;
            loggedIn = false;
            initialized = false;
            currentChannel = null;
            GeracaoPtt++;
            pttHeld = false;
            joinedRevision = -1;
            appliedInputMuted = null;
            appliedOutputMuted = null;
            ClearParticipants();
            if (!string.IsNullOrEmpty(desiredChannel))
            {
                pendingJoin = true;
                ScheduleRetry(L("Voice signed out", "Voz desconectada"));
            }
            else
            {
                SetState(VoiceState.Ready, L("Voice signed out", "Voz desconectada"));
            }
        }

        private void OnChannelLeft(string channelName)
        {
            if (destroyed || sdkOwner != this || currentChannel != channelName) return;
            currentChannel = null;
            joinedRevision = -1;
            ClearParticipants();
            ApplyMuteState();
            if (!joining && !string.IsNullOrEmpty(desiredChannel))
            {
                pendingJoin = true;
                ScheduleRetry(L("Voice disconnected", "Voz desconectada"));
            }
        }

        private void OnParticipantAdded(VivoxParticipant participant)
        {
            if (destroyed || sdkOwner != this || participant == null || string.IsNullOrEmpty(participant.PlayerId) ||
                participant.ChannelName != desiredChannel)
                return;
            participants[participant.PlayerId] = participant;
            if (!participant.IsSelf && volumePorParticipante.TryGetValue(participant.PlayerId, out int ganho))
                AjustarVolumeDaVoz(participant.PlayerId, ganho);
        }

        private void OnParticipantRemoved(VivoxParticipant participant)
        {
            if (destroyed || sdkOwner != this || participant == null || string.IsNullOrEmpty(participant.PlayerId))
                return;
            if (participants.TryGetValue(participant.PlayerId, out var atual) && ReferenceEquals(atual, participant))
                participants.Remove(participant.PlayerId);
        }

        private void ClearParticipants()
        {
            participants.Clear();
        }

        internal void CopyActiveSpeakers(List<string> output)
        {
            output.Clear();
            foreach (var kvp in participants)
            {
                VivoxParticipant p = kvp.Value;
                if (p == null || !p.SpeechDetected)
                    continue;
                if(p.IsSelf&&!IsTransmitting)continue;
                if(!p.IsSelf&&(outputMuted||p.IsMuted))
                    continue;
                string speaker = string.IsNullOrWhiteSpace(p.DisplayName) ? "Player" : p.DisplayName.Trim();
                output.Add(speaker);
            }
        }

        internal bool ToggleParticipantLocalMute(string playerId)
        {
            if (string.IsNullOrEmpty(playerId) || !participants.TryGetValue(playerId, out VivoxParticipant p) || p == null || p.IsSelf)
                return false;
            if (p.IsMuted) p.UnmutePlayerLocally();
            else p.MutePlayerLocally();
            return true;
        }

        internal readonly struct PessoaNaVoz
        {
            internal readonly string Id, Nome;
            internal readonly bool Falando, Mudo;
            internal readonly int Volume;

            internal PessoaNaVoz(string id, string nome, bool falando, bool mudo, int volume)
            {
                Id = id;
                Nome = nome;
                Falando = falando;
                Mudo = mudo;
                Volume = volume;
            }
        }

        private readonly Dictionary<string, int> volumePorParticipante = new();
        private readonly HashSet<string> bloqueadosNaVoz = new(StringComparer.Ordinal);
        internal bool BloqueioEmCurso { get; private set; }
        internal string FeedbackDoBloqueio { get; private set; } = "";

        internal bool BloqueadoNaVoz(string id) => id != null && bloqueadosNaVoz.Contains(id);

        internal async Task AlterarBloqueioDaVoz(string id, bool bloquear)
        {
            if (!Available || BloqueioEmCurso || string.IsNullOrEmpty(id)
                || bloquear && (!participants.TryGetValue(id, out var pessoa) || pessoa == null || pessoa.IsSelf))
                return;
            BloqueioEmCurso = true;
            FeedbackDoBloqueio = "";
            try
            {
                if (bloquear)
                {
                    await VivoxService.Instance.BlockPlayerAsync(id);
                    bloqueadosNaVoz.Add(id);
                }
                else
                {
                    await VivoxService.Instance.UnblockPlayerAsync(id);
                    bloqueadosNaVoz.Remove(id);
                }
                FeedbackDoBloqueio = bloquear
                    ? L("Blocked in Vivox", "Bloqueado no Vivox")
                    : L("Unblocked in Vivox", "Desbloqueado no Vivox");
            }
            catch (Exception)
            {
                FeedbackDoBloqueio = L("Vivox could not update the block", "O Vivox não confirmou o bloqueio");
            }
            finally
            {
                BloqueioEmCurso = false;
            }
        }

        internal void CopiarParticipantesDaVoz(List<PessoaNaVoz> lista)
        {
            lista.Clear();
            foreach (var par in participants)
            {
                var pessoa = par.Value;
                if (pessoa == null || pessoa.IsSelf)
                    continue;
                lista.Add(new PessoaNaVoz(par.Key, pessoa.DisplayName,
                    !OutputMuted && !pessoa.IsMuted && pessoa.SpeechDetected, pessoa.IsMuted,
                    volumePorParticipante.TryGetValue(par.Key, out int volume) ? volume : 0));
            }
            lista.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        }

        internal void AjustarVolumeDaVoz(string id, int volume)
        {
            if (!participants.TryGetValue(id, out var pessoa) || pessoa == null || pessoa.IsSelf)
                return;
            volume = Mathf.Clamp(volume, -50, 20);
            try
            {
                pessoa.SetLocalVolume(volume);
                volumePorParticipante[id] = volume;
            }
            catch (Exception erro)
            {
                Debug.LogWarning("Vivox volume: " + erro.GetType().Name);
            }
        }

        private void OnChannelMessageReceived(VivoxMessage msg)
        {
            if (destroyed || sdkOwner != this || !IsInChannel || msg == null || msg.ChannelName != currentChannel ||
                BloqueadoNaVoz(msg.SenderPlayerId) || string.IsNullOrWhiteSpace(msg.MessageText))
                return;
            string sender = string.IsNullOrWhiteSpace(msg.SenderDisplayName) ? "Player" : msg.SenderDisplayName.Trim();
            EnqueueMessage(new IncomingTextMessage(sender, msg.SenderPlayerId ?? "", msg.MessageText.Trim(), false, msg.FromSelf));
        }

        private void OnDirectedMessageReceived(VivoxMessage msg)
        {
            if (destroyed || sdkOwner != this || msg == null || BloqueadoNaVoz(msg.SenderPlayerId) || string.IsNullOrWhiteSpace(msg.MessageText))
                return;
            string sender = string.IsNullOrWhiteSpace(msg.SenderDisplayName) ? "Player" : msg.SenderDisplayName.Trim();
            EnqueueMessage(new IncomingTextMessage(sender, msg.SenderPlayerId ?? "", msg.MessageText.Trim(), true, msg.FromSelf));
        }

        private void EnqueueMessage(IncomingTextMessage msg)
        {
            lock (messageLock)
            {
                if (incomingMessages.Count >= 40)
                    incomingMessages.Dequeue();
                incomingMessages.Enqueue(msg);
            }
        }

        internal bool TryDequeueTextMessage(out IncomingTextMessage msg)
        {
            lock (messageLock)
            {
                if (incomingMessages.Count > 0)
                {
                    msg = incomingMessages.Dequeue();
                    return true;
                }
            }
            msg = default;
            return false;
        }

        internal bool SendChannelMessage(string raw)
        {
            if (!IsInChannel || string.IsNullOrWhiteSpace(raw))
                return false;
            if (Time.unscaledTime < nextTextSendAt)
            {
                EnqueueMessage(new IncomingTextMessage("", "", L("Wait a moment before sending again.", "Aguarde um instante para enviar outra mensagem."), false, false, true));
                return true;
            }
            string clean = raw.Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (clean.Length == 0)
                return false;
            if (clean.Length > 200)
                clean = clean.Substring(0, 200);
            nextTextSendAt = Time.unscaledTime + TextSendCooldownSeconds;
            _ = SendChannelTextAsync(currentChannel, clean);
            return true;
        }

        private async Task SendChannelTextAsync(string channelName, string text)
        {
            try
            {
                await VivoxService.Instance.SendChannelTextMessageAsync(channelName, text);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vivox] SendChannelTextMessage failed: " + e.Message);
                EnqueueMessage(new IncomingTextMessage("", "", L("Message rate-limited or failed.", "Mensagem bloqueada ou falhou ao enviar."), false, false, true));
            }
        }

        internal bool SendDirectMessage(string playerId, string raw)
        {
            if (!Available || string.IsNullOrWhiteSpace(playerId) || string.IsNullOrWhiteSpace(raw))
                return false;
            string clean = raw.Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (clean.Length == 0)
                return false;
            if (clean.Length > 200)
                clean = clean.Substring(0, 200);
            _ = SendDirectTextAsync(playerId.Trim(), clean);
            return true;
        }

        private async Task SendDirectTextAsync(string playerId, string text)
        {
            try
            {
                await VivoxService.Instance.SendDirectTextMessageAsync(playerId, text);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Vivox] SendDirectTextMessage failed: " + e.Message);
            }
        }

        internal void JoinRoom(string roomCode)
        {
            if (destroyed) return;
            string clean = (roomCode ?? "").Trim();
            if (clean.Length == 0)
                return;
            string nextChannel = "costa-" + Sanitize(clean);
            if (desiredRoomCode == clean && desiredChannel == nextChannel && (currentChannel == nextChannel || joining || pendingJoin))
                return;
            desiredRoomCode = clean;
            desiredChannel = nextChannel;
            desiredRevision++;
            nextRetryAt = 0f;
            pendingJoin = true;
            ApplyMuteState();
            TryJoinDesired();
        }

        internal void JoinProximity(string roomCode) => JoinRoom(roomCode);

        private void TryJoinDesired()
        {
            if (destroyed || joining || !pendingJoin) return;
            if (!Available)
            {
                if (desiredChannel != null && !initializing) Begin(displayName, localListener);
                return;
            }
            _ = ReconcileChannelAsync();
        }

        private async Task ReconcileChannelAsync()
        {
            joining = true;
            joinTimeoutReported = false;
            joinStartedAt = Time.unscaledTime;
            ApplyMuteState();
            string target = desiredChannel;
            int revision = desiredRevision;
            bool positional = proximityMode;
            SetState(VoiceState.Joining, target == null ? L("Leaving voice…", "Saindo da voz…")
                : L("Joining voice…", "Entrando na voz…"));
            await voiceGate.WaitAsync();
            try
            {
                if (destroyed || sdkOwner != this || revision != desiredRevision) return;
                var sdk = VivoxService.Instance;
                string old = currentChannel;
                if (old != null)
                {
                    if (sdk.ActiveChannels.ContainsKey(old)) await sdk.LeaveChannelAsync(old);
                    currentChannel = null;
                }
                ClearParticipants();
                if (destroyed || revision != desiredRevision) return;
                if (target == null)
                {
                    pendingJoin = false;
                    SetState(VoiceState.Ready, L("Voice left", "Voz encerrada"));
                    return;
                }
                // An SDK fault can occur after it has already created the channel.
                if (sdk.ActiveChannels.ContainsKey(target))
                    await sdk.LeaveChannelAsync(target);
                if (destroyed || revision != desiredRevision) return;

                currentChannel = target; // Tracks cleanup even if the SDK throws after joining.
                if (positional)
                {
                    var props = new Channel3DProperties(48, 6, 1.0f, AudioFadeModel.InverseByDistance);
                    await sdk.JoinPositionalChannelAsync(target, ChatCapability.TextAndAudio, props);
                }
                else
                    await sdk.JoinGroupChannelAsync(target, ChatCapability.TextAndAudio);

                if (destroyed || revision != desiredRevision)
                {
                    await sdk.LeaveChannelAsync(target);
                    currentChannel = null;
                    ClearParticipants();
                    return;
                }
                joinedRevision = revision;
                pendingJoin = false;
                retryCount = 0;
                nextRetryAt = 0f;
                SetState(VoiceState.InChannel, L("Voice: ", "Voz: ") + (positional ? "3D" : L("Room", "Sala")));
            }
            catch (Exception e)
            {
                if (!destroyed && revision == desiredRevision)
                    ScheduleRetry(L("Voice transition failed", "Falha ao trocar de canal de voz"));
                Debug.LogWarning("[Vivox] Voice transition failed: " + e.Message);
            }
            finally
            {
                joining = false;
                voiceGate.Release();
                if (!destroyed) ApplyMuteState();
            }
        }

        internal void Leave()
        {
            if (desiredChannel == null && pendingJoin) return;
            desiredRoomCode = "";
            desiredChannel = null;
            desiredRevision++;
            pendingJoin = joining || currentChannel != null;
            retryCount = 0;
            nextRetryAt = 0f;
            ClearParticipants();
            ApplyMuteState();
            TryJoinDesired();
        }

        internal void SetPushToTalk(bool enabled)
        {
            if (pushToTalk == enabled)
                return;
            pushToTalk = enabled;
            GeracaoPtt++;
            pttHeld = false;
            PlayerPrefs.SetInt(PttPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMuteState();
        }

        internal void AlternarPttNoControle()
        {
            PttNoControle = !PttNoControle;
            GeracaoPtt++;
            CancelarPtt();
            PlayerPrefs.SetInt(PttPadKey, PttNoControle ? 1 : 0);
            PlayerPrefs.Save();
        }

        internal void CancelarPtt()
        {
            if (destroyed || !pushToTalk) return;
            bool interromper = pttHeld;
            pttHeld = false;
            if (interromper || appliedInputMuted == false) ApplyMuteState();
        }

        private void AtualizarSuspensaoDaCaptura(bool antes)
        {
            if(antes==CapturaSuspensa||destroyed)return;
            GeracaoPtt++;
            pttHeld=false;
            ApplyMuteState();
        }

        private void OnApplicationFocus(bool focused)
        {
            bool antes=CapturaSuspensa;
            capturaSemFoco=!focused;
            AtualizarSuspensaoDaCaptura(antes);
        }

        private void OnApplicationPause(bool paused)
        {
            bool antes=CapturaSuspensa;
            capturaAplicativoPausado=paused;
            AtualizarSuspensaoDaCaptura(antes);
        }

        private void OnEnable()
        {
            bool antes=CapturaSuspensa;
            capturaComponenteDesligado=false;
            capturaSemFoco=!Application.isFocused;
            AtualizarSuspensaoDaCaptura(antes);
        }

        private void OnDisable()
        {
            bool antes=CapturaSuspensa;
            capturaComponenteDesligado=true;
            AtualizarSuspensaoDaCaptura(antes);
            // Mesmo em mic aberto, desativar o componente deve fechar entrada.
            if(!destroyed&&appliedInputMuted!=true)ApplyMuteState();
        }

        internal void SetPushToTalkHeld(bool held)
        {
            // No LateUpdate, o botão costuma continuar no mesmo estado. Se o mute
            // falhou ao soltar, ainda precisamos tentar novamente neste quadro.
            if (destroyed || !pushToTalk || inputMuted || CapturaSuspensa) return;
            if (pttHeld == held && (held || appliedInputMuted == true)) return;
            if (!IsInChannel || !isActiveAndEnabled) return;
            pttHeld = held;
            ApplyMuteState();
        }

        internal void ToggleMicMute()
        {
            inputMuted = !inputMuted;
            GeracaoPtt++;
            if (inputMuted) CancelarPtt();
            ApplyMuteState();
        }

        internal void ToggleOutputMute()
        {
            outputMuted = !outputMuted;
            ApplyMuteState();
        }

        private void ApplyMuteState()
        {
            bool noCanal = IsInChannel;
            if (!noCanal)
            {
                GeracaoPtt++;
                pttHeld = false;
                if (!Available) return;
            }
            bool effectiveInputMute=CostaControlesHud.DeveMutarMicrofone(noCanal,inputMuted,pushToTalk,pttHeld,CapturaSuspensa);
            bool effectiveOutputMute = !noCanal || outputMuted;
            if (appliedInputMuted != effectiveInputMute)
            {
                try
                {
                    if (effectiveInputMute) VivoxService.Instance.MuteInputDevice();
                    else VivoxService.Instance.UnmuteInputDevice();
                    appliedInputMuted = effectiveInputMute;
                }
                catch (Exception e)
                {
                    proximaTentativaDeMudo=Time.unscaledTime+.25f;
                    Debug.LogWarning("[Vivox] Mic mute failed: "+e.Message);
                }
            }
            if (appliedOutputMuted != effectiveOutputMute)
            {
                try
                {
                    if (effectiveOutputMute) VivoxService.Instance.MuteOutputDevice();
                    else VivoxService.Instance.UnmuteOutputDevice();
                    appliedOutputMuted = effectiveOutputMute;
                }
                catch (Exception e) { Debug.LogWarning("[Vivox] Output mute failed: " + e.Message); }
            }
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
            if(CapturaSuspensa&&appliedInputMuted!=true&&Available&&Time.unscaledTime>=proximaTentativaDeMudo)
                ApplyMuteState();
            if (destroyed) return;

            if (joining && !joinTimeoutReported && Time.unscaledTime - joinStartedAt > JoinTimeoutSeconds)
            {
                joinTimeoutReported = true;
                // Never start a second SDK call while the first one is still in flight.
                SetState(VoiceState.Reconnecting, L("Waiting for the voice service…", "Aguardando o serviço de voz…"));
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

            // Entre envios, só examine referências gerenciadas. Ainda valide o
            // objeto da Unity (inclusive destruído) antes de enviar a posição.
            if (!proximityMode || currentChannel == null || joining || localListener is null) return;
            float agora = Time.unscaledTime;
            if (agora < nextPosUpdate || !IsInChannel || localListener == null) return;
            nextPosUpdate = agora + PosUpdateInterval;
            try
            {
                VivoxService.Instance.Set3DPosition(localListener.gameObject, currentChannel);
                posUpdateFailures = 0;
            }
            catch (Exception e)
            {
                // Falha de posição não deve matar a voz; loga só na primeira falha da sequência.
                posUpdateFailures++;
                if (posUpdateFailures == 1) Debug.LogWarning("[Vivox] Pos update failed: " + e.Message);
            }
        }

        internal void Shutdown()
        {
            if (destroyed) return;
            capturaComponenteDesligado=true;
            pttHeld=false;
            ApplyMuteState();
            destroyed = true;
            pendingJoin = false;
            desiredChannel = null;
            desiredRoomCode = "";
            _ = ShutdownAsync();
        }

        private async Task ShutdownAsync()
        {
            await voiceGate.WaitAsync();
            try
            {
                if (sdkOwner == this && VivoxService.Instance?.IsLoggedIn == true)
                {
                    await VivoxService.Instance.LeaveAllChannelsAsync();
                    await VivoxService.Instance.LogoutAsync();
                }
            }
            catch { /* ignore shutdown errors */ }
            finally
            {
                if (sdkOwner == this) sdkOwner = null;
                voiceGate.Release();
                UnbindEvents();
                loggedIn = false;
                initialized = false;
                initializing = false;
                joining = false;
                currentChannel = null;
                appliedInputMuted = null;
                appliedOutputMuted = null;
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
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    /// <summary>
    /// Stub de Vivox. Ative o define COSTA_VIVOX em Player Settings > Scripting Define Symbols
    /// após os pacotes Unity Services/Vivox serem resolvidos.
    /// </summary>
    internal sealed class CostaVivoxVoice : MonoBehaviour
    {
        internal enum VoiceState { Disabled, Initializing, Ready, Joining, InChannel, Reconnecting, Failed }

        internal readonly struct IncomingTextMessage
        {
            internal readonly string SenderName;
            internal readonly string SenderId;
            internal readonly string Text;
            internal readonly bool IsDirect;
            internal readonly bool FromSelf;
            internal readonly bool SystemNotice;

            internal IncomingTextMessage(string senderName, string senderId, string text, bool isDirect, bool fromSelf, bool systemNotice = false)
            {
                SenderName = senderName;
                SenderId = senderId;
                Text = text;
                IsDirect = isDirect;
                FromSelf = fromSelf;
                SystemNotice = systemNotice;
            }
        }

        internal bool Available => false;
        internal bool IsInChannel => false;
        internal bool InputMuted => false;
        internal bool OutputMuted => false;
        internal bool FalandoAgora => false;
        internal bool PushToTalk => true;
        internal bool PttNoControle => false;
        internal int GeracaoPtt => 0;
        internal void CancelarPtt() { }
        internal bool PushToTalkActive => false;
        internal bool IsTransmitting => false;
        internal bool CapturaSuspensa => true;
        internal bool ProximityMode => false;
        internal int ParticipantCount => 0;
        internal VoiceState State => VoiceState.Disabled;
        internal string Status { get; private set; } = L("Voice unavailable in this build", "Voz indisponível nesta versão");
        internal string CurrentChannel => "";
        internal string DesiredRoom => "";
        internal void SetProximityMode(bool enabled) { }
        internal void SetPushToTalk(bool enabled) { }
        internal void SetPushToTalkHeld(bool held) { }
        internal void SetListener(Transform listener) { }
        internal void SetDisplayName(string playerName) { }
        internal void Begin(string playerName, Transform listener) { }
        internal void JoinRoom(string roomCode) { }
        internal void JoinProximity(string roomCode) { }
        internal void Leave() { }
        internal void ToggleMicMute() { }
        internal void ToggleOutputMute() { }
        internal void CopyActiveSpeakers(List<string> output) => output.Clear();
        internal bool ToggleParticipantLocalMute(string playerId) => false;
        internal bool TryDequeueTextMessage(out IncomingTextMessage msg) { msg = default; return false; }
        internal bool SendChannelMessage(string raw) => false;
        internal bool SendDirectMessage(string playerId, string raw) => false;
        internal void Shutdown() { }
    }
}
#endif
