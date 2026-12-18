using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Authentication.PlayerAccounts;
using Unity.Services.Core;
using Unity.Services.Friends;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Options;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Unity é o único processo que lê sua sessão ou contata UGS. A leitura v1
    // continua disponível; comandos exigem a chave efêmera do launcher que abriu o jogo.
    internal sealed class CostaLauncherSocial : MonoBehaviour
    {
        private const string Flag = "--cl2-friends";
        private const string Protocol = "cl2-friends-v1";
        private static string helperNonce;
        private static CostaSocialChannel channel;
        private static CostaOnlinePanel panel;
        private static Func<bool> canJoin;
        private static bool pendingAction;
        internal static void BindPanel(CostaOnlinePanel current, Func<bool> allow)
        {
            if (channel == null) return;
            panel = current;
            canJoin = allow;
        }

        internal static void UnbindPanel(CostaOnlinePanel current)
        {
            if (current != panel) return;
            panel = null;
            canJoin = null;
        }

        private static bool CanJoin => panel?.CanJoinFromLauncher == true && canJoin?.Invoke() == true;
        private static bool linkPending, linked;
        internal static string LinkStatus { get; private set; } = "";
        internal static bool LinkPending => linkPending;
        internal static bool Linked => linked;
        internal static bool IsCompanion => helperNonce != null;
        internal static bool ProfileUnavailable { get; private set; }
        private static bool? accountLinkConfigured;
        internal static bool AccountLinkConfigured => AvailableOnDevice &&
            (accountLinkConfigured ??= CheckAccountLinkConfiguration());

        private static bool CheckAccountLinkConfiguration()
        {
            // A classe do SDK é interna. O asset já é carregado pelo próprio SDK.
            // Se o módulo/asset não expuser o ID, não inicie um login destinado a falhar.
            try
            {
                var settings = Resources.Load<ScriptableObject>("UnityPlayerAccountSettings");
                return settings?.GetType().GetProperty("ClientId")?.GetValue(settings) is string id &&
                    !string.IsNullOrWhiteSpace(id);
            }
            catch (Exception) { return false; }
        }
        internal static bool AvailableOnDevice =>
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            true;
#else
            false;
#endif
        private static bool BridgeAvailable =>
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX) && !UNITY_EDITOR
            true;
#else
            false;
#endif

        private static string LauncherRoot()
        {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
            string data = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            if (string.IsNullOrEmpty(data) || !Path.IsPathRooted(data))
            {
                string home = Environment.GetEnvironmentVariable("HOME");
                if (string.IsNullOrEmpty(home) || !Path.IsPathRooted(home)) return null;
                data = Path.Combine(home, ".local", "share");
            }
            return Path.Combine(data, "costa-livre-2-launcher");
#else
            string data = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return string.IsNullOrEmpty(data) || !Path.IsPathRooted(data) ? null : Path.Combine(data, "CostaLivre2Launcher");
#endif
        }

        private static string folder;
        private static string Folder => folder;
        // A trava sobrevive a cenas e callbacks de encerramento; o SO a libera com o processo.
        private static FileStream profileLease;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        [DllImport("libc", EntryPoint = "flock", SetLastError = true)]
        private static extern int Flock(IntPtr descriptor, int operation);
#endif

        private static bool TryLeaseProfile(string root)
        {
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX) && !UNITY_EDITOR
            if (profileLease != null) return true;
            FileStream lease = null;
            try
            {
                Directory.CreateDirectory(root);
                string path = Path.Combine(root, "game.lock");
                if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 ||
                    (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0))
                    return false;
                lease = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
                // fs2 usa flock(LOCK_EX | LOCK_NB) no Linux; FileStream.Lock usa outra família.
                if (Flock(lease.SafeFileHandle.DangerousGetHandle(), 2 | 4) != 0) return false;
#else
                lease.Lock(0, 1);
#endif
                profileLease = lease;
                lease = null;
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (DllNotFoundException) { return false; }
            catch (EntryPointNotFoundException) { return false; }
            finally { lease?.Dispose(); }
#else
            return false;
