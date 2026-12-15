using System.Numerics;
using CostaLivre;
using V = CostaLivre.CostaAvariaVisual;

// Executar na raiz do checkout. Lê CLV1 diretamente, sem importar malhas na Unity.
int n = 0, modelos = 0, paineis = 0, triangulos = 0;
void Check(bool ok, string teste)
{
    if (!ok) throw new InvalidDataException(teste);
    n++;
}
Check(V.Lado(-.51f, 2f) == -1 && V.Lado(.51f, 2f) == 1 &&
    V.Lado(.20f, 2f) == 0 && V.Lado(float.NaN, 2f) == 0, "zona da batida");
foreach (int lado in new[] { -1, 0, 1 })
{
    int anterior = 0;
    float brilho = 1f;
    for (int i = 0; i <= 100; i++)
    {
        float dano = i / 100f;
        int perfil = V.Perfil(dano, lado);
        Check(perfil >= anterior && perfil <= V.Variantes, "perfil progressivo");
        anterior = perfil;
        float nova = V.Emissao(dano, lado, lado * .55f);
        Check(nova <= brilho && nova > 0f, "intensidade da lanterna");
        if (lado != 0)
            Check(V.Emissao(dano, lado, -.55f * lado) == 1f, "farol oposto");
        brilho = nova;
    }
    Check(V.Perfil(0f, lado) == 0 && V.Emissao(0f, lado, .55f) == 1f, "reparação");
}
string pasta = "Assets/HarborPrototype/Resources/Harbor";
foreach (string arquivo in Directory.EnumerateFiles(pasta, "Orla*.bytes"))
{
    using var b = new BinaryReader(File.OpenRead(arquivo));
    if (b.ReadUInt32() != 0x31564C43u) continue;
    modelos++;
    int vistos = 0;
    int total = b.ReadUInt16();
    for (int i = 0; i < total; i++)
    {
        int k = b.ReadByte();
        b.BaseStream.Seek(13, SeekOrigin.Current);
        int nv = b.ReadUInt16(), ni = b.ReadInt32();
        if (k is not (13 or 14))
        {
            b.BaseStream.Seek(nv * 12 + ni * 2, SeekOrigin.Current);
            continue;
        }
        Check(nv <= 96 && ni <= 384, "friso fora do orçamento de geometrias");
        paineis++;
        vistos |= 1 << (k - 13);
        Vector3[] p = new Vector3[nv], q = new Vector3[nv];
        int[] indices = new int[ni];
        for (int j = 0; j < nv; j++)
        {
            p[j] = new Vector3(b.ReadInt16(), b.ReadInt16(), b.ReadInt16()) * .001f;
            b.BaseStream.Seek(6, SeekOrigin.Current);
        }
        for (int j = 0; j < ni; j++) indices[j] = b.ReadUInt16();
        for (int perfil = 0; perfil <= V.Variantes; perfil++)
        {
            int movidos = 0;
            for (int j = 0; j < nv; j++)
            {
                var v = V.Vinco(perfil, k == 13, p[j].X);
                var espelho = V.Vinco(perfil, k != 13, p[j].X);
                Check(v.y == espelho.y && v.z == -espelho.z, "eixo invertido");
                q[j] = p[j] + new Vector3(0f, v.y, v.z);
                Check(Vector3.Distance(q[j], p[j]) < .129f, "vinco fora de escala");
                if (q[j] != p[j]) movidos++;
            }
            Check(perfil == 0 ? movidos == 0 : movidos > 0 && movidos < nv, "deformação localizada");
            for (int j = 0; j < ni; j += 3)
            {
                int a = indices[j], c = indices[j + 1], d = indices[j + 2];
                Vector3 normal = Vector3.Cross(p[c] - p[a], p[d] - p[a]);
                Vector3 agora = Vector3.Cross(q[c] - q[a], q[d] - q[a]);
                Check(Vector3.Dot(normal, agora) > 0f, $"triângulo invertido: {arquivo} {k}/{perfil}");
                triangulos++;
            }
        }
    }
    Check(vistos == 3, "faltou friso");
}
Check(modelos >= 24 && paineis == modelos * 2, "frota incompleta");
Console.WriteLine($"{n} verificações, {modelos} CLV1, {paineis} frisos, {triangulos} triângulos nos perfis. Sem PhysX ou renderização.");
