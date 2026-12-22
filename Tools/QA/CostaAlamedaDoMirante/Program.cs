using System;
using A = CostaLivre.CostaAlamedaDoMirante;

int checks = 0;
void Check(bool ok) { checks++; if (!ok) throw new Exception($"check {checks}"); }

(float x, float z) de = (A.EntradaX, A.EntradaZ);
for (int i = 0; i <= A.Total; ++i)
{
    var para = A.Marco(i);
    Check(para.z > de.z);
    float dx = para.x-de.x, dz = para.z-de.z;
    Check(dx*dx+dz*dz >= 2f && dx*dx+dz*dz < 25f);
    // Sample full walkable band around each centerline segment.
    for (int t = 0; t < 100; ++t)
    {
        float x = de.x + dx * t/100f, z = de.z + dz * t/100f;
        for (int off = -3; off <= 3; ++off)
        {
            float edge = x + off*.2f;
            Check(edge > 29f && edge < 65f && z > 91.5f && z < 144.5f);
            Check(A.NoPasseio(edge,.046f,z));
            Check((edge-42f)*(edge-42f)+(z-101f)*(z-101f) > 4f*4f);
            Check(z < 119f);
        }
    }
    de = para;
}
Check(A.PertoDaEntrada(A.EntradaX, .046f, A.EntradaZ));
Check(!A.PertoDaEntrada(A.EntradaX, 1.25f, A.EntradaZ));
Check(A.Chegou(A.ChegadaX, .046f, A.ChegadaZ));
Check(!A.Chegou(A.EntradaX, .046f, A.EntradaZ));
Check(!A.NoPasseio(float.NaN, .046f, 99f));
Check(!A.NoPasseio(A.ChegadaX, .046f, 122f));
Check(!A.NoPasseio(A.ChegadaX, 3f, A.ChegadaZ));
for (int tenth = 0; tenth <= 1000; ++tenth)
    Check(A.Acesa(100f+tenth/10f, 100f+A.Duracao) == (tenth < 550));
Check(!A.Acesa(float.NaN, 155f) && !A.Acesa(100f, float.PositiveInfinity));
Console.WriteLine($"{checks} targeted path assertions passed.");
