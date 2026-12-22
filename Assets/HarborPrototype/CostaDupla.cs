using System;

namespace CostaLivre
{
    internal sealed class CostaDupla
    {
        internal enum Tipo { Balsa, Revezamento, Entregas }
        internal enum Fase { Convite, Estrada, Cais, Despedida, Volta, Caixas, Pagamento, Concluida, Falhou, Encerrada }
        internal enum Acao { Usar, RotaA, RotaB, Trocar, Retomar, Sair }
        internal const int Trechos = 4, Passageiros = 7, MarcosDaVolta = 5;
        internal const float LimiteBalsa = 720f;
        private const float TempoDaPlataforma = 13f;
        private const float VelocidadeDoPassageiro = 1.3f;

        [Serializable]
        internal sealed class Vista
        {
            public int id, revisao, inscritos, jogador, papel, trecho, rota, passageiros, caixas, entregas, voltas;
            public Tipo tipo;
            public Fase fase;
            public int segundos;
            public float embarque, plataforma;
            public bool seguindo, alternativa, operadorAcionou, parceiroAusente, retomavel;

            internal bool EmAndamento => fase is Fase.Estrada or Fase.Cais or Fase.Despedida or
                Fase.Volta or Fase.Caixas or Fase.Pagamento or Fase.Falhou;
        }

        internal readonly struct Amostra
        {
            internal readonly bool Presente, APe, Dirige, NoAlvo, NaAlternativa, NaPlataforma, ComPassageiro, NoCais, NaTroca;

            internal Amostra(bool presente, bool aPe, bool dirige, bool noAlvo, bool naAlternativa,
                bool naPlataforma, bool comPassageiro, bool noCais, bool naTroca)
            {
                Presente = presente;
                APe = aPe;
                Dirige = dirige;
                NoAlvo = noAlvo;
                NaAlternativa = naAlternativa;
                NaPlataforma = naPlataforma;
                ComPassageiro = comPassageiro;
                NoCais = noCais;
                NaTroca = naTroca;
            }
        }

        internal Tipo Atividade { get; }
        internal int Id { get; }
        internal int Revisao { get; private set; } = 1;
        internal Fase Etapa { get; private set; }
        internal int Trecho { get; private set; }
        internal int Rota { get; private set; } = -1;
        internal int Embarcados { get; private set; }
        internal int Caixas { get; private set; }
        internal int Entregas { get; private set; }
        internal int Voltas { get; private set; }
        internal float CaminhoPassageiro { get; private set; }
        internal float Plataforma { get; private set; } = 1f;
        internal int Responsavel { get; private set; }

        private Fase checkpoint;
        private float restante, espera, ausentes, trechoAberto;
        private int inscritos, aceitarTroca;
        private bool recuperou, seguindo, alternativa, motorLigado, subir, faltaParceiro;
        internal bool Encerrada => Etapa == Fase.Encerrada;

        internal CostaDupla(Tipo tipo, int id)
        {
            Atividade = tipo;
            Id = id;
        }

        internal bool Inscrever(int jogador)
        {
            if (Etapa != Fase.Convite || jogador is < 0 or > 1 || (inscritos & (1 << jogador)) != 0)
                return false;
            inscritos |= 1 << jogador;
            espera = 75f;
            if (inscritos == 3)
            {
                Etapa = Atividade switch
                {
                    Tipo.Balsa => Fase.Estrada,
                    Tipo.Revezamento => Fase.Volta,
                    _ => Fase.Caixas
                };
                restante = Atividade == Tipo.Balsa ? LimiteBalsa : 260f;
            }
            Revisao++;
            return true;
        }

        internal int Papel(int jogador) => jogador == Responsavel ? 0 : 1;

