using System;

namespace CostaLivre
{
    // Estado do Modo Livre local. Não depende de tempo real, Unity ou da rede.
    internal enum TipoSantaLuzEvento { Nenhum, Feira, Volta, Vigilia }

    internal static class CostaSantaLuzEventoRegras
    {
        internal const float LeituraDoClimaEm = .30f;
        internal const float RaioDecoracao = 73f;
        internal const float AlcanceDesvio = 165f;
        internal const float RaioDaFeiraNoTrafego = 11.5f, RaioDaVoltaNoTrafego = 11f;

        internal readonly struct Ponto
        {
            internal readonly float X, Y, Z;
            internal Ponto(float x, float y, float z) { X = x; Y = y; Z = z; }
            internal bool Valido => float.IsFinite(X) && float.IsFinite(Y) && float.IsFinite(Z);
            internal float Distancia2(Ponto b)
            {
                float dx = b.X - X, dz = b.Z - Z;
                return dx * dx + dz * dz;
            }
            internal bool Perto(Ponto b, float raio, float altura) =>
                Valido && b.Valido && Math.Abs(Y - b.Y) <= altura && Distancia2(b) <= raio * raio;
        }

        // A ordem é do papel da atividade (a pé), não uma nova missão do
        // mundo. Todos os pontos a pé reutilizam os passeios da Linha 02.
        private static readonly Ponto[] feira =
        {
            new(60.9f, .09f, 68.4f), new(59.98f, .10f, 64f), new(59.98f, .10f, 57.8f),
            new(60.9f, .10f, 48f), new(60.9f, .09f, 68.4f)
        };
        // Uma volta inteira pelas ruas existentes, sem cruzar o parque ou a
        // calçada. O sentido horário acompanha as faixas da mão correta.
        private static readonly Ponto[] volta =
        {
            new(0f, .04f, 120.75f), new(15.75f, .04f, 98.5f), new(-9f, .04f, 78.25f),
            new(-27.75f, .04f, 98.5f), new(-12f, .04f, 120.75f), new(0f, .04f, 120.75f)
        };
        private static readonly Ponto[] vigilia =
        {
            new(32f, .10f, 36.67f), new(37.6f, .10f, 36.67f),
            new(46f, .10f, 36.67f), new(59.98f, .10f, 36.67f)
        };
        private static readonly Ponto[] vazio = Array.Empty<Ponto>();

        private static Ponto[] Percurso(TipoSantaLuzEvento tipo) => tipo switch
        {
            TipoSantaLuzEvento.Feira => feira,
            TipoSantaLuzEvento.Volta => volta,
            TipoSantaLuzEvento.Vigilia => vigilia,
            _ => vazio
        };

        internal static int Total(TipoSantaLuzEvento tipo) => Math.Max(0, Percurso(tipo).Length - 1);
        internal static Ponto Em(TipoSantaLuzEvento tipo, int etapa) => Percurso(tipo)[etapa];
        internal static int Premio(TipoSantaLuzEvento tipo) => tipo switch
        {
            TipoSantaLuzEvento.Feira => 180,
            TipoSantaLuzEvento.Volta => 280,
            TipoSantaLuzEvento.Vigilia => 150,
            _ => 0
        };
        internal static float Duracao(TipoSantaLuzEvento tipo) => tipo switch
        {
            TipoSantaLuzEvento.Feira => 120f,
            TipoSantaLuzEvento.Volta => 55f,
            TipoSantaLuzEvento.Vigilia => 90f,
            _ => 0f
        };
        internal static float RaioDeUso(TipoSantaLuzEvento tipo) =>
            tipo == TipoSantaLuzEvento.Volta ? 3.2f : 1.75f;

        internal static float RaioDoAlvo(TipoSantaLuzEvento tipo) =>
            tipo == TipoSantaLuzEvento.Volta ? 3.30f : 1.45f;

