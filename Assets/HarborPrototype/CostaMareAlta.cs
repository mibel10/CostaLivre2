using System;

namespace CostaLivre
{
    internal enum CostaMareAltaFase { Convite, EmCurso, Intervalo, Falhou, Concluida, Encerrada }

    internal enum CostaMareAltaAcao
    {
        LerSinal0, LerSinal1, LerSinal2, LerSinal3, Operar, Retomar, Continuar, Sair
    }

    // Adaptadores observam posição, assento, velocidade e estado do jogador. Na sala,
    // a autoridade fornece as duas amostras; pedidos de clientes não incluem amostras.
    internal readonly struct CostaMareAltaAmostra
    {
        internal readonly bool Presente;
        internal readonly bool PilotoNoAlvo;
        internal readonly bool NavegadorNoAlvo;

        internal CostaMareAltaAmostra(bool presente, bool pilotoNoAlvo, bool navegadorNoAlvo)
        {
            Presente = presente;
            PilotoNoAlvo = presente && pilotoNoAlvo;
            NavegadorNoAlvo = presente && navegadorNoAlvo;
        }
    }

    internal sealed class CostaMareAlta
    {
        internal const int Piloto = 0, Navegador = 1;
        internal const int CustoSinalErrado = 7;
        internal const float EsperaSinalErrado = 2f, TempoDoRadioSolo = .8f;

        internal readonly int Id;
        internal readonly bool Solo;

        internal int Inscritos { get; private set; }
        internal int Revisao { get; private set; } = 1;
        internal CostaMareAltaFase Fase { get; private set; }
        internal int MissaoIndice { get; private set; }
        internal int EtapaIndice { get; private set; }
        internal int MissoesConcluidas { get; private set; }
        internal int Retomadas { get; private set; }
        internal int SegundosRestantes => (int)Math.Ceiling(restante);
        internal int EsperaSinalRestante => (int)Math.Ceiling(esperaSinal);
        internal bool PilotoConfirmou { get; private set; }
        internal bool NavegadorConfirmou { get; private set; }
        internal bool ParceiroAusente => !Solo && faltaParticipante;
        internal bool SoloPodeContinuar => !Solo || CostaMareAltaMissoes.Get(MissaoIndice + 1)?.PermiteSolo == true;
        internal CostaMareAltaMissao Missao => CostaMareAltaMissoes.Get(MissaoIndice);
        internal CostaMareAltaEtapa Etapa => Missao.Get(EtapaIndice);

        private float restante, esperaSinal, tempoRadio;
        private bool faltaParticipante, presencaConfirmada;

        internal CostaMareAlta(int id, bool solo, int missao = 0)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
            CostaMareAltaMissao definicao = CostaMareAltaMissoes.Get(missao);
            if (definicao == null || solo && !definicao.PermiteSolo)
                throw new ArgumentOutOfRangeException(nameof(missao));
            Id = id;
            Solo = solo;
            MissaoIndice = missao;
        }

        internal bool Inscrito(int slot) => (uint)slot < 2u && (Inscritos & (1 << slot)) != 0;
        internal bool SlotInscrito(int slot) => Inscrito(slot);

        internal bool Entrar(int slot)
        {
            if (Fase != CostaMareAltaFase.Convite || (uint)slot > 1u || Inscrito(slot) ||
                slot == Navegador && (Solo || !Inscrito(Piloto))) return false;

            Inscritos |= 1 << slot;
            if (Solo || Inscritos == 3) IniciarCheckpoint();
            else AtualizarRevisao();
            return true;
        }

        internal bool Agir(int slot, int revisao, CostaMareAltaAcao acao, in CostaMareAltaAmostra amostra)
        {
            if (!Inscrito(slot) || Revisao != revisao || !amostra.Presente ||
                Fase == CostaMareAltaFase.Encerrada) return false;

            // Qualquer membro pode sair, inclusive do convite ou enquanto espera o outro.
            if (acao == CostaMareAltaAcao.Sair)
            {
                restante = 0f;
                LimparAcoesDaEtapa();
                faltaParticipante = false;
                Fase = CostaMareAltaFase.Encerrada;
                AtualizarRevisao();
                return true;
            }

            if (faltaParticipante || !presencaConfirmada) return false;
            switch (Fase)
            {
                case CostaMareAltaFase.Falhou:
                    if (slot != Piloto || acao != CostaMareAltaAcao.Retomar) return false;
                    if (Retomadas < int.MaxValue) Retomadas++;
                    IniciarCheckpoint();
                    return true;
                case CostaMareAltaFase.Intervalo:
                    if (slot != Piloto || acao != CostaMareAltaAcao.Continuar || !SoloPodeContinuar) return false;
                    MissaoIndice++;
                    EtapaIndice = 0;
                    IniciarCheckpoint();
                    return true;
                case CostaMareAltaFase.EmCurso:
                    return AgirNaEtapa(slot, acao, amostra);
                default:
                    return false;
            }
        }

