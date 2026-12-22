using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Vida Selvagem Costeira (estilo Leonida / GTA 6):
    // jacarés nas margens da Ilha das Garças e bandos leves de aves na orla,
    // respeitando o orçamento de hardware (máximo 2 jacarés e 4 aves).
    internal sealed class CostaWildlife
    {
        private const int GatorCount = 2;
        private const int BirdCount = 4;

        private readonly Transform[] gators = new Transform[GatorCount];
        private readonly Transform[] birds = new Transform[BirdCount];
        private readonly Vector3[] gatorHomes =
        {
            CostaArquipelago.Vila + new Vector3(-12f, 0.12f, -10f),
            new(44f, 0.12f, 12f)
        };
        private float nextBiteAt;

        internal CostaWildlife(HarborBlockout art, Transform parent)
        {
            var root = new GameObject("Leonida Wildlife").transform;
            root.SetParent(parent, false);

            for (int i = 0; i < GatorCount; i++)
            {
                var g = new GameObject($"Alligator_{i + 1}").transform;
                g.SetParent(root, false);
                g.position = gatorHomes[i];
                art.Part(g, PrimitiveType.Cube, "Body", Vector3.zero, new(0.65f, 0.26f, 2.2f), new Color(0.18f, 0.30f, 0.16f));
                art.Part(g, PrimitiveType.Cube, "Snout", new(0f, 0.04f, 1.35f), new(0.38f, 0.18f, 0.72f), new Color(0.20f, 0.33f, 0.18f));
                art.Part(g, PrimitiveType.Cube, "Tail", new(0f, -0.02f, -1.45f), new(0.28f, 0.16f, 0.95f), new Color(0.15f, 0.25f, 0.13f));
                gators[i] = g;
            }

            for (int i = 0; i < BirdCount; i++)
            {
                var b = art.Part(root, PrimitiveType.Cube, $"Shorebird_{i + 1}",
                    new Vector3(36f + i * 2.4f, 0.25f, 22f + (i % 2) * 3f),
                    new Vector3(0.32f, 0.18f, 0.42f), new Color(0.95f, 0.94f, 0.90f)).transform;
                birds[i] = b;
            }
        }

        // Consulta apenas perto do ponto de observação. Não atrai nem congela animais.
        // -1 denota perigo: não incentive o jogador a ficar se houver jacaré por perto.
        internal int AvesParaObservar(Vector3 pe)
        {
            foreach (Transform g in gators)
            {
                if (g == null) continue;
                Vector3 d = pe - g.position;
                if (d.x*d.x + d.z*d.z < 13f*13f) return -1;
            }
            int total = 0;
            foreach (Transform b in birds)
            {
                if (b != null && b.position.y <= .36f && (b.position - pe).sqrMagnitude < 13f*13f)
                    total++;
            }
            return total;
        }

        internal int Tick(float dt, float now, Vector3 playerPos, bool onFoot, out string warning,
            bool aproximacaoSilenciosa = false)
        {
            warning = null;
            int damage = 0;

            for (int i = 0; i < GatorCount; i++)
            {
                var g = gators[i];
                if (g == null) continue;
                // Use a posição mundial deste tick, inclusive se o pai mudou.
                Vector3 origem = g.position;
                Vector3 toPlayer = playerPos - origem;
                // Perseguir no plano não autoriza atingir alguém em outra altura.
                float biteDistanceSq = toPlayer.sqrMagnitude;
                toPlayer.y = 0f;
                float dSq = toPlayer.sqrMagnitude;
                if (onFoot && dSq < 11f * 11f)
                {
                    Vector3 dir = toPlayer.normalized;
                    g.SetPositionAndRotation(origem + dir * (3.6f * dt), Quaternion.LookRotation(dir));
                    if (biteDistanceSq < 1.9f * 1.9f && now >= nextBiteAt)
                    {
                        nextBiteAt = now + 1.8f;
                        damage = 18;
                        warning = L("Alligator attack!", "Ataque de jacaré!");
                    }
                }
                else
                {
                    float ang = now * 0.45f + i * 2.1f;
                    Vector3 patrol = gatorHomes[i] + new Vector3(Mathf.Cos(ang) * 3.5f, 0f, Mathf.Sin(ang) * 3.5f);
                    Vector3 dir = patrol - origem;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.05f)
                    {
                        g.SetPositionAndRotation(origem + dir.normalized * (1.1f * dt), Quaternion.LookRotation(dir));
                    }
                }
            }

            for (int i = 0; i < BirdCount; i++)
            {
                var b = birds[i];
                if (b == null) continue;
                Vector3 origem = b.position;
                float dSq = (playerPos - origem).sqrMagnitude;
                float susto = onFoot && aproximacaoSilenciosa ? 2.9f : 8f;
                if (dSq < susto * susto && origem.y < 8f)
                    b.position = origem + new Vector3(0.8f * dt, 4.5f * dt, 1.2f * dt);
                else if (dSq > 26f * 26f && origem.y > 0.3f)
                    b.position = new Vector3(36f + i * 2.4f, 0.25f, 22f + (i % 2) * 3f);
            }
            return damage;
        }
    }
}

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static readonly Vector3 PontoDasAves = new(35.5f,.03f,25f);
        private float proximaObservacaoDeAves;

        private bool PassoSilenciosoParaAves(Vector3 p) =>
            crouching && grounded && !Sliding && rollClock <= 0f && knockbackTimer <= 0f &&
            groundVelocity.sqrMagnitude < 4.6f && (p - PontoDasAves).sqrMagnitude < 18f*18f &&
            arsenal?.Armed == false && !pursuit && wantedLevel == 0 && Lazer22Livre;

        private bool ObservacaoDasAvesAcessivel(Vector3 p) => wildlife != null &&
            (p - PontoDasAves).sqrMagnitude < 1.90f*1.90f && Lazer22Livre && grounded &&
            car == null && !pursuit && wantedLevel == 0 && !Sliding && rollClock <= 0f &&
            arsenal?.Armed == false;

        private string DicaDasAves(Vector3 p, string usar)
        {
            if (!ObservacaoDasAvesAcessivel(p)) return "";
            if (!PassoSilenciosoParaAves(p))
                return L("Birdwatch · Crouch and approach slowly", "Aves da orla · Agache e chegue devagar");
            return textoConducao.Acao(usar,L("Observe shorebirds", "Observar aves da orla"));
        }

        private bool UsarObservacaoDasAves()
        {
            Vector3 p = player.transform.position;
            if (!ObservacaoDasAvesAcessivel(p) || !PassoSilenciosoParaAves(p)) return false;
            if (Time.unscaledTime < proximaObservacaoDeAves) return true;
            proximaObservacaoDeAves = Time.unscaledTime + 1.5f;
            int aves = wildlife.AvesParaObservar(p);
            ShowWorldNotice(aves switch
            {
                < 0 => L("Alligator nearby · Move away", "Jacaré por perto · Afaste-se"),
                0 => L("No birds on the ground. Come back later.", "Nenhuma ave no chão. Volte mais tarde."),
                1 => L("One shorebird resting.", "Uma ave costeira descansando."),
                _ => L($"{aves} shorebirds resting.", $"{aves} aves costeiras descansando.")
            });
            return true;
        }

        private void MontarPlacaDasAves()
        {
            Vector3 p = PontoDasAves + new Vector3(-.95f,.96f,-.43f);
            harbor.Part(transform,PrimitiveType.Cube,"Painel Aves da Orla",p,new(1.05f,.34f,.08f),
                new Color(.10f,.29f,.28f));
            harbor.Part(transform,PrimitiveType.Cube,"Poste Aves da Orla",p + Vector3.down*.48f,new(.095f,.91f,.095f),
                new Color(.24f,.31f,.27f));
            harbor.Sign("AVES DA ORLA",p+Vector3.back*.049f,.080f,new Color(.95f,.90f,.72f));
        }
    }
}
