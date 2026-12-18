// Records the calls from the real production generator without loading the Unity Player.
// These checks validate its authored planar clearances, not PhysX, URP, or NavMesh.
using CostaLivre;
using UnityEngine;

foreach (bool lean in new[] { true, false })
{
    for (int i = 0; i < 3; i++)
    {
        float center = new[] { 721f, 615f, 788f }[i];
        var local = new CostaCity(center, lean);
        var progress = local.Build();
        bool Below(float x, float y) => x < y + 1e-4f;
        void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException($"Vice center={center} lean={lean}: {reason}");
        }

        Check(progress.Length >= 5 && progress[^1] == 1f && progress.SequenceEqual(progress.Order()),
            "fatia cooperativa progride até concluir");
        Check(local.Boxes.All(b => b.Size.x > 0 && b.Size.y > 0 && b.Size.z > 0), "dimensões físicas positivas");
        Check(local.Structures.All(b => b.Left >= -16f && b.Right <= 49f &&
            b.Front >= center + 45.75f && b.Back <= center + 63f), "objetos ficam na zona reservada");
        Check(local.Structures.All(b => Below(b.Top, 7.9f)), "limite vertical de todas as construções");
        Check(local.Lights == 1 && local.Emitters == 2, "um poste orçado e apenas duas sancas emissivas");
        Check(local.Palms == 2 && local.Restingas == 4, "vegetação, mesma silhueta e colisão em perfil móvel");
        Check(local.Water == 1 && local.Floors == 7 && local.Footprints.Count == 2, "piscina, passeios, deck e mapa");
        Check(local.Boxes.Count(b => b.Name.Contains("Mureta do espelho")) == 4, "perímetro físico do espelho");
        Check(local.Boxes.Count(b => b.Name.Contains("Cobertura da galeria") && b.Solid) == 2, "telhados sólidos");
        Check(local.Solids.Count <= 22 && local.Decor <= (lean ? 50 : 56), "orçamento de geometria");

        // Luas de acesso: cada segmento é amostrado na planta a cada 0,1 m
        // com raio maior que o CharacterController. Superfícies de teto
        // suficientemente altas não bloqueiam o volume do pedestre.
        const float clearance = .61f;
        int probes = 0;
        void Route(params (float x, float z)[] pts)
        {
            for (int j = 1; j < pts.Length; j++)
            {
                var a = pts[j - 1]; var b = pts[j];
                int n = (int)MathF.Ceiling(MathF.Max(MathF.Abs(b.x - a.x), MathF.Abs(b.z - a.z)) * 10f);
                for (int t = 0; t <= n; t++)
                {
                    float s = n == 0 ? 0f : t / (float)n;
                    var p = (x: a.x + (b.x - a.x) * s, z: center + a.z + (b.z - a.z) * s);
                    Check(local.Solids.All(box => box.Bottom >= 2.18f || box.Top <= .13f ||
                        p.x < box.Left - clearance || p.x > box.Right + clearance ||
                        p.z < box.Front - clearance || p.z > box.Back + clearance), $"rota bloqueada @ {p}");
                    probes++;
                }
            }
        }

        Route((19.85f, 43.3f), (19.85f, 49.7f), (19.85f, 53.85f), (42.55f, 53.85f));
        Route((19.85f, 49.7f), (-1.76f, 49.7f), (-1.76f, 60.85f),
            (19.85f, 60.85f), (19.85f, 49.7f));
        Route((-7.35f, 50.1f), (-7.35f, 56.4f), (-9.75f, 57.1f));
        Route((26.1f, 50.1f), (26.1f, 56.4f), (28.8f, 57.1f));

        // Probe the four edges, including joins: an unguarded seam cannot
        // present a gap in the 18.4 × 7.3 m pool edge.
        for (int k = 0; k <= 184; k++)
        {
            float x = 8.6f - 9.2f + k * .1f;
            for (int side = -1; side <= 1; side += 2)
                Check(local.Solids.Any(b => b.Contains(x, center + 56f + side * 3.45f)), $"borda longa {k}/{side}");
        }
        for (int k = 0; k <= 73; k++)
        {
            float z = center + 56f - 3.65f + k * .1f;
            for (int side = -1; side <= 1; side += 2)
                Check(local.Solids.Any(b => b.Contains(8.6f + side * 9f, z)), $"borda curta {k}/{side}");
        }

        Console.WriteLine($"Centro={center}, leve={lean}: {probes} amostras de travessia; " +
            $"{local.Solids.Count} caixas físicas, {local.Decor} peças no lote, 518 provas da borda.");
    }
}
