using System;

namespace CostaLivre
{
    // Apenas dados de apresentação. Identidade, pontos e confirmações nunca vêm do cliente.
    [Serializable]
    internal sealed class CostaMareAltaVista
    {
        public int id, revisao, missao, etapa, fase, jogador, inscritos, segundos, sinalAguarde;
        public bool solo, piloto, navegador, ausente, podeContinuar;
        internal CostaMareAltaFase Fase => (CostaMareAltaFase)fase;
        internal CostaMareAltaMissao Missao => CostaMareAltaMissoes.Get(missao);
        internal CostaMareAltaEtapa Etapa => Fase == CostaMareAltaFase.EmCurso ? Missao.Get(etapa) : null;
        internal bool Temporal => Etapa?.Temporal == true;

        internal static bool Valida(CostaMareAltaVista v) => v != null && v.id > 0 && v.revisao > 0 &&
            v.missao >= 0 && v.missao < CostaMareAltaMissoes.Count &&
            v.etapa >= 0 && v.etapa < v.Missao.Count && v.jogador is >= 0 and <= 1 &&
            v.fase >= (int)CostaMareAltaFase.Convite && v.fase < (int)CostaMareAltaFase.Encerrada &&
            v.inscritos is >= 1 and <= 3 && (v.inscritos & (1 << v.jogador)) != 0 &&
            (!v.solo || v.jogador == 0 && v.inscritos == 1) &&
            v.segundos is >= 0 and <= 1800 && v.sinalAguarde is >= 0 and <= 2;

        internal static CostaMareAltaVista Ler(CostaMareAlta campanha, int jogador, CostaMareAltaVista destino)
        {
            if (!campanha.Inscrito(jogador) || campanha.Fase == CostaMareAltaFase.Encerrada) return null;
            destino ??= new CostaMareAltaVista();
            destino.id = campanha.Id;
            destino.revisao = campanha.Revisao;
            destino.missao = campanha.MissaoIndice;
            destino.etapa = campanha.EtapaIndice;
            destino.fase = (int)campanha.Fase;
            destino.jogador = jogador;
            destino.inscritos = campanha.Inscritos;
            destino.segundos = campanha.SegundosRestantes;
            destino.sinalAguarde = campanha.EsperaSinalRestante;
            destino.solo = campanha.Solo;
            destino.piloto = campanha.PilotoConfirmou;
            destino.navegador = campanha.NavegadorConfirmou;
            destino.ausente = campanha.ParceiroAusente;
            destino.podeContinuar = campanha.SoloPodeContinuar;
            return destino;
        }
    }

    // Fonte de presença da campanha online: chaves autenticadas da sessão, nunca ID pedido pelo cliente.
    internal sealed class CostaMareAltaFonte
    {
        private readonly string[] chaves = new string[2];
        internal CostaMareAlta Campanha { get; }

        internal CostaMareAltaFonte(CostaMareAlta campanha) => Campanha = campanha;
        internal string Chave(int vaga) => (uint)vaga < 2u ? chaves[vaga] : null;
        internal int Jogador(string chave) => string.IsNullOrEmpty(chave) ? -1 : Array.IndexOf(chaves, chave);
        internal bool Inscrever(string chave)
        {
            if (string.IsNullOrEmpty(chave) || Jogador(chave) >= 0) return false;
            int vaga = chaves[0] == null ? 0 : chaves[1] == null ? 1 : -1;
            if (vaga < 0 || !Campanha.Entrar(vaga)) return false;
            chaves[vaga] = chave;
            return true;
        }

        internal static bool AcaoValida(int acao) =>
            acao is >= (int)CostaMareAltaAcao.LerSinal0 and <= (int)CostaMareAltaAcao.Sair;
    }
}
