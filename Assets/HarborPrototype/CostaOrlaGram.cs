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

        // Notícias locais não são ações virais: nem curtidas simuladas, nem
        // alteração de fama, recompensa, contagem ou histórico no ledger.
        private int faseDaFoto;
        private bool desvioEmCurso;

        internal void ReiniciarNoticias(bool desvioAnterior)
        {
            faseDaFoto = 0;
            desvioEmCurso = desvioAnterior;
            for (int i = feed.Count - 1; i >= 0; i--)
                if (feed[i].Likes == 0) feed.RemoveAt(i);
        }

        internal void AcompanharFoto(int fase)
        {
            if (fase == faseDaFoto) return;
            int anterior = faseDaFoto;
            faseDaFoto = fase;
            if (fase == 1)
                Publicar(new Post("@linha02", "Copper coupe on Route 02. Who’s on its tail?",
                    "Cupê cobre na Linha 02. Quem tá na cola dele?", 0));
            else if (anterior == 1 && fase == 2)
                Publicar(new Post("@acervo", "Found the negative: “The Last Crossing of Route 02”.",
                    "Salvamos o negativo: “Última travessia da Linha 02”.", 0));
            else if (anterior == 1 && fase == 3)
                Publicar(new Post("@linha02", "The chase is over. Waiting on the archive.",
                    "Fim da perseguição. Alguma notícia do acervo?", 0));
        }

        // Só na borda inicial: chegar depois ao ponto não faz da pessoa uma testemunha.
        internal bool InicioDoDesvio(bool ativo)
        {
            bool inicio = ativo && !desvioEmCurso;
            desvioEmCurso = ativo;
            return inicio;
        }

        internal static bool NoCampoDeVisao(float distancia2, Vector3 tela) =>
            distancia2 <= 36f * 36f && tela.z > 0f && tela.x >= 0f && tela.x <= 1f && tela.y >= 0f && tela.y <= 1f;

        internal void PublicarDesvio() =>
            Publicar(new Post("@ponto02", "Just saw traffic dodge a crash by the kiosks.",
                "Vi o trânsito contornar uma batida perto dos quiosques.", 0));

        private void Publicar(Post post)
        {
            if (feed.Count >= 6) feed.RemoveAt(feed.Count - 1);
            feed.Insert(0, post);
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
            Publicar(new Post(author, en, pt, likes));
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
