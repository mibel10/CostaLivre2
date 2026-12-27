using System;

namespace CostaLivre
{
    // Núcleo puro (zero-GC pós-aquecimento, NaN-safe, sem UnityEngine) para:
    // 1) Caça a Recompensas / Fugitivos (captura viva 100%+20% vs neutralizado 60%)
    // 2) Exportação Portuária de Carros Raros (integridade, bônus Impecável >= 90%, combo até +50%)
    // 3) Encontros de Rua 2.0 (4 cenários 3D com escolhas táticas: Ajudar vs Saque/Confronto)
    // 4) DTO CostaMundoVivoNet (Protocolo 63) e persistência retrocompatível CostaContratosSave.

    internal enum TipoContratoEmergente
    {
        Nenhum = 0,
        CacaRecompensas = 1,
        ExportacaoPortuaria = 2
    }

    internal enum EstadoFugitivo
    {
        Inativo = 0,
        EmFuga = 1,
        EmCombate = 2,
        Rendido = 3,
        CapturadoVivo = 4,
        Neutralizado = 5
    }

    internal enum TipoEncontroRua2
    {
        Nenhum = 0,
        AssaltoEmLoja = 1,
        RachaIlegal = 2,
        BrigaFaccoes = 3,
        MotoristaParado = 4
    }

    internal enum EscolhaEncontroRua2
    {
        Nenhuma = 0,
        Ajudar = 1,
        SaqueOuConfronto = 2
    }

    [Serializable]
    internal sealed class CostaMundoVivoNet
    {
        public int sequenciaContrato;
        public int tipoContrato;
        public int alvoId;
        public int regiao;
        public int estadoFugitivo;
        public float x;
        public float y;
        public float z;
        public float destinoX;
        public float destinoZ;
        public float integridade;
        public float restante;
        public int recompensaBase;
        public int comboExportacao;

        public int sequenciaEncontro;
        public int tipoEncontro;
        public float encontroX;
        public float encontroZ;
        public float encontroRestante;
    }

    [Serializable]
    internal sealed class CostaContratosSave
    {
        public int fugitivosVivos;
        public int fugitivosNeutralizados;
        public int carrosExportados;
        public int exportacoesImpecaveis;
        public int encontrosResolvidos;
        public int sequenciaExportacao;
        public int listaExportacaoSeed;
        public int listaExportacaoMascara;

        internal static CostaContratosSave Normalizar(CostaContratosSave save)
        {
            save ??= new CostaContratosSave();
            save.fugitivosVivos = Math.Max(0, save.fugitivosVivos);
            save.fugitivosNeutralizados = Math.Max(0, save.fugitivosNeutralizados);
            save.carrosExportados = Math.Max(0, save.carrosExportados);
            save.exportacoesImpecaveis = Math.Max(0, save.exportacoesImpecaveis);
            save.encontrosResolvidos = Math.Max(0, save.encontrosResolvidos);
            save.sequenciaExportacao = Math.Clamp(save.sequenciaExportacao, 0, 999);
            save.listaExportacaoMascara &= CostaExportacaoPortuariaCore.MascaraListaCompleta;
            return save;
        }

        internal static void RegistrarFugitivo(ref CostaContratosSave save, bool vivo)
        {
            save = Normalizar(save);
            if (vivo) save.fugitivosVivos++;
            else save.fugitivosNeutralizados++;
        }

        internal static void RegistrarExportacao(ref CostaContratosSave save, int indiceVeiculo, bool impecavel)
        {
            save = Normalizar(save);
            save.carrosExportados++;
            if (impecavel) save.exportacoesImpecaveis++;
            save.sequenciaExportacao = Math.Min(999, save.sequenciaExportacao + 1);
            if (indiceVeiculo >= 0 && indiceVeiculo < CostaExportacaoPortuariaCore.TotalVeiculos)
            {
                save.listaExportacaoMascara |= 1 << indiceVeiculo;
                if ((save.listaExportacaoMascara & CostaExportacaoPortuariaCore.MascaraListaCompleta) ==
                    CostaExportacaoPortuariaCore.MascaraListaCompleta)
                {
                    save.listaExportacaoMascara = 0;
                    save.listaExportacaoSeed++;
                }
            }
        }

