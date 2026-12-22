using System;
using System.Collections.Generic;

namespace CostaLivre
{
    // Registro em memória: só o evento mais recente por amigo pode ser retirado.
    internal sealed class CostaInviteLedger
    {
        internal const long LifetimeMs = 300_000;
        private readonly Dictionary<string, (string id, long at, string room)> entries = new(StringComparer.Ordinal);
        private readonly List<string> old = new();
        private string eventoEmEnvio,salaEmEnvio;
        private bool salaFechadaDuranteEnvio;

        internal void IniciarEnvio(string evento,string sala)
        {
            eventoEmEnvio=evento;salaEmEnvio=sala;salaFechadaDuranteEnvio=false;
        }
        internal void MarcarSalaFechada(string sala)
        {
            if(!string.IsNullOrEmpty(eventoEmEnvio)&&!string.IsNullOrEmpty(sala)&&salaEmEnvio==sala)
                salaFechadaDuranteEnvio=true;
        }
        internal bool ConcluirEnvio(string evento,out bool fechada)
        {
            fechada=false;
            if(string.IsNullOrEmpty(evento)||eventoEmEnvio!=evento)return false;
            fechada=salaFechadaDuranteEnvio;
            AbandonarEnvio(evento);
            return true;
        }
        internal void AbandonarEnvio(string evento)
        {
            if(eventoEmEnvio!=evento)return;
            eventoEmEnvio=salaEmEnvio=null;salaFechadaDuranteEnvio=false;
        }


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

        internal void Record(string friend, string id, long at, string room = "")
        {
            Prune(at);
            if (entries.Count < 512 || entries.ContainsKey(friend)) entries[friend] = (id, at, room ?? "");
        }

        internal void CopyForRoom(string room, long now, List<(string Friend, string Event)> output)
        {
            output.Clear();
            if (string.IsNullOrEmpty(room)) return;
            Prune(now);
            foreach (var entry in entries)
                if (!string.IsNullOrEmpty(entry.Value.id) && entry.Value.room == room)
                    output.Add((entry.Key, entry.Value.id));
        }

        internal void Clear()
        {
            entries.Clear();
            old.Clear();
            eventoEmEnvio=salaEmEnvio=null;salaFechadaDuranteEnvio=false;
        }

        internal void Cancel(string friend, string id)
        {
            if (entries.TryGetValue(friend, out var last) && last.id == id)
                entries[friend] = ("", last.at, "");
        }
    }
}
