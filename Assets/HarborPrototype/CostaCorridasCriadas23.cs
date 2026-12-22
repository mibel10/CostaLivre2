using System;
using System.Collections.Generic;
using System.IO;

namespace CostaLivre
{
    // Pistas locais de usuário. Nunca altera o estado de campanha, banco ou rede.
    internal sealed class CostaCorridasCriadas23
    {
        internal const int Slots = 4, MaxPontos = 24, MinPontos = 3, MaxVoltas = 5;
        internal const float Raio = 4f, Altura = 2.4f;
        private const float DistanciaMinima2 = 144f;
        private const int Versao = 1;
        internal readonly struct Ponto
        {
            internal readonly float X, Y, Z;
            internal Ponto(float x, float y, float z) { X = x; Y = y; Z = z; }
            internal bool Valido => float.IsFinite(X) && float.IsFinite(Y) && float.IsFinite(Z) &&
                X >= -180 && X <= 145 && Y >= -2 && Y <= 30 && Z >= -82 && Z <= 835;
            internal float DistanciaHorizontal2(Ponto outro)
            {
                float dx = X - outro.X, dz = Z - outro.Z;
                return dx * dx + dz * dz;
            }
            internal static Ponto Entre(Ponto a, Ponto b, float t) =>
                new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
        }

        internal sealed class Pista
        {
            private readonly List<Ponto> pontos = new(MaxPontos);
            internal IReadOnlyList<Ponto> Pontos => pontos;
            internal int Voltas { get; private set; } = 1;
            internal bool Jogavel => pontos.Count >= MinPontos;
            internal bool Adicionar(Ponto p)
            {
                if (!p.Valido || pontos.Count >= MaxPontos) return false;
                foreach (var existente in pontos)
                    if (p.DistanciaHorizontal2(existente) < DistanciaMinima2) return false;
                pontos.Add(p);
                return true;
            }
            internal bool Desfazer()
            {
                if (pontos.Count == 0) return false;
                pontos.RemoveAt(pontos.Count - 1);
                return true;
            }
            internal void CiclarVoltas() => Voltas = Voltas % MaxVoltas + 1;
            internal Pista Copiar()
            {
                var pista = new Pista { Voltas = Voltas };
                pista.pontos.AddRange(pontos);
                return pista;
            }
        }

        internal readonly Pista[] Pistas = { new(), new(), new(), new() };
        internal byte[] Serializar(int indice, Pista substituta)
        {
            using var bytes = new MemoryStream(1200);
            using var escritor = new BinaryWriter(bytes);
            escritor.Write(Versao);
            for (int i = 0; i < Slots; i++)
            {
                Pista pista = i == indice ? substituta : Pistas[i];
                escritor.Write((byte)pista.Voltas);
                escritor.Write((byte)pista.Pontos.Count);
                foreach (var p in pista.Pontos) { escritor.Write(p.X); escritor.Write(p.Y); escritor.Write(p.Z); }
            }
            return bytes.ToArray();
        }

        internal static CostaCorridasCriadas23 Ler(byte[] dados)
        {
            if (dados == null || dados.Length < 4 + Slots * 2 ||
                dados.Length > 4 + Slots * (2 + 12 * MaxPontos)) return null;
            try
            {
                using var leitor = new BinaryReader(new MemoryStream(dados, writable: false));
                if (leitor.ReadInt32() != Versao) return null;
                var banco = new CostaCorridasCriadas23();
                foreach (var pista in banco.Pistas)
                {
                    int voltas = leitor.ReadByte(), n = leitor.ReadByte();
                    if (voltas < 1 || voltas > MaxVoltas || n > MaxPontos) return null;
                    for (int i = 1; i < voltas; ++i) pista.CiclarVoltas();
                    for (int i = 0; i < n; ++i)
                        if (!pista.Adicionar(new Ponto(leitor.ReadSingle(), leitor.ReadSingle(), leitor.ReadSingle())))
                            return null;
                }
                return leitor.BaseStream.Position == dados.Length ? banco : null;
            }
            catch (EndOfStreamException) { return null; }
        }

