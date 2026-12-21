using System;

namespace CostaLivre
{
    // Não concede dinheiro nem mexe na missão principal. Só a instalação
    // completa vira persistente; a caixa e o primeiro poste são temporários.
    internal struct CostaFeiraDoBeco
    {
        internal const float Raio = 1.65f;
        internal enum Etapa { Conversa, Bar, PrimeiroPoste, SegundoPoste }
        internal enum Resultado { Nada, Comecou, Pegou, PrimeiroAceso, Concluiu, FalhaAoGuardar, Cumprimento }

        internal Etapa Proximo { get; private set; }
        internal bool Ativa => Proximo != Etapa.Conversa;

        internal static bool Abre(float hora) => float.IsFinite(hora) &&
            hora is >= 0f and < 24f && (hora >= 18f || hora < 5f);

        internal static (float x, float y, float z) Ponto(Etapa etapa) => etapa switch
        {
            Etapa.Bar => (-120.85f, 0f, -9.2f),
            Etapa.PrimeiroPoste => (-118.1f, 0f, -16.8f),
            Etapa.SegundoPoste => (-118.1f, 0f, -23.35f),
            _ => (-118.1f, 0f, -12.8f)
        };

        internal static bool Perto(Etapa etapa, float x, float y, float z)
        {
            var p = Ponto(etapa);
            float dx = x - p.x, dz = z - p.z;
            return Math.Abs(y - p.y) <= .8f && dx * dx + dz * dz <= Raio * Raio;
        }

        internal void Cancelar() => Proximo = Etapa.Conversa;

        internal Resultado Usar(float x, float y, float z, bool acesa, Func<bool> guardar)
        {
            if (acesa)
            {
                Cancelar();
                return Perto(Etapa.Conversa, x, y, z) ? Resultado.Cumprimento : Resultado.Nada;
            }
            if (!Perto(Proximo, x, y, z)) return Resultado.Nada;
            switch (Proximo)
            {
                case Etapa.Conversa:
                    Proximo = Etapa.Bar;
                    return Resultado.Comecou;
                case Etapa.Bar:
                    Proximo = Etapa.PrimeiroPoste;
                    return Resultado.Pegou;
                case Etapa.PrimeiroPoste:
                    Proximo = Etapa.SegundoPoste;
                    return Resultado.PrimeiroAceso;
                default:
                    // A UI só confirma depois da gravação; se o disco estiver
                    // ocupado, conservar o primeiro poste e aceitar novo toque.
                    if (guardar?.Invoke() != true) return Resultado.FalhaAoGuardar;
                    Cancelar();
                    return Resultado.Concluiu;
            }
        }
    }
}
