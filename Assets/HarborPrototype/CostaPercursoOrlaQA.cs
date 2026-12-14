#if UNITY_EDITOR
using System;
using static CostaLivre.CostaOrlaPorto;

namespace CostaLivre
{
    // Instrumentação manual, ausente no player. A captura só é válida após passar
    // por todos os pontos em ordem; não inferir clima ou desempenho de conta sintética.
    internal sealed class CostaPercursoOrlaQA
    {
        internal enum Estado { Aguardando, Medindo, Concluido, Interrompido }
        internal static readonly Ponto[] Caminhada =
        {
            Mural, new(38f,44.02f), Clube.Sul, new(38f,PasseioZ), Abrigo, new(25.67f,PasseioZ),
            new(23.8f,FaixaLesteZ), new(FaixaPortoX,FaixaLesteZ), new(FaixaPortoX,23.26f),
            new(6.75f,14.38f),Camara.Norte,BalcaoFrio,Camara.Norte,new(6.75f,14.38f),
            new(FaixaPortoX,23.26f),new(FaixaPortoX,FaixaLesteZ),new(23.8f,FaixaLesteZ),
            new(25.67f,PasseioZ),Abrigo,new(59.98f,PasseioZ),new(59.98f,64),Feira
        };
        internal static readonly Ponto[] Volta =
        {
            CostaLinha02.Portoes[0],CostaVidaDaOrla.Volta[1],CostaLinha02.Portoes[1],
            CostaVidaDaOrla.Volta[2],CostaLinha02.Portoes[2],CostaVidaDaOrla.Volta[3],
            CostaLinha02.Portoes[3],CostaVidaDaOrla.Volta[0],CostaLinha02.Portoes[4]
        };
        internal static readonly Ponto[] SaidaClube =
        {
            Mural,new(39.76f,44.02f),Clube.Norte,new(39.76f,47.56f),new(37f,47.56f),new(37f,49.2f)
        };
        internal static readonly Ponto[] EntradaPorto =
        {
            new(10.5f,2.8f),Camara.Sul,new(10.5f,8.75f),BalcaoFrio
        };

        private readonly float[] quadroMs = new float[36000];
        private double dia, noite, chuva;
        private Ponto anterior;
        private int veiculoInicial;
        private bool ordenado;
        internal readonly bool DeCarro;
        internal readonly Ponto[] Pontos;
        internal Estado Fase { get; private set; }
        internal int Proximo { get; private set; }
        internal int Quadros { get; private set; }
        internal double Segundos { get; private set; }
        internal int AcimaDe33 { get; private set; }
        internal int AcimaDe16 { get; private set; }
        internal string Motivo { get; private set; }
        internal string Clima => Fase != Estado.Concluido ? "incompleto" :
            chuva >= Segundos*.9 ? "chuva" : dia >= Segundos*.9 ? "dia seco" :
            noite >= Segundos*.9 ? "noite seca" : "misto (repetir)";
        internal float Raio => DeCarro ? 3.6f : Proximo == 0 ? 1.1f : 1.38f;

        internal CostaPercursoOrlaQA(bool deCarro)
        {
            DeCarro = deCarro;
            Pontos = deCarro ? Volta : Caminhada;
        }

        internal void Parar(string motivo)
        {
            if (Fase is Estado.Concluido or Estado.Interrompido) return;
            Fase = Estado.Interrompido;
            Motivo = motivo;
        }

        // Chamar uma vez por frame de jogo, nunca na atualização do Inspector.
        internal void Amostrar(float dt, Ponto p, float y, int veiculo, float luzNoturna, float agua)
        {
            if (Fase is Estado.Concluido or Estado.Interrompido) return;
            if (!(dt > 0 && dt <= 5f) || !float.IsFinite(p.X) || !float.IsFinite(p.Z) || !float.IsFinite(y) ||
                !float.IsFinite(luzNoturna) || !float.IsFinite(agua))
            {
                Parar("amostra inválida ou pausa longa");
                return;
            }
            bool chao = y >= -.18f && y <= .42f;
            var alvo = Pontos[Proximo];
            if (Fase == Estado.Aguardando)
            {
                if (!chao || (veiculo >= 0) != DeCarro || alvo.Distancia2(p.X,p.Z) > Raio*Raio) return;
                anterior = p;
                veiculoInicial = veiculo;
                Fase = Estado.Medindo;
                Proximo++;
                return; // não contar o tempo anterior à largada
            }
            if (veiculo != veiculoInicial) { Parar("troca de veículo ou de modo"); return; }
            float limite = 1.6f + (DeCarro ? 75f : 13f) * dt;
            if (anterior.Distancia2(p.X,p.Z) > limite*limite) { Parar("salto de posição"); return; }
            quadroMs[Quadros++] = dt * 1000f;
            Segundos += dt;
            if (dt > 1f/30f) AcimaDe33++;
            if (dt > 1f/60f) AcimaDe16++;
            if (agua >= .42f) chuva += dt;
            else if (agua <= .10f)
            {
                if (luzNoturna >= .75f) noite += dt;
                else if (luzNoturna <= .25f) dia += dt;
            }
            float distancia = CostaCitizenRules.SegmentDistanceSquared(alvo.X,alvo.Z,anterior.X,anterior.Z,p.X,p.Z);
            anterior = p;
            if (chao && distancia <= Raio*Raio && ++Proximo == Pontos.Length)
            {
                Fase = Estado.Concluido;
                return;
            }
            if (Quadros >= quadroMs.Length || Segundos >= 300) Parar("limite de amostras ou de cinco minutos");
        }

        internal float Percentil(float fracao)
        {
            if (Fase != Estado.Concluido || !(fracao > 0f && fracao <= 1f)) return float.NaN;
            if (!ordenado)
            {
                Array.Sort(quadroMs,0,Quadros);
                ordenado = true;
            }
            return quadroMs[(int)Math.Ceiling(Quadros*fracao)-1];
        }
    }
}
#endif
