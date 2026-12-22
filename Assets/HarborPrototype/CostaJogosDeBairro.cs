using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaJogosDeBairro
    {
        internal enum Jogo { Sinuca, Domino, Fliperama }
        internal enum Estado { Espera, Jogando, Resultado }

        [Serializable]
        internal sealed class Vista
        {
            public Jogo jogo;
            public Estado estado;
            public int id, lado, vez, vencedor, a, b, esquerda, direita, monte, rival, alvo, alvoId, votos;
            public float tempo;
            public bool bolando, votou;
            public int fora;
            public Vector2[] bolas;
            public int[] mao;
            public int ultimaPeca = -1;
            public string adversario;
        }

        private const float Raio = .052f;
        private readonly System.Random sorte = new();
        private readonly Vector2[] bolas = new Vector2[7], velocidades = new Vector2[7];
        private readonly List<int>[] maos = { new(), new() };
        private readonly List<int> monte = new();
        private readonly int[] placar = new int[2], toques = new int[2];
        private readonly bool[] votos = new bool[2];
        private float acumulado, trocaAlvo;
        private int fora, vez, esquerda = -1, direita = -1, passes, alvo, alvoId, pontosDaTacada, ultimaPeca = -1;
        private bool bolando;
        internal readonly int Id;
        internal readonly Jogo Tipo;
        internal Estado Fase { get; private set; }
        internal float Ate { get; private set; }
        internal int Vencedor { get; private set; } = -1;

        internal readonly bool MesaLivre;
        internal int TacadasLivres { get; private set; }

        internal CostaJogosDeBairro(int id, Jogo tipo, float agora)
            : this(id, tipo, agora, false) { }

        private CostaJogosDeBairro(int id, Jogo tipo, float agora, bool mesaLivre)
        {
            Id = id; Tipo = tipo; Ate = agora + 35f;
            MesaLivre = mesaLivre;
        }

        internal static CostaJogosDeBairro CriarMesaLivre(int id, float agora) =>
            new CostaJogosDeBairro(id, Jogo.Sinuca, agora, true);

        internal static string Nome(Jogo jogo) => jogo switch
        {
            Jogo.Sinuca => L("Pool", "Sinuca"),
            Jogo.Domino => L("Dominoes", "Dominó"),
            _ => L("Arcade", "Fliperama")
        };

        internal void Iniciar(float agora)
        {
            Fase = Estado.Jogando;
            Ate = MesaLivre ? float.PositiveInfinity : agora + (Tipo == Jogo.Fliperama ? 30f : 150f);
            if (Tipo == Jogo.Sinuca)
            {
                bolas[0] = new(-.60f, 0);
                int bola = 1;
                for (int fila = 0; fila < 3; fila++)
                    for (int i = 0; i <= fila; i++)
                        bolas[bola++] = new Vector2(.24f + fila * .108f, (i - fila * .5f) * .11f);
            }
            else if (Tipo == Jogo.Domino)
            {
                for (int a = 0; a <= 6; a++)
                    for (int b = a; b <= 6; b++)
                        monte.Add(a * 7 + b);
                for (int lado = 0; lado < 2; lado++)
                    for (int i = 0; i < 7; i++)
                        Comprar(lado);
            }
            else
                RotacionarAlvo(agora);
        }

        internal void Jogar(int lado, int valor, int extra, float agora)
        {
            if (Fase != Estado.Jogando || lado is < 0 or > 1 || agora >= Ate)
                return;
            if (Tipo == Jogo.Fliperama)
            {
                if (extra == alvoId && valor is >= 0 and < 9 && toques[lado] != alvoId)
                {
                    toques[lado] = alvoId;
                    if (valor == alvo)
                        placar[lado]++;
                }
                return;
            }
            if (vez != lado)
                return;
            if (Tipo == Jogo.Sinuca && !bolando && valor is >= 0 and < 72 && extra is >= 1 and <= 4)
            {
                float angulo = valor * Mathf.PI / 36f;
                velocidades[0] = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * (.95f + extra * .51f);
                pontosDaTacada = 0;
                if (MesaLivre && TacadasLivres < int.MaxValue) TacadasLivres++;
                bolando = true;
            }
            else if (Tipo == Jogo.Domino)
                JogarDomino(lado, valor, extra, agora);
        }

        private bool Encaixa(int peca) => esquerda < 0 || peca / 7 == esquerda || peca % 7 == esquerda ||
            peca / 7 == direita || peca % 7 == direita;

        private void JogarDomino(int lado, int peca, int ponta, float agora)
        {
            var mao = maos[lado];
            if (peca == -1)
            {
                if (mao.Exists(Encaixa))
                    return;
                if (monte.Count > 0)
                    Comprar(lado);
                else if (++passes >= 2)
                    Encerrar(agora, Comparar(Pintas(maos[1]), Pintas(maos[0])));
                else
                    vez ^= 1;
                return;
            }
            if (ponta is < 0 or > 1 || !mao.Contains(peca))
                return;
            int a = peca / 7, b = peca % 7;
            if (esquerda < 0)
                (esquerda, direita) = (a, b);
            else if (ponta == 0 && (a == esquerda || b == esquerda))
                esquerda = a == esquerda ? b : a;
            else if (ponta == 1 && (a == direita || b == direita))
                direita = a == direita ? b : a;
            else return;
            mao.Remove(peca);
            ultimaPeca = peca;
            passes = 0;
            if (mao.Count == 0) Encerrar(agora, lado);
            else vez ^= 1;
        }

        private static int Pintas(List<int> mao)
        {
            int total = 0;
            foreach (int peca in mao)
                total += peca / 7 + peca % 7;
            return total;
        }

        private void Comprar(int lado)
        {
            int i = sorte.Next(monte.Count);
            maos[lado].Add(monte[i]);
            monte.RemoveAt(i);
        }

        private void RotacionarAlvo(float agora)
        {
            alvo = sorte.Next(9);
            alvoId++;
            trocaAlvo = agora + .85f;
        }

        internal void Tick(float agora, float delta)
        {
            if (Fase != Estado.Jogando)
                return;
            if (agora >= Ate)
            {
                Encerrar(agora, Tipo == Jogo.Domino ? Comparar(Pintas(maos[1]), Pintas(maos[0])) : Comparar(placar[0], placar[1]));
                return;
            }
            if (Tipo == Jogo.Fliperama && agora >= trocaAlvo)
                RotacionarAlvo(agora);
            if (!bolando)
                return;
            acumulado += Mathf.Min(.1f, delta);
            while (acumulado >= .0125f && bolando)
            {
                acumulado -= .0125f;
                SimularTacada(agora);
            }
        }

        private void SimularTacada(float agora)
        {
            for (int i = 0; i < bolas.Length; i++)
            {
                if ((fora & (1 << i)) != 0) continue;
                Vector2 p = bolas[i] + velocidades[i] * .0125f;
                Vector2 v = velocidades[i] * .982f;
                if (Mathf.Abs(p.y) >= .445f && (Mathf.Abs(p.x) >= .902f || Mathf.Abs(p.x) <= .098f))
                {
                    fora |= 1 << i;
                    velocidades[i] = Vector2.zero;
                    if (i != 0) { placar[vez]++; pontosDaTacada++; }
                    continue;
                }
                if (Mathf.Abs(p.x) >= .95f) { p.x = Mathf.Clamp(p.x, -.95f, .95f); v.x *= -.82f; }
                if (Mathf.Abs(p.y) >= .45f) { p.y = Mathf.Clamp(p.y, -.45f, .45f); v.y *= -.82f; }
                bolas[i] = p;
                velocidades[i] = v.sqrMagnitude < .0036f ? Vector2.zero : v;
            }
            for (int i = 0; i < bolas.Length; i++)
                for (int j = i + 1; j < bolas.Length; j++)
                {
                    if ((fora & ((1 << i) | (1 << j))) != 0) continue;
                    Vector2 passo = bolas[j] - bolas[i];
                    float distancia = passo.magnitude;
                    if (distancia <= 0f || distancia >= 2 * Raio) continue;
                    Vector2 normal = passo / distancia;
                    float impulso = Vector2.Dot(velocidades[i] - velocidades[j], normal);
                    Vector2 separar = normal * ((2 * Raio - distancia) * .51f);
                    bolas[i] -= separar; bolas[j] += separar;
                    if (impulso > 0f) { velocidades[i] -= normal * impulso; velocidades[j] += normal * impulso; }
                }
            foreach (Vector2 v in velocidades)
                if (v.sqrMagnitude > 0) return;
            bolando = false;
            if ((fora & 126) == 126) { Encerrar(agora, Comparar(placar[0], placar[1])); return; }
            if ((fora & 1) != 0)
            {
                fora &= ~1;
                bolas[0] = new Vector2(-.7f, 0);
                if (!MesaLivre) vez ^= 1;
            }
            else if (!MesaLivre && pontosDaTacada == 0)
                vez ^= 1;
        }

        private static int Comparar(int a, int b) => a == b ? -1 : a > b ? 0 : 1;

        internal void Encerrar(float agora, int vencedor)
        {
            Fase = Estado.Resultado;
            Vencedor = vencedor;
            Ate = agora + 30f;
        }

        internal bool Votar(int lado)
        {
            if (Fase != Estado.Resultado || lado is < 0 or > 1)
                return false;
            votos[lado] = true;
            return votos[0] && votos[1];
        }

        internal Vista Para(int lado, float agora, string rivalNome) => new Vista
        {
            id = Id, jogo = Tipo, estado = Fase, lado = lado, vez = vez, vencedor = Vencedor,
            tempo = MesaLivre ? 0f : Mathf.Max(0, Ate - agora), a = placar[0], b = placar[1], bolando = bolando, fora = fora,
            bolas = Tipo == Jogo.Sinuca ? bolas : null, mao = Tipo == Jogo.Domino ? maos[lado].ToArray() : null,
            esquerda = esquerda, direita = direita, monte = monte.Count, rival = maos[1 - lado].Count, ultimaPeca = ultimaPeca,
            alvo = alvo, alvoId = alvoId, votou = votos[lado], votos = (votos[0] ? 1 : 0) + (votos[1] ? 1 : 0), adversario = rivalNome
        };
    }
}
