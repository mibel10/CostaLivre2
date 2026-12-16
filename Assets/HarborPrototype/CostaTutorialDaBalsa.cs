using System;

namespace CostaLivre
{
    internal struct CostaTutorialDaBalsa
    {
        internal enum Fase { Caminhar, Entrar, Dirigir, Parar, Encontrar, Concluido }
        internal const float Limite = 300f;
        internal const float RuaZ = 262f;
        internal const float DestinoX = 35f;
        internal const float DudaX = 38.4f, DudaZ = 257.75f;
        internal Fase Etapa { get; private set; }
        internal float Tempo { get; private set; }
        internal bool Atrasado => Tempo >= Limite;
        internal float Restante => Math.Max(0, Limite - Tempo);
        internal int Marco { get; private set; }
        private float distancia;
        internal float ProximoX => Marco == 0 ? -15f : Marco == 1 ? 13f : DestinoX;

        private static bool AoAlcance(float x, float z, float raio)
        {
            float dx = x - DudaX, dz = z - DudaZ;
            return dx * dx + dz * dz <= raio * raio;
        }

        private static bool NaMarca(float x, float z, float velocidade) =>
            Math.Abs(x - DestinoX) < 9f && Math.Abs(z - RuaZ) < 8f &&
            Math.Abs(velocidade) < 1.5f && AoAlcance(x, z, 9f);

        // O aviso e a ação usam a mesma área. No controle e no toque, o
        // botão de conversa também serve para sair do carro fora dela.
        internal bool PodeChamar(float x, float z, float velocidade, bool noEmprestado) =>
            noEmprestado ? (Etapa is Fase.Parar or Fase.Encontrar) && NaMarca(x, z, velocidade)
                : (Etapa is Fase.Entrar or Fase.Encontrar) && Marco >= 2 && AoAlcance(x, z, 4f);

        internal void Avancar(float dt, float x, float z, float metros, float velocidade,
            bool noEmprestado, bool pertoDoCarro, bool encontrou)
        {
            if (!float.IsFinite(dt) || dt <= 0 || !float.IsFinite(x) || !float.IsFinite(z) ||
                !float.IsFinite(metros) || !float.IsFinite(velocidade) || Etapa == Fase.Concluido) return;
            Tempo = Math.Min(Limite, Tempo + dt);
            if (Etapa == Fase.Caminhar)
            {
                if (!noEmprestado) distancia += Math.Clamp(metros, 0, 2);
                if (distancia >= .7f || pertoDoCarro) Etapa = Fase.Entrar;
            }
            if (Etapa == Fase.Entrar)
            {
                if (noEmprestado) Etapa = Marco >= 2 ? Fase.Parar : Fase.Dirigir;
                else if (encontrou && PodeChamar(x, z, velocidade, false)) Etapa = Fase.Concluido;
            }
            float zDist = Math.Abs(z - RuaZ);
            if (Etapa == Fase.Dirigir)
            {
                if (!noEmprestado) { Etapa = Fase.Entrar; return; }
                // A rua não é um corredor de anéis: chegar pela próxima
                // esquina é válido, inclusive com uma atualização atrasada.
                if (zDist < 11f)
                {
                    if (x >= -18f) Marco = Math.Max(Marco, 1);
                    if (x >= 10f) Marco = 2;
                }
                if (Marco == 2) Etapa = Fase.Parar;
            }
            if (Etapa == Fase.Parar)
            {
                if (!noEmprestado) { Etapa = Fase.Entrar; return; }
                if (NaMarca(x, z, velocidade)) Etapa = Fase.Encontrar;
            }
            if (Etapa == Fase.Encontrar)
            {
                if (noEmprestado && !NaMarca(x, z, velocidade)) Etapa = Fase.Parar;
                else if (encontrou && PodeChamar(x, z, velocidade, noEmprestado)) Etapa = Fase.Concluido;
            }
        }
    }
}
