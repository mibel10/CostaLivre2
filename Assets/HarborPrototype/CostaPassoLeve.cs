namespace CostaLivre
{
    internal static class CostaPassoLeve
    {
        internal static bool CorridaAnalogica(bool habilitado, bool leve, bool comBandeja) =>
            habilitado && !leve && !comBandeja;

        internal static float Velocidade(float normal, bool leve, bool soloNoChao,
            bool correndo, bool agachado, bool mirando, bool rolando, bool deslizando, bool impacto) =>
            leve && soloNoChao && !correndo && !agachado && !mirando && !rolando && !deslizando && !impacto
                ? normal * .64f : normal;
    }
}
