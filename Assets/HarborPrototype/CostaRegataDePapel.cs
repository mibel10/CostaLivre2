using System;

namespace CostaLivre
{
    internal struct CostaRegataDePapel
    {
        internal const int Total = 10;
        internal const float Ritmo = 1f / 60f, Intervalo = 1.48f, Primeiro = 2.45f, MeiaPorta = .235f;
        internal const float PassoDaVista = 5.5f;
        private static readonly float[] Centros = { -.26f, .28f, .62f, .09f, -.56f, -.40f, .40f, .62f, -.07f, -.58f };
        private int lado, passos;
        private float acumulo, velocidade;
        internal bool Ativa { get; private set; }
        internal bool Terminou { get; private set; }
        internal bool Treino { get; private set; }
        internal float MeiaPortaAtual => Treino ? .315f : MeiaPorta;
        internal float X { get; private set; }
        internal float Avanco { get; private set; }
        internal int Portas { get; private set; }
        internal int Pontos { get; private set; }
        internal int MelhorSerie { get; private set; }
        internal int Serie { get; private set; }
        internal int Medalha => !Terminou || Treino ? 0 : Pontos == Total ? 3 : Pontos >= 8 ? 2 : Pontos >= 5 ? 1 : 0;
        internal float Vento => Corrente(passos * Ritmo);

        internal void Iniciar(bool espelhar, bool treino = false)
        {
            this = default;
            Treino = treino;
            lado = espelhar ? -1 : 1;
            Ativa = true;
        }

        internal void Cancelar() => this = default;
        internal static float AlturaDaPorta(int porta) => Primeiro + porta * Intervalo;
        internal float CentroDaPorta(int porta) => Centros[porta] * lado;
        private float Corrente(float t) => lado * (.56f * (float)Math.Sin(t * 1.84f) + .19f * (float)Math.Sin(.47f + t * 3.62f));

        // Simulação fixa; nos cruzamentos usa a posição interpolada na porta,
        // não o último quadro. Retorna 1 num acerto, -1 num erro, 0 sem cruzamento.
        internal int Avancar(float dt, float leme, bool freio)
        {
            if (!Ativa || !float.IsFinite(dt) || dt <= 0) return 0;
            acumulo += Math.Min(dt, .10f);
            leme = float.IsFinite(leme) ? Math.Clamp(leme, -1f, 1f) : 0f;
            int resposta = 0;
            while (Ativa && acumulo + .0000001f >= Ritmo)
            {
                acumulo = Math.Max(0, acumulo - Ritmo);
                passos++;
                float anterior = X;
                velocidade += (leme * 2.68f + Vento - velocidade * (freio ? 3.2f : 2.45f)) * Ritmo;
                X = Math.Clamp(X + velocidade * Ritmo, -.93f, .93f);
                if (X == -.93f && velocidade < 0 || X == .93f && velocidade > 0) velocidade = 0;
                float antes = Avanco;
                Avanco += (freio ? .53f : 1f) * (Treino ? .77f : 1f) * Ritmo;
                float porta = AlturaDaPorta(Portas);
                if (Avanco < porta) continue;
                float cruzou = anterior + (X - anterior) * ((porta - antes) / (Avanco - antes));
                bool dentro = Math.Abs(cruzou - CentroDaPorta(Portas)) <= MeiaPortaAtual;
                Portas++;
                if (dentro)
                {
                    Pontos++;
                    Serie++;
                    MelhorSerie = Math.Max(MelhorSerie, Serie);
                }
                else Serie = 0;
                resposta = dentro ? 1 : -1;
                if (Portas >= Total) { Ativa = false; Terminou = true; }
            }
            return resposta;
        }
    }
}
