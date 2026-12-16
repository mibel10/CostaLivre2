using UnityEngine;
using CostaLivre;
using static CostaLivre.HarborCharacter;

namespace CostaLivre
{
    internal sealed class CostaVehicle { internal bool IsBike; }
    internal partial class CostaVehicleMotion
    {
        internal readonly struct BancoVisual
        {
            internal readonly Vector3 Centro => default;
            internal readonly Quaternion Rumo => default;
        }
    }

    // Captura apenas o que seria enviado ao mixer. A fase e a escolha real
    // entre Animate e Marchar são extraídas do início de CruzarPorta.
    internal partial class HarborCharacter
    {
        internal enum Motion { Idle, Walk, Run }
        internal Motion activeMotion;
        internal float Fase;
        internal bool AmostraDaPorta;
        internal int Amostras;
        private Vector2 travelBlend;
        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        private void Animate(Motion motion, float progress = -1f)
        {
            activeMotion = motion;
            Fase = progress;
            Amostras++;
        }
        private void Marchar(Motion motion, float ritmo, float ciclo, bool snap)
        {
            activeMotion = motion;
            Fase = ciclo;
            Amostras++;
        }
    }
}

internal static class Programa
{
    private static void Exigir(bool ok, string caso)
    {
        if (!ok) throw new Exception(caso);
    }

    internal static void Main()
    {
        int amostras = 0, paradas = 0;
        float maximo = 0f;
        foreach (int hz in new[] { 15, 30, 45, 60, 90, 120 })
        foreach (float percurso in new[] { 0f, .07f, .08f, .60f, 1.449f, 1.45f, 2.15f, 3.40f })
        foreach (bool moto in new[] { false, true })
        foreach (bool aberta in new[] { false, true })
        foreach (bool entrar in new[] { false, true })
        {
            var ator = new HarborCharacter { activeMotion = Motion.Run };
            var carro = new CostaVehicle { IsBike = moto };
            float duracao = CostaVehicleMotion.EnterTime;
            // Inclui os pontos exatos das emendas e amostras intermediárias
            // de diferentes FPS. A fase de raiz é calculada pelo código da porta.
            var pontos = new SortedSet<float> { 0f, .28999f, .29f, .30f, .34f, .34999f, .35f, .4f, .52f, .82f, .94f };
            for (int f = 1; f / (float)hz < .95f * duracao; f++) pontos.Add(f / (hz * duracao));
            float trecho = entrar && !aberta ? percurso : 0f;
            foreach (float p in pontos)
            {
                var pose = entrar ? CostaCoreografiaVeicular.Entrar(p, moto, aberta)
                    : CostaCoreografiaVeicular.Sair(p, moto);
                ator.AmostraDaPorta = false;
                ator.Amostras = 0;
                ator.CruzarPorta(entrar, p, 1, 0, carro, pose, default, default, default, trecho);
                float raiz = Aproximar(entrar, aberta, p);
                bool andando = trecho >= .08f && raiz < 1f;
                bool corre = trecho >= 1.45f;
                Exigir(ator.Amostras == 1, "quantidade de amostras do corpo mudou");
                Exigir(ator.AmostraDaPorta == (!entrar || p >= .29f), "porta perdeu o início da coreografia");
                if (andando && ator.activeMotion == Motion.Idle)
                {
                    paradas++;
                    maximo = Math.Max(maximo, (1f - raiz) * trecho);
                }
                else
                {
                    Exigir(ator.activeMotion == (andando ? corre ? Motion.Run : Motion.Walk : Motion.Idle),
                        "clipe incompatível com a aproximação");
                    if (andando)
                    {
                        float metros = CostaPassada.MetrosPorCiclo(trecho / (.35f * CostaVehicleMotion.EnterTime), corre, false);
                        float fase = Mathf.Repeat(trecho * raiz / metros, 1f);
                        Exigir(Math.Abs(fase - ator.Fase) < .00001f, "o clipe não acompanhou a distância da raiz");
                    }
                }
                amostras++;
            }
        }
        Console.WriteLine($"Embarque: {amostras} amostras; {paradas} em repouso com aproximação em curso; " +
            $"deslocamento restante máximo {maximo * 100f:F2} cm.");
        Exigir(paradas == 0, "a passada acabou antes de alcançar o ponto validado da porta");
    }
}
