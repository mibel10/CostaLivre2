namespace CostaLivre
{
    // O catálogo usa apenas L; a implementação de produção lê PlayerPrefs da Unity.
    internal static class CostaText
    {
        internal static bool Portugues { get; set; } = true;
        internal static string L(string en, string pt) => Portugues ? pt : en;
    }
}
