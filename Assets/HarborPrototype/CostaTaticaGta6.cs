using System;

namespace CostaLivre
{
    // Modelos puros do Lote 1 (GTA VI): movimentação tática, bypass veicular,
    // parceiro IA, memória policial de veículo/roupa e polícia tática.
    // Sem dependência de UnityEngine: 100% testáveis em bancada .NET leve e
    // seguros para simulação autoritativa no anfitrião.

    internal enum EstadoPosturaTatica { EmPe = 0, Agachado = 1, DeitadoProne = 2 }

    internal struct CostaPosturaTatica
    {
        internal const float AlturaEmPe = 1.78f;
        internal const float AlturaAgachado = 1.24f;
        internal const float AlturaDeitado = 0.56f;
        internal const float VelocidadeRastejo = 0.34f;
        internal const float VelocidadeAgachado = 0.62f;

        private float alturaAtual;
        private float ombroAtual;

        internal EstadoPosturaTatica Estado { get; private set; }
        internal bool OmbroEsquerdo { get; private set; }
        internal float AlturaAtual => alturaAtual <= 0f ? AlturaEmPe : alturaAtual;
        internal float LadoOmbro => ombroAtual == 0f ? 1f : ombroAtual;

        internal float MultiplicadorVelocidade => Estado switch
        {
            EstadoPosturaTatica.DeitadoProne => VelocidadeRastejo,
            EstadoPosturaTatica.Agachado => VelocidadeAgachado,
            _ => 1f
        };

        internal float EstabilidadeMira => Estado switch
        {
            EstadoPosturaTatica.DeitadoProne => 1.45f,
            EstadoPosturaTatica.Agachado => 1.20f,
            _ => 1f
        };

        internal void AlternarOmbro() => OmbroEsquerdo = !OmbroEsquerdo;

        internal void Definir(EstadoPosturaTatica alvo, bool emCorridaOuQueda = false)
        {
            if (emCorridaOuQueda)
            {
                Estado = EstadoPosturaTatica.EmPe;
                return;
            }
            if ((uint)alvo > 2u) alvo = EstadoPosturaTatica.EmPe;
            Estado = alvo;
        }

        internal void AlternarDeitado(bool emCorridaOuQueda = false)
        {
            if (emCorridaOuQueda)
            {
                Estado = EstadoPosturaTatica.EmPe;
                return;
            }
            Estado = Estado == EstadoPosturaTatica.DeitadoProne
                ? EstadoPosturaTatica.EmPe
                : EstadoPosturaTatica.DeitadoProne;
        }

        internal void Atualizar(float dt, bool imediato = false)
        {
            if (alturaAtual <= 0f) alturaAtual = AlturaEmPe;
            if (ombroAtual == 0f) ombroAtual = 1f;
            float alvoAltura = Estado switch
            {
                EstadoPosturaTatica.DeitadoProne => AlturaDeitado,
                EstadoPosturaTatica.Agachado => AlturaAgachado,
                _ => AlturaEmPe
            };
            float alvoOmbro = OmbroEsquerdo ? -1f : 1f;
            if (imediato || !float.IsFinite(dt) || dt <= 0f)
            {
                alturaAtual = alvoAltura;
                ombroAtual = alvoOmbro;
                return;
            }
            float passo = 1f - MathF.Exp(-10f * Math.Min(dt, 0.2f));
            alturaAtual += (alvoAltura - alturaAtual) * passo;
            ombroAtual += (alvoOmbro - ombroAtual) * passo;
        }
    }

    internal struct CostaBypassVeicular
    {
        internal const float DuracaoPopular = 0.8f;
        internal const float DuracaoLuxo = 1.6f;

        internal enum Resultado { Nenhum, EmProgresso, AbertoSilencioso, QuebrouVidro }

        internal bool Ativo { get; private set; }
        internal bool EhLuxo { get; private set; }
        internal float DuracaoAtual { get; private set; }
        internal float Progresso { get; private set; }
        internal int VeiculoId { get; private set; }

        internal float Razao => DuracaoAtual > 0f ? Math.Clamp(Progresso / DuracaoAtual, 0f, 1f) : (Ativo ? 1f : 0f);

        internal Resultado Iniciar(int veiculoId, bool luxoEstacionado) =>
            Iniciar(veiculoId, luxoEstacionado, carroDoJogador: !luxoEstacionado);

        internal Resultado Iniciar(int veiculoId, bool luxo, bool carroDoJogador)
        {
            VeiculoId = veiculoId;
            EhLuxo = luxo;
            Progresso = 0f;
            if (carroDoJogador)
            {
                DuracaoAtual = 0f;
                Ativo = false;
                return Resultado.AbertoSilencioso;
            }
            DuracaoAtual = luxo ? DuracaoLuxo : DuracaoPopular;
            Ativo = true;
            return Resultado.EmProgresso;
        }