        internal static TipoSantaLuzEvento Agenda(float hora, float chuva, TipoSantaLuzEvento anterior)
        {
            if (!float.IsFinite(hora) || hora < 0f || hora >= 24f || !float.IsFinite(chuva) || chuva < 0f || chuva > 1f)
                return TipoSantaLuzEvento.Nenhum;
            // A margem evita alternar barracas e desvios no limiar do clima.
            if (hora >= 8f && hora < 14f && chuva <= (anterior == TipoSantaLuzEvento.Feira ? .59f : .49f))
                return TipoSantaLuzEvento.Feira;
            if (hora >= 15.5f && hora < 20f && chuva <= (anterior == TipoSantaLuzEvento.Volta ? .49f : .39f))
                return TipoSantaLuzEvento.Volta;
            if ((hora >= 20f || hora < 1.5f) && chuva <= (anterior == TipoSantaLuzEvento.Vigilia ? .82f : .72f))
                return TipoSantaLuzEvento.Vigilia;
            return TipoSantaLuzEvento.Nenhum;
        }

        internal static bool TemporalPara(TipoSantaLuzEvento tipo, float chuva) => !float.IsFinite(chuva) ||
            chuva > (tipo == TipoSantaLuzEvento.Volta ? .49f : tipo == TipoSantaLuzEvento.Feira ? .64f : .82f);

        internal static float DistanciaDesvio(TipoSantaLuzEvento tipo) => tipo switch
        {
            TipoSantaLuzEvento.Feira => RaioDaFeiraNoTrafego,
            TipoSantaLuzEvento.Volta => RaioDaVoltaNoTrafego,
            _ => 0f
        };

        // Continua a contar após a meia-noite e muda no amanhecer, como o
        // ciclo comprimido do mundo. Recebimento não depende de hora do PC.
        internal static int Dia(double segundos, double deslocamento, double ciclo)
        {
            if (!double.IsFinite(segundos) || !double.IsFinite(deslocamento) ||
                !double.IsFinite(ciclo) || ciclo <= 0d) return 0;
            return (int)Math.Clamp(Math.Floor((segundos + deslocamento) / ciclo), 0d, int.MaxValue);
        }

        internal static bool AptoParaIniciar(TipoSantaLuzEvento tipo, Ponto p,
            bool aPe, bool motorista, float velocidade)
        {
            if (Total(tipo) == 0 || !float.IsFinite(velocidade)) return false;
            bool modo = tipo == TipoSantaLuzEvento.Volta
                ? motorista && !aPe && Math.Abs(velocidade) <= 1.15f
                : aPe && !motorista;
            return modo && Em(tipo, 0).Perto(p, RaioDeUso(tipo), .8f);
        }

        internal enum Resultado { Nada, Iniciou, Marco, Pronto, Terminou, Perdeu, Resetou }

        internal sealed class Prova
        {
            private Ponto anterior;
            private bool amostraAnterior;
            private float permanencia, espera;
            private int pagos, dia = -1;
            internal float Restante { get; private set; }
            internal int Etapa { get; private set; }
            internal TipoSantaLuzEvento Tipo { get; private set; }
            internal bool Ativa => Tipo != TipoSantaLuzEvento.Nenhum;
            internal bool Pagamento => Ativa && Etapa > Total(Tipo);
            internal float Permanencia => permanencia;
            internal bool JaPago(TipoSantaLuzEvento qual) => (pagos & (1 << (int)qual)) != 0;

            internal void NovoDia(int atual)
            {
                if (dia == atual) return;
                dia = atual;
                pagos = 0;
            }

            internal Resultado Iniciar(TipoSantaLuzEvento qual, Ponto p, bool aPe, bool motorista, float velocidade)
            {
                if (Ativa || JaPago(qual) || !AptoParaIniciar(qual, p, aPe, motorista, velocidade)) return Resultado.Nada;
                Tipo = qual;
                Etapa = 1;
                Restante = Duracao(qual);
                anterior = p;
                amostraAnterior = true;
                return Resultado.Iniciou;
            }

            internal Resultado UsarFeira(Ponto p, bool aPe)
            {
                if (Tipo != TipoSantaLuzEvento.Feira || Pagamento || !aPe ||
                    !Em(Tipo, Etapa).Perto(p, RaioDoAlvo(Tipo), .65f)) return Resultado.Nada;
                return Avancar();
            }

