using System;
using UnityEngine;

namespace CostaLivre
{
    // Apresentação apenas. A pose aceita pelo anfitrião continua intacta para
    // interações, próximos snapshots e reconciliação. Uma janela por modelo.
    internal sealed class CostaTrilhaRemota
    {
        internal struct Amostra
        {
            internal double Hora;
            internal Vector3 Pos, PontoTravessia;
            internal float Rumo, Salto, Compressao, FaseTravessia, Rolo, Deslize;
            internal CostaParkour.Move Travessia;
            internal bool Andando, Correndo, Agachado;
            internal static Amostra Ler(CostaSession.Avatar a, double hora) => new()
            {
                Hora = hora, Pos = a.pos, Rumo = a.yaw, Salto = a.jumpPose,
                Compressao = a.landingCompression, Travessia = a.parkour,
                FaseTravessia = a.parkourProgress, PontoTravessia = a.parkourPoint,
                Rolo = a.rollPose, Deslize = a.sliding ? a.slideProgress : -1f,
                Andando = a.moving, Correndo = a.running, Agachado = a.crouched
            };

            internal bool EmPassada => Andando && Salto < 0 && Rolo < 0 && Deslize < 0 &&
                Travessia == CostaParkour.Move.None;
        }

        // 12 Hz, atraso de até 240 ms. Reserva para rajadas, sem filas alocadas por frame.
        private readonly Amostra[] janela = new Amostra[12];
        private int inicio, quantidade;
        private double cursor;
        private int Indice(int i) => (inicio + i) % janela.Length;
        internal void Limpar() { inicio = quantidade = 0; cursor = 0; }

        // Um corte também redefine a passada e os sons. Retomar após uma pausa
        // ou mudar de assento não deve virar um passo de vários metros.
        internal bool Receber(CostaSession.Avatar anterior, CostaSession.Avatar atual, double hora)
        {
            bool continua = quantidade > 0 && anterior != null && anterior.id == atual.id &&
                anterior.revision == atual.revision && anterior.vehicle == atual.vehicle &&
                anterior.seatIndex == atual.seatIndex && anterior.seat == atual.seat && anterior.lift == atual.lift;
            if (continua)
            {
                ref readonly var fim = ref janela[Indice(quantidade - 1)];
                double dt = hora - fim.Hora;
                continua = dt >= 0 && dt <= .65 && (atual.pos - fim.Pos).sqrMagnitude <= 100f;
                if (continua && dt == 0) quantidade--; // uma leitura por Update
            }
            if (!continua)
            {
                Limpar();
                cursor = hora;
            }
            if (quantidade == janela.Length) Descartar();
            janela[Indice(quantidade++)] = Amostra.Ler(atual, hora);
            return continua;
        }

        private void Descartar()
        {
            inicio = Indice(1);
            quantidade--;
        }

        internal Amostra Apresentar(double agora, float atraso)
        {
            if (quantidade == 0) return default;
            Amostra fim = janela[Indice(quantidade - 1)];
            // Não reproduzir um gesto ou contato pela segunda vez se o atraso
            // aumentar. Descarta amortizado, em vez de percorrer 24 poses por frame.
            cursor = Math.Max(cursor, agora - Math.Clamp(atraso, .0f, .24f));
            while (quantidade > 2 && janela[Indice(1)].Hora <= cursor) Descartar();
            Amostra a = janela[inicio];
            if (quantidade == 1 || cursor <= a.Hora) return a;
            if (cursor >= fim.Hora)
            {
                float idade = (float)(cursor - fim.Hora);
                bool obsoleto = CostaContinuidadeVisual.MovimentoObsoleto(agora - fim.Hora);
                if (fim.Deslize >= 0f)
                    fim.Deslize = Mathf.Min(1f, fim.Deslize + idade / CostaSlide.Duration);
                // Uma falta breve de pacote só admite projeção de uma passada
                // confirmada nos dois extremos. Nunca manter inércia da corrida
                // ao parar, atravessar uma borda ou inventar um pouso.
                float dt = (float)(fim.Hora - a.Hora);
                if (a.EmPassada && fim.EmPassada && dt >= .016f && dt <= .25f)
                {
                    float t = Mathf.Clamp01(idade / .08f);
                    float extra = .08f * t * (1f - .5f * t);
                    Vector3 passo = fim.Pos - a.Pos;
                    passo.y = 0f;
                    fim.Pos += Vector3.ClampMagnitude(passo / dt, 10f) * extra;
                    fim.Rumo += Mathf.Clamp(Mathf.DeltaAngle(a.Rumo, fim.Rumo) / dt, -450f, 450f) * extra;
                }
                if (obsoleto) fim.Andando = fim.Correndo = false;
                return fim;
            }

            Amostra b = janela[Indice(1)];
            float fase = (float)((cursor - a.Hora) / (b.Hora - a.Hora));
            var pose = a;
            pose.Hora = cursor;
            pose.Pos = Vector3.Lerp(a.Pos, b.Pos, fase);
            pose.Rumo = Mathf.LerpAngle(a.Rumo, b.Rumo, fase);
            pose.Salto = CostaTravessia.Interpolar(a.Salto, b.Salto, fase);
            pose.Compressao = Mathf.Lerp(a.Compressao, b.Compressao, fase);
            if (a.Travessia != CostaParkour.Move.None && a.Travessia == b.Travessia &&
                a.FaseTravessia <= b.FaseTravessia)
            {
                pose.FaseTravessia = Mathf.Lerp(a.FaseTravessia, b.FaseTravessia, fase);
                if (a.Travessia == CostaParkour.Move.Grapple)
                    pose.PontoTravessia = Vector3.Lerp(a.PontoTravessia, b.PontoTravessia, fase);
            }
            if (a.Deslize >= 0f && b.Deslize >= a.Deslize)
                pose.Deslize = Mathf.Lerp(a.Deslize, b.Deslize, fase);
            if (a.Rolo >= 0f && b.Rolo >= a.Rolo)
                pose.Rolo = Mathf.Lerp(a.Rolo, b.Rolo, fase);
            if (!a.Andando && b.Andando && (b.Pos - a.Pos).sqrMagnitude > .00001f)
            {
                pose.Andando = true;
                pose.Correndo = b.Correndo;
                pose.Agachado = b.Agachado;
            }
            return pose;
        }
    }
}