        internal static void ZerarSequenciaExportacao(ref CostaContratosSave save)
        {
            save = Normalizar(save);
            save.sequenciaExportacao = 0;
        }

        internal static void RegistrarEncontro(ref CostaContratosSave save)
        {
            save = Normalizar(save);
            save.encontrosResolvidos++;
        }
    }

    internal static class CostaContratosEmergentesRegras
    {
        // Quadro físico de contratos no cais/orla de Santa Luz (fora de colisores)
        internal const float QuadroX = 14.5f;
        internal const float QuadroZ = 22.5f;
        internal const float RaioQuadro = 3.2f;

        // Zona iluminada de entrega portuária (cais de Santa Luz / Carga Fria)
        internal const float CaisEntregaX = 22.5f;
        internal const float CaisEntregaZ = 12.0f;
        internal const float RaioCaisEntrega = 6.2f;

        internal const float RaioCapturaFugitivo = 3.6f;
        internal const float RaioInteracaoEncontro = 6.0f;
        internal const int MaxRecompensaValida = 20000;

        internal static bool ValidarQuadro(CostaMundoVivoNet q)
        {
            if (q == null) return false;
            if (q.sequenciaContrato < 0 || q.sequenciaEncontro < 0) return false;
            if (q.tipoContrato < (int)TipoContratoEmergente.Nenhum ||
                q.tipoContrato > (int)TipoContratoEmergente.ExportacaoPortuaria) return false;
            if (q.estadoFugitivo < (int)EstadoFugitivo.Inativo ||
                q.estadoFugitivo > (int)EstadoFugitivo.Neutralizado) return false;
            if (q.tipoEncontro < (int)TipoEncontroRua2.Nenhum ||
                q.tipoEncontro > (int)TipoEncontroRua2.MotoristaParado) return false;
            if (q.regiao < 0 || q.regiao > 5) return false;
            if (q.alvoId < 0 || q.alvoId >= 32) return false;
            if (q.recompensaBase < 0 || q.recompensaBase > MaxRecompensaValida) return false;
            if (q.comboExportacao < 0 || q.comboExportacao > 999) return false;
            if (!Finito(q.x) || !Finito(q.y) || !Finito(q.z)) return false;
            if (!Finito(q.destinoX) || !Finito(q.destinoZ)) return false;
            if (!Finito(q.integridade) || q.integridade < 0f || q.integridade > 1f) return false;
            if (!Finito(q.restante) || q.restante < 0f || q.restante > 600f) return false;
            if (!Finito(q.encontroX) || !Finito(q.encontroZ)) return false;
            if (!Finito(q.encontroRestante) || q.encontroRestante < 0f || q.encontroRestante > 300f) return false;
            return true;
        }

        internal static string NomeRegiao(int regiao, bool pt) => regiao switch
        {
            0 => "Calado City",
            1 => "Vértice City",
            2 => "Costa Rosa",
            3 => pt ? "Rodovia Costeira" : "Coastal Highway",
            _ => "Santa Luz"
        };

        internal static bool Finito(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        internal static float Sanitizar(float v, float padrao = 0f) => Finito(v) ? v : padrao;

        internal static float Distancia2D(float ax, float az, float bx, float bz)
        {
            if (!Finito(ax) || !Finito(az) || !Finito(bx) || !Finito(bz)) return float.PositiveInfinity;
            float dx = ax - bx;
            float dz = az - bz;
            return MathF.Sqrt(dx * dx + dz * dz);
        }
    }

    internal readonly struct FichaFugitivo
    {
        internal readonly string NomePt;
        internal readonly string NomeEn;
        internal readonly int Regiao;
        internal readonly float SpawnX;
        internal readonly float SpawnZ;
        internal readonly int RecompensaBase;
        internal readonly int EstrelasRisco;

        internal FichaFugitivo(string nomePt, string nomeEn, int regiao, float spawnX, float spawnZ,
            int recompensaBase, int estrelasRisco)
        {
            NomePt = nomePt;
            NomeEn = nomeEn;
            Regiao = regiao;
            SpawnX = spawnX;
            SpawnZ = spawnZ;
            RecompensaBase = recompensaBase;
            EstrelasRisco = estrelasRisco;
        }

        internal string Nome(bool pt) => pt ? NomePt : NomeEn;
    }

