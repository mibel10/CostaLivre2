using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace CostaLivre
{
    // Canal local e efêmero. Não é uma credencial Unity, autorização de sala nem
    // proteção contra outro processo que já controle a conta de sistema operacional.
    internal sealed class CostaSocialChannel
    {
        internal const string EnvironmentName = "CL2_SOCIAL_CHANNEL_V1";
        private readonly byte[] key;
        private readonly Dictionary<string, long> used = new(StringComparer.Ordinal);
        private readonly List<string> expired = new();
        private long next;

        internal CostaSocialChannel(string hex)
        {
            if (!Hex(hex, 64)) throw new ArgumentException("Chave local inválida.");
            key = new byte[32];
            for (int i = 0; i < key.Length; i++)
                key[i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        internal static bool Hex(string value, int length)
        {
            if (value == null || value.Length != length) return false;
            foreach (char c in value)
                if (!(c is >= '0' and <= '9' or >= 'a' and <= 'f')) return false;
            return true;
        }

        internal string Mac(string value)
        {
            using var hash = new HMACSHA256(key);
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(value)))
                .Replace("-", "").ToLowerInvariant();
        }

        internal string Owner(string owner) => Mac("owner\n" + owner);

        // O pedido carrega somente identificadores opacos; o jogo decide se o alvo
        // ainda existe. A reserva ocorre antes de qualquer await e dura além da validade.
        internal bool Take(string value, string nonce, string owner, long now, out string verb, out string target)
        {
            verb = target = "";
            if (string.IsNullOrEmpty(owner) || value == null || value.Length > 512 || !Hex(nonce, 32)) return false;
            string[] lines = value.Split('\n');
            if (lines.Length != 7 || lines[0] != "cl2-action-v1" || lines[1] != nonce ||
                !long.TryParse(lines[2], NumberStyles.None, CultureInfo.InvariantCulture, out long utc) ||
                utc < now - 10 || utc > now + 2 || lines[3] != Owner(owner) ||
                !Hex(lines[6], 64) || used.ContainsKey(nonce)) return false;
            string proof = Mac(string.Join("\n", lines, 0, 6));
            int difference = 0;
            for (int i = 0; i < proof.Length; i++) difference |= proof[i] ^ lines[6][i];
            if (difference != 0) return false;

            expired.Clear();
            foreach (var item in used) if (item.Value < now) expired.Add(item.Key);
            foreach (string old in expired) used.Remove(old);
            if (used.Count >= 64) return false;
            used.Add(nonce, utc + 12);
            if (now < next) { verb = "limited"; return true; }
            next = now + 2;
            verb = lines[4];
            target = lines[5];
            return true;
        }

        internal string Acknowledge(string nonce, string status)
        {
            string message = "cl2-ack-v1\n" + nonce + "\n" + status;
            return message + "\n" + Mac(message);
        }
    }
}
