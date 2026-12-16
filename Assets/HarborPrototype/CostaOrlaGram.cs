using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Rede Social 'OrlaGram' & Recompensa Viral (estilo GTA 6):
    // gera posts virais sobre as ações do jogador; acima de 60 de fama ativa caçadores.
    internal sealed class CostaOrlaGram
    {
        internal readonly struct Post
        {
            internal readonly string Author;
            internal readonly string En;
            internal readonly string Pt;
            internal readonly int Likes;

            internal string Text => L(En, Pt);

            internal Post(string author, string en, string pt, int likes)
            {
                Author = author;
                En = en;
                Pt = pt;
                Likes = likes;
            }
        }

        private readonly List<Post> feed = new(6);
        internal IReadOnlyList<Post> Feed => feed;

        internal CostaOrlaGram()
        {
            feed.Add(new Post("@praia_news", "Alligator spotted near Heron Island docks! #LeonidaVibes",
                "Jacaré avistado perto das docas da Ilha das Garças! #OrlaVibe", 412));
            feed.Add(new Post("@vice_drift", "Late night burnout on Vice Boulevard #CostaLivre",
                "Fritando pneu de madrugada no Boulevard Vice #CostaLivre", 289));
        }

        internal void RegisterEvent(CostaOrlaGramSave save, string tag, int fameDelta,
            string author, string en, string pt)
        {
            if (save == null) return;
            save.viralFame = Mathf.Clamp(save.viralFame + fameDelta, 0, 100);
            save.postsCount++;
            save.lastTag = tag ?? "";
            save.bountyActive = save.viralFame >= 60;

            int likes = 120 + save.viralFame * 38 + (save.postsCount % 97);
            if (feed.Count >= 6) feed.RemoveAt(feed.Count - 1);
            feed.Insert(0, new Post(author, en, pt, likes));
        }

        internal static bool TryCollectViralBounty(CostaOrlaGramSave save, out int reward)
        {
            reward = 0;
            if (save == null || !save.bountyActive) return false;
            reward = 900 + save.viralFame * 15;
            save.viralFame = Mathf.Max(0, save.viralFame - 35);
            save.bountyActive = save.viralFame >= 60;
            return true;
        }
    }
}