    internal struct CostaCacaRecompensasCore
    {
        internal const float DuracaoSegundos = 210f;
        internal const float CooldownSegundos = 12f;
        internal const float BonusVivoFracao = 0.20f;
        internal const float FracaoNeutralizado = 0.60f;

        internal static readonly FichaFugitivo[] Catalogo =
        {
            new("Léo \"Cais\" Mendes", "Leo \"Pier\" Mendes", 0, -48f, 250f, 1800, 1),
            new("Vânia \"Brisa\" Rocha", "Vania \"Breeze\" Rocha", 4, 24f, 84f, 2000, 1),
            new("Cássio \"Farol\" Lima", "Cassio \"Beacon\" Lima", 0, -76f, 286f, 2200, 2),
            new("Renata \"Neon\" Dias", "Renata \"Neon\" Dias", 2, 16f, 708f, 2500, 2),
            new("Tadeu \"Torque\" Costa", "Tadeu \"Torque\" Costa", 1, 22f, 478f, 2700, 2),
            new("Breno \"Vidro\" Alves", "Breno \"Glass\" Alves", 1, -64f, 514f, 2900, 2),
            new("Mônica \"Duna\" Sales", "Monica \"Dune\" Sales", 2, -62f, 738f, 3100, 3),
            new("Dário \"Sombra\" Nunes", "Dario \"Shadow\" Nunes", 3, -30f, 386f, 3400, 3)
        };

        internal int Sequencia { get; private set; }
        internal int AlvoId { get; private set; }
        internal EstadoFugitivo Estado { get; private set; }
        internal float X { get; private set; }
        internal float Y { get; private set; }
        internal float Z { get; private set; }
        internal float Restante { get; private set; }
        internal float CooldownAte { get; private set; }
        internal bool Ativo => Estado is EstadoFugitivo.EmFuga or EstadoFugitivo.EmCombate or EstadoFugitivo.Rendido;
        internal FichaFugitivo Ficha => Catalogo[Math.Clamp(AlvoId, 0, Catalogo.Length - 1)];

        internal bool Iniciar(int seed, float agora)
        {
            if (Ativo || !CostaContratosEmergentesRegras.Finito(agora)) return false;
            if (agora < CooldownAte) return false;
            Sequencia++;
            AlvoId = Math.Abs(seed) % Catalogo.Length;
            FichaFugitivo f = Catalogo[AlvoId];
            Estado = EstadoFugitivo.EmFuga;
            X = f.SpawnX;
            Y = 0f;
            Z = f.SpawnZ;
            Restante = DuracaoSegundos;
            return true;
        }

        internal void AtualizarPosicao(float x, float y, float z)
        {
            if (!Ativo) return;
            if (CostaContratosEmergentesRegras.Finito(x)) X = x;
            if (CostaContratosEmergentesRegras.Finito(y)) Y = y;
            if (CostaContratosEmergentesRegras.Finito(z)) Z = z;
        }

        internal void AtualizarEstadoCombate(bool emCombate)
        {
            if (Estado is EstadoFugitivo.EmFuga or EstadoFugitivo.EmCombate)
                Estado = emCombate ? EstadoFugitivo.EmCombate : EstadoFugitivo.EmFuga;
        }

        internal bool MarcarRendido()
        {
            if (Estado is not (EstadoFugitivo.EmFuga or EstadoFugitivo.EmCombate)) return false;
            Estado = EstadoFugitivo.Rendido;
            return true;
        }

        internal bool Atualizar(float dt, float agora, out bool expirou)
        {
            expirou = false;
            if (!Ativo) return false;
            if (!CostaContratosEmergentesRegras.Finito(dt) || dt <= 0f) return true;
            Restante -= dt;
            if (Restante <= 0f)
            {
                Restante = 0f;
                Estado = EstadoFugitivo.Inativo;
                CooldownAte = CostaContratosEmergentesRegras.Sanitizar(agora) + CooldownSegundos;
                expirou = true;
                return false;
            }
            return true;
        }

