namespace CostaLivre
{
    // A preferência só reordena as três consultas: cada candidato continua
    // dependendo de uma passagem livre no mundo, inclusive ao mudar de face.
    internal struct CostaDeslizeCobertura
    {
        private int ladoAnterior, preferenciaAnterior;
        private float conservarAte;

        internal static bool Sair(float intensidade2, float afastamento) =>
            afastamento > .13f && afastamento * afastamento > .19f * intensidade2;

        internal static bool ConservarCanto(float entreNormais, float afastamento, float intensidade2) =>
            entreNormais >= -.12f && !Sair(intensidade2, afastamento);

        internal readonly int Candidato(int tentativa, float ombro, float agora)
        {
            // O produto vetorial com a normal que aponta PARA o jogador é
            // inverso ao eixo direito da câmera. Não inverter o código da rede.
            int preferido = ombro < 0f ? 1 : -1;
            int primeiro = ladoAnterior != 0 && preferido == preferenciaAnterior &&
                agora < conservarAte ? ladoAnterior : preferido;
            int segundo = primeiro == preferido ? 2 : preferido;
            // A soma da permutação (-1, 1, 2) é sempre dois.
            return tentativa == 0 ? primeiro : tentativa == 1 ? segundo : 2 - primeiro - segundo;
        }

        internal void Confirmar(int lado, float ombro, float agora)
        {
            int preferido = ombro < 0f ? 1 : -1;
            if (ladoAnterior != lado || preferenciaAnterior != preferido || agora >= conservarAte)
                conservarAte = agora + .16f;
            ladoAnterior = lado;
            preferenciaAnterior = preferido;
        }
    }
}
