using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace CostaLivre
{
    // Favoritos locais por perfil autenticado. Não muda amizades, presença
    // ou convites e não envia nenhum dado para UGS.
    internal sealed class CostaFavoritosAmigos
    {
        internal const int Limite = 32;
        private const int MaxId = 128;
        private readonly HashSet<string> ids = new(StringComparer.Ordinal);

        internal static string Chave(string dono)
        {
            if (string.IsNullOrEmpty(dono) || dono.Length > MaxId) return null;
            try
            {
                using var digest = SHA256.Create();
                return "CostaAmigosFavoritos." + BitConverter.ToString(digest.ComputeHash(Encoding.UTF8.GetBytes(dono))).Replace("-", "");
            }
            catch (CryptographicException) { return null; }
            catch (PlatformNotSupportedException) { return null; }
        }

        internal static bool TrocaDePerfil(string anterior, string atual) =>
            !string.IsNullOrEmpty(anterior) && !string.Equals(anterior, atual, StringComparison.Ordinal);

        private static bool Valido(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > MaxId) return false;
            foreach (char c in id)
                if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_'))
                    return false;
            return true;
        }

        internal void Carregar(string dados)
        {
            ids.Clear();
            if (string.IsNullOrEmpty(dados) || dados.Length > Limite * (MaxId + 1)) return;
            foreach (string id in dados.Split(';'))
                if (Valido(id) && ids.Count < Limite) ids.Add(id);
        }

        internal static string Mensagem(bool marcado, bool somenteSessao, bool pt) =>
            !marcado ? (pt ? "Retirado dos favoritos." : "Removed from favorites.") :
            somenteSessao ? (pt ? "Favorito só nesta sessão." : "Favorite for this session only.") :
            pt ? "Favorito neste aparelho." : "Favorite on this device.";

        internal static bool MostrarMensagem(float agora, float ate) =>
            float.IsFinite(agora) && float.IsFinite(ate) && agora >= ate - 2.5f && agora < ate;

        internal bool Tem(string id) => id != null && ids.Contains(id);

        internal bool Alternar(string id)
        {
            if (!Valido(id)) return false;
            if (ids.Remove(id)) return true;
            return ids.Count < Limite && ids.Add(id);
        }

        internal string Serializar()
        {
            var lista = new List<string>(ids);
            lista.Sort(StringComparer.Ordinal);
            return string.Join(";", lista);
        }
    }
}