        internal bool Concluir(bool vivo, float agora, out int premioTotal, out int bonusVivo)
        {
            premioTotal = 0;
            bonusVivo = 0;
            if (!Ativo) return false;
            int baseVal = Ficha.RecompensaBase;
            if (vivo)
            {
                bonusVivo = (int)MathF.Round(baseVal * BonusVivoFracao);
                premioTotal = baseVal + bonusVivo;
                Estado = EstadoFugitivo.CapturadoVivo;
            }
            else
            {
                premioTotal = (int)MathF.Round(baseVal * FracaoNeutralizado);
                Estado = EstadoFugitivo.Neutralizado;
            }
            Restante = 0f;
            CooldownAte = CostaContratosEmergentesRegras.Sanitizar(agora) + CooldownSegundos;
            return true;
        }

        internal void Cancelar(float agora)
        {
            Estado = EstadoFugitivo.Inativo;
            Restante = 0f;
            CooldownAte = CostaContratosEmergentesRegras.Sanitizar(agora) + 4f;
        }

        internal void Reset() => this = default;
    }

    internal readonly struct FichaExportacao
    {
        internal readonly string NomePt;
        internal readonly string NomeEn;
        internal readonly int EstiloVeiculo; // Mapeia para CostaVehicle.Style
        internal readonly int Regiao;
        internal readonly float SpawnX;
        internal readonly float SpawnZ;
        internal readonly int RecompensaBase;
        internal readonly int EstrelasProcura;

        internal FichaExportacao(string nomePt, string nomeEn, int estiloVeiculo, int regiao,
            float spawnX, float spawnZ, int recompensaBase, int estrelasProcura)
        {
            NomePt = nomePt;
            NomeEn = nomeEn;
            EstiloVeiculo = estiloVeiculo;
            Regiao = regiao;
            SpawnX = spawnX;
            SpawnZ = spawnZ;
            RecompensaBase = recompensaBase;
            EstrelasProcura = estrelasProcura;
        }

        internal string Nome(bool pt) => pt ? NomePt : NomeEn;
    }

    internal struct CostaExportacaoPortuariaCore
    {
        internal const int TotalVeiculos = 5;
        internal const int MascaraListaCompleta = (1 << TotalVeiculos) - 1;
        internal const float DuracaoSegundos = 270f;
        internal const float CooldownSegundos = 10f;
        internal const float LimiarImpecavel = 0.90f;
        internal const float BonusImpecavelFracao = 0.25f;
        internal const float PisoIntegridade = 0.35f;
        internal const float BonusPorCombo = 0.10f;
        internal const int MaxComboBonus = 5; // +50%

        // Índices de EstiloVeiculo correspondem a CostaVehicle.Style:
        // Super=3, Track=4, Voluta=8, Vertice=9, Furia=14
        internal static readonly FichaExportacao[] Catalogo =
        {
            new("Costa Fúria", "Costa Furia", 14, 0, -56f, 240f, 2400, 1),
            new("Voluta GT", "Voluta GT", 8, 4, -2f, 118f, 3000, 1),
            new("Arraia / Track", "Track Spec", 4, 1, 24f, 502f, 3600, 2),
            new("Super Costeiro", "Coastal Super", 3, 2, -48f, 704f, 4100, 2),
            new("Vértice RS", "Vertice RS", 9, 1, -58f, 480f, 4800, 2)
        };

        internal int Sequencia { get; private set; }
        internal int AlvoId { get; private set; }
        internal bool Ativo { get; private set; }
        internal float X { get; private set; }
        internal float Y { get; private set; }
        internal float Z { get; private set; }
        internal float Integridade { get; private set; }
        internal float Restante { get; private set; }
        internal int ComboAtual { get; private set; }
        internal float CooldownAte { get; private set; }
        internal FichaExportacao Ficha => Catalogo[Math.Clamp(AlvoId, 0, Catalogo.Length - 1)];

        internal bool Iniciar(int seed, int mascaraFeita, int sequenciaAtual, float agora)
        {
            if (Ativo || !CostaContratosEmergentesRegras.Finito(agora)) return false;
            if (agora < CooldownAte) return false;
            int mask = mascaraFeita & MascaraListaCompleta;
            int escolhido = -1;
            int baseIdx = Math.Abs(seed) % TotalVeiculos;
            for (int i = 0; i < TotalVeiculos; i++)
            {
                int cand = (baseIdx + i) % TotalVeiculos;
                if ((mask & (1 << cand)) == 0)
                {
                    escolhido = cand;
                    break;
                }
            }
            if (escolhido < 0) escolhido = baseIdx;

            Sequencia++;
            AlvoId = escolhido;
            FichaExportacao f = Catalogo[escolhido];
            Ativo = true;
            X = f.SpawnX;
            Y = 0f;
            Z = f.SpawnZ;
            Integridade = 1f;
            Restante = DuracaoSegundos;
            ComboAtual = Math.Max(0, sequenciaAtual);
            return true;
        }