        internal bool Agir(int jogador, int revisao, Acao acao, bool apto, bool perto, bool outroNaTroca)
        {
            if (jogador is < 0 or > 1 || !apto || !perto || revisao != Revisao ||
                (inscritos & (1 << jogador)) == 0) return false;

            int bit = 1 << jogador;
            bool principal = Papel(jogador) == 0;
            switch (acao)
            {
                case Acao.Sair when Etapa is not (Fase.Pagamento or Fase.Concluida or Fase.Encerrada):
                    Etapa = Fase.Encerrada;
                    break;
                case Acao.Retomar when Etapa == Fase.Falhou && Atividade == Tipo.Balsa && !recuperou:
                    recuperou = true;
                    restante = 240f;
                    Etapa = checkpoint;
                    break;
                case Acao.Trocar when outroNaTroca && Atividade == Tipo.Balsa && Etapa is Fase.Estrada or Fase.Cais:
                    if ((aceitarTroca & bit) != 0) return false;
                    aceitarTroca |= bit;
                    if (aceitarTroca != 3) return true;
                    Responsavel = 1 - Responsavel;
                    aceitarTroca = 0;
                    break;
                case Acao.RotaA or Acao.RotaB when Etapa == Fase.Estrada && !principal &&
                    Trecho < Trechos && (Rota < 0 || trechoAberto >= 45f) && !alternativa:
                    int rota = acao == Acao.RotaA ? 0 : 1;
                    if (Rota == rota) return false;
                    alternativa = Rota >= 0;
                    Rota = rota;
                    trechoAberto = 0f;
                    break;
                case Acao.Usar when Etapa == Fase.Cais && principal &&
                    PodeAcionarPlataforma(Plataforma, CaminhoPassageiro, motorLigado):
                    if (Plataforma >= 1f)
                        subir = false;
                    else
                        subir = true;
                    motorLigado = true;
                    break;
                case Acao.Usar when Etapa == Fase.Cais && !principal && !seguindo:
                    seguindo = true;
                    break;
                case Acao.Usar when Etapa == Fase.Caixas && (Caixas & bit) == 0:
                    Caixas |= bit;
                    break;
                case Acao.Usar when Etapa == Fase.Caixas && (Caixas & bit) != 0 && (Entregas & bit) == 0:
                    Entregas |= bit;
                    if (Entregas == 3) Etapa = Fase.Pagamento;
                    break;
                default: return false;
            }
            Revisao++;
            return true;
        }

        internal void Avancar(float dt, in Amostra um, in Amostra dois, float metrosDoPassageiro)
        {
            if (!float.IsFinite(dt) || dt <= 0f ||
                Etapa is Fase.Pagamento or Fase.Encerrada) return;
            dt = Math.Min(dt, 1f);
            if (Etapa is Fase.Convite or Fase.Concluida or Fase.Falhou)
            {
                if (inscritos != 0 && (espera -= dt) <= 0f) Etapa = Fase.Encerrada;
                return;
            }

            ref readonly Amostra principal = ref (Responsavel == 0 ? ref um : ref dois);
            ref readonly Amostra apoio = ref (Responsavel == 0 ? ref dois : ref um);
            faltaParceiro = !um.Presente || !dois.Presente;
            if (!um.NaTroca || !dois.NaTroca) aceitarTroca = 0;
            if (faltaParceiro)
            {
                ausentes += dt;
                if (ausentes >= 300f)
                {
                    Etapa = Fase.Encerrada;
                    Revisao++;
                }
                return;
            }

            ausentes = 0f;
            restante -= dt;
            if (restante <= 0f)
            {
                checkpoint = Etapa;
                // A retomada conserva o percurso, não a autorização para trocar papéis.
                aceitarTroca = 0;
                Etapa = Fase.Falhou;
                espera = recuperou || Atividade != Tipo.Balsa ? 40f : 90f;
                Revisao++;
                return;
            }

            switch (Etapa)
            {
                case Fase.Estrada:
                    AvancarEstrada(dt, principal.Dirige, principal.NoAlvo, principal.NaAlternativa);
                    break;
                case Fase.Cais:
                    AvancarCais(dt, principal.APe && principal.NaPlataforma, apoio.APe && apoio.ComPassageiro, metrosDoPassageiro);
                    break;
                case Fase.Despedida when um.APe && dois.APe && um.NoCais && dois.NoCais:
                    Etapa = Fase.Pagamento;
                    Revisao++;
                    break;
                case Fase.Volta when Trecho < MarcosDaVolta && principal.APe && principal.NoAlvo:
                    Trecho++;
                    Revisao++;
                    if (Trecho == MarcosDaVolta && Voltas == 1) Etapa = Fase.Pagamento;
                    break;
                case Fase.Volta when Trecho == MarcosDaVolta && um.APe && dois.APe && um.NaTroca && dois.NaTroca:
                    Voltas = 1;
                    Responsavel = 1 - Responsavel;
                    Trecho = 0;
                    Revisao++;
                    break;
            }
        }

