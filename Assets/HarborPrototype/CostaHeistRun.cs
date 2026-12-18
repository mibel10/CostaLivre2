using System;
using static CostaLivre.CostaHeistPlan;

namespace CostaLivre
{
    // Somente valores: o mesmo domínio é usado pelo RoomWork e pelo adaptador solo.
    [Serializable]
    internal sealed class CostaHeistRun
    {
        [Serializable] internal sealed class Membro
        {
            public string chave, nome;
            public Papel papel;
            public bool pronto, participou, extraido;
            // Contribuições confirmadas no fechamento da fase. Nunca contar tentativa vencida.
            public int contribuicao;
            [NonSerialized] internal bool pularCena;
            internal Membro Copiar() => (Membro)MemberwiseClone();
        }

        public int versao = 1, revisao, alvo, rota, transporte, veiculo = -1, objetivos;
        public string id, autoridade, motivo;
        public bool solo, pausa, destinoRevisto, passagemRegistrada;
        internal bool TrechoDeFuga => alvo is 2 or 3 && fase == Fase.Fuga && !passagemRegistrada &&
            Array.TrueForAll(membros, m => !m.extraido);
        internal bool PodeDesviar => alvo == 3 && TrechoDeFuga && !pausa && !destinoRevisto;
        internal bool ConduzTrecho(int indice) => !PodeDesviar && TrechoDeFuga && !pausa &&
            (uint)indice < (uint)membros.Length && (solo || (transporte == 1 && membros.Length >= 3
                ? membros[indice].papel == Papel.Motorista : indice == 0));
        internal bool Consenso => !solo && membros.Length >= 2 && Array.TrueForAll(membros, m => m.pularCena);
        public Abordagem abordagem;
        public Fase fase;
        public long prazo, pausaAte, pausadoEm, coordenacaoAte;
        public Membro[] membros = Array.Empty<Membro>();
        public int[] atores = { -1, -1, -1 };

        [NonSerialized] private CostaHeistRun vistaDeRede;

        // O cliente usa membro e os índices dos atores. Nunca serialize o
        // identificador durável da carteira dos colegas; os aliases só têm
        // significado dentro desta operação. O ledger continua com as chaves reais.
        internal CostaHeistRun ParaParticipantes()
        {
            if (vistaDeRede != null && vistaDeRede.revisao == revisao) return vistaDeRede;
            var vista = Copiar();
            for (int i = 0; i < vista.membros.Length; ++i)
                vista.membros[i].chave = "p" + i;
            return vistaDeRede = vista;
        }

        internal bool VistaValida(int membro, int equipe) =>
            !solo && Valido() && equipe == membros.Length && (uint)membro < (uint)equipe;

        internal CostaHeistRun Copiar()
        {
            var copia = (CostaHeistRun)MemberwiseClone();
            copia.vistaDeRede = null;
            copia.membros = Array.ConvertAll(membros, m => m.Copiar());
            copia.atores = (int[])atores.Clone();
            return copia;
        }

        internal int Indice(string chave)
        {
            if (membros == null || string.IsNullOrEmpty(chave)) return -1;
            for (int i = 0; i < membros.Length; ++i)
                if (membros[i]?.chave == chave) return i;
            return -1;
        }
        internal bool VotarCena(string chave, long agora)
        {
            int indice = Indice(chave);
            if (solo || indice < 0 || TempoDaCena(agora) < 0 || membros[indice].pularCena) return false;
            membros[indice].pularCena = true;
            return true;
        }

        internal int TempoDaCena(long agora)
        {
            if (alvo < 2 || fase != Fase.Preparacao || pausa) return -1;
            long ms = agora - (prazo - Duracao);
            return ms >= 0 && ms < 9500 ? (int)ms : -1;
        }

        internal bool Encerrado => Terminal(fase);
        internal bool CargaNoturna => alvo == 3 && fase is Fase.Execucao or Fase.Fuga;

        internal float HoraDaCarga(long agora)
        {
            // Comprima a operação entre 20h e 4h, inclusive após reconexão.
            double restante = Math.Clamp((prazo - (pausa ? pausadoEm : agora)) / (double)Duracao, 0d, 1d);
            return (float)((28d - 8d * restante) % 24d);
        }

        internal bool EmJogo => fase is Fase.Preparacao or Fase.Execucao or Fase.Fuga;

        internal static CostaHeistRun Criar(string autoridade, bool solo, int alvo, string[] chaves, string[] nomes)
        {
            if (string.IsNullOrEmpty(autoridade) || !AlvoValido(alvo) || chaves == null || nomes?.Length != chaves.Length ||
                chaves.Length < (solo ? 1 : 2) || chaves.Length > (solo ? 1 : MaxMembros)) return null;
            var run = new CostaHeistRun { id = Guid.NewGuid().ToString("N"), autoridade = autoridade, solo = solo, alvo = alvo };
            run.membros = new Membro[chaves.Length];
            for (int i = 0; i < chaves.Length; i++)
                run.membros[i] = new Membro { chave = chaves[i], nome = nomes[i], papel = (Papel)i };
            return run.Valido() ? run : null;
        }