        internal void AtualizarPoseEIntegridade(float x, float y, float z, float integridade01)
        {
            if (!Ativo) return;
            if (CostaContratosEmergentesRegras.Finito(x)) X = x;
            if (CostaContratosEmergentesRegras.Finito(y)) Y = y;
            if (CostaContratosEmergentesRegras.Finito(z)) Z = z;
            if (CostaContratosEmergentesRegras.Finito(integridade01))
                Integridade = Math.Clamp(integridade01, 0f, 1f);
        }

        internal bool Atualizar(float dt, float agora, out bool expirou)
        {
            expirou = false;
            if (!Ativo) return false;
            if (!CostaContratosEmergentesRegras.Finito(dt) || dt <= 0f) return true;
            Restante -= dt;
            if (Restante <= 0f)
            {
                Restante = 0f;
                Ativo = false;
                ComboAtual = 0;
                CooldownAte = CostaContratosEmergentesRegras.Sanitizar(agora) + CooldownSegundos;
                expirou = true;
                return false;
            }
            return true;
        }

        internal static int CalcularPremio(int recompensaBase, float integridade01, int sequenciaAtual,
            out bool impecavel, out int bonusImpecavel, out int bonusCombo)
        {
            int baseVal = Math.Max(0, recompensaBase);
            float intSegura = CostaContratosEmergentesRegras.Finito(integridade01)
                ? Math.Clamp(integridade01, 0f, 1f)
                : 0f;
            impecavel = intSegura >= LimiarImpecavel;
            int valorIntegridade;
            if (impecavel)
            {
                valorIntegridade = baseVal;
                bonusImpecavel = (int)MathF.Round(baseVal * BonusImpecavelFracao);
            }
            else
            {
                float fator = PisoIntegridade + (1f - PisoIntegridade) * (intSegura / LimiarImpecavel);
                valorIntegridade = (int)MathF.Round(baseVal * Math.Clamp(fator, PisoIntegridade, 1f));
                bonusImpecavel = 0;
            }
            int comboClamped = Math.Clamp(sequenciaAtual, 0, MaxComboBonus);
            bonusCombo = (int)MathF.Round(baseVal * (comboClamped * BonusPorCombo));
            return valorIntegridade + bonusImpecavel + bonusCombo;
        }

        internal bool ConcluirEntrega(float integridade01, float agora, out int premioTotal,
            out bool impecavel, out int bonusImpecavel, out int bonusCombo)
        {
            premioTotal = 0;
            impecavel = false;
            bonusImpecavel = 0;
            bonusCombo = 0;
            if (!Ativo) return false;
            float intFinal = CostaContratosEmergentesRegras.Finito(integridade01)
                ? Math.Clamp(integridade01, 0f, 1f)
                : Integridade;
            premioTotal = CalcularPremio(Ficha.RecompensaBase, intFinal, ComboAtual,
                out impecavel, out bonusImpecavel, out bonusCombo);
            Integridade = intFinal;
            ComboAtual++;
            Ativo = false;
            Restante = 0f;
            CooldownAte = CostaContratosEmergentesRegras.Sanitizar(agora) + CooldownSegundos;
            return true;
        }

        internal void Falhar(float agora)
        {
            if (!Ativo) return;
            Ativo = false;
            Restante = 0f;
            ComboAtual = 0;
            CooldownAte = CostaContratosEmergentesRegras.Sanitizar(agora) + CooldownSegundos;
        }

        internal void Reset() => this = default;
    }

    internal struct CostaEncontrosRua2Core
    {
        internal const float PrimeiroSpawnSegundos = 35f;
        internal const float CooldownSegundos = 80f;
        internal const float DuracaoSegundos = 75f;