        internal Resultado Avancar(float dt, bool segurandoInteracao, bool quebrarAgora, out bool dispararAlarme)
        {
            dispararAlarme = false;
            if (!Ativo) return Resultado.Nenhum;
            if (quebrarAgora)
            {
                Ativo = false;
                Progresso = 0f;
                dispararAlarme = true;
                return Resultado.QuebrouVidro;
            }
            if (!segurandoInteracao)
            {
                Cancelar();
                return Resultado.Nenhum;
            }
            if (!float.IsFinite(dt) || dt <= 0f) return Resultado.EmProgresso;
            Progresso += Math.Min(dt, 0.2f);
            float meta = DuracaoAtual > 0f ? DuracaoAtual : DuracaoLuxo;
            if (Progresso >= meta)
            {
                Ativo = false;
                Progresso = meta;
                return Resultado.AbertoSilencioso;
            }
            return Resultado.EmProgresso;
        }

        internal void Cancelar()
        {
            Ativo = false;
            Progresso = 0f;
            DuracaoAtual = 0f;
            EhLuxo = false;
            VeiculoId = -1;
        }
    }

    internal enum OrdemParceiroIa { Seguir = 0, CobrirPosicao = 1, AtacarRender = 2 }

    internal sealed class CostaParceiroIa
    {
        internal bool Ativo { get; private set; }
        internal OrdemParceiroIa Ordem { get; private set; } = OrdemParceiroIa.Seguir;
        internal bool NoPassageiro { get; private set; }
        internal bool EmDriveBy { get; private set; }
        internal bool BuscandoNoPortaMalas { get; private set; }
        internal float AncoraX { get; private set; }
        internal float AncoraZ { get; private set; }

        internal bool SincronizarSessao(int jogadoresHumanos)
        {
            if (jogadoresHumanos > 1)
            {
                Desativar();
                return false;
            }
            return Ativo;
        }

        internal bool Chamar(int jogadoresHumanos, float posX, float posZ)
        {
            if (jogadoresHumanos > 1)
            {
                Desativar();
                return false;
            }
            Ativo = true;
            Ordem = OrdemParceiroIa.Seguir;
            AncoraX = float.IsFinite(posX) ? posX : 0f;
            AncoraZ = float.IsFinite(posZ) ? posZ : 0f;
            return true;
        }

        internal void Desativar()
        {
            Ativo = false;
            NoPassageiro = false;
            EmDriveBy = false;
            BuscandoNoPortaMalas = false;
            Ordem = OrdemParceiroIa.Seguir;
        }

        internal OrdemParceiroIa DefinirOrdem(OrdemParceiroIa ordem, float ancoraX, float ancoraZ)
        {
            if (!Ativo) return Ordem;
            Ordem = (uint)ordem <= 2u ? ordem : OrdemParceiroIa.Seguir;
            if (float.IsFinite(ancoraX)) AncoraX = ancoraX;
            if (float.IsFinite(ancoraZ)) AncoraZ = ancoraZ;
            BuscandoNoPortaMalas = false;
            return Ordem;
        }

        internal OrdemParceiroIa AlternarOrdem(float ancoraX, float ancoraZ) =>
            DefinirOrdem((OrdemParceiroIa)(((int)Ordem + 1) % 3), ancoraX, ancoraZ);

        internal void AtualizarVeiculo(bool jogadorDirigindo, bool alvoHostilProximo, bool precisaMunicao)
        {
            if (!Ativo)
            {
                NoPassageiro = false;
                EmDriveBy = false;
                BuscandoNoPortaMalas = false;
                return;
            }
            NoPassageiro = jogadorDirigindo;
            EmDriveBy = jogadorDirigindo && alvoHostilProximo && Ordem != OrdemParceiroIa.CobrirPosicao;
            BuscandoNoPortaMalas = !jogadorDirigindo && precisaMunicao && Ordem == OrdemParceiroIa.Seguir;
        }

        internal string FalaContextual(bool portugues)
        {
            if (!Ativo) return "";
            if (EmDriveBy) return portugues ? "Cobrindo pela janela!" : "Covering from the window!";
            if (BuscandoNoPortaMalas) return portugues ? "Vou pegar munição no porta-malas." : "Grabbing ammo from the trunk.";
            return Ordem switch
            {
                OrdemParceiroIa.CobrirPosicao => portugues ? "Segurando posição." : "Holding position.",
                OrdemParceiroIa.AtacarRender => portugues ? "Avançando — mãos pro alto!" : "Moving in — hands up!",
                _ => portugues ? "Tô na sua cola." : "Right behind you."
            };
        }
    }

    internal enum StatusIdentidadePolicial { Limpo = 0, CarroProcurado = 1, SuspeitoAPe = 2, Disfarcado = 3 }

    internal struct CostaIdentidadeProcurada
    {
        internal const float FatorReducaoDisfarce = 0.40f; // -60% no raio de detecção

