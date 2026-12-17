using UnityEngine;
using static CostaLivre.CostaText;
using FaseCarga = CostaLivre.CostaCargas21.Fase;
using FaseServico = CostaLivre.CostaServicos21.Fase;

namespace CostaLivre
{
    // Uma instância por jogador local: nenhuma meta, rédea ou taxa de P1
    // é reutilizada. A carteira é a do slot compartilhado na tela dividida.
    internal sealed class CostaTurnoDupla21
    {
        internal const int Taxi = 0, Entrega = 1, Particular = 2, Frete = 3, Guincho = 4, Mecanica = 5, Emergencia = 6;
        internal const int Quantidade = 7;
        internal readonly CostaSideJobs Transporte;
        internal readonly CostaCargas21.Contrato Carga = new();
        internal readonly CostaServicos21.Trabalho Plantao = new();
        private readonly CostaCargas21.Vista vistaCarga = new();
        private readonly CostaServicos21.Vista vistaPlantao = new();
        internal CostaCargas21.Vista VistaCarga(float agora) { Carga.Preencher(vistaCarga, agora); return vistaCarga; }
        internal CostaServicos21.Vista VistaPlantao(float agora) { Plantao.Preencher(vistaPlantao, agora); return vistaPlantao; }
        private CostaLedger livro;
        private CostaLedger.Account conta;
        private float tentarPagarEm;

        internal CostaTurnoDupla21(CostaSideJobs transporte) => Transporte = transporte;
        internal bool Pendente => Carga.Pendente || Plantao.Estado == FaseServico.Pagando;
        internal bool Ativo => Transporte.Active || Carga.Ativo || Plantao.Ocupado || Carga.Pendente;
        internal CostaLedger.Account Conta => conta;

        internal Vector3? Destino(float agora) =>
            Transporte.Destination ?? CostaCargas21.Objetivo(VistaCarga(agora)) ??
            (Plantao.Estado == FaseServico.EmCurso ? CostaServicos21.Alvo(Plantao.Tipo, Plantao.Rota, Plantao.Etapa) : (Vector3?)null);

        internal static int Proximo(int indice, int direcao) => ((indice + direcao) % Quantidade + Quantidade) % Quantidade;
        internal static Vector3 Base(int tipo) => tipo switch
        {
            Taxi => CostaSideJobs.TaxiStand,
            Entrega => CostaSideJobs.DeliveryHub,
            Particular => CostaSideJobs.PrivateStand,
            Frete => CostaCargas21.Rotas[CostaCargas21.Frete].Base,
            Guincho => CostaCargas21.Rotas[CostaCargas21.Guincho].Base,
            Mecanica => CostaServicos21.Base(CostaServicos21.Mecanica),
            _ => CostaServicos21.Base(CostaServicos21.Emergencia)
        };

        internal bool Iniciar(int tipo, CostaLedger livroLocal, CostaLedger.Account contaLocal, int veiculo,
            bool taxi, bool dirigindo, Vector3 local, float velocidade, float dano, float agora)
        {
            if (Ativo || (uint)tipo >= Quantidade || livroLocal?.Disponivel != true || contaLocal == null ||
                livroLocal.TemPagamentoServico(contaLocal))
                return false;
            bool iniciou;
            if (tipo is Taxi or Entrega or Particular)
            {
                var esperado = tipo == Taxi ? CostaSideJobs.JobType.Taxi :
                    tipo == Entrega ? CostaSideJobs.JobType.Delivery : CostaSideJobs.JobType.PrivateDriver;
                iniciou = CostaSideJobs.AtStand(local) == esperado && Transporte.TryStart(local, taxi, dirigindo,
                    velocidade, motoristaDaEntrega: dirigindo) != CostaSideJobs.Notice.None;
            }
            else if (tipo is Frete or Guincho)
                iniciou = dirigindo && Carga.Iniciar(tipo == Frete ? CostaCargas21.Frete : CostaCargas21.Guincho,
                    veiculo, local, velocidade, agora);
            else if (tipo == Mecanica)
                iniciou = dirigindo && CostaPostosVeiculares.Civil(veiculo) &&
                    (contaLocal.ownedVehicles & (1 << veiculo)) != 0 &&
                    CostaServicos21.PrecisaMecanica(CostaLedger.EstadoDaFrota(contaLocal, veiculo)) &&
                    Plantao.Iniciar(CostaServicos21.Mecanica, veiculo, local, velocidade, dano, agora);
            else
                iniciou = dirigindo && taxi && Plantao.Iniciar(CostaServicos21.Emergencia, veiculo, local, velocidade, dano, agora);
            if (iniciou)
            {
                livro = livroLocal;
                conta = contaLocal;
                tentarPagarEm = 0f;
            }
            return iniciou;
        }

        internal void Cancelar()
        {
            Transporte.Cancel();
            Carga.Cancelar();
            Plantao.Cancelar();
            if (!Pendente) { livro = null; conta = null; }
        }

        internal (CostaSideJobs.Notice Aviso, int Valor) Simular(CostaLedger.Account atual, float delta, float agora, int veiculo,
            bool dirigindo, bool taxi, bool apoiado, Vector3 local, float rumo, float velocidade, float dano,
            ICostaAcessoAoCarro carro = null)
        {
            if (atual != conta) { Cancelar(); return default; }
            if (Carga.Ativo) Carga.Amostrar(veiculo, dirigindo, local, rumo, velocidade, dano, agora);
            if (Plantao.Estado == FaseServico.EmCurso) Plantao.Atualizar(veiculo, dirigindo, local, velocidade, dano, agora);
            if (Transporte.Active)
                return Transporte.Update(delta, local, dirigindo, taxi, velocidade, livro, conta, carro, podeEntregar: dirigindo || apoiado);
            return default;
        }

        internal bool Interagir(int veiculo, Vector3 local, float rumo, float velocidade, float agora)
        {
            if (Carga.Ativo) return Carga.Usar(veiculo, local, rumo, velocidade, agora);
            return Plantao.Estado == FaseServico.EmCurso && Plantao.Interagir(Plantao.Etapa, veiculo,
                true, local, velocidade);
        }

        // Depois de concluir não há recibo duplicado por nova tecla, pausa ou
        // troca de slot. Uma falha conserva o destinatário até tentar de novo.
        internal int Depositar(float agora)
        {
            if (!Pendente || livro == null || conta == null || agora < tentarPagarEm) return 0;
            tentarPagarEm = agora + 2.5f;
            if (Carga.Pendente)
                return Carga.Depositar(livro, conta) ? Carga.Recompensa : 0;
            bool ok = Plantao.Tipo == CostaServicos21.Mecanica
                ? livro.ConcluirMecanica21(conta, Plantao.Veiculo, out _)
                : livro.Apply(conta, CostaLedger.Operation.Reward, Plantao.Premio);
            if (!ok) return 0;
            Plantao.Confirmar();
            return Plantao.Premio;
        }
    }
}