        internal int Sequencia { get; private set; }
        internal TipoEncontroRua2 Tipo { get; private set; }
        internal float X { get; private set; }
        internal float Z { get; private set; }
        internal float Restante { get; private set; }
        internal float ProximoSpawnEm { get; private set; }
        internal bool Ativo => Tipo != TipoEncontroRua2.Nenhum;

        internal void Inicializar(float agora)
        {
            ProximoSpawnEm = CostaContratosEmergentesRegras.Sanitizar(agora) + PrimeiroSpawnSegundos;
        }

        internal bool Tick(float agora, float dt, float playerX, float playerZ, bool permitido, out bool surgiuNovo)
        {
            surgiuNovo = false;
            if (!CostaContratosEmergentesRegras.Finito(agora) || !CostaContratosEmergentesRegras.Finito(dt))
                return Ativo;

            if (Ativo)
            {
                if (!permitido)
                {
                    EncerrarSemPremio(agora);
                    return false;
                }
                Restante -= Math.Max(0f, dt);
                if (Restante <= 0f)
                {
                    EncerrarSemPremio(agora);
                    return false;
                }
                return true;
            }

            if (!permitido) return false;
            if (ProximoSpawnEm <= 0f) ProximoSpawnEm = agora + PrimeiroSpawnSegundos;
            if (agora < ProximoSpawnEm) return false;

            int roll = Math.Abs((int)MathF.Round(agora * 13f + CostaContratosEmergentesRegras.Sanitizar(playerX) +
                CostaContratosEmergentesRegras.Sanitizar(playerZ))) % 4;
            ForcarSpawn((TipoEncontroRua2)(roll + 1),
                CostaContratosEmergentesRegras.Sanitizar(playerX) + (roll % 2 == 0 ? 28f : -28f),
                CostaContratosEmergentesRegras.Sanitizar(playerZ) + 32f,
                agora);
            surgiuNovo = true;
            return true;
        }

        internal void ForcarSpawn(TipoEncontroRua2 tipo, float x, float z, float agora)
        {
            Sequencia++;
            Tipo = tipo;
            X = CostaContratosEmergentesRegras.Sanitizar(x);
            Z = CostaContratosEmergentesRegras.Sanitizar(z);
            Restante = DuracaoSegundos;
            ProximoSpawnEm = CostaContratosEmergentesRegras.Sanitizar(agora) + CooldownSegundos;
        }

        internal bool Resolver(EscolhaEncontroRua2 escolha, float agora,
            out int premio, out int deltaRespeito, out int deltaFama, out int estrelas)
        {
            premio = 0;
            deltaRespeito = 0;
            deltaFama = 0;
            estrelas = 0;
            if (!Ativo || escolha == EscolhaEncontroRua2.Nenhuma) return false;

            bool ajudar = escolha == EscolhaEncontroRua2.Ajudar;
            switch (Tipo)
            {
                case TipoEncontroRua2.AssaltoEmLoja:
                    premio = ajudar ? 750 : 1350;
                    break;
                case TipoEncontroRua2.RachaIlegal:
                    premio = ajudar ? 1100 : 1800;
                    break;
                case TipoEncontroRua2.BrigaFaccoes:
                    premio = ajudar ? 850 : 1450;
                    break;
                default: // MotoristaParado
                    premio = ajudar ? 650 : 1150;
                    break;
            }
            deltaRespeito = ajudar ? 2 : 1;
            deltaFama = ajudar ? 4 : 10;
            estrelas = ajudar ? 0 : 1;

            Tipo = TipoEncontroRua2.Nenhum;
            Restante = 0f;
            ProximoSpawnEm = CostaContratosEmergentesRegras.Sanitizar(agora) + CooldownSegundos;
            return true;
        }

        internal void EncerrarSemPremio(float agora)
        {
            Tipo = TipoEncontroRua2.Nenhum;
            Restante = 0f;
            ProximoSpawnEm = CostaContratosEmergentesRegras.Sanitizar(agora) + CooldownSegundos;
        }

