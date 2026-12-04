namespace CostaLivre
{
    internal sealed class CostaLatenciaSala
    {
        private const float Intervalo = 2f;
        private const float LimiteResposta = 6f;
        private const float ValidadeDaAmostra = 8f;
        private float proxima, enviadaAt, recebidaAt, milissegundos;
        private int sequencia;
        private bool aguardando, temAmostra;

        internal bool Preparar(float agora, out int identificador)
        {
            identificador = 0;
            if (!float.IsFinite(agora) || agora < proxima || aguardando && agora - enviadaAt < LimiteResposta)
                return false;
            sequencia = sequencia == int.MaxValue ? 1 : sequencia + 1;
            identificador = sequencia;
            enviadaAt = agora;
            proxima = agora + Intervalo;
            aguardando = true;
            return true;
        }

        internal void Receber(int identificador, float agora)
        {
            float decorrido = agora - enviadaAt;
            if (!aguardando || identificador != sequencia || !float.IsFinite(decorrido) ||
                decorrido < 0f || decorrido > LimiteResposta)
                return;
            aguardando = false;
            float medida = decorrido * 1000f;
            // Smooth live RTT samples, but never carry an expired sample into a new estimate.
            milissegundos = Amostra(agora).HasValue ? milissegundos + (medida - milissegundos) * .35f : medida;
            recebidaAt = agora;
            temAmostra = true;
        }

        internal float? Amostra(float agora) =>
            temAmostra && agora >= recebidaAt && agora - recebidaAt <= ValidadeDaAmostra ? milissegundos : null;

        internal void Limpar()
        {
            aguardando = temAmostra = false;
            proxima = 0;
        }
    }
}
