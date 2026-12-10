using System;
using System.Collections.Generic;
using UnityEngine;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed class CostaAchievements
    {
        internal struct Achievement
        {
            internal string id;
            internal string en;
            internal string pt;
            internal string icon;
        }

        internal struct Notification
        {
            internal string text;
            internal float until;
        }

        private static readonly Achievement[] defs =
        {
            new() { id="first_robbery", en="First Score", pt="Primeiro Golpe", icon="★" },
            new() { id="escape_3star", en="Hot Wheels", pt="Fuga Quente", icon="★" },
            new() { id="10_robberies", en="Serial Thief", pt="Ladrão em Série", icon="★" },
            new() { id="first_kill", en="First Blood", pt="Primeiro Sangue", icon="★" },
            new() { id="50k_cash", en="Fat Stack", pt="Bolso Cheio", icon="$" },
            new() { id="max_wanted", en="Most Wanted", pt="Mais Procurado", icon="!" },
            new() { id="buy_car", en="New Wheels", pt="Carro Novo", icon="★" },
            new() { id="finish_campaign", en="Coast Legend", pt="Lenda do Litoral", icon="★" },
            new() { id="survive_siege", en="Siege Survivor", pt="Sobrevivente", icon="★" },
            new() { id="nitro_master", en="Nitro Master", pt="Mestre do Nitro", icon="★" },
        };

        private readonly HashSet<string> unlocked = new();
        private readonly List<Notification> notifications = new();
        private readonly string[] panelLabels = new string[defs.Length];
        private bool? panelPortuguese;
        private GUIStyle notificationStyle;
        private int robberyCount;

        internal void Load()
        {
            foreach (var entry in defs)
                if (PlayerPrefs.GetInt("CostaAch." + entry.id, 0) == 1)
                    unlocked.Add(entry.id);
            robberyCount = Mathf.Clamp(PlayerPrefs.GetInt("CostaAch.RobberyCount", 0), 0, 10);
        }

        internal void DrawPanel(float x, float top)
        {
            if (panelPortuguese != CostaText.Portuguese)
            {
                panelPortuguese = CostaText.Portuguese;
                for (int i = 0; i < defs.Length; i++)
                    panelLabels[i] = defs[i].icon + "  " + L(defs[i].en, defs[i].pt);
            }
            for (int i = 0; i < defs.Length; i++)
            {
                var entry = defs[i];
                float left = x + i / 5 * 288f;
                float y = top + i % 5 * 43f;
                string status = unlocked.Contains(entry.id)
                    ? L("Unlocked", "Desbloqueada") : L("Locked", "Bloqueada");
                GUI.Label(new Rect(left, y, 280, 21), panelLabels[i]);
                GUI.Label(new Rect(left + 18, y + 19, 260, 17), status);
            }
        }

        internal bool Unlock(string id)
        {
            if (string.IsNullOrEmpty(id) || unlocked.Contains(id))
                return false;
            for (int i = 0; i < defs.Length; i++)
            {
                if (defs[i].id != id) continue;
                unlocked.Add(id);
                PlayerPrefs.SetInt("CostaAch." + id, 1);
                PlayerPrefs.Save();
                string name = L(defs[i].en, defs[i].pt);
                notifications.Add(new Notification
                {
                    text = L($"Achievement: {name}", $"Conquista: {name}"),
                    until = Time.unscaledTime + 4f
                });
                return true;
            }
            return false;
        }

        internal void OnRobbery()
        {
            if (robberyCount >= 10)
                return;
            robberyCount++;
            PlayerPrefs.SetInt("CostaAch.RobberyCount", robberyCount);
            if (robberyCount == 1) Unlock("first_robbery");
            else if (robberyCount == 10) Unlock("10_robberies");
            else PlayerPrefs.Save();
        }

        internal void OnKill() => Unlock("first_kill");
        internal void OnCash(int cash) { if (cash >= 50000) Unlock("50k_cash"); }
        internal void OnWanted(int level, int max) { if (level >= max) Unlock("max_wanted"); }
        internal void OnCarPurchase() => Unlock("buy_car");
        internal void OnCampaignEnd() => Unlock("finish_campaign");
        internal void OnNitro() => Unlock("nitro_master");

        internal void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            float y = Screen.height * 0.22f;
            for (int i = notifications.Count - 1; i >= 0; i--)
            {
                Notification n = notifications[i];
                float remaining = n.until - now;
                if (remaining <= 0) { notifications.RemoveAt(i); continue; }
                float alpha = Mathf.Clamp01(remaining / 0.5f) * Mathf.Clamp01((4f - remaining) / 0.3f);
                float w = 320f;
                Rect r = new((Screen.width - w) * 0.5f, y, w, 34f);
                Color prev = GUI.color;
                GUI.color = new Color(0.08f, 0.10f, 0.14f, 0.88f * alpha);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.84f, 0.35f, alpha);
                notificationStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold };
                GUI.Label(r, n.text, notificationStyle);
                GUI.color = prev;
                y += 38f;
            }
        }

        private static string L(string en, string pt) => CostaText.L(en, pt);
    }
}
