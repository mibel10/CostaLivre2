using System;

namespace CostaLivre
{
    internal struct CostaTutorialDaBalsa
    {
        internal enum Fase { Caminhar, Entrar, Dirigir, Parar, Encontrar, Concluido }
        internal const float Limite = 300f;
        internal const float RuaZ = 262f;
        internal const float DestinoX = 35f;
        internal Fase Etapa { get; private set; }
        internal float Tempo { get; private set; }
        internal bool Atrasado => Tempo >= Limite;
        internal float Restante => Math.Max(0, Limite - Tempo);
        internal int Marco { get; private set; }
        private float distancia;
        internal float ProximoX => Marco == 0 ? -15f : Marco == 1 ? 13f : DestinoX;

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
                else if (Marco >= 2 && encontrou) Etapa = Fase.Concluido;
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
                if (Math.Abs(x - DestinoX) < 9f && zDist < 8f && Math.Abs(velocidade) < 1.5f)
                    Etapa = Fase.Encontrar;
            }
            if (Etapa == Fase.Encontrar)
            {
                if (encontrou) Etapa = Fase.Concluido;
                else if (noEmprestado && (Math.Abs(x - DestinoX) >= 12f || zDist >= 10f)) Etapa = Fase.Parar;
            }
        }
    }
}