        internal bool Valido()
        {
            if (versao != 1 || string.IsNullOrEmpty(id) || id.Length > 80 || string.IsNullOrEmpty(autoridade) || autoridade.Length > 80 ||
                revisao < 0 || !AlvoValido(alvo) || rota is < 0 or > 1 || transporte is < 0 or > 1 || veiculo is < -1 or >= CostaVehicle.GarageSize ||
                abordagem is < Abordagem.Furtiva or > Abordagem.Forcada || fase is < Fase.Planejamento or > Fase.Interrompido ||
                prazo < 0 || pausaAte < 0 || pausadoEm < 0 || coordenacaoAte < 0 || objetivos is < 0 or > 7 ||
                membros == null || membros.Length < (solo ? 1 : 2) || membros.Length > (solo ? 1 : 4) || atores?.Length != 3) return false;
            for (int i = 0; i < membros.Length; i++)
            {
                var membro = membros[i];
                if (membro == null || string.IsNullOrEmpty(membro.chave) || membro.chave.Length > 512 || membro.nome?.Length > 80 ||
                    membro.papel is < Papel.Operador or > Papel.Apoio || membro.contribuicao is < 0 or > 6) return false;
                for (int j = 0; j < i; j++) if (membros[j].chave == membro.chave) return false;
            }
            foreach (int ator in atores) if (ator < -1 || ator >= membros.Length) return false;
            return true;
        }

        // O adaptador já comprovou posição/LOS/vida/veículo no mundo autoritativo.
        internal bool Agir(string chave, int revisaoEsperada, Acao acao, int valor, long agora, int veiculoValidado = -1)
        {
            int ator = Indice(chave);
            if (!Valido() || ator < 0 || revisao != revisaoEsperada || revisao == int.MaxValue || Encerrado || agora < 0) return false;
            if (acao == Acao.Abandonar && fase != Fase.PagamentoPendente)
            {
                Encerrar(Fase.Abandonado, "Abandono confirmado");
                return true;
            }
            if (pausa) return false;
            if (fase == Fase.Planejamento)
            {
                bool mudou = true;
                switch (acao)
                {
                    case Acao.Alvo when ator == 0 && AlvoValido(valor): alvo = valor; break;
                    case Acao.Abordagem when ator == 0 && valor is >= 0 and <= 1: abordagem = (Abordagem)valor; break;
                    case Acao.Rota when ator == 0 && valor is >= 0 and <= 1: rota = valor; break;
                    case Acao.Transporte when ator == 0 && valor is >= 0 and <= 1: transporte = valor; break;
                    case Acao.Papel when valor is >= 0 and <= 3: membros[ator].papel = (Papel)valor; break;
                    case Acao.Pronto: membros[ator].pronto = !membros[ator].pronto; mudou = false; break;
                    case Acao.Iniciar when ator == 0 && PapeisValidos(this) && Array.TrueForAll(membros, m => m.pronto):
                        fase = Fase.Preparacao; prazo = agora + Duracao; mudou = false; break;
                    default: return false;
                }
                if (mudou) foreach (var membro in membros) membro.pronto = false;
                revisao++;
                return true;
            }
            if (EmJogo && agora >= prazo) return false;
            if (!solo && TempoDaCena(agora) >= 0 && !Consenso) return false;
            // A proposta do planejamento não substitui a decisão depois da recuperação.
            if (acao == Acao.Rota && ator == 0 && PodeDesviar && valor is 0 or 1)
            {
                rota = valor;
                destinoRevisto = true;
                revisao++;
                return true;
            }
            if (acao == Acao.Objetivo && ConduzTrecho(ator) && valor == 0)
            {
                passagemRegistrada = true;
                membros[ator].contribuicao++;
                revisao++;
                return true;
            }
            if (acao == Acao.Objetivo && fase is Fase.Preparacao or Fase.Execucao)
            {
                int total = Objetivos(this);
                if (valor < 0 || valor >= total || (objetivos & (1 << valor)) != 0 ||
                    !solo && membros[ator].papel != PapelDoObjetivo(this, valor)) return false;
                if (!solo)
                    for (int i = 0; i < total; i++) if (atores[i] == ator) return false;
                if (fase == Fase.Preparacao && valor == 1 && transporte == 1 &&
                    (veiculoValidado < 0 || veiculoValidado >= (solo ? CostaVehicle.GarageSize : CostaVehicle.NetworkGarageSize)))
                    return false;
                if (fase == Fase.Execucao && objetivos != 0 && agora > coordenacaoAte) return false;
                if (fase == Fase.Execucao && objetivos == 0) coordenacaoAte = agora + (solo ? Duracao : JanelaDaEquipe);
                if (fase == Fase.Preparacao && valor == 1) veiculo = transporte == 1 ? veiculoValidado : -1;
                objetivos |= 1 << valor; atores[valor] = ator; membros[ator].participou = true;
                if (objetivos == (1 << total) - 1)
                {
                    if (alvo is 2 or 3)
                        for (int i = 0; i < total; i++)
                            if (atores[i] >= 0) membros[atores[i]].contribuicao++;
                    fase = fase == Fase.Preparacao ? Fase.Execucao : Fase.Fuga;
                    objetivos = 0; coordenacaoAte = 0; Array.Fill(atores, -1);
                }
                revisao++;
                return true;
            }
            if (acao == Acao.Extrair && fase == Fase.Fuga && !TrechoDeFuga && !membros[ator].extraido)
            {
                membros[ator].extraido = membros[ator].participou = true;
                if (Array.TrueForAll(membros, m => m.extraido)) fase = Fase.PagamentoPendente;
                revisao++;
                return true;
            }
            return false;
        }