            internal void Pausar()
            {
                amostraAnterior = false;
                permanencia = 0f;
            }

            internal Resultado Passo(Ponto p, float dt, bool modoValido, bool amostraValida)
            {
                if (!Ativa || Pagamento || !float.IsFinite(dt) || dt <= 0f) return Resultado.Nada;
                if (!modoValido || !p.Valido) return Cancelar();
                // Frames atrasados ainda vencem relógio, mas não creditam
                // uma lanterna ou atravessam vários portões por teleporte.
                Restante = Math.Max(0f, Restante - Math.Min(dt, 2f));
                if (Restante <= 0f) { Cancelar(); return Resultado.Perdeu; }
                Ponto centro = Em(Tipo, 0);
                if (centro.Distancia2(p) > (Tipo == TipoSantaLuzEvento.Volta ? 145f * 145f : 88f * 88f))
                    return Cancelar();
                if (!amostraValida || dt > .25f)
                {
                    Pausar();
                    return Resultado.Nada;
                }
                if (Tipo == TipoSantaLuzEvento.Feira) return Resultado.Nada;

                Ponto alvo = Em(Tipo, Etapa);
                float raio = RaioDoAlvo(Tipo);
                Ponto a = anterior;
                anterior = p;
                if (!amostraAnterior) { amostraAnterior = true; return Resultado.Nada; }
                float dist2 = a.Distancia2(p);
                if (Tipo == TipoSantaLuzEvento.Vigilia)
                {
                    float passoDePermanencia = Math.Max(.035f, dt * .90f);
                    if (alvo.Perto(p, raio, .65f) && dist2 <= passoDePermanencia * passoDePermanencia) permanencia += dt;
                    else permanencia = 0f;
                    return permanencia >= 1.30f ? Avancar() : Resultado.Nada;
                }

                float limite = 1.6f + 72f * dt;
                if (dist2 > limite * limite || Math.Abs(a.Y - alvo.Y) > .85f || Math.Abs(p.Y - alvo.Y) > .85f)
                    return Resultado.Nada;
                // Amostra cruzando o portão, nunca um carro parado ou em
                // marcha a ré. O sentido vem da rua de cada etapa.
                (float x, float z) = Etapa switch
                {
                    1 => (0f, -1f),
                    2 => (-1f, 0f),
                    3 => (0f, 1f),
                    _ => (1f, 0f)
                };
                float movimento = (p.X - a.X) * x + (p.Z - a.Z) * z;
                float antesDoPlano = (a.X - alvo.X) * x + (a.Z - alvo.Z) * z;
                if (!(movimento > .001f) || antesDoPlano > 0f || antesDoPlano + movimento < 0f)
                    return Resultado.Nada;
                float t = -antesDoPlano / movimento;
                float px = a.X + (p.X - a.X) * t - alvo.X, pz = a.Z + (p.Z - a.Z) * t - alvo.Z;
                return px * px + pz * pz <= raio * raio ? Avancar() : Resultado.Nada;
            }

            internal Resultado Pagar(float agora, Func<int, bool> gravar)
            {
                if (!Pagamento || !float.IsFinite(agora) || agora < espera || gravar == null)
                    return Resultado.Nada;
                if (!gravar(Premio(Tipo)))
                {
                    espera = agora + 2f;
                    return Resultado.Nada;
                }
                pagos |= 1 << (int)Tipo;
                Cancelar();
                return Resultado.Terminou;
            }

            internal Resultado Cancelar()
            {
                if (!Ativa) return Resultado.Nada;
                Tipo = TipoSantaLuzEvento.Nenhum;
                Etapa = 0;
                amostraAnterior = false;
                Restante = permanencia = espera = 0f;
                return Resultado.Resetou;
            }

            private Resultado Avancar()
            {
                permanencia = 0f;
                return ++Etapa > Total(Tipo) ? Resultado.Pronto : Resultado.Marco;
            }
        }
    }
}
