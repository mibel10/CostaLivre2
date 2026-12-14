using System;
using static CostaLivre.CostaOrlaPorto;

namespace CostaLivre
{
    // Três turnos voluntários e independentes do inventário e da campanha.
    // Não gravar progresso no save: encomenda, tempo e veículo são desta tentativa.
    internal sealed class CostaLinha02
    {
        internal enum Turno { Nenhum, Gelo, Postais, Giro }
        internal enum Meio { APe, Carro, Moto, Manobra }
        internal enum Resultado { Nada, Assinou, Etapa, Fim, Derreteu, Repetir, Velocidade, Contramao, Interrompido }

        internal readonly struct Contexto
        {
            internal readonly bool Solo, Ocupado, Campanha, Gps, Pausa;
            private readonly int slot, etapa;
            private readonly string no, execucao;
            internal Contexto(bool solo, bool ocupado, bool campanha, bool gps, bool pausa,
                int slot, string no, string execucao, int etapa)
            {
                Solo = solo;
                Ocupado = ocupado;
                Campanha = campanha;
                Gps = gps;
                Pausa = pausa;
                this.slot = slot;
                this.no = no;
                this.execucao = execucao;
                this.etapa = etapa;
            }

            // Active também é true durante passeio livre até o contato inicial.
            // O dono da campanha decide se a etapa bloqueia o desafio opcional.
            // O convite para o primeiro frete não é o frete iniciado. A sede
            // fica a 66 m da lanchonete, dentro do raio genérico de 68 m.
            internal static bool PriorizarCampanha(bool perto, bool bloqueio, bool oferta, bool primeiroFrete, float prazo) =>
                perto || prazo > 0f || bloqueio && !(oferta && primeiroFrete && prazo == 0f);

            internal bool Livre => Solo && !Ocupado && !Campanha && !Gps;
            internal bool MesmaEtapa(Contexto outro) => slot == outro.slot && no == outro.no &&
                execucao == outro.execucao && etapa == outro.etapa;
        }

        internal readonly struct Amostra
        {
            internal readonly Ponto Pos;
            internal readonly float Y, Tempo, Velocidade, Noite, Chuva;
            internal readonly Meio Transporte;
            internal readonly int Carro;
            internal readonly bool Enquadrado;

            internal Amostra(Ponto pos, float y, float tempo, Meio transporte, int carro,
                float velocidade, float noite, float chuva, bool enquadrado)
            {
                Pos = pos;
                Y = y;
                Tempo = tempo;
                Transporte = transporte;
                Carro = carro;
                Velocidade = velocidade;
                Noite = noite;
                Chuva = chuva;
                Enquadrado = enquadrado;
            }
            internal bool Valida => float.IsFinite(Pos.X) && float.IsFinite(Pos.Z) && float.IsFinite(Y) &&
                float.IsFinite(Velocidade) && float.IsFinite(Tempo) && Tempo > 0 && Tempo <= 1f &&
                Noite >= 0 && Noite <= 1 && Chuva >= 0 && Chuva <= 1;
        }

        internal readonly struct Postal
        {
            internal readonly Ponto Mirante, Assunto;
            internal readonly float Altura;
            internal Postal(Ponto mirante, Ponto assunto, float altura)
            {
                Mirante = mirante;
                Assunto = assunto;
                Altura = altura;
            }

            // Coordenadas de viewport, não pixels: também funciona em tela estreita.
            internal static bool EmQuadro(float x, float y, float z, bool visivel) =>
                visivel && z > 0 && float.IsFinite(z) && x >= .30f && x <= .70f && y >= .23f && y <= .77f;
        }

        internal static readonly Postal[] Album =
        {
            new(new(39.95f,36.87f),new(38f,42.31f),2.46f),      // faixa do clube, personalizável
            new(new(6.75f,18.62f),new(6.75f,13.395f),3.47f), // saída norte da câmara
            new(new(0,12.68f),new(0,21.446f),5.45f)          // letreiro SANTA LUZ
        };
        internal static readonly Ponto[] Portoes =
        {
            new(30.25f,26.75f), new(69.25f,47.5f), new(44.75f,78.25f),
            new(15.75f,59.3f), new(30.25f,26.75f)
        };

        private const float DuracaoDaVolta = 145f, Capacidade = 64f;
        private Contexto origem;
        private int motorista;
        private Ponto anterior;
        private bool haAnterior, avisado;
        private float reserva, parado;
        internal Turno Atual { get; private set; }
        internal int Etapa { get; private set; }
        internal float Duracao { get; private set; }
        internal bool Ativa => Atual != Turno.Nenhum;
        internal bool Assinado { get; private set; }
        internal bool ComGelo => Atual == Turno.Gelo && Etapa > 0;
        internal int Gelo => (int)Math.Ceiling(reserva * 100f / Capacidade);
        internal int Segundos => (int)Math.Ceiling(Math.Max(0f, DuracaoDaVolta - Duracao));
        internal float Espera => Math.Min(1f, parado / (Assinado && Atual == Turno.Postais ? 1.2f : .85f));
        internal static int Limite(float chuva) => chuva >= .42f ? 30 : 36;
        internal static bool Coberto(Ponto p, float y) => Camara.Dentro(p.X,y,p.Z,0) || Clube.Dentro(p.X,y,p.Z,0) ||
            (y >= -.18f && y <= .38f && Math.Abs(29f-p.X) <= 3.2f && Math.Abs(36.93f-p.Z) <= 1.2f);
        internal Ponto Destino => Ativa && !Assinado ? Mural : Atual switch
        {
            Turno.Gelo => Etapa == 0 ? BalcaoFrio : Etapa == 1 ? Abrigo : Feira,
            Turno.Postais => Album[Etapa].Mirante,
            Turno.Giro => Portoes[Etapa],
            _ => default
        };