        internal long JanelaDaEquipe => CostaHeistCoopRegras.JanelaCoordenadaMs(
            Array.Exists(membros, m => m.papel == Papel.Operador));

        // A marca é um compromisso de presença, não uma extração pessoal definitiva.
        // O host remove apenas marcas inválidas, numa revisão atômica do plano.
        internal bool RemoverMarcasDeExtracao(int mascara)
        {
            if (solo || pausa || fase != Fase.Fuga || TrechoDeFuga || revisao == int.MaxValue) return false;
            bool alterou = false;
            for (int i = 0; i < membros.Length; i++)
                if ((mascara & (1 << i)) != 0 && membros[i].extraido)
                {
                    membros[i].extraido = false;
                    alterou = true;
                }
            if (alterou) revisao++;
            return alterou;
        }

        private enum MudancaObservada { Nada, SemAutoridade, Falha, Expirou, Retomou, Pausou, TempoEsgotado, JanelaEsgotada }

        private MudancaObservada ClassificarObservacao(long agora, bool todosPresentes, bool falha, bool semAutoridade)
        {
            if (Encerrado || fase == Fase.PagamentoPendente || revisao == int.MaxValue) return MudancaObservada.Nada;
            if (semAutoridade) return MudancaObservada.SemAutoridade;
            if (falha) return MudancaObservada.Falha;
            if (pausa)
                return agora >= pausaAte ? MudancaObservada.Expirou :
                    todosPresentes ? MudancaObservada.Retomou : MudancaObservada.Nada;
            if (fase != Fase.Planejamento && agora >= prazo) return MudancaObservada.TempoEsgotado;
            if (!todosPresentes) return MudancaObservada.Pausou;
            if (fase == Fase.Execucao && objetivos != 0 && agora > coordenacaoAte) return MudancaObservada.JanelaEsgotada;
            return MudancaObservada.Nada;
        }

        internal CostaHeistRun PrepararObservacao(long agora, bool todosPresentes, bool falha)
        {
            var mudanca = ClassificarObservacao(agora, todosPresentes, falha, false);
            if (mudanca == MudancaObservada.Nada) return null;
            var proximo = Copiar();
            proximo.AplicarObservacao(agora, mudanca);
            return proximo;
        }

        internal bool Observar(long agora, bool todosPresentes, bool falha, bool semAutoridade = false)
            => AplicarObservacao(agora, ClassificarObservacao(agora, todosPresentes, falha, semAutoridade));

        private bool AplicarObservacao(long agora, MudancaObservada mudanca)
        {
            switch (mudanca)
            {
                case MudancaObservada.SemAutoridade:
                    Encerrar(Fase.Interrompido, "Sem checkpoint de autoridade; não haverá pagamento por estado do cliente"); return true;
                case MudancaObservada.Falha:
                    Encerrar(Fase.Falhou, "Morte, prisão, alarme furtivo ou veículo de fuga perdido"); return true;
                case MudancaObservada.Expirou:
                    Encerrar(Fase.Interrompido, "Reconexão expirou; operação interrompida"); return true;
                case MudancaObservada.Retomou:
                    // Congelar também a janela entre as duas ações da equipe. Uma
                    // desconexão não deve consumir os segundos restantes nem renovar a janela.
                    long pausaReal = Math.Max(0, agora - pausadoEm);
                    if (prazo > 0) prazo += pausaReal;
                    if (coordenacaoAte > 0) coordenacaoAte += pausaReal;
                    pausa = false; pausaAte = pausadoEm = 0; revisao++; return true;
                case MudancaObservada.Pausou:
                    pausa = true; pausadoEm = agora; pausaAte = agora + Reconexao; revisao++; return true;
                case MudancaObservada.TempoEsgotado:
                    Encerrar(Fase.Falhou, "Tempo de operação esgotado"); return true;
                case MudancaObservada.JanelaEsgotada:
                    objetivos = 0; coordenacaoAte = 0; Array.Fill(atores, -1); revisao++; return true;
                default:
                    return false;
            }
        }

        internal void Encerrar(Fase resultado, string razao)
        {
            fase = resultado; motivo = razao; pausa = false; revisao++;
        }
    }
}
