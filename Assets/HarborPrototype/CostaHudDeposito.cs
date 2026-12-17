using System;
using System.Globalization;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Uma cópia por metade da tela, só com as últimas legendas. Não guarda
    // jogadores, missões ou controles; a partida fornece os valores a cada desenho.
    internal struct CostaHudDeposito
    {
        private (bool pt, bool contato, string tecla) chaveEntrada;
        private (bool pt, int jogador, int selo, bool ambos) chavePista;
        private (bool pt, int anel, int outro, int simbolo, bool confirmou, string tecla) chaveCofre;
        private (bool pt, int segundos, int suspeita, string alerta, string fase, bool saiu, string tecla) chavePainel;
        private NumberFormatInfo formato;
        private string entrada, pista, cofre, painel;

        internal string Entrada(bool contato, string tecla)
        {
            var chave = (Portuguese, contato, tecla);
            if (entrada != null && chaveEntrada == chave) return entrada;
            chaveEntrada = chave;
            entrada = tecla + (contato ? L(" · Deliver ledger to the contact", " · Entregar o livro-caixa ao contato") :
                L(" · Start The Last Deposit with your partner", " · Começar O Último Depósito em dupla"));
            return entrada;
        }

        internal string Pista(int jogador, int selo, bool ambos)
        {
            var chave = (Portuguese, jogador, selo, ambos);
            if (pista != null && chavePista == chave) return pista;
            chavePista = chave;
            pista = selo < 0 ? (jogador == 0 ? L("Read the lobby note", "Leia a nota no saguão") :
                L("Check the delivery board", "Confira o quadro da entrega")) :
                (jogador == 0 ? L("Original seal: ", "Selo do original: ") + Marca(selo)
                    : $"A: {Marca(selo)}  /  B: {Marca(1 - selo)}");
            if (ambos) pista += L(" · A left / B right. Agree together.", " · A esquerda / B direita. Escolham juntos.");
            return pista;
        }

        internal string Cofre(int anel, int outro, int simbolo, bool confirmou, string tecla)
        {
            var chave = (Portuguese, anel, outro, simbolo, confirmou, tecla);
            if (cofre != null && chaveCofre == chave) return cofre;
            chaveCofre = chave;
            string acao = confirmou ? L(" · Waiting for partner", " · Aguardando parceiro")
                : " · " + tecla + L(" confirm", " confirmar");
            cofre = $"←/→: {Disco(anel)} | {L("Partner ring", "Parceiro")}: {Disco(outro)} → {Disco(simbolo)}{acao}";
            return cofre;
        }

        internal string Painel(int segundos, float suspeita, string alerta, string fase, bool saiu, string tecla)
        {
            // Não suponha regras de arredondamento nem reutilize formatos editáveis.
            var atual = NumberFormatInfo.CurrentInfo;
            var chave = (Portuguese, segundos, BitConverter.SingleToInt32Bits(suspeita), alerta, fase, saiu, tecla);
            if (ReferenceEquals(formato, atual) && chavePainel == chave) return painel;
            formato = atual.IsReadOnly ? atual : null;
            chavePainel = chave;
            string acao = saiu ? "" : " · " + tecla + L(" interact", " interagir");
            string titulo = L("THE LAST DEPOSIT", "O ÚLTIMO DEPÓSITO"), medidor = L("Suspicion", "Suspeita");
            painel = $"{titulo}  {segundos/60}:{segundos%60:00}  |  {medidor} {suspeita:0}%{alerta}\n{fase}{acao}";
            return painel;
        }

        private static string Marca(int valor) => valor == 0 ? L("Moon", "Lua") : L("Sun", "Sol");
        private static string Disco(int valor) => valor switch
        {
            0 => L("Moon", "Lua"), 1 => L("Sun", "Sol"), 2 => L("Wave", "Onda"),
            3 => L("Star", "Estrela"), 4 => L("Tower", "Torre"), _ => L("Kite", "Pipa")
        };
    }
}
