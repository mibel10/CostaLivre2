using CostaLivre;
using UnityEngine;

internal static class Program
{
    private const float Eps = .001f;
    private static int checks;
    private static void Check(bool ok, string message)
    {
        ++checks;
        if (!ok) throw new InvalidOperationException(message);
    }

    private static bool NoChao(float x, float z)
    {
        if (z >= -64f && z <= 168f && x >= -152 && x <= (z >= 22 ? 78 : 25)) return true;
        if (z >= 168 && z <= 786 && MathF.Abs(x - CostaCity.HighwayX) <= 13f) return true;
        return CostaCity.Districts.Any(d => x >= -104 && x <= 50 && z >= d.Area.yMin && z <= d.Area.yMax);
    }

    private static void Main()
    {
        var completa = new CostaCity(leve: false);
        var compacta = new CostaCity(leve: true);
        var semPausas = completa.Executar(exausto: false);
        var pausarSempre = compacta.Executar(exausto: true);
        Check(semPausas.Length == 0 && pausarSempre.Length >= 12, "O fatiamento não respondeu ao orçamento");
        Check(pausarSempre.Zip(pausarSempre.Skip(1)).All(p => p.First <= p.Second) &&
            pausarSempre.All(x => x is >= 0f and <= 1f), "Progresso recua ou excede a faixa");
        int qtd = CostaCity.MarcosRemakeLigacoes.Length;
        Check(qtd == 9, "Sala territorial incorreta");
        Check(completa.Formas.Count(b => b.Nome == "Cobertura do passeio costeiro") == qtd &&
            completa.Formas.Count(b => b.Nome == "Banco do passeio costeiro") == qtd &&
            completa.Formas.Count(b => b.Nome == "Pilar do passeio costeiro") == 2 * qtd &&
            completa.Formas.Count(b => b.Nome == "placa") == qtd, "Refúgio não foi construído por completo");
        Check(completa.Formas.Where(b => b.Solido).SequenceEqual(compacta.Formas.Where(b => b.Solido)),
            "LOD móvel mudou a colisão");
        Check(compacta.Formas.Count < completa.Formas.Count, "Perfil leve não reduziu detalhes físicos/renderizáveis");

        // Maior intervalo vazio dentro de cada ponte, incluindo suas extremidades.
        foreach (var (inicio, fim) in new[] { (168f, 200f), (330f, 430f), (560f, 656f) })
        {
            var pontos = CostaCity.MarcosRemakeLigacoes.Select(m => m.Z)
                .Where(z => z > inicio && z < fim).Prepend(inicio).Append(fim).ToArray();
            foreach (var (a,b) in pontos.Zip(pontos.Skip(1)))
                Check(b - a <= 28f, $"Trecho voltou a ficar vazio: {a}–{b} m.");
        }

        foreach (var marco in CostaCity.MarcosRemakeLigacoes)
        {
            Check(NoChao(marco.Ponto.x, marco.Ponto.z), $"Pino sem chão: {marco.Nome}");
            // As palmeiras/postes existentes ficam alternados a cada 14 m.
            float pos = (marco.Z - 176f) / 14f;
            float vizinho = MathF.Abs(pos - MathF.Round(pos)) * 14f;
            Check(vizinho >= 6.9f, $"Sobrepõe vegetação ou postes: {marco.Nome}");
        }
        foreach (int lado in new[] { -1, 1 })
        {
            float x = CostaCity.EixoPasseioRemake(lado);
            // Amostras densas do corredor livre no tabuleiro (passo de 5 cm).
            for (float z = CostaCity.InicioPasseioRemake; z <= CostaCity.FimPasseioRemake; z += .05f)
            {
                Check(NoChao(x - .5f, z) && NoChao(x + .5f, z), $"Rota interrompida em z={z:F2}.");
                bool bate = completa.Formas.Any(b => b.Solido && b.P.y - b.D.y / 2 < 2f &&
                    MathF.Abs(b.P.x - x) < b.D.x / 2 + .53f &&
                    MathF.Abs(b.P.z - z) < b.D.z / 2 + .45f);
                Check(!bate, $"A passagem pedestre ficou obstruída em z={z:F2}.");
            }
            foreach (var distrito in CostaCity.Districts)
                Check(MathF.Abs(x - (CostaCity.HighwayX + lado * 7.45f)) + .30f < 1.325f,
                    "Rota não encontra a travessia já desenhada.");
            foreach (int cidade in Enumerable.Range(0, 4))
            {
                var destino = CostaCity.AcessoPasseioRemake(cidade, lado);
                for (int i = 0; i <= 36; i++)
                    Check(NoChao(x + (destino.x - x) * i / 36f, destino.z), "Ramal de entrada no mar.");
            }
        }
        foreach (var b in completa.Formas.Where(b => b.Nome != "placa"))
        {
            float lateral = MathF.Abs(b.P.x - CostaCity.HighwayX);
            Check(lateral - b.D.x / 2 >= 7.19f - Eps, "Peça invadiu acostamento/faixa da rodovia.");
            // Para refugios dentro dos vazios, considerar também a barreira
            // de 35 cm centrada em x = eixo ±12.83.
            if (b.Solido)
                Check(lateral + b.D.x / 2 < 12.655f && b.D.z <= 5.61f,
                    "Abrigo ultrapassou o guarda-corpo ou saiu do lote.");
            foreach (var xx in new[] { b.P.x - b.D.x / 2, b.P.x + b.D.x / 2 })
                foreach (var zz in new[] { b.P.z - b.D.z / 2, b.P.z + b.D.z / 2 })
                    Check(NoChao(xx, zz), "Peça do passeio fora do tabuleiro.");
        }
        Console.WriteLine($"{checks:N0} verificações; {qtd} abrigos; {completa.Formas.Count} elementos padrão, " +
            $"{compacta.Formas.Count} leves; {pausarSempre.Length} checkpoints monotônicos.");
    }
}

