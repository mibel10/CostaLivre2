using System;
using System.Collections.Generic;

namespace CostaLivre
{
    // Sem códigos de sala. Só o evento mais recente por amigo pode ser retirado.
    internal sealed class CostaInviteLedger
    {
        internal const long LifetimeMs = 300_000;
        private readonly Dictionary<string, (string id, long at)> entries = new(StringComparer.Ordinal);
        private readonly List<string> old = new();

        internal string Active(string friend, long now) =>
            entries.TryGetValue(friend, out var last) && last.at > now - LifetimeMs ? last.id : "";

        internal bool CanSend(string friend, long now)
        {
            if (entries.TryGetValue(friend, out var last))
                return last.at <= now - LifetimeMs || (last.id.Length == 0 && last.at <= now - 15_000);
            if (entries.Count >= 512) Prune(now);
            return entries.Count < 512;
        }

        private void Prune(long now)
        {
            old.Clear();
            foreach (var entry in entries)
                if (entry.Value.at <= now - LifetimeMs) old.Add(entry.Key);
            foreach (string key in old) entries.Remove(key);
        }

        internal void Record(string friend, string id, long at)
        {
            Prune(at);
            if (entries.Count < 512 || entries.ContainsKey(friend)) entries[friend] = (id, at);
        }

        internal void Clear()
        {
            entries.Clear();
            old.Clear();
        }

        internal void Cancel(string friend, string id)
        {
            if (entries.TryGetValue(friend, out var last) && last.id == id)
                entries[friend] = ("", last.at);
        }
    }
}