        internal bool Iniciar(Turno qual, Contexto c)
        {
            if (Ativa || !c.Livre || qual is not (Turno.Gelo or Turno.Postais or Turno.Giro)) return false;
            origem = c;
            Assinado = false;
            Atual = qual;
            ZerarTentativa();
            return true;
        }
        internal bool Compativel(Contexto c) => Ativa && c.Livre && origem.MesmaEtapa(c);
        internal void Cancelar()
        {
            Atual = Turno.Nenhum;
            origem = default;
            Assinado = false;
            ZerarTentativa();
        }

        private void ZerarTentativa()
        {
            Etapa = 0;
            motorista = -1;
            // Um novo lote ou uma nova largada não autoriza saltar pelo mapa.
            if (!Assinado) haAnterior = false;
            avisado = false;
            Duracao = reserva = parado = 0;
        }

        private Resultado Proxima(int total)
        {
            parado = 0;
            avisado = false;
            if (++Etapa < total) return Resultado.Etapa;
            // Uma única transição Fim, mesmo que continue em cima do destino.
            Atual = Turno.Nenhum;
            return Resultado.Fim;
        }

        internal Resultado Avancar(Contexto c, Amostra a)
        {
            if (!Ativa) return Resultado.Nada;
            if (!Compativel(c))
            {
                Cancelar();
                return Resultado.Interrompido;
            }
            if (c.Pausa) return Resultado.Nada;
            if (!a.Valida) { parado = 0; return Resultado.Nada; }
            float dx = a.Pos.X - anterior.X, dz = a.Pos.Z - anterior.Z;
            float d2 = dx*dx + dz*dz;
            bool primeiro = !haAnterior;
            anterior = a.Pos;
            haAnterior = true;
            bool carro = a.Transporte == Meio.Carro;
            float margem = 2.5f + (carro ? 75f : 13f) * a.Tempo;
            if (!primeiro && d2 > margem*margem)
            {
                Cancelar();
                return Resultado.Interrompido;
            }
            bool chao = a.Y >= -.18f && a.Y <= .38f;
            bool aPeParado = a.Transporte == Meio.APe && chao && !primeiro && d2 <= .64f * a.Tempo * a.Tempo;
            if (!Assinado)
            {
                parado = aPeParado && Clube.Dentro(a.Pos.X,a.Y,a.Pos.Z,.2f) &&
                    Mural.Distancia2(a.Pos.X,a.Pos.Z) <= 1.10f * 1.10f ? parado + a.Tempo : 0;
                if (Espera < 1f) return Resultado.Nada;
                parado = 0;
                Assinado = true;
                return Resultado.Assinou;
            }
            if (Atual == Turno.Giro) return Dirigir(a, dx, dz, primeiro, chao);

            Duracao += a.Tempo;
            if (ComGelo)
            {
                float custo = 1f - .35f*a.Noite - .24f*a.Chuva;
                reserva -= a.Tempo * custo * (Coberto(a.Pos,a.Y) ? .18f : 1f);
                if (reserva <= 0 || a.Transporte is Meio.Moto or Meio.Carro)
                {
                    ZerarTentativa();
                    return Resultado.Derreteu;
                }
            }
            bool postal = Atual == Turno.Postais;
            float raio = postal ? 1.65f : Etapa == 0 ? 1.05f : 1.35f;
            bool perto = Destino.Distancia2(a.Pos.X,a.Pos.Z) <= raio * raio;
            bool valido = aPeParado && perto && (postal ? a.Enquadrado : Etapa switch
                {
                    0 => Camara.Dentro(a.Pos.X,a.Y,a.Pos.Z,.2f),
                    1 => Coberto(a.Pos,a.Y),
                    _ => true
                });
            parado = valido ? parado + a.Tempo : 0f;
            if (Espera < 1f) return Resultado.Nada;
            if (!postal) reserva = Etapa == 0 ? Capacidade : Math.Min(Capacidade,reserva + 12f);
            return Proxima(3);
        }

        private Resultado Dirigir(Amostra a, float dx, float dz, bool primeiro, bool chao)
        {
            bool conduzindo = a.Transporte == Meio.Carro && a.Carro >= 0;
            if (Etapa > 0)
            {
                Duracao += a.Tempo;
                if (!conduzindo || motorista != a.Carro || Duracao >= DuracaoDaVolta)
                {
                    ZerarTentativa();
                    return Resultado.Repetir;
                }
            }
            if (!conduzindo || !chao || primeiro) return Resultado.Nada;
            float longitudinal = Etapa switch { 1 => dz, 2 => -dx, 3 => -dz, _ => dx };
            float lateral = Etapa is 1 or 3 ? dx : dz;
            if (Destino.Distancia2(a.Pos.X,a.Pos.Z) > 3f*3f)
            {
                avisado = false;
                return Resultado.Nada;
            }
            if (Math.Abs(a.Velocidade) < .6f || dx*dx + dz*dz < .000001f) return Resultado.Nada;
            bool contrario = longitudinal < Math.Abs(lateral) || a.Velocidade < 0;
            if (contrario || a.Velocidade * 3.6f > Limite(a.Chuva))
            {
                if (avisado) return Resultado.Nada;
                avisado = true;
                return contrario ? Resultado.Contramao : Resultado.Velocidade;
            }
            motorista = a.Carro;
            return Proxima(Portoes.Length);
        }
    }
}