namespace UnityEngine
{
    internal readonly record struct Vector3(float x, float y, float z);
    internal readonly record struct Color(float r, float g, float b);
    internal static class Mathf { internal static float Abs(float f) => MathF.Abs(f); }
}

namespace CostaLivre
{
    internal sealed class CostaWorldBuildSlice
    {
        internal readonly bool Exhausted;
        internal CostaWorldBuildSlice(bool esgotado) => Exhausted = esgotado;
        internal void BeginFrame() { }
    }

    internal sealed partial class CostaCity
    {
        // Bancada registra geometria efetivamente emitida. As âncoras fixas
        // espelham CostaCity.cs e CostaCity.Rodovia.cs; não substitui Unity.
        internal const float HighwayX = -30f, HighwayStart = 168f;
        private const float RecuoCruzamento = 11.5f;
        internal readonly record struct AreaDaCidade(float yMin, float yMax);
        internal readonly record struct Distrito(float Center)
        {
            internal AreaDaCidade Area => new(Center - 65f, Center + 65f);
            internal Color Accent => new(.30f, .70f, .60f);
        }
        internal static readonly Distrito[] Districts = { new(265f), new(495f), new(721f) };
        private static readonly Color Brass = default, Terracotta = default, Glass = default, LinenSign = default;
        private readonly bool RuaLeve;
        private readonly Captura art = new();
        internal CostaCity(bool leve) => RuaLeve = leve;
        internal float[] Executar(bool exausto) => MontarRemakeLigacoes(new(exausto)).ToArray();
        internal List<Forma> Formas => art.Formas;
        internal readonly record struct Forma(string Nome, Vector3 P, Vector3 D, bool Solido);
        private sealed class Captura
        {
            internal readonly List<Forma> Formas = new();
            internal void PisoLiso(float x, float z, float l, float p, Color cor) =>
                Formas.Add(new("piso", new(x, .016f, z), new(l, 0, p), false));
            internal void BatchDecoration(Vector3 pos, Vector3 dim, Color cor, bool fine = false) =>
                Formas.Add(new("lote", pos, dim, false));
            internal void Box(string nome, Vector3 pos, Vector3 dim, Color cor, bool solid = false) =>
                Formas.Add(new(nome, pos, dim, solid));
            internal void Sign(string nome, Vector3 pos, float altura, Color cor, float giro) =>
                Formas.Add(new("placa", pos, default, false));
            internal void NeonTrim(Vector3 pos, Vector3 dim, Color cor) =>
                Formas.Add(new("neon", pos, dim, false));
        }
    }
}