        private void AvancarEstrada(float dt, bool dirige, bool chegou, bool alternativaPerto)
        {
            if (Rota >= 0) trechoAberto += dt;
            if (!dirige || Trecho < Trechos && Rota < 0) return;
            if (chegou)
            {
                Trecho++;
                Rota = -1;
                alternativa = false;
                trechoAberto = 0f;
                if (Trecho > Trechos) Etapa = Fase.Cais;
                Revisao++;
            }
            else if (alternativaPerto && !alternativa && Trecho < Trechos && trechoAberto >= 12f)
            {
                Rota = 1 - Rota;
                alternativa = true;
                Revisao++;
            }
        }

        internal static bool PodeAcionarPlataforma(float altura, float embarque, bool motorAtivo) =>
            !motorAtivo && (altura >= 1f || altura <= 0f && embarque >= 1f);

        private void AvancarCais(float dt, bool noComando, bool juntoDoPassageiro, float metros)
        {
            if (motorLigado && noComando)
            {
                float passo = dt / TempoDaPlataforma;
                Plataforma = subir ? Math.Min(1f, Plataforma + passo) : Math.Max(0f, Plataforma - passo);
                if (subir ? Plataforma == 1f : Plataforma == 0f)
                {
                    motorLigado = false;
                    if (subir)
                    {
                        Embarcados++;
                        CaminhoPassageiro = 0f;
                        seguindo = false;
                        if (Embarcados == Passageiros) Etapa = Fase.Despedida;
                    }
                    Revisao++;
                }
            }
            if (seguindo && juntoDoPassageiro && float.IsFinite(metros) && metros > 0f)
            {
                float ate = Plataforma == 0f ? 1f : .88f;
                CaminhoPassageiro = Math.Max(CaminhoPassageiro,
                    Math.Min(ate, CaminhoPassageiro + dt * VelocidadeDoPassageiro / metros));
            }
        }

        internal void MarcarPaga()
        {
            if (Etapa != Fase.Pagamento) return;
            Etapa = Fase.Concluida;
            espera = 26f;
            Revisao++;
        }

        internal void Ler(Vista destino, int jogador)
        {
            destino.id = Id;
            destino.revisao = Revisao;
            destino.tipo = Atividade;
            destino.fase = Etapa;
            destino.inscritos = inscritos;
            destino.jogador = jogador;
            destino.papel = jogador < 0 ? -1 : Papel(jogador);
            destino.trecho = Trecho;
            destino.rota = Rota;
            destino.passageiros = Embarcados;
            destino.caixas = Caixas;
            destino.entregas = Entregas;
            destino.voltas = Voltas;
            destino.segundos = (int)Math.Ceiling(Math.Max(0, restante));
            destino.embarque = CaminhoPassageiro;
            destino.plataforma = Plataforma;
            destino.seguindo = seguindo;
            destino.alternativa = alternativa;
            destino.operadorAcionou = motorLigado;
            destino.parceiroAusente = faltaParceiro;
            destino.retomavel = Atividade == Tipo.Balsa && Etapa == Fase.Falhou && !recuperou;
        }
    }
}