        // Interseção segmento × cilindro: respeita a altura do chão/viaduto,
        // aceita tangências e não pula uma baliza cruzada entre quadros.
        internal static bool Cruzou(Ponto de, Ponto para, Ponto alvo, float minimo, out float entrada)
        {
            entrada = 0;
            float sy = para.Y - de.Y;
            float lo = minimo, hi = 1f;
            if (Math.Abs(sy) < .00001f)
            {
                if (Math.Abs(de.Y - alvo.Y) > Altura) return false;
            }
            else
            {
                float ya = (alvo.Y - Altura - de.Y) / sy, yb = (alvo.Y + Altura - de.Y) / sy;
                lo = Math.Max(lo, Math.Min(ya, yb));
                hi = Math.Min(hi, Math.Max(ya, yb));
                if (lo > hi) return false;
            }

            float dx = para.X - de.X, dz = para.Z - de.Z;
            float x = de.X - alvo.X, z = de.Z - alvo.Z;
            float a = dx * dx + dz * dz, b = x * dx + z * dz, c = x * x + z * z - Raio * Raio;
            if (a < .0000001f)
            {
                if (c > 0) return false;
            }
            else
            {
                float d = b * b - a * c;
                if (d < 0) return false;
                float raiz = (float)Math.Sqrt(d);
                lo = Math.Max(lo, (-b - raiz) / a);
                hi = Math.Min(hi, (-b + raiz) / a);
            }
            if (lo > hi) return false;
            entrada = lo;
            return true;
        }

        internal sealed class Corrida
        {
            internal enum Resultado { Aguardando, Correndo, Concluida, TempoEsgotado, Interrompida }
            private readonly Pista pista;
            private int indice;
            private Ponto anterior;
            private bool amostra, exigeSaidaDaBaliza;
            private float espera;
            internal Resultado Estado { get; private set; }
            internal bool Ativa => Estado is Resultado.Aguardando or Resultado.Correndo;
            internal int Indice => indice;
            internal int Volta { get; private set; } = 1;
            internal int Voltas => pista.Voltas;
            internal int Total => pista.Pontos.Count;
            internal float Tempo { get; private set; }
            internal readonly bool Invertida;
            // Com voltas fechadas, o ponto 0 continua sendo largada e
            // chegada. Em trajeto aberto, a antiga chegada vira a largada.
            internal Ponto Alvo => pista.Pontos[!Invertida ? indice : Voltas == 1 ? Total - 1 - indice : (Total - indice) % Total];

            internal Corrida(Pista modelo, bool invertida = false)
            {
                if (modelo == null || !modelo.Jogavel) throw new ArgumentException("Pista incompleta", nameof(modelo));
                pista = modelo.Copiar();
                Invertida = invertida;
            }

            internal void PausarAmostra() => amostra = false;
            internal void Cancelar() => Estado = Resultado.Interrompida;
            internal void Avancar(Ponto atual, float dt)
            {
                if (!Ativa || !float.IsFinite(dt) || dt <= 0) return;
                if (!atual.Valido) { Cancelar(); return; }
                bool primeiraAmostra = !amostra;
                if (primeiraAmostra) { anterior = atual; amostra = true; }
                // Deslocamento inverossímil: teleporte e retomada não contam.
                // Num frame longo também não credite trajeto desconhecido.
                float max = 4f + 105f * Math.Min(dt, .5f);
                if (atual.DistanciaHorizontal2(anterior) > max * max || Math.Abs(atual.Y - anterior.Y) > max)
                {
                    Cancelar();
                    return;
                }
                if (primeiraAmostra || dt > .5f || exigeSaidaDaBaliza)
                {
                    // No começo, após pausa ou após salto de tempo, não
                    // conhecemos o caminho até a amostra. Se já está na baliza,
                    // só uma saída seguida de nova entrada vale como travessia.
                    exigeSaidaDaBaliza = Cruzou(atual, atual, Alvo, 0f, out _);
                    anterior = atual;
                    if (Estado == Resultado.Correndo) Tempo += dt;
                    else espera += dt;
                    if (Tempo >= 3600f || espera >= 600f) Estado = Resultado.TempoEsgotado;
                    return;
                }
                float t = 0;
                for (int vistos = 0; vistos <= Total && Ativa && Cruzou(anterior, atual, Alvo, t, out float cruz); ++vistos)
                {
                    bool largada = Estado == Resultado.Aguardando;
                    if (largada) Estado = Resultado.Correndo;
                    else Tempo += (cruz - t) * dt;
                    if (!largada && (Voltas == 1 && indice + 1 == Total || Voltas > 1 && indice == 0))
                    {
                        if (Volta == Voltas) { Estado = Resultado.Concluida; break; }
                        Volta++;
                    }
                    indice = (indice + 1) % Total;
                    t = cruz;
                }
                if (Estado == Resultado.Correndo) Tempo += (1f - t) * dt;
                else if (Estado == Resultado.Aguardando) espera += dt;
                if (Ativa && (Tempo >= 3600f || espera >= 600f)) Estado = Resultado.TempoEsgotado;
                anterior = atual;
            }
        }
    }
}
