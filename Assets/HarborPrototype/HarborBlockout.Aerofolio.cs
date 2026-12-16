using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private TintasDeAsa tintasDeAsa;

        // As cores RGB da oficina não são uma paleta finita de cenário.
        // Só as tintas Standard nascidas aqui são candidatas a reúso.
        private sealed class TintasDeAsa
        {
            private readonly List<(Renderer Dono, Color Cor)> asas = new();
            private readonly Dictionary<Color, int> referencias = new();
            private readonly Stack<Material> reserva = new();

            // Uma consulta normal pode abastecer um lote, mesmo sem Renderer.
            // A partir daí a chave pertence ao mapa até ReleaseMaterials.
            internal void Fixar(Color cor) => referencias.Remove(cor);

            internal Material Obter(HarborBlockout mapa, Renderer dono, Color cor)
            {
                // Só ao trocar os acessórios. Acessório inativo, prévia oculta
                // e Destroy adiado ainda contam até a Unity invalidar o Renderer.
                for (int i = asas.Count - 1; i >= 0; --i)
                {
                    var anterior = asas[i];
                    if (anterior.Dono != null) continue;
                    asas[i] = asas[asas.Count - 1];
                    asas.RemoveAt(asas.Count - 1);
                    if (!referencias.TryGetValue(anterior.Cor, out int n)) continue;
                    if (n > 1)
                    {
                        referencias[anterior.Cor] = n - 1;
                        continue;
                    }

                    referencias.Remove(anterior.Cor);
                    var antiga = (anterior.Cor, Finish.Standard);
                    reserva.Push(mapa.palette[antiga]);
                    mapa.palette.Remove(antiga);
                }

                var chave = (cor, Finish.Standard);
                if (mapa.palette.TryGetValue(chave, out var tinta))
                {
                    if (!referencias.TryGetValue(cor, out int n)) return tinta;
                    referencias[cor] = n + 1;
                }
                else
                {
                    tinta = reserva.Count == 0 ? null : reserva.Pop();
                    if (tinta == null)
                        tinta = mapa.SolidMaterial(cor, Finish.Standard);
                    else
                    {
                        // Mesmo mapa, shader e acabamento. Só varia a cor.
                        tinta.color = cor;
                        mapa.palette.Add(chave, tinta);
                    }
                    referencias.Add(cor, 1);
                }
                asas.Add((dono, cor));
                return tinta;
            }

            internal void LiberarReserva()
            {
                // As demais tintas continuam sob responsabilidade da paleta.
                while (reserva.Count > 0) Object.Destroy(reserva.Pop());
                referencias.Clear();
                asas.Clear();
            }
        }
    }
}
