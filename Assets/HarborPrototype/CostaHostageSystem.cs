using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaHostageSystem
    {
        private sealed class Hostage
        {
            internal HarborCharacter Body;
            internal CapsuleCollider Hitbox;
            internal Vector3 Home;
            internal float HomeYaw;
            internal bool IsClerk;
            internal bool ArmedSecurity;
            internal float Fear;
            internal float Courage;
            internal float GazeAwayTimer;
            internal float SilentAlarmProgress;
            internal bool AlarmTriggered;
            internal bool ArmedReacting;
            internal float FireCooldown;
            internal CostaNpcReactions Reaction;
            internal bool Alive => Reaction?.Alive == true;
            internal float RespawnAt;
            internal Vector3 CurrentPos;
        }

        private const int NpcsPerSite = 3;
        private const float ActiveRadius = 26f;
        private const float AimRange = 11.5f;
        private const float GazeLossGrace = 3.5f;
        private const float WarningShotRadius = 15.5f;
        private const float UpwardPitchThreshold = -18f;

        private readonly Hostage[,] pool;
        private readonly bool[] siteAlerted;
        private readonly float[] siteCalmAt;
        private readonly Transform root;
        private bool online;
        private int activeSite = -1;
        private GUIStyle labelStyle;
        private GUIStyle barTextStyle;

        internal CostaHostageSystem(HarborBlockout art, Transform parent)
        {
            int count = CostaRobberies.LegacySites;
            pool = new Hostage[count, NpcsPerSite];
            siteAlerted = new bool[count];
            siteCalmAt = new float[count];

            root = new GameObject("RobberyHostages").transform;
            root.SetParent(parent, false);

            Vector3[] offsets =
            {
                new(-1.55f, 0f, 1.55f),
                new(1.55f, 0f, -0.75f),
                new(-1.35f, 0f, -1.35f)
            };

            for (int s = 0; s < count; s++)
            {
                Vector3 center = CostaRobberies.Sites[s].Point;
                for (int n = 0; n < NpcsPerSite; n++)
                {
                    bool clerk = n == 0;
                    float seed = Mathf.Sin((s * 17 + n * 31 + 5) * 1.37f) * 0.5f + 0.5f;
                    float courage = clerk ? Mathf.Lerp(0.56f, 0.88f, seed) : Mathf.Lerp(0.18f, 0.54f, seed);
                    bool armed = clerk && courage > 0.72f;
                    Vector3 home = center + offsets[n];
                    HarborCharacter body = art.Person(
                        clerk ? $"ShopClerk_{s}" : $"Hostage_{s}_{n}",
                        root,
                        home,
                        armed ? new Color(0.24f, 0.30f, 0.38f) : Color.white);
                    Texture2D look = Resources.Load<Texture2D>($"Harbor/Wardrobe/look-{(s * 3 + n) % 10 + 1}");
                    if (look != null)
                        body.WearTexture(look);

                    CapsuleCollider col = body.Root.gameObject.AddComponent<CapsuleCollider>();
                    col.center = Vector3.up * 0.92f;
                    col.radius = 0.32f;
                    col.height = 1.84f;
                    col.isTrigger = true;
                    var reaction = CostaNpcReactions.Attach(body.Root.gameObject, body, armed ? 90f : 60f, courage, false, false);
                    body.Root.gameObject.SetActive(false);

                    var hostage = new Hostage
                    {
                        Body = body,
                        Hitbox = col,
                        Home = home,
                        HomeYaw = clerk ? 180f : (n == 1 ? -135f : 135f),
                        IsClerk = clerk,
                        ArmedSecurity = armed,
                        Courage = courage,
                        Reaction = reaction,
                        CurrentPos = home
                    };
                    pool[s, n] = hostage;
                    int site = s;
                    reaction.Died += () => HostageDied(hostage, site);
                }
            }
        }

        internal void SetOnline(bool online)
        {
            this.online = online;
            root.gameObject.SetActive(!online);
            if (online && activeSite >= 0)
            {
                SetSiteVisible(activeSite, false);
                activeSite = -1;
            }
        }

        internal void NotifyRobberyStarted(int site)
        {
            if (site < 0 || site >= siteAlerted.Length)
                return;
            siteAlerted[site] = true;
            siteCalmAt[site] = Time.time + 45f;
            for (int n = 0; n < NpcsPerSite; n++)
            {
                Hostage h = pool[site, n];
                if (!h.Alive) continue;
                h.Fear = Mathf.Max(h.Fear, 0.42f);
                h.GazeAwayTimer = 0f;
            }
        }

        internal float GetLootSpeedMultiplier(int site)
        {
            if (site < 0 || site >= siteAlerted.Length)
                return 1f;
            int aliveCount = 0;
            int intimidatedCount = 0;
            float avgFear = 0f;
            for (int n = 0; n < NpcsPerSite; n++)
            {
                Hostage h = pool[site, n];
                if (!h.Alive) continue;
                aliveCount++;
                avgFear += h.Fear;
                if (h.Fear >= 0.65f)
                    intimidatedCount++;
            }
            if (aliveCount == 0)
                return 1.35f;
            if (intimidatedCount == aliveCount)
                return 2.0f;
            return Mathf.Lerp(1.0f, 1.75f, avgFear / aliveCount);
        }

        internal void ThreatenShout(Vector3 origin)
        {
            if (activeSite < 0)
                return;
            for (int n = 0; n < NpcsPerSite; n++)
            {
                Hostage h = pool[activeSite, n];
                if (!h.Alive || (h.CurrentPos - origin).sqrMagnitude > 144f)
                    continue;
                h.Fear = Mathf.Clamp01(h.Fear + (h.ArmedSecurity ? 0.22f : 0.42f));
                h.SilentAlarmProgress = Mathf.Max(0f, h.SilentAlarmProgress - 0.35f);
                h.GazeAwayTimer = 0f;
            }
        }

        internal bool TryHit(Collider collider, int damage, Action<string> onNotice, Action onCrime, out bool kill) =>
            TryHitComImpulso(collider, damage, Vector3.back * 4f, onNotice, onCrime, out kill);

        internal bool TryHit(Collider collider, int damage, Vector3 origin, Action<string> onNotice, Action onCrime, out bool kill)
        {
            Vector3 impulso = Vector3.back * 4f;
            if (collider != null)
            {
                Vector3 direcao = new Vector3(collider.bounds.center.x - origin.x, 0f, collider.bounds.center.z - origin.z);
                if (direcao.sqrMagnitude > .01f)
                    impulso = direcao.normalized * 4f;
            }
            return TryHitComImpulso(collider, damage, impulso, onNotice, onCrime, out kill);
        }

        private bool TryHitComImpulso(Collider collider, int damage, Vector3 impulso, Action<string> onNotice, Action onCrime, out bool kill)
        {
            kill = false;
            if (collider == null || activeSite < 0 || damage <= 0)
                return false;
            for (int n = 0; n < NpcsPerSite; n++)
            {
                Hostage h = pool[activeSite, n];
                if (!h.Alive || h.Hitbox != collider)
                    continue;
                if (h.Body == null || h.Body.Root == null)
                    return false;
                // Uma única fonte de HP e uma aplicação de dano, também para execução/atropelamento.
                h.Reaction.TakeHit(damage, h.CurrentPos + Vector3.up * 1.1f, Vector3.up, impulso);
                h.Fear = Mathf.Clamp01(h.Fear + 0.35f);
                siteAlerted[activeSite] = true;
                siteCalmAt[activeSite] = Time.time + 50f;
                if (!h.Alive)
                {
                    kill = true;
                    onNotice?.Invoke(h.ArmedSecurity
                        ? L("Armed security neutralized!", "Segurança armado neutralizado!")
                        : L("Hostage down! Police alerted.", "Refém abatido! Polícia alertada."));
                    onCrime?.Invoke();
                }
                return true;
            }
            return false;
        }

        private void HostageDied(Hostage hostage, int site)
        {
            // Callback é notificação idempotente, não um segundo pedido de morte.
            if (hostage.RespawnAt > 0f) return;
            hostage.RespawnAt = Time.time + 90f;
            hostage.ArmedReacting = false;
            if (hostage.Body?.Root != null)
                hostage.Body.Root.gameObject.SetActive(false);
            siteAlerted[site] = true;
            siteCalmAt[site] = Time.time + 50f;
        }

        private static void RespawnHostage(Hostage hostage)
        {
            hostage.Body.Root.gameObject.SetActive(false);
            hostage.CurrentPos = hostage.Home;
            hostage.Reaction.ResetForSpawn(hostage.ArmedSecurity ? 90f : 60f);
            hostage.Body.Root.SetPositionAndRotation(hostage.Home, Quaternion.Euler(0f, hostage.HomeYaw, 0f));
            hostage.Hitbox.enabled = true;
            hostage.Fear = hostage.GazeAwayTimer = hostage.SilentAlarmProgress = hostage.FireCooldown = 0f;
            hostage.AlarmTriggered = hostage.ArmedReacting = false;
            hostage.RespawnAt = 0f;
            hostage.Body.Animate(HarborCharacter.Motion.Idle, snap: true);
            hostage.Body.Root.gameObject.SetActive(true);
        }

        internal void Update(
            Vector3 playerPos,
            Camera cam,
            bool aiming,
            bool hasFirearm,
            float pitch,
            bool shotFired,
            float delta,
            Action<int, string> onSilentAlarm,
            Action<Vector3, int> onSecurityHitPlayer)
        {
            if (online)
                return;
            float bestDistSq = ActiveRadius * ActiveRadius;
            int nearest = -1;
            for (int s = 0; s < CostaRobberies.LegacySites; s++)
            {
                float dSq = (CostaRobberies.Sites[s].Point - playerPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    nearest = s;
                }
            }

            if (activeSite != nearest)
            {
                if (activeSite >= 0)
                    SetSiteVisible(activeSite, false);
                activeSite = nearest;
                if (activeSite >= 0)
                {
                    // O relógio continua enquanto o NPC está descarregado. Ao voltar
                    // direto à loja (por exemplo, após trocar de interior), não reative
                    // a mira de um alarme que já venceu.
                    if (siteAlerted[activeSite] && Time.time >= siteCalmAt[activeSite])
                        ResetSiteState(activeSite);
                    SetSiteVisible(activeSite, true);
                }
            }

            if (activeSite < 0)
                return;

            Vector3 siteCenter = CostaRobberies.Sites[activeSite].Point;
            float distToSite = Vector3.Distance(playerPos, siteCenter);
            bool inShop = distToSite <= 14.5f;
            bool warningShot = shotFired && hasFirearm && distToSite <= WarningShotRadius;
            bool upwardShot = warningShot && pitch < UpwardPitchThreshold;

            if ((aiming && hasFirearm && inShop) || warningShot)
            {
                siteAlerted[activeSite] = true;
                siteCalmAt[activeSite] = Time.time + 40f;
            }
            else if (siteAlerted[activeSite] && Time.time > siteCalmAt[activeSite] && distToSite > 18f)
            {
                ResetSiteState(activeSite);
            }

            bool podeMirar = aiming && hasFirearm;
            Vector3 camPos = default, camFwd = default;
            if (podeMirar)
            {
                if (cam != null)
                {
                    Transform pose = cam.transform;
                    camPos = pose.position;
                    camFwd = pose.forward;
                }
                else
                {
                    camPos = playerPos + Vector3.up * 1.5f;
                    camFwd = Vector3.forward;
                }
            }

            for (int n = 0; n < NpcsPerSite; n++)
            {
                Hostage h = pool[activeSite, n];
                if (h.Body == null || h.Body.Root == null)
                    continue;
                if (!h.Alive)
                {
                    // HP zero por atropelamento pode anteceder o fim da queda. Encerrar a vida
                    // pela API única também nesse caminho, sem reviver a partir de RespawnAt=0.
                    if (h.RespawnAt <= 0f)
                        h.Reaction.Kill(-h.Body.Root.forward);
                    if (h.RespawnAt > 0f && Time.time >= h.RespawnAt && distToSite > 18f)
                    {
                        RespawnHostage(h);
                    }
                    continue;
                }

                if (warningShot)
                {
                    float pulse = upwardShot ? 0.48f : 0.36f;
                    h.Fear = Mathf.Clamp01(h.Fear + pulse);
                    h.GazeAwayTimer = 0f;
                    h.SilentAlarmProgress = Mathf.Max(0f, h.SilentAlarmProgress - 0.45f);
                    if (h.Fear >= 0.65f)
                        h.ArmedReacting = false;
                }

                Vector3 npcHead = (h.Reaction.IsLaunched ? h.Body.Root.position : h.CurrentPos) + Vector3.up * 1.35f;
                bool playerAimingAtNpc = false;
                if (podeMirar)
                {
                    Vector3 toNpc = npcHead - camPos;
                    float npcDist = toNpc.magnitude;
                    playerAimingAtNpc = npcDist <= AimRange
                        && Vector3.Dot(camFwd, toNpc / Mathf.Max(0.01f, npcDist)) > 0.72f;
                }

                if (playerAimingAtNpc)
                {
                    h.Fear = Mathf.Clamp01(h.Fear + 0.55f * delta);
                    h.GazeAwayTimer = 0f;
                    h.SilentAlarmProgress = Mathf.Max(0f, h.SilentAlarmProgress - 0.35f * delta);
                    if (h.Fear >= 0.62f)
                        h.ArmedReacting = false;
                }
                else if (siteAlerted[activeSite])
                {
                    h.GazeAwayTimer += delta;
                    if (h.GazeAwayTimer > GazeLossGrace)
                    {
                        float decay = (0.14f + h.Courage * 0.16f) * delta;
                        h.Fear = Mathf.Max(0f, h.Fear - decay);
                    }

                    if (h.Fear < 0.35f && h.Courage >= 0.48f && inShop)
                    {
                        if (!h.AlarmTriggered)
                        {
                            h.SilentAlarmProgress = Mathf.Min(1f, h.SilentAlarmProgress + (0.22f + h.Courage * 0.25f) * delta);
                            if (h.SilentAlarmProgress >= 1f)
                            {
                                h.AlarmTriggered = true;
                                if (h.ArmedSecurity)
                                {
                                    h.ArmedReacting = true;
                                    h.FireCooldown = 0.6f;
                                    onSilentAlarm?.Invoke(activeSite,
                                        L("Security drew a weapon and alerted police!", "Segurança sacou uma arma e acionou a polícia!"));
                                }
                                else
                                {
                                    onSilentAlarm?.Invoke(activeSite,
                                        L("A brave clerk triggered the silent alarm!", "Um funcionário corajoso acionou o alarme silencioso!"));
                                }
                            }
                        }
                        else if (h.ArmedSecurity && !h.ArmedReacting)
                        {
                            h.ArmedReacting = true;
                            h.FireCooldown = 0.8f;
                        }
                    }
                }
                else
                {
                    h.Fear = Mathf.Max(0f, h.Fear - 0.25f * delta);
                    h.SilentAlarmProgress = 0f;
                }

                if (h.ArmedReacting && inShop)
                {
                    h.FireCooldown -= delta;
                    if (h.FireCooldown <= 0f)
                    {
                        h.FireCooldown = 1.35f;
                        // Sem linha de visão, sem dano através da parede (padrão Territory).
                        if (!Physics.Linecast(npcHead, playerPos + Vector3.up * 1.1f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            onSecurityHitPlayer?.Invoke(npcHead, 9);
                    }
                }

                // Pose & animation (lightweight distance-culled)
                if (h.Reaction.IsLaunched || h.Reaction.IsIntimidated)
                    continue;
                // Aterrissagem veicular: adota o ponto real do corpo em vez de
                // saltar de volta para Home na primeira pose pós-voo.
                h.CurrentPos = h.Body.Root.position;
                Vector3 lookDir = playerPos - h.CurrentPos;
                lookDir.y = 0f;
                float targetYaw = siteAlerted[activeSite] && lookDir.sqrMagnitude > 0.04f
                    ? Mathf.Atan2(lookDir.x, lookDir.z) * Mathf.Rad2Deg
                    : h.HomeYaw;
                h.Body.Root.position = h.CurrentPos;
                h.Body.Root.rotation = Quaternion.Slerp(h.Body.Root.rotation, Quaternion.Euler(0f, targetYaw, 0f), delta * 7f);

                bool crouched = h.Fear >= 0.60f && !h.ArmedReacting;
                bool aimingGun = h.ArmedReacting;
                bool amostrou = h.Body.AmostrarRepousoDeNpc(HarborCharacter.Motion.Idle,
                    distToSite * distToSite, crouched, essencial: aimingGun);
                if (amostrou && !crouched && aimingGun)
                    h.Body.HoldWeapon(true, 0f, true);
            }
        }

        internal void DrawHud(Camera cam, int lootingSite, float lootProgress, float lootMult)
        {
            if (online || cam == null)
                return;

            EnsureStyles();

            if (activeSite >= 0 && siteAlerted[activeSite])
            {
                for (int n = 0; n < NpcsPerSite; n++)
                {
                    Hostage h = pool[activeSite, n];
                    if (!h.Alive) continue;
                    Vector3 worldHead = (h.Reaction != null && h.Reaction.IsLaunched ? h.Body.Root.position : h.CurrentPos)
                        + Vector3.up * (h.Fear >= 0.60f ? 1.55f : 2.08f);
                    Vector3 screen = cam.WorldToScreenPoint(worldHead);
                    if (screen.z <= 0.3f || screen.z > 18f)
                        continue;

                    float x = screen.x;
                    float y = Screen.height - screen.y;
                    float w = 96f;
                    float bh = 7f;

                    string tag;
                    Color fill;
                    if (h.ArmedReacting)
                    {
                        tag = L("Armed!", "Armado!");
                        fill = new Color(0.95f, 0.24f, 0.22f);
                    }
                    else if (h.SilentAlarmProgress > 0.05f && !h.AlarmTriggered)
                    {
                        tag = L("Alarm!", "Alarme!");
                        fill = new Color(0.96f, 0.42f, 0.16f);
                    }
                    else if (h.Fear >= 0.65f)
                    {
                        tag = L("Surrendered", "Rendido");
                        fill = new Color(0.24f, 0.84f, 0.50f);
                    }
                    else
                    {
                        tag = h.IsClerk ? L("Nervous clerk", "Caixa nervoso") : L("Nervous", "Nervoso");
                        fill = new Color(0.94f, 0.76f, 0.24f);
                    }

                    GUI.color = new Color(0.05f, 0.08f, 0.10f, 0.78f);
                    GUI.DrawTexture(new Rect(x - w * 0.5f - 2, y - 20, w + 4, 30), Texture2D.whiteTexture);

                    GUI.color = Color.white;
                    GUI.Label(new Rect(x - w * 0.5f, y - 19, w, 16), tag, labelStyle);

                    GUI.color = new Color(0.18f, 0.22f, 0.24f, 0.9f);
                    GUI.DrawTexture(new Rect(x - w * 0.5f, y - 1, w, bh), Texture2D.whiteTexture);
                    GUI.color = fill;
                    GUI.DrawTexture(new Rect(x - w * 0.5f, y - 1, w * Mathf.Clamp01(h.Fear), bh), Texture2D.whiteTexture);

                    if (h.SilentAlarmProgress > 0.05f && !h.AlarmTriggered)
                    {
                        GUI.color = new Color(0.98f, 0.22f, 0.20f, 0.95f);
                        GUI.DrawTexture(new Rect(x - w * 0.5f, y + bh + 1, w * h.SilentAlarmProgress, 4f), Texture2D.whiteTexture);
                    }
                    GUI.color = Color.white;
                }
            }

            if (lootingSite >= 0 && lootProgress > 0f)
            {
                float bw = 260f;
                float bx = (Screen.width - bw) * 0.5f;
                float by = Screen.height - 152f;
                GUI.color = new Color(0.05f, 0.08f, 0.10f, 0.85f);
                GUI.DrawTexture(new Rect(bx - 8, by - 26, bw + 16, 46), Texture2D.whiteTexture);
                GUI.color = Color.white;
                string title = L($"Looting ({lootMult:0.0}x intimidation)", $"Saqueando ({lootMult:0.0}x intimidação)");
                GUI.Label(new Rect(bx, by - 23, bw, 18), title, barTextStyle);
                GUI.color = new Color(0.20f, 0.25f, 0.28f, 0.9f);
                GUI.DrawTexture(new Rect(bx, by, bw, 10), Texture2D.whiteTexture);
                GUI.color = lootMult >= 1.95f ? new Color(0.24f, 0.88f, 0.52f) : new Color(0.95f, 0.72f, 0.26f);
                GUI.DrawTexture(new Rect(bx, by, bw * Mathf.Clamp01(lootProgress), 10), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

        private void SetSiteVisible(int site, bool visible)
        {
            for (int n = 0; n < NpcsPerSite; n++)
            {
                Hostage h = pool[site, n];
                if ((!visible || h.Alive) && h.Body != null && h.Body.Root != null)
                    h.Body.Root.gameObject.SetActive(visible);
            }
        }

        private void ResetSiteState(int site)
        {
            siteAlerted[site] = false;
            for (int n = 0; n < NpcsPerSite; n++)
            {
                Hostage h = pool[site, n];
                h.Fear = 0f;
                h.GazeAwayTimer = 0f;
                h.SilentAlarmProgress = 0f;
                h.AlarmTriggered = false;
                h.ArmedReacting = false;
            }
        }

        private void EnsureStyles()
        {
            if (labelStyle != null)
                return;
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                fontStyle = FontStyle.Bold
            };
            labelStyle.normal.textColor = new Color(0.95f, 0.96f, 0.94f);
            barTextStyle = new GUIStyle(labelStyle) { fontSize = 12 };
        }
    }
}
