using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Encontros Aleatórios de Rua 2.0 (estilo GTA 6):
    // evolui os pontos antigos para cenas 3D reais integradas a CostaEncontrosRua2Core,
    // preservando compatibilidade com os chamadores anteriores.
    internal sealed class CostaStreetEncounters
    {
        internal enum Kind { None, StoreMugging, IllegalRace, GangClash, RoadAmbush }

        private CostaEncontrosRua2Core core;
        private CostaNoiteViral noiteViral;
        private bool inicializado;
        private bool aguardandoGravacao;
        private float proximaTentativa;
        private bool remotoAtivo;

        internal Kind ActiveKind => (Kind)(int)core.Tipo;
        internal TipoEncontroRua2 TipoAtual => core.Tipo;
        internal int SequenciaAtual => core.Sequencia;
        internal Vector3 ActivePoint => new(core.X, 0f, core.Z);
        internal Vector3 PontoAtual => ActivePoint;
        internal EventoNoiteViral EventoViralAtivo { get; private set; }
        internal string HashtagViral { get; private set; } = "#CostaLivre";
        internal bool Active => core.Ativo;

        internal string RotuloAjudar => CostaEncontrosRua2Core.RotuloAjudar(core.Tipo, Portuguese);
        internal string RotuloConfrontar => CostaEncontrosRua2Core.RotuloConfrontar(core.Tipo, Portuguese);

        internal void Tick(float now, Vector3 playerPos, out string announcement)
            => Tick(now, Time.deltaTime, playerPos, permitido: true, out announcement);

        internal void Tick(float now, float dt, Vector3 playerPos, bool permitido, out string announcement)
        {
            announcement = null;
            if (remotoAtivo) return;
            if (!inicializado)
            {
                inicializado = true;
                core.Inicializar(now);
            }
            if (core.Tick(now, dt, playerPos.x, playerPos.z, permitido, out bool surgiuNovo) && surgiuNovo)
            {
                int roll = Math.Abs(core.Sequencia) % 4;
                EventoViralAtivo = noiteViral.SortearEvento(now % 24f, roll, out string tagViral);
                HashtagViral = tagViral;
                announcement = CostaEncontrosRua2Core.Descricao(core.Tipo, Portuguese);
            }
        }

        internal void SincronizarRemoto(CostaMundoVivoNet quadro)
        {
            remotoAtivo = true;
            if (quadro == null || quadro.tipoEncontro <= (int)TipoEncontroRua2.Nenhum ||
                quadro.tipoEncontro > (int)TipoEncontroRua2.MotoristaParado)
            {
                if (core.Ativo) core.EncerrarSemPremio(Time.time);
                return;
            }
            if (!core.Ativo || core.Sequencia != quadro.sequenciaEncontro || (int)core.Tipo != quadro.tipoEncontro)
            {
                core.ForcarSpawn((TipoEncontroRua2)quadro.tipoEncontro, quadro.encontroX, quadro.encontroZ, Time.time);
                EventoViralAtivo = noiteViral.SortearEvento(Time.time % 24f, Math.Abs(quadro.sequenciaEncontro) % 4, out string tagViral);
                HashtagViral = tagViral;
            }
        }

        internal void LimparRemoto()
        {
            remotoAtivo = false;
        }

        internal bool ResolverComEscolha(EscolhaEncontroRua2 escolha, Vector3 playerPos, float now,
            Func<int, bool> registrar, out int cashReward, out int deltaRespeito,
            out int viralFameDelta, out int estrelas, out string notice)
        {
            cashReward = 0;
            deltaRespeito = 0;
            viralFameDelta = 0;
            estrelas = 0;
            notice = null;
            if (!Active || escolha == EscolhaEncontroRua2.Nenhuma) return false;
            Vector3 d = playerPos - ActivePoint;
            d.y = 0f;
            if (d.sqrMagnitude > CostaContratosEmergentesRegras.RaioInteracaoEncontro * CostaContratosEmergentesRegras.RaioInteracaoEncontro)
                return false;
            if (now < proximaTentativa) return false;
            proximaTentativa = now + 0.5f;

            var copia = core;
            if (!copia.Resolver(escolha, now, out int premio, out int resp, out int fama, out int est))
                return false;
            if (registrar?.Invoke(premio) != true)
                return false;

            core = copia;
            aguardandoGravacao = false;
            cashReward = premio;
            deltaRespeito = resp;
            viralFameDelta = fama;
            estrelas = est;
            notice = escolha == EscolhaEncontroRua2.Ajudar
                ? L($"Encounter resolved (Helped)! +${cashReward:N0}", $"Encontro resolvido (Ajuda)! +${cashReward:N0}")
                : L($"Encounter cleared (Bold)! +${cashReward:N0}", $"Encontro resolvido (Confronto)! +${cashReward:N0}");
            return true;
        }

        internal bool TryResolve(Vector3 playerPos, float now, Func<int, bool> registrar,
            out int cashReward, out int viralFameDelta, out string notice)
        {
            if (aguardandoGravacao && now < proximaTentativa)
            {
                cashReward = 0;
                viralFameDelta = 0;
                notice = null;
                return false;
            }
            aguardandoGravacao = false;
            return ResolverComEscolha(EscolhaEncontroRua2.Ajudar, playerPos, now, registrar,
                out cashReward, out _, out viralFameDelta, out _, out notice);
        }

        internal static string Description(Kind kind)
            => CostaEncontrosRua2Core.Descricao((TipoEncontroRua2)(int)kind, Portuguese);
    }
}
