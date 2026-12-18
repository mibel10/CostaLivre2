using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CostaLivre
{
    // Local authoring data only. No scripts, rewards, or host commands come from drafts.
    internal sealed class CostaCriacaoMissoes23
    {
        internal const int Maximo = 12;
        internal const int Minimo = 2;
        internal enum Objetivo : byte { Chegar, Observar }
        internal enum Resultado : byte { Nenhum, Objetivo, Concluida, Esgotada, Cancelada }
        internal readonly struct Marco
        {
            internal readonly float X, Y, Z;
            internal readonly Objetivo Tipo;
            internal Marco(float x, float y, float z, Objetivo tipo)
            {
                X = x; Y = y; Z = z; Tipo = tipo;
            }
        }

        private static readonly int[] tempos = { 0, 60, 120, 180, 300, 600 };
        private readonly List<Marco> pontos = new(Maximo);
        private Marco[] emTeste;
        private int duracaoDoTeste;
        private float permanencia;
        internal int Tempo { get; private set; }
        internal float Decorrido { get; private set; }
        internal int Proximo { get; private set; }
        internal int TotalEmTeste => emTeste?.Length ?? 0;
        internal bool Ativa => emTeste != null;
        internal Resultado Ultimo { get; private set; }
        internal int Quantidade => pontos.Count;
        internal int LimiteEmTeste => duracaoDoTeste;
        internal int SegundoDeObservacao => (int)Math.Floor(permanencia);
        internal Marco Este(int i) => pontos[i];
        internal Marco Alvo => emTeste[Proximo];

        internal void CiclarTempo() => Tempo = tempos[(Array.IndexOf(tempos, Tempo) + 1) % tempos.Length];
        internal bool Adicionar(Marco m)
        {
            if (pontos.Count >= Maximo || !CoordenadasValidas(m)) return false;
            foreach (Marco a in pontos)
            {
                float dx = a.X - m.X, dz = a.Z - m.Z;
                if (dx * dx + dz * dz < 36f) return false;
            }
            pontos.Add(m);
            return true;
        }
        internal bool Remover(int i)
        {
            if ((uint)i >= (uint)pontos.Count) return false;
            pontos.RemoveAt(i);
            return true;
        }
        internal bool Mover(int i, int delta)
        {
            if (delta != -1 && delta != 1 || (uint)i >= (uint)pontos.Count ||
                (uint)(i + delta) >= (uint)pontos.Count) return false;
            (pontos[i], pontos[i + delta]) = (pontos[i + delta], pontos[i]);
            return true;
        }
        internal void Limpar()
        {
            pontos.Clear();
            Tempo = 0;
        }

        private static bool CoordenadasValidas(Marco m) =>
            float.IsFinite(m.X) && float.IsFinite(m.Y) && float.IsFinite(m.Z) &&
            Math.Abs(m.X) <= 5000f && Math.Abs(m.Z) <= 5000f && m.Y >= -12f && m.Y <= 360f &&
            m.Tipo is Objetivo.Chegar or Objetivo.Observar;

        internal bool Comecar()
        {
            if (Ativa || pontos.Count < Minimo) return false;
            emTeste = pontos.ToArray();
            duracaoDoTeste = Tempo;
            Proximo = 0;
            Decorrido = 0;
            permanencia = 0;
            Ultimo = Resultado.Nenhum;
            return true;
        }

        internal Resultado Passo(float dt, float x, float y, float z, bool aPe)
        {
            if (!Ativa || !float.IsFinite(dt) || dt <= 0f) return Resultado.Nenhum;
            dt = Math.Min(dt, .25f);
            Decorrido += dt;
            if (duracaoDoTeste > 0 && Decorrido >= duracaoDoTeste) return Terminar(Resultado.Esgotada);
            var alvo = Alvo;
            float dx = x - alvo.X, dz = z - alvo.Z;
            if (!aPe || !float.IsFinite(y) || Math.Abs(y - alvo.Y) > 1.7f ||
                !float.IsFinite(dx) || !float.IsFinite(dz) || dx * dx + dz * dz > 6.25f)
            {
                permanencia = 0f;
                return Resultado.Nenhum;
            }
            if (alvo.Tipo == Objetivo.Observar && (permanencia += dt) < 3f) return Resultado.Nenhum;
            permanencia = 0f;
            if (++Proximo == emTeste.Length) return Terminar(Resultado.Concluida);
            return Resultado.Objetivo;
        }

        internal Resultado Cancelar() => !Ativa ? Resultado.Nenhum : Terminar(Resultado.Cancelada);
        private Resultado Terminar(Resultado resultado)
        {
            emTeste = null;
            permanencia = 0;
            return Ultimo = resultado;
        }

        // Compact, versioned and culture-independent. Input size checked before splits.
        internal string Gravar()
        {
            var s = new StringBuilder(24 + pontos.Count * 61);
            s.Append("M23|").Append(Tempo.ToString(CultureInfo.InvariantCulture));
            foreach (Marco p in pontos)
                s.Append('|').Append(((byte)p.Tipo).ToString(CultureInfo.InvariantCulture))
                    .Append(',').Append(p.X.ToString("R", CultureInfo.InvariantCulture))
                    .Append(',').Append(p.Y.ToString("R", CultureInfo.InvariantCulture))
                    .Append(',').Append(p.Z.ToString("R", CultureInfo.InvariantCulture));
            return s.ToString();
        }

        internal static bool TentarLer(string texto, out CostaCriacaoMissoes23 leitura)
        {
            leitura = null;
            if (string.IsNullOrEmpty(texto) || texto.Length > 1100) return false;
            string[] blocos = texto.Split('|');
            if (blocos.Length < 2 || blocos.Length > Maximo + 2 || blocos[0] != "M23" ||
                !int.TryParse(blocos[1], NumberStyles.None, CultureInfo.InvariantCulture, out int tempo) ||
                Array.IndexOf(tempos, tempo) < 0) return false;
            var novo = new CostaCriacaoMissoes23 { Tempo = tempo };
            for (int i = 2; i < blocos.Length; i++)
            {
                string[] itens = blocos[i].Split(',');
                if (itens.Length != 4 || !byte.TryParse(itens[0], NumberStyles.None, CultureInfo.InvariantCulture, out byte tipo) ||
                    !float.TryParse(itens[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ||
                    !float.TryParse(itens[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) ||
                    !float.TryParse(itens[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z) ||
                    !novo.Adicionar(new Marco(x, y, z, (Objetivo)tipo))) return false;
            }
            leitura = novo;
            return true;
        }
    }
}