        internal bool Ativa { get; private set; }
        internal int ModeloCarro { get; private set; }
        internal int CorCarro { get; private set; }
        internal int PlacaId { get; private set; }
        internal int RoupaId { get; private set; }
        internal bool ComMascaraNoCrime { get; private set; }

        internal void RegistrarCrime(int modeloCarro, int corCarro, int placaId, int roupaId, bool comMascara)
        {
            Ativa = true;
            ModeloCarro = modeloCarro;
            CorCarro = corCarro;
            PlacaId = placaId;
            RoupaId = roupaId;
            ComMascaraNoCrime = comMascara;
        }

        internal void Limpar()
        {
            Ativa = false;
            ModeloCarro = 0;
            CorCarro = 0;
            PlacaId = 0;
            RoupaId = 0;
            ComMascaraNoCrime = false;
        }

        internal readonly StatusIdentidadePolicial Avaliar(bool emCarro, int modeloAtual, int corAtual,
            int placaAtual, int roupaAtual, bool comMascaraAtual, out float fatorDeteccao)
        {
            fatorDeteccao = 1f;
            if (!Ativa) return StatusIdentidadePolicial.Limpo;

            if (emCarro)
            {
                bool mesmoCarro = ModeloCarro > 0 && modeloAtual == ModeloCarro &&
                                  corAtual == CorCarro && placaAtual == PlacaId;
                if (mesmoCarro)
                {
                    fatorDeteccao = 1f;
                    return StatusIdentidadePolicial.CarroProcurado;
                }
                fatorDeteccao = FatorReducaoDisfarce;
                return StatusIdentidadePolicial.Disfarcado;
            }

            bool disfarcouMascara = ComMascaraNoCrime && !comMascaraAtual;
            bool trocouRoupa = roupaAtual != RoupaId;
            if (disfarcouMascara || trocouRoupa)
            {
                fatorDeteccao = FatorReducaoDisfarce;
                return StatusIdentidadePolicial.Disfarcado;
            }
            return StatusIdentidadePolicial.SuspeitoAPe;
        }
    }

    internal struct CostaPoliciaTatica
    {
        internal const float JanelaMegafoneSegundos = 8f;
        internal const float TempoOpenCarryAlerta = 3.5f;

        internal bool MegafoneAtivo { get; private set; }
        internal float MegafoneRestante { get; private set; }
        internal bool CercoAtivo { get; private set; }
        internal bool NegociacaoRefem { get; private set; }
        private float tempoArmaExposta;

        internal int FiancaRendicao(int estrelas) => Math.Max(0, Math.Min(estrelas, 5)) * 250;

        internal void Atualizar(float dt, int estrelas, bool linhaDeVisao, bool assaltoEmLoja, bool comRefem)
        {
            if (!float.IsFinite(dt) || dt < 0f) dt = 0f;
            float passo = Math.Min(dt, 0.25f);

            CercoAtivo = assaltoEmLoja && estrelas >= 1;
            NegociacaoRefem = CercoAtivo && comRefem;

            if (estrelas == 1 && linhaDeVisao && !assaltoEmLoja)
            {
                if (!MegafoneAtivo)
                {
                    MegafoneAtivo = true;
                    MegafoneRestante = JanelaMegafoneSegundos;
                }
                else
                {
                    MegafoneRestante = Math.Max(0f, MegafoneRestante - passo);
                    if (MegafoneRestante <= 0f) MegafoneAtivo = false;
                }
            }
            else if (estrelas != 1)
            {
                MegafoneAtivo = false;
                MegafoneRestante = 0f;
            }
        }

        internal bool TentarRender(int estrelas, int saldo, out int fiancaCobrada, out bool preservaArmasLegais)
        {
            fiancaCobrada = 0;
            preservaArmasLegais = false;
            if (!MegafoneAtivo || estrelas != 1) return false;
            int valor = FiancaRendicao(estrelas);
            if (saldo < valor) return false;
            fiancaCobrada = valor;
            preservaArmasLegais = true;
            MegafoneAtivo = false;
            MegafoneRestante = 0f;
            return true;
        }

        internal bool AvaliarOpenCarry(float dt, bool armaPesadaEmpunhada, bool apontando,
            bool pertoDeViaturaOuCivil, bool emAreaSegura)
        {
            if (!armaPesadaEmpunhada || !pertoDeViaturaOuCivil || emAreaSegura)
            {
                tempoArmaExposta = 0f;
                return false;
            }
            if (apontando)
            {
                tempoArmaExposta = TempoOpenCarryAlerta;
                return true;
            }
            if (!float.IsFinite(dt) || dt <= 0f) return false;
            tempoArmaExposta += Math.Min(dt, 0.25f);
            return tempoArmaExposta >= TempoOpenCarryAlerta;
        }

        internal void Resetar()
        {
            MegafoneAtivo = false;
            MegafoneRestante = 0f;
            CercoAtivo = false;
            NegociacaoRefem = false;
            tempoArmaExposta = 0f;
        }
    }
}
