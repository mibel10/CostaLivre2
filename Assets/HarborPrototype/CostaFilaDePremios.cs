using System;
using System.Collections.Generic;

namespace CostaLivre
{
    // Cada atividade entrega a sua própria função. Uma tentativa antiga não
    // escreve no callback da atividade que o jogador está disputando agora.
    internal sealed class CostaFilaDePremios
    {
        private struct Pendente
        {
            internal Func<int,string,bool> Confirmar;
            internal int Valor,Tentativas;
            internal string Mensagem;
        }
        private readonly Queue<Pendente> fila=new();
        private float proxima;
        internal int Pendentes=>fila.Count;

        internal void Entregar(Func<int,string,bool> confirmar,int valor,string mensagem,float agora)
        {
            if (confirmar==null || confirmar(valor,mensagem)) return;
            bool vazia=fila.Count==0;
            fila.Enqueue(new Pendente{Confirmar=confirmar,Valor=valor,Mensagem=mensagem,Tentativas=1});
            // Uma falha nova não empurra a tentativa anterior para a frente.
            if (vazia) proxima=agora+3f;
        }

        internal void Atualizar(float agora)
        {
            if (fila.Count==0 || !float.IsFinite(agora) || agora<proxima) return;
            proxima=agora+3f;
            Pendente p=fila.Dequeue();
            if (p.Confirmar(p.Valor,p.Mensagem)) return;
            if (++p.Tentativas<20) fila.Enqueue(p);
        }
    }
}
