// Mede escritas no dublê do Transform. Não mede custo de renderização nem FPS.
using UnityEngine;

namespace CostaLivre;

internal partial class Painel
{
    internal readonly record struct Giro(float Angulo)
    {
        public static Giro Euler(float x, float y, float z) => new(z);
        public static Vector3 operator *(Giro q, Vector3 v)
        {
            float r = q.Angulo * MathF.PI / 180f;
            return new(v.x * MathF.Cos(r) - v.y * MathF.Sin(r), v.x * MathF.Sin(r) + v.y * MathF.Cos(r), v.z);
        }
    }
    internal sealed class Peca
    {
        private Giro giro;
        private Vector3 centro;
        internal int Escritas;
        internal Giro localRotation { get => giro; set { giro = value; Escritas++; } }
        internal Vector3 localPosition { get => centro; set { centro = value; Escritas++; } }
    }
    private float Speed, TopSpeed;
    private bool Wrecked;
    private int GlassMask;

    internal static void Validar()
    {
        var p = new Painel { TopSpeed = 44f, inicioDoIndicador = new(-.43f, 1f, .72f), cursoDoIndicador = .21f };
        p.AtualizarPainel(1f); // A versão leve sem painel não toca nos Transforms.
        p.limpador = new();
        p.indicador = new();
        float fase = 0f, marcada = -1f;
        int escritas = 0, passos = 0;
        void Passo(float chuva, float velocidade, float dt)
        {
            p.Speed = velocidade;
            Time.deltaTime = dt;
            float anterior = fase;
            fase = chuva > .06f && (p.GlassMask & 1) == 0 && !p.Wrecked
                ? Mathf.Repeat(fase + dt * (3f + chuva * 6f), 2f * Mathf.PI) : 0f;
            var giro = new Giro(-4f - 51f * (1f - Mathf.Cos(fase)));
            float fracao = Mathf.Clamp01(velocidade / Mathf.Max(1f, p.TopSpeed));
            var posicao = p.inicioDoIndicador + Vector3.right * (p.cursoDoIndicador * fracao);
            if (passos == 0 || anterior != fase) escritas += 2;
            if (marcada != fracao) escritas++;
            marcada = fracao;
            p.AtualizarPainel(chuva);
            passos++;
            if (p.limpador.localRotation != giro || !p.limpador.localPosition.Equals(giro * Vector3.left * .29f)
                || !p.indicador.localPosition.Equals(posicao))
                throw new Exception($"Pose do painel incorreta em {passos}.");
        }

        for (int i = 0; i < 1000; i++) Passo(0f, 0f, .02f);
        foreach (int hz in new[] { 15, 30, 45, 60, 120 })
        {
            for (int i = 0; i < 300; i++)
            {
                p.GlassMask = i is >= 80 and < 150 ? 1 : 2;
                p.Wrecked = i is >= 170 and < 200;
                p.TopSpeed = i < 50 ? 47f : 35f;
                Passo(i < 250 ? .95f : .06f, i < 100 ? 20f : (i % 55), i % 7 == 0 ? 0f : 1f / hz);
            }
        }
        Passo(.06f, 20f, .02f);
        Passo(.06001f, MathF.BitIncrement(20f), .02f);
        Passo(0f, 0f, .02f);
        int total = p.limpador.Escritas + p.indicador.Escritas;
        Console.WriteLine($"Painel: {passos} poses, {total} escritas para {escritas} mudanças.");
        if (total != escritas) throw new Exception("Reenvio de pose parada ao Transform.");
    }
}
