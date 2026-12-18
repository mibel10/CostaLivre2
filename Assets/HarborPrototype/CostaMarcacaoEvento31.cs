namespace CostaLivre
{
    // O GPS de um evento é opt-in e só vale naquela ocorrência. O ponto
    // do mapa nunca vira automaticamente um objetivo de campanha.
    internal struct CostaMarcacaoEvento31
    {
        private (int Sequencia, int Tipo, bool Sala, float X, float Y, float Z)? atual, marcado;
        internal (int Sequencia, int Tipo, bool Sala, float X, float Y, float Z)? Atual => atual;
        internal bool Marcado => marcado.HasValue;

        internal bool Atualizar(CostaEventoCidadeFrame quadro, bool sala)
        {
            atual = quadro?.tipo > 0 && quadro.restante > 0f && CostaEventosCidadeRegras.ValidarQuadro(quadro)
                ? (quadro.sequence, quadro.tipo, sala, quadro.x, quadro.y, quadro.z) : null;
            if (!marcado.HasValue || marcado == atual)
                return false;
            marcado = null;
            return true;
        }

        internal bool Marcar()
        {
            marcado = atual;
            return marcado.HasValue;
        }

        internal void LimparMarcacao() => marcado = null;
    }
}