#endif
        }
        // A session-scoped MAC gives stable deduplication for live invites without
        // exposing a room code or making its short code space guessable from the ID.
        private static byte[] inviteDigestKey;
        private static readonly List<CostaFriends.RoomInvite> inviteBuffer = new();

        // Capability is emitted only by a build whose bootstrap recognizes the
        // flag. Old players must NEVER be launched speculatively as helpers.
#if UNITY_EDITOR
        [UnityEditor.Callbacks.PostProcessBuild(100)]
        private static void WriteProfileLeaseCapability(UnityEditor.BuildTarget target, string player)
        {
            if (target != UnityEditor.BuildTarget.StandaloneWindows64 &&
                target != UnityEditor.BuildTarget.StandaloneLinux64) return;
            string path = Path.Combine(Path.GetDirectoryName(player),
                Path.GetFileNameWithoutExtension(player) + "_Data", "StreamingAssets");
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, "costa-profile-lease-v2.txt"), "cl2-profile-lease-v2", new UTF8Encoding(false));
        }
#endif

        // The lease helper uses EXACTLY the same Windows LockFile / native flock
        // as normal players, including older builds. It performs no login, no
        // gameplay initialization and no save read/write. No global TCP port.
        private static void HoldProfileLease(string root, string nonce)
        {
            string temporary = null;
            bool ownsTemporary = false;
            bool ownsAlive = false;
            string alive = null;
            try
            {
                folder = Path.Combine(root, "social");
                if (!ValidFolder()) return;
                string request = Path.Combine(folder, "lease-" + nonce + ".req");
                var info = new FileInfo(request);
                if (!info.Exists || info.Length != 0 || (info.Attributes & FileAttributes.ReparsePoint) != 0 ||
                    (DateTime.UtcNow - info.LastWriteTimeUtc).TotalSeconds is < -2 or > 4) return;
                bool held = TryLeaseProfile(root);
                string outcome = held ? "held" : "busy";
                alive = Path.Combine(folder, "lease-" + nonce + ".alive");
                if (held)
                {
                    using (var file = new FileStream(alive, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                    { ownsAlive = true; file.WriteByte(1); }
                }
                temporary = Path.Combine(folder, "lease-" + nonce + ".tmp");
                string response = Path.Combine(folder, "lease-" + nonce + ".result");
                using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    ownsTemporary = true;
                    byte[] proof = Encoding.ASCII.GetBytes(nonce + ":" + outcome);
                    file.Write(proof, 0, proof.Length);
                    file.Flush();
                }
                File.Move(temporary, response);
                temporary = null;
                ownsTemporary = false;
                while (held)
                {
                    info.Refresh();
                    if (!info.Exists || info.Length != 0 || (info.Attributes & FileAttributes.ReparsePoint) != 0 ||
                        (DateTime.UtcNow - info.LastWriteTimeUtc).TotalSeconds is < -2 or > 4) break;
                    File.SetLastWriteTimeUtc(alive, DateTime.UtcNow);
                    System.Threading.Thread.Sleep(250);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            finally
            {
                profileLease?.Dispose();
                profileLease = null;
                if (ownsAlive)
                    try { File.Delete(alive); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                if (ownsTemporary && temporary != null)
                    try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                Application.Quit();
            }
        }

        [Serializable] private sealed class Person
        {
            public string name, state;
            public string target = "";
            public bool withdraw;
            public bool online;
        }
        [Serializable] private sealed class Snapshot
        {
            public string schema = Protocol;
            public string nonce, owner, status;
            public long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public bool live;
            public string caller = "", mode = "";
            public bool changing, joinable;
            public Person[] friends = Array.Empty<Person>();
            public Invite[] invites = Array.Empty<Invite>();
        }
        [Serializable] private sealed class Invite
        {
            public string id, sender, room;
            public long expires;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            helperNonce = null;
            panel = null;
            canJoin = null;
            pendingAction = false;
            channel = null;
            ProfileUnavailable = false;
            accountLinkConfigured = null;
            folder = null;
            inviteDigestKey = null;
            inviteBuffer.Clear();
            if (!BridgeAvailable) return;
            string root = LauncherRoot();
            string[] args = Environment.GetCommandLineArgs();
            int gateCheck = Array.IndexOf(args, "--cl2-profile-lease-v2");
            if (Application.isBatchMode && gateCheck >= 0 && gateCheck + 1 < args.Length && ValidNonce(args[gateCheck + 1]))
            {
                ProfileUnavailable = true; // HarborRun must not initialize even while Quit is pending.
                if (!string.IsNullOrEmpty(root)) HoldProfileLease(root, args[gateCheck + 1]);
                else Application.Quit(73);
                return;
            }
            if (string.IsNullOrEmpty(root) || !TryLeaseProfile(root))
            {
                ProfileUnavailable = true;
                Debug.LogWarning("Costa Livre 2: perfil em uso ou inacessível. Nenhuma gravação foi iniciada.");
                Application.Quit(73);
                return;
            }
            folder = Path.Combine(root, "social");
            int flag = Array.IndexOf(args, Flag);
            if (flag >= 0 && flag + 1 < args.Length && ValidNonce(args[flag + 1]) && Application.isBatchMode)
                helperNonce = args[flag + 1];
            if (!IsCompanion)
            {
                try
                {
                    string secret = Environment.GetEnvironmentVariable(CostaSocialChannel.EnvironmentName);
                    if (CostaSocialChannel.Hex(secret, 64))
                    {
                        Environment.SetEnvironmentVariable(CostaSocialChannel.EnvironmentName, null);
                        channel = new CostaSocialChannel(secret);
                    }
                }
                catch (Exception) { channel = null; } // Leitura v1 não depende do canal.
            }
            var runner = new GameObject("Costa Friends Bridge");
            UnityEngine.Object.DontDestroyOnLoad(runner);
            runner.AddComponent<CostaLauncherSocial>();
        }

        internal static bool ValidNonce(string text) =>
            text is { Length: 32 } && text.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

        private static bool ValidFolder()
        {
            var root = Path.GetDirectoryName(Folder);
            return root != null && Directory.Exists(Folder) &&
                (File.GetAttributes(root) & FileAttributes.ReparsePoint) == 0 &&
                (File.GetAttributes(Folder) & FileAttributes.ReparsePoint) == 0;
        }

        private static bool ValidRequest(string nonce)
        {
            if (!ValidNonce(nonce)) return false;
            var p = new FileInfo(Path.Combine(Folder, nonce + ".req"));
            if (!p.Exists || p.Length != 0 || (p.Attributes & FileAttributes.ReparsePoint) != 0) return false;
            double age = (DateTime.UtcNow - p.LastWriteTimeUtc).TotalSeconds;
            return age >= -2 && age <= 45 && !File.Exists(Path.Combine(Folder, nonce + ".json"));
        }

        private static bool ActionExists(string path)
        {
            var file = new FileInfo(path);
            return file.Exists && file.Length is > 0 and <= 512 &&
                (file.Attributes & FileAttributes.ReparsePoint) == 0 &&
                (DateTime.UtcNow - file.LastWriteTimeUtc).TotalSeconds is >= -2 and <= 12;
        }

        private static void PublishFile(string target, string value)
        {
            string tmp = Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".tmp");
            bool own = false;
            try
            {
                using (var file = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    own = true;
                    byte[] bytes = Encoding.UTF8.GetBytes(value);
                    file.Write(bytes, 0, bytes.Length);
                }
                File.Move(tmp, target);
                own = false;
            }
            finally { if (own) File.Delete(tmp); }
        }

        private static void ReadAction()
        {
            if (pendingAction || channel == null || !CostaFriends.LauncherReady || !ValidFolder()) return;
            foreach (string path in Directory.EnumerateFiles(Folder, "*.act"))
            {
                string nonce = Path.GetFileNameWithoutExtension(path);
                if (!ValidNonce(nonce) || !ActionExists(path)) continue;
                string result = Path.Combine(Folder, nonce + ".ack");
                if (File.Exists(result)) continue;
                string value;
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (file.Length is <= 0 or > 512) continue;
                    byte[] bytes = new byte[(int)file.Length];
                    if (file.Read(bytes, 0, bytes.Length) != bytes.Length || file.ReadByte() != -1) continue;
                    value = Encoding.ASCII.GetString(bytes);
                }
                if (!channel.Take(value, nonce, CostaFriends.PlayerId, DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    out string verb, out string target)) continue;
                _ = Execute(path, nonce, result, verb, target);
                return;
            }
        }

        private static async Task Execute(string path, string nonce, string result, string verb, string target)
        {
            pendingAction = true;
            try
            {
                string owner = CostaFriends.PlayerId;
                string status;
                try
                {
                    status = verb switch
                    {
                        "presence" => CostaFriends.ChoosePresence(target),
                        "limited" => "limited",
                        "accept" or "decline" => Reply(verb, target),
                        "send" or "cancel" => await Deliver(verb, target),
                        _ => "invalid"
                    };
                }
                catch (Exception) { status = "unconfirmed"; }
                if (channel != null && ValidFolder() && ActionExists(path) && owner == CostaFriends.PlayerId)
                    PublishFile(result, channel.Acknowledge(nonce, status));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException) { }
            finally { pendingAction = false; }
        }

        private static string Target(string user, string code, string sentId) =>
            sentId.Length != 0 ? channel.Mac("cancel\n" + user + "\n" + sentId) :
            string.IsNullOrEmpty(code) ? "" : channel.Mac("send\n" + user + "\n" + code);

        private static Person Describe(CostaFriends.Person friend, string code, long now)
        {
            string sentId = channel == null ? "" : CostaFriends.OutgoingId(friend.Id, now);
            return new Person {
                name = InviteLabel(friend.Name, 80, L("Friend", "Amigo")),
                state = Limit(friend.Availability, 90), online = friend.Online,
                target = channel == null ? "" : Target(friend.Id, code, sentId),
                withdraw = sentId.Length != 0
            };
        }

        private static Task<string> Deliver(string verb, string target)
        {
            if (!CostaSocialChannel.Hex(target, 64) || panel == null) return Task.FromResult("invalid");
            // Recalcular contra a sessão ATUAL: um botão antigo não pode convidar para outra sala.
            bool available = panel.LauncherRoom(out string code, out string title);
            if (verb == "send" && !available) return Task.FromResult("unavailable");
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var people = new List<CostaFriends.Person>();
            CostaFriends.CopyFriends(people, new List<CostaFriends.Person>(), new List<CostaFriends.Person>());
            foreach (var friend in people)
            {
                string sentId = CostaFriends.OutgoingId(friend.Id, now);
                if ((verb == "cancel") != (sentId.Length != 0)) continue;
                if (Target(friend.Id, code, sentId) == target)
                    return CostaFriends.OperateRoomInvite(friend.Id, code, title, sentId);
            }
            return Task.FromResult("expired");
        }

        private static string Reply(string verb, string target)
        {
            if (inviteDigestKey == null || !CostaSocialChannel.Hex(target, 64)) return "invalid";
            using var mac = new HMACSHA256(inviteDigestKey);
            var current = new List<CostaFriends.RoomInvite>();
            CostaFriends.CopyRoomInvites(current);
            foreach (var pending in current)
            {
                if (InviteId(mac, pending) != target || !CostaFriends.CurrentInvite(pending)) continue;
                if (verb == "decline")
                {
                    CostaFriends.RemoveRoomInvite(pending.SenderId, pending.EventId);
                    return "dismissed";
                }
                if (!CanJoin) return "menu";
                // O fluxo normal continua responsável por pedir senha e validar a sala.
                // O convite permanece pendente até a conexão ser confirmada no painel.
                return panel.JoinFriendRoom(pending) ? "joining" : "unavailable";
            }
            return "expired";
        }

        internal static void Pump()
        {
            try
            {
                if (channel != null)
                {
                    CostaFriends.RefreshPresence();
                    ReadAction();
                }
                if (!ValidFolder()) return;
                foreach (string path in Directory.EnumerateFiles(Folder, "*.req"))
                {
                    string nonce = Path.GetFileNameWithoutExtension(path);
                    if (!ValidRequest(nonce)) continue;
                    if (!CostaFriends.LauncherReady)
                    {
                        if (CostaFriends.Loading) return;
                        Write(nonce, "open_game", "", Array.Empty<Person>());
                    }
                    else
                    {
                        try
                        {
                            string directory = Path.GetDirectoryName(Application.dataPath);
                            if (!string.IsNullOrEmpty(directory))
                                File.WriteAllText(Path.Combine(Folder, "companion-path.txt"), directory);
                        }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                        var people = new List<CostaFriends.Person>();
                        CostaFriends.CopyFriends(people, new List<CostaFriends.Person>(), new List<CostaFriends.Person>());
                        string code = "";
                        if (channel != null && panel != null) panel.LauncherRoom(out code, out _);
                        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        Write(nonce, "ok", CostaFriends.PlayerId, people.Take(300)
                            .Select(p => Describe(p, code, now)).ToArray(), live: true, invites: CaptureInvites());
                    }
                    return;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal static async Task ReadWhileClosed()
        {
            string nonce = helperNonce;
            bool valid = false;
            try
            {
                valid = ValidFolder() && ValidRequest(nonce);
                if (!valid) return;
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                var player = AuthenticationService.Instance;
                // A cache miss must never create a second anonymous identity.
                if (!player.IsSignedIn && !player.SessionTokenExists)
                {
                    Write(nonce, "open_game", "", Array.Empty<Person>());
                    return;
                }
                if (!player.IsSignedIn)
                    await player.SignInAnonymouslyAsync(new SignInOptions { CreateAccount = false });
                var friends = FriendsService.Instance;
                await friends.InitializeAsync(new InitializeOptions().WithMemberProfile(true).WithMemberPresence(true).WithEvents(false));
                var people = new List<Person>();
                foreach (var item in friends.Friends)
                {
                    if (people.Count >= 300) break;
                    var member = item?.Member;
                    if (member == null || string.IsNullOrEmpty(member.Id)) continue;
                    var availability = member.Presence?.Availability;
                    string state = availability switch {
                        Availability.Online => "Online", Availability.Busy => "Na sala",
                        Availability.Away => "Ausente", Availability.Invisible or Availability.Offline => "Offline", _ => "Desconhecido"
                    };
                    string name = member.Profile?.Name;
                    people.Add(new Person { name = Limit(string.IsNullOrWhiteSpace(name) ? Limit(member.Id, 8) : name, 80),
                        state = state, online = availability is Availability.Online or Availability.Busy });
                }
                Write(nonce, "ok", player.PlayerId, people.ToArray());
                // Do not sign out or send presence from the helper.
            }
            catch (Exception)
            {
                if (valid)
                {
                    try { Write(nonce, "unavailable", "", Array.Empty<Person>()); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            finally { Application.Quit(); }
        }

        private static string Limit(string text, int length) =>
            string.IsNullOrEmpty(text) ? "" : new string(text.Where(c => !char.IsControl(c)).Take(length).ToArray());

        private static string InviteLabel(string text, int length, string fallback)
        {
            // Remove formatting characters such as bidi overrides before desktop display.
            string label = string.IsNullOrEmpty(text) ? "" : new string(text
                .Where(c => !char.IsControl(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)
                .Take(length).ToArray()).Trim();
            if (label.Length != 0 && char.IsHighSurrogate(label[label.Length - 1]))
                label = label.Substring(0, label.Length - 1);
            return label.Length == 0 ? fallback : label;
        }

        private static string InviteId(HMACSHA256 mac, CostaFriends.RoomInvite pending)
        {
            byte[] digest = mac.ComputeHash(Encoding.UTF8.GetBytes(
                pending.SenderId.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" +
                pending.SenderId + pending.EventId));
            return BitConverter.ToString(digest).Replace("-", "").ToLowerInvariant();
        }

        private static Invite[] CaptureInvites()
        {
            CostaFriends.CopyRoomInvites(inviteBuffer);
            if (inviteBuffer.Count == 0) return Array.Empty<Invite>();
            try
            {
                if (inviteDigestKey == null)
                {
                    byte[] key = new byte[32];
                    using (var random = RandomNumberGenerator.Create())
                        random.GetBytes(key);
                    inviteDigestKey = key;
                }
                using var mac = new HMACSHA256(inviteDigestKey);
                var invites = new List<Invite>();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var pending in inviteBuffer)
                {
                    if (invites.Count >= 32) break;
                    if (pending == null || string.IsNullOrEmpty(pending.SenderId) || !ValidNonce(pending.EventId)) continue;
                    string id = InviteId(mac, pending);
                    if (!seen.Add(id)) continue;
                    invites.Add(new Invite {
                        id = id,
                        expires = pending.ExpiresUtcMs / 1000,
                        sender = InviteLabel(pending.SenderName, 80, L("Friend", "Amigo")),
                        room = InviteLabel(pending.RoomName, 100, "Costa Livre 2")
                    });
                }
                return invites.ToArray();
            }
            catch (CryptographicException) { return Array.Empty<Invite>(); }
            finally { inviteBuffer.Clear(); }
        }

        private static void Write(string nonce, string status, string owner, Person[] people, bool live = false,
            Invite[] invites = null)
        {
            if (!ValidFolder() || !ValidRequest(nonce)) return;
            var data = new Snapshot { nonce = nonce, owner = Limit(owner, 160), status = status, friends = people,
                live = live, invites = live ? invites ?? Array.Empty<Invite>() : Array.Empty<Invite>() };
            if (live && channel != null && CostaFriends.LauncherReady && data.owner == CostaFriends.PlayerId)
            {
                data.caller = channel.Owner(data.owner);
                data.mode = CostaFriends.PresenceMode;
                data.changing = CostaFriends.PresencePending;
                data.joinable = CanJoin;
            }
            string json = JsonUtility.ToJson(data);
            if (data.caller.Length != 0)
                PublishFile(Path.Combine(Folder, nonce + ".proof"), channel.Mac("cl2-snapshot-v1\n" + json));
            if (ValidRequest(nonce)) PublishFile(Path.Combine(Folder, nonce + ".json"), json);
        }

        internal static async void LinkUnityAccount()
        {
            if (linkPending || linked || !AvailableOnDevice) return;
            if (!AccountLinkConfigured)
            {
                LinkStatus = L("Unity account linking is not configured in this build.",
                    "O vínculo de conta Unity não está configurado nesta build.");
                return;
            }
            linkPending = true;
            LinkStatus = L("Finish linking in your browser…", "Conclua o vínculo no navegador…");
            try
            {
                var player = AuthenticationService.Instance;
                string current = player.PlayerId;
                if (!player.IsSignedIn || string.IsNullOrEmpty(current))
                    throw new InvalidOperationException();
                var info = await player.GetPlayerInfoAsync();
                if (!string.IsNullOrEmpty(info.GetUnityId()))
                {
                    linked = true;
                    LinkStatus = L("Unity account already linked.", "Esta conta Unity já está vinculada.");
                    return;
                }
                var account = PlayerAccountService.Instance;
                if (!account.IsSignedIn)
                {
                    var signedIn = new TaskCompletionSource<bool>();
                    void Complete() => signedIn.TrySetResult(true);
                    account.SignedIn += Complete;
                    try
                    {
                        var flow = account.StartSignInAsync();
                        var limit = Task.Delay(120_000);
                        if (await Task.WhenAny(flow, limit) != flow) throw new TimeoutException();
                        await flow;
                        if (!account.IsSignedIn && await Task.WhenAny(signedIn.Task, limit) != signedIn.Task)
                            throw new TimeoutException();
                    }
                    finally { account.SignedIn -= Complete; }
                }
                if (!player.IsSignedIn || current != player.PlayerId || string.IsNullOrEmpty(account.AccessToken))
                    throw new InvalidOperationException();
                await player.LinkWithUnityAsync(account.AccessToken);
                if (player.PlayerId != current)
                    throw new InvalidOperationException();
                linked = true;
                LinkStatus = L("Unity account linked. Player ID unchanged.", "Conta Unity vinculada. Seu ID continua o mesmo.");
            }
            catch (TimeoutException)
            {
                LinkStatus = L("Link timed out. Try again.", "O vínculo expirou. Tente novamente.");
            }
            catch (Exception)
            {
                LinkStatus = L("Could not link. Check the Unity provider setup.", "Não consegui vincular. Confira o provedor Unity.");
            }
            finally { linkPending = false; }
        }

        private float next;
        private void Start()
        {
            if (CostaLauncherSocial.IsCompanion)
            {
                Application.runInBackground = true;
                _ = CostaLauncherSocial.ReadWhileClosed();
            }
        }

        private void Update()
        {
            if (CostaLauncherSocial.IsCompanion || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1.5f;
            CostaLauncherSocial.Pump();
        }
    }
}
