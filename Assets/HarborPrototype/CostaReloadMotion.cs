using UnityEngine;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    internal sealed class CostaReloadMotion
    {
        private readonly struct Ritmo
        {
            internal readonly Vector3 Giro, Trajeto, GiroDaPeca, Acao;
            internal readonly float Guarda, Saida, Longe, Volta, AcaoInicio, AcaoPico;

            internal Ritmo(Vector3 giro, Vector3 trajeto, Vector3 giroDaPeca, Vector3 acao,
                float guarda, float saida, float longe, float volta, float acaoInicio, float acaoPico)
            {
                Giro = giro;
                Trajeto = trajeto;
                GiroDaPeca = giroDaPeca;
                Acao = acao;
                Guarda = guarda;
                Saida = saida;
                Longe = longe;
                Volta = volta;
                AcaoInicio = acaoInicio;
                AcaoPico = acaoPico;
            }
        }

        private static readonly Ritmo[] ritmos =
        {
            new(new(15, 0, -19), new(-.06f, -.18f, .035f), new(10, 3, -13), new(0, 0, -.055f),
                .18f, .22f, .40f, .62f, .72f, .79f),
            new(new(10, -7, -31), new(-.14f, -.13f, -.07f), new(0, 12, -12), new(0, 0, -.14f),
                .23f, .24f, 0f, .72f, .77f, .83f),
            new(new(25, 4, 16), new(-.12f, -.14f, .08f), new(12, 20, 22), new(-.025f, 0, -.065f),
                .15f, .20f, .35f, .54f, .64f, .73f),
            new(new(16, -9, -36), new(-.16f, -.25f, .08f), new(16, 7, -28), new(0, 0, -.095f),
                .24f, .27f, .44f, .66f, .75f, .82f),
            new(new(9, 9, 22), new(.065f, -.18f, -.13f), new(-19, -17, 12), new(.055f, .028f, -.095f),
                .26f, .31f, .46f, .67f, .72f, .84f)
        };

        private Transform part, action;
        private Vector3 seated, actionRest;
        private Quaternion seatedRotation;
        private bool partWasActive, emPose;
        private int slot = -1;
        private CostaBatidasRecarga batidas;

        internal void Attach(Transform weapon, int index = -1)
        {
            LimparPose();
            part = weapon != null ? weapon.Find("Reload prop") : null;
            action = weapon != null ? weapon.Find("Reload action") : null;
            if (part != null)
            {
                seated = part.localPosition;
                seatedRotation = part.localRotation;
                partWasActive = part.gameObject.activeSelf;
            }
            if (action != null)
                actionRest = action.localPosition;
            slot = index >= 0 && index < ritmos.Length ? index : -1;
            batidas = default;
        }

        internal void Interromper()
        {
            LimparPose();
            batidas = default;
        }

        internal void OcultarPose() => LimparPose();

        internal bool Apply(float progress, HarborCharacter body, Transform mount, CostaEffects effects,
            bool animar = true, bool audivel = true)
        {
            if (slot < 0 || !(progress >= 0f))
            {
                Interromper();
                return false;
            }

            var ritmo = ritmos[slot];
            Cue? cue = batidas.Avancar(progress, slot == 1, ritmo.Saida, ritmo.Volta);
            if (cue.HasValue && audivel)
                effects?.PlayAt(cue.Value, mount.position, slot == 2 ? .37f : .46f);
            if (!animar || part == null || body == null)
            {
                LimparPose();
                return false;
            }

            emPose = true;
            float baixar = Decorrer(progress, 0f, ritmo.Guarda) * (1f - Decorrer(progress, .87f, 1f));
            Vector3 hand = body.ReloadGrip(baixar);
            mount.SetPositionAndRotation(hand, body.Root.rotation * Quaternion.Euler(ritmo.Giro * baixar));
            float acao = Decorrer(progress, ritmo.AcaoInicio, ritmo.AcaoPico) * (1f - Decorrer(progress, ritmo.AcaoPico, .95f));
            if (action != null)
                action.localPosition = actionRest + ritmo.Acao * acao;

            if (slot == 1)
            {
                const float passo = .16f;
                bool alimentando = progress >= ritmo.Saida && progress < ritmo.Volta;
                float fase = Mathf.Repeat(Mathf.Max(0f, progress - ritmo.Saida), passo) / passo;
                float entrada = Decorrer(fase, .12f, .85f);
                part.gameObject.SetActive(alimentando);
                part.SetLocalPositionAndRotation(seated + ritmo.Trajeto * (1f - entrada),
                    seatedRotation * Quaternion.Euler(ritmo.GiroDaPeca * (1f - entrada)));
            }
            else
            {
                float curso = Decorrer(progress, ritmo.Saida - .07f, ritmo.Longe)
                    * (1f - Decorrer(progress, ritmo.Longe, ritmo.Volta));
                part.SetLocalPositionAndRotation(seated + ritmo.Trajeto * curso,
                    seatedRotation * Quaternion.Euler(ritmo.GiroDaPeca * curso));
            }

            Vector3 grip = acao > .1f && action != null ? action.position : part.position;
            body.ReloadSupport(grip - body.Root.right * .032f, baixar);
            return true;
        }

        private void LimparPose()
        {
            if (!emPose)
                return;
            emPose = false;
            if (part != null)
            {
                part.SetLocalPositionAndRotation(seated, seatedRotation);
                part.gameObject.SetActive(partWasActive);
            }
            if (action != null)
                action.localPosition = actionRest;
        }

        private static float Decorrer(float valor, float inicio, float fim) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicio, fim, valor));
    }

    internal struct CostaBatidasRecarga
    {
        private bool ativa;
        private float ultimo;

        internal Cue? Avancar(float progresso, bool repetida, float saida, float volta)
        {
            if (!ativa)
            {
                ativa = true;
                ultimo = progresso;
                return null;
            }
            if (progresso <= ultimo)
                return null;

            float anterior = ultimo;
            ultimo = progresso;
            if (progresso - anterior > .27f)
                return null;

            bool Cruzou(float marco) => anterior < marco && progresso >= marco;
            if (repetida)
                return Cruzou(.37f) || Cruzou(.53f) || Cruzou(.69f) ? Cue.ReloadIn : null;
            if (Cruzou(volta))
                return Cue.ReloadIn;
            return Cruzou(saida) ? Cue.ReloadOut : null;
        }
    }
}
