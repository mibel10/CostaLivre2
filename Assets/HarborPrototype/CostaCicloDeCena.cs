using System;

namespace CostaLivre
{
    // Dono por instância de HarborRun; transições exclusivamente na thread principal.
    // Não há singletons nem callbacks estáticos retendo o mundo da cena anterior.
    internal sealed class CostaCicloDeCena : IDisposable
    {
        // Mesmo se um recurso opcional falhar ao ser destruído, a sessão
        // tem chance de sair voluntariamente. A limpeza normal continua
        // escolhendo a posição do encerramento e ele ocorre uma só vez.
        internal static void EncerrarComSessao(Action preparar,Action<Action> limpar,Action encerrar)
        {
            bool encerrou=false;
            void Fechar()
            {
                if(encerrou)return;
                encerrou=true;
                encerrar?.Invoke();
            }
            try
            {
                try{preparar?.Invoke();}
                finally{limpar?.Invoke(Fechar);}
            }
            finally{Fechar();}
        }

        private enum Fase { Menu, PreCarga, Entrada, Pronta, Falha, Saida, Encerrada }
        private Fase fase;
        private CostaPreparacaoDaCidade etapas;
        private Action aoEntrar;

        internal bool Pronta => fase == Fase.Pronta;
        internal bool Carregando => fase is Fase.PreCarga or Fase.Entrada;
        internal bool Bloqueando => fase == Fase.Entrada;
        internal bool Falhou => fase == Fase.Falha;
        internal bool Saindo => fase is Fase.Saida or Fase.Encerrada;
        internal float Progresso => etapas?.Fracao ?? 0f;
        internal object Espera { get; private set; }
        internal Exception Erro { get; private set; }

        // No Xbox Dev Mode a cidade não disputa recursos com a primeira tela.
        // Abrir Campanha, Modo Livre ou uma sala continua sendo uma entrada explícita.
        internal bool PodeAnteciparNoTitulo(bool xbox, bool precisaDoMundo, float tempoNoTitulo) =>
            !xbox && fase == Fase.Menu && precisaDoMundo && tempoNoTitulo > 1.2f;

        // A primeira entrada explícita vence. Um pedido posterior de pré-carga
        // não pode apagar o destino nem iniciar uma segunda montagem.
        internal void Solicitar(Action entrar, Func<CostaPreparacaoDaCidade> preparar)
        {
            if (Pronta)
            {
                entrar?.Invoke();
                return;
            }
            if (fase != Fase.Menu && fase != Fase.PreCarga)
                return;
            if (fase == Fase.Menu)
            {
                fase = Fase.PreCarga;
                try
                {
                    etapas = preparar() ?? throw new InvalidOperationException("Preparação da cidade ausente.");
                }
                catch (Exception erro)
                {
                    Falhar(erro);
                    return;
                }
            }
            if (entrar != null)
            {
                aoEntrar = entrar;
                fase = Fase.Entrada;
            }
        }

        // Uma fatia por quadro, só quando a operação anterior terminou. Desativar o
        // GameObject interrompe Update sem perder os enumeradores ou a espera.
        internal bool Avancar(out Action destino)
        {
            destino = null;
            if (!Carregando) return false;
            if (etapas.Avancar(out object espera))
            {
                Espera = espera;
                return false;
            }
            if (etapas.Falha != null)
                Falhar(etapas.Falha);
            else
            {
                destino = aoEntrar;
                fase = Fase.Pronta;
                LiberarCarga();
            }
            return true;
        }

        internal void Falhar(Exception erro)
        {
            if (Saindo) return;
            Erro = erro;
            fase = Fase.Falha;
            LiberarCarga();
        }

        // Reentrância protegida antes de entregar o pedido à Unity. Se o pedido
        // for recusado, a cena antiga ainda pode avançar exatamente de onde parou.
        internal bool Recarregar(Func<bool> iniciar)
        {
            if (Saindo || Bloqueando) return false;
            Fase anterior = fase;
            fase = Fase.Saida;
            bool aceita = false;
            try
            {
                aceita = iniciar();
                return aceita;
            }
            finally
            {
                if (aceita) LiberarCarga();
                else if (fase == Fase.Saida) fase = anterior;
            }
        }

        internal enum Troca { Aceita, Recusada, RestauracaoPendente }

        // Persistir a seleção não muda o usuário da cena em execução. A cena
        // seguinte só ativa o novo slot em Awake, antes de abrir o seu livro.
        internal Troca TrocarSlot(int anterior, int novo, Func<int, bool> selecionar, Func<bool> iniciar)
        {
            if (Saindo || Falhou || Bloqueando || anterior == novo || !selecionar(novo))
                return Troca.Recusada;
            bool aceita = false, restaurou = false;
            try { aceita = Recarregar(iniciar); }
            finally
            {
                if (!aceita)
                    restaurou = selecionar(anterior) || selecionar(anterior);
            }
            return aceita ? Troca.Aceita : restaurou ? Troca.Recusada : Troca.RestauracaoPendente;
        }

        private void LiberarCarga()
        {
            aoEntrar = null;
            Espera = null;
            etapas?.Dispose();
            etapas = null;
        }

        public void Dispose()
        {
            fase = Fase.Encerrada;
            LiberarCarga();
        }
    }
}