        internal void Avancar(float dt, in CostaMareAltaAmostra piloto, in CostaMareAltaAmostra navegador)
        {
            if (Fase == CostaMareAltaFase.Convite || Fase == CostaMareAltaFase.Encerrada ||
                Fase == CostaMareAltaFase.Concluida || float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f)
                return;

            bool falta = !piloto.Presente || !Solo && !navegador.Presente;
            presencaConfirmada = !falta;
            if (falta != faltaParticipante)
            {
                if (falta) LimparAcoesDaEtapa();
                faltaParticipante = falta;
                AtualizarRevisao();
            }
            if (falta || Fase != CostaMareAltaFase.EmCurso || dt == 0f) return;

            if (dt >= restante)
            {
                FalharEtapa();
                return;
            }

            restante -= dt;
            esperaSinal = Math.Max(0f, esperaSinal - dt);
            if (Solo && !NavegadorConfirmou)
            {
                tempoRadio += dt;
                NavegadorConfirmou = tempoRadio >= TempoDoRadioSolo;
            }
            if (Etapa.Modo != CostaMareAltaModo.Tool && piloto.PilotoNoAlvo &&
                (!Etapa.DescobrirRota || NavegadorConfirmou)) PilotoConfirmou = true;
            if (PilotoConfirmou && NavegadorConfirmou) ConcluirEtapa();
        }

        private bool AgirNaEtapa(int slot, CostaMareAltaAcao acao, in CostaMareAltaAmostra amostra)
        {
            if (slot == Piloto && acao == CostaMareAltaAcao.Operar && Etapa.Modo == CostaMareAltaModo.Tool &&
                amostra.PilotoNoAlvo && !PilotoConfirmou)
            {
                PilotoConfirmou = true;
                return true;
            }

            if (slot != Navegador || Solo || !amostra.NavegadorNoAlvo || NavegadorConfirmou ||
                esperaSinal > 0f || acao < CostaMareAltaAcao.LerSinal0 || acao > CostaMareAltaAcao.LerSinal3)
                return false;

            if ((int)acao - (int)CostaMareAltaAcao.LerSinal0 == Etapa.Padrao)
            {
                NavegadorConfirmou = true;
                return true;
            }

            restante = Math.Max(0f, restante - CustoSinalErrado);
            esperaSinal = EsperaSinalErrado;
            if (restante <= 0f) FalharEtapa();
            return true;
        }

        private void ConcluirEtapa()
        {
            if (EtapaIndice + 1 < Missao.Count)
            {
                EtapaIndice++;
                IniciarCheckpoint();
                return;
            }

            MissoesConcluidas++;
            restante = 0f;
            LimparAcoesDaEtapa();
            Fase = MissaoIndice + 1 < CostaMareAltaMissoes.Count && SoloPodeContinuar
                ? CostaMareAltaFase.Intervalo : CostaMareAltaFase.Concluida;
            AtualizarRevisao();
        }

        private void IniciarCheckpoint()
        {
            restante = Etapa.Limite;
            LimparAcoesDaEtapa();
            Fase = CostaMareAltaFase.EmCurso;
            AtualizarRevisao();
        }

        private void FalharEtapa()
        {
            restante = 0f;
            LimparAcoesDaEtapa();
            Fase = CostaMareAltaFase.Falhou;
            AtualizarRevisao();
        }

        private void LimparAcoesDaEtapa()
        {
            PilotoConfirmou = NavegadorConfirmou = false;
            tempoRadio = esperaSinal = 0f;
        }

        private void AtualizarRevisao() => Revisao = Revisao == int.MaxValue ? 1 : Revisao + 1;
    }
}