        internal static string Descricao(TipoEncontroRua2 tipo, bool pt) => tipo switch
        {
            TipoEncontroRua2.AssaltoEmLoja => pt
                ? "Encontro de Rua: Assalto em andamento por perto!"
                : "Street Event: Store mugging nearby!",
            TipoEncontroRua2.RachaIlegal => pt
                ? "Encontro de Rua: Racha ilegal acontecendo!"
                : "Street Event: Illegal street race spotted!",
            TipoEncontroRua2.BrigaFaccoes => pt
                ? "Encontro de Rua: Confronto de facções por perto!"
                : "Street Event: Rival gang clash nearby!",
            TipoEncontroRua2.MotoristaParado => pt
                ? "Encontro de Rua: Motorista parado pedindo ajuda!"
                : "Street Event: Stranded driver asking for help!",
            _ => ""
        };

        internal static string RotuloAjudar(TipoEncontroRua2 tipo, bool pt) => tipo switch
        {
            TipoEncontroRua2.AssaltoEmLoja => pt ? "Defender vítima" : "Defend victim",
            TipoEncontroRua2.RachaIlegal => pt ? "Sinalizar polícia" : "Report race",
            TipoEncontroRua2.BrigaFaccoes => pt ? "Separar / Apoiar" : "Break it up",
            TipoEncontroRua2.MotoristaParado => pt ? "Ajudar motorista" : "Help driver",
            _ => ""
        };

        internal static string RotuloConfrontar(TipoEncontroRua2 tipo, bool pt) => tipo switch
        {
            TipoEncontroRua2.AssaltoEmLoja => pt ? "Ficar com o saque" : "Take the loot",
            TipoEncontroRua2.RachaIlegal => pt ? "Apostar / Disputar" : "Crash the race",
            TipoEncontroRua2.BrigaFaccoes => pt ? "Atacar / Saquear" : "Ambush & loot",
            TipoEncontroRua2.MotoristaParado => pt ? "Levar a carga" : "Steal the cargo",
            _ => ""
        };

        internal void Reset() => this = default;
    }

    internal struct CostaContratosHudCache
    {
        private int tipo;
        private int alvoId;
        private int estado;
        private int intPercent;
        private int combo;
        private bool pt;
        private string texto;

        internal string ObterTexto(TipoContratoEmergente tipoContrato, int idAlvo,
            EstadoFugitivo estadoFugitivo, float integridade01, int comboExportacao, bool portugues)
        {
            int t = (int)tipoContrato;
            int e = (int)estadoFugitivo;
            int pct = CostaContratosEmergentesRegras.Finito(integridade01)
                ? (int)MathF.Round(Math.Clamp(integridade01, 0f, 1f) * 100f)
                : 0;
            if (texto != null && tipo == t && alvoId == idAlvo && estado == e &&
                intPercent == pct && combo == comboExportacao && pt == portugues)
                return texto;

            tipo = t;
            alvoId = idAlvo;
            estado = e;
            intPercent = pct;
            combo = comboExportacao;
            pt = portugues;

            if (tipoContrato == TipoContratoEmergente.CacaRecompensas)
            {
                FichaFugitivo f = CostaCacaRecompensasCore.Catalogo[Math.Clamp(idAlvo, 0, CostaCacaRecompensasCore.Catalogo.Length - 1)];
                string vivoTag = estadoFugitivo == EstadoFugitivo.Rendido
                    ? (pt ? "Rendido · Capture!" : "Surrendered · Capture!")
                    : (pt ? "Vivo +20% · Neutralizar 60%" : "Alive +20% · Neutralize 60%");
                texto = (pt ? "RECOMPENSA · " : "BOUNTY · ") + f.Nome(pt) + " (" + vivoTag + ")";
            }
            else if (tipoContrato == TipoContratoEmergente.ExportacaoPortuaria)
            {
                FichaExportacao f = CostaExportacaoPortuariaCore.Catalogo[Math.Clamp(idAlvo, 0, CostaExportacaoPortuariaCore.Catalogo.Length - 1)];
                string selo = pct >= 90 ? (pt ? " · IMPECÁVEL" : " · PRISTINE") : "";
                string comboTxt = comboExportacao > 0 ? $" · x{comboExportacao + 1}" : "";
                texto = (pt ? "EXPORTAÇÃO · " : "EXPORT · ") + f.Nome(pt) + $" · {pct}%" + selo + comboTxt;
            }
            else
            {
                texto = "";
            }
            return texto;
        }
    }
}
