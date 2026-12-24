using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Testemunhas com Celular (estilo GTA 6):
    // pedestres próximos a crimes filmam por 3,5s antes de enviar para o OrlaGram e chamar a polícia.
    internal sealed class CostaWitnessPhone
    {
        internal const float RecordDuration = 3.5f;

        private CostaNpcReactions witness;
        private float progress;
        private float cooldownUntil;

        internal bool Active => witness != null && witness.Alive && !witness.IsIntimidated;
        internal float ProgressRatio => Active ? Mathf.Clamp01(progress / RecordDuration) : 0f;
        internal Vector3? WitnessPosition => Active ? witness.transform.position : null;

        internal void OnCrimeCommitted(Vector3 playerPos)
        {
            if (Active || Time.time < cooldownUntil) return;
            var list = CostaNpcReactions.Active;
            float bestSq = 22f * 22f;
            CostaNpcReactions chosen = null;
            for (int i = 0; i < list.Count; i++)
            {
                var npc = list[i];
                if (npc == null || !npc.Alive || npc.ImmuneToIntimidation || npc.IsIntimidated) continue;
                float dSq = (npc.transform.position - playerPos).sqrMagnitude;
                if (dSq < bestSq && dSq > 4f)
                {
                    bestSq = dSq;
                    chosen = npc;
                }
            }
            if (chosen != null)
            {
                witness = chosen;
                progress = 0f;
            }
        }

        internal bool Tick(float dt, Vector3 playerPos, bool intimidating, out string notice)
        {
            notice = null;
            if (!Active)
            {
                witness = null;
                progress = 0f;
                return false;
            }
            float dSq = (witness.transform.position - playerPos).sqrMagnitude;
            if (dSq > 34f * 34f || intimidating && dSq < 12f * 12f)
            {
                witness = null;
                progress = 0f;
                cooldownUntil = Time.time + 10f;
                if (intimidating)
                    notice = L("Witness scared off before uploading!", "Testemunha assustada antes de postar!");
                return false;
            }
            progress += dt;
            if (progress >= RecordDuration)
            {
                witness = null;
                progress = 0f;
                cooldownUntil = Time.time + 22f;
                notice = L("Witness reported your crime to the police!", "Testemunha denunciou você à polícia!");
                return true;
            }
            return false;
        }

        internal bool TentarAcalmar(bool sucesso, out string notice)
        {
            notice = null;
            if (!Active || !sucesso) return false;
            witness = null;
            progress = 0f;
            cooldownUntil = Time.time + 16f;
            notice = L("Witness calmed down and stopped recording.", "Testemunha acalmada — parou de gravar.");
            return true;
        }
    }
}
