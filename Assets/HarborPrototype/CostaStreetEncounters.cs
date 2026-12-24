using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Encontros Aleatórios de Rua (estilo GTA 6):
    // assalto em andamento, racha ilegal, briga de facções ou emboscada de beira de estrada.
    internal sealed class CostaStreetEncounters
    {
        internal enum Kind { None, StoreMugging, IllegalRace, GangClash, RoadAmbush }

        internal Kind ActiveKind { get; private set; }
        internal Vector3 ActivePoint { get; private set; }
        internal EventoNoiteViral EventoViralAtivo { get; private set; }
        internal string HashtagViral { get; private set; } = "#CostaLivre";
        private CostaNoiteViral noiteViral;
        private float nextSpawnAt = 35f;
        private float expiresAt;
        private bool aguardandoGravacao;
        private float proximaTentativa;

        internal bool Active => ActiveKind != Kind.None;

        internal void Tick(float now, Vector3 playerPos, out string announcement)
        {
            announcement = null;
            if (Active)
            {
                if (!aguardandoGravacao && now >= expiresAt)
                    ActiveKind = Kind.None;
                return;
            }
            if (now < nextSpawnAt) return;
            nextSpawnAt = now + 90f;

            int roll = Mathf.Abs(Mathf.RoundToInt(now * 13f + playerPos.x + playerPos.z)) % 4;
            ActiveKind = (Kind)(roll + 1);
            ActivePoint = playerPos + new Vector3(roll % 2 == 0 ? 28f : -28f, 0f, 32f);
            expiresAt = now + 75f;
            EventoViralAtivo = noiteViral.SortearEvento(now % 24f, roll, out string tagViral);
            HashtagViral = tagViral;
            announcement = Description(ActiveKind);
        }

        internal bool TryResolve(Vector3 playerPos, float now, Func<int, bool> registrar,
            out int cashReward, out int viralFameDelta, out string notice)
        {
            cashReward = 0;
            viralFameDelta = 0;
            notice = null;
            if (!Active) return false;
            if (!aguardandoGravacao)
            {
                Vector3 d = playerPos - ActivePoint;
                d.y = 0f;
                if (d.sqrMagnitude > 5.5f * 5.5f) return false;
                aguardandoGravacao = true;
                proximaTentativa = now;
            }
            if (now < proximaTentativa) return false;
            proximaTentativa = now + .5f;

            cashReward = ActiveKind switch
            {
                Kind.StoreMugging => 650,
                Kind.IllegalRace => 1200,
                Kind.GangClash => 850,
                _ => 750
            };
            if (registrar?.Invoke(cashReward) != true)
            {
                cashReward = 0;
                return false;
            }
            aguardandoGravacao = false;
            viralFameDelta = 8;
            notice = L($"Street encounter cleared! +${cashReward:N0}", $"Encontro resolvido! +${cashReward:N0}");
            ActiveKind = Kind.None;
            return true;
        }

        internal static string Description(Kind kind) => kind switch
        {
            Kind.StoreMugging => L("Street Event: Mugging nearby!", "Evento de Rua: Assalto acontecendo perto!"),
            Kind.IllegalRace => L("Street Event: Illegal street race spotted!", "Evento de Rua: Racha clandestino próximo!"),
            Kind.GangClash => L("Street Event: Rival gang clash nearby!", "Evento de Rua: Briga de facções por perto!"),
            Kind.RoadAmbush => L("Street Event: Stranded driver asking for help!", "Evento de Rua: Motorista parado pedindo ajuda!"),
            _ => ""
        };
    }
}
