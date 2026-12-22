using System;

namespace CostaLivre
{
    // Estado local e temporário: só credita a recompensa depois da confirmação no mirante.
    internal struct CostaBandejaDoMorro
    {
        internal const int Total = 4;
        internal enum Desfecho { Nenhum, Derramou, Acabou }
        private float risco, vxAnterior, vzAnterior;
        private bool agitando, virando;
        internal bool Ativa { get; private set; }
        internal bool Treino { get; private set; }
        internal int Copos { get; private set; }
        internal float Risco => risco;
        internal int Gorjeta => Treino ? 0 : Copos switch { 4 => 90, 3 => 65, 2 => 40, 1 => 20, _ => 0 };

        internal static (float x, float y, float z) Saida => (-96f, .0f, -32f);
        internal static (float x, float y, float z) Destino =>
            (CostaPlantaAltoDaMare.MiranteX, CostaPlantaAltoDaMare.MiranteY, CostaPlantaAltoDaMare.MiranteZ);

        internal static (float x, float y, float z) PontoGuia(float x, float y, float z)
        {
            if (y >= 6.93f && z < -67.5f) return Destino;
            float viela = x < Saida.x ? CostaPlantaAltoDaMare.VielaOeste : CostaPlantaAltoDaMare.VielaLeste;
            // São os planos secos após cada rampa, acima dos quais outra
            // seta escolhida só por z poderia apontar para o pé do terreno.
            if (y < 1.02f) return (viela, 1.2f, -40f);
            if (y < 2.49f) return (viela, 2.7f, -49f);
            if (y < 3.98f) return (viela, 4.2f, -57.5f);
            if (y < 5.34f) return (viela, 5.55f, -65.6f);
            return (viela, 7.25f, -73.6f);
        }

        internal static bool Perto((float x, float y, float z) p, float x, float y, float z, float raio)
        {
            float dx = p.x - x, dz = p.z - z;
            return Math.Abs(p.y - y) <= .76f && dx * dx + dz * dz <= raio * raio;
        }

        internal void Iniciar(bool treino = false)
        {
            this = default;
            Treino = treino;
            Ativa = true;
            Copos = Total;
        }

        internal void Cancelar() => this = default;
        internal void PausarAmostra()
        {
            vxAnterior = vzAnterior = 0f;
            virando = false;
        }

        internal Desfecho Avancar(float dt, float vx, float vz, bool agitou)
        {
            if (!Ativa || !float.IsFinite(dt) || dt <= 0f || !float.IsFinite(vx) || !float.IsFinite(vz))
                return Desfecho.Nenhum;
            dt = Math.Min(.10f, dt);
            vx = Math.Clamp(vx, -15f, 15f);
            vz = Math.Clamp(vz, -15f, 15f);
            float quadrado = vx * vx + vz * vz;
            float anterior = vxAnterior * vxAnterior + vzAnterior * vzAnterior;
            float dot = vx * vxAnterior + vz * vzAnterior;
            bool virou = quadrado > 3.25f * 3.25f && anterior > 3.25f * 3.25f &&
                (dot <= 0f || dot * dot < .60f * quadrado * anterior);
            vxAnterior = vx;
            vzAnterior = vz;

            // Uma manobra não derrama a cada frame. Corrida prolongada,
            // porém, acumula instabilidade até o próximo copo.
            if (agitou && !agitando) risco += 1f;
            if (virou && !virando && !agitou) risco += .33f;
            agitando = agitou;
            virando = virou;
            if (quadrado > 4.55f * 4.55f && !agitou)
                risco += Math.Min(2.33f, ((float)Math.Sqrt(quadrado) - 4.55f) * .68f) * dt;
            else if (!agitou && !virou && quadrado <= 4.26f * 4.26f && risco < 1f)
                risco = Math.Max(0f, risco - (quadrado < 2.6f * 2.6f ? .77f : .21f) * dt);

            if (risco < 1f) return Desfecho.Nenhum;
            risco -= 1f;
            Copos--;
            if (Copos > 0) return Desfecho.Derramou;
            Cancelar();
            return Desfecho.Acabou;
        }

        internal bool Entregar(Func<int, bool> creditar)
        {
            if (!Ativa || Copos <= 0) return false;
            if (!Treino && (Gorjeta <= 0 || creditar == null || !creditar(Gorjeta))) return false;
            Cancelar();
            return true;
        }
    }
}
