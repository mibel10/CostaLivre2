namespace CostaLivre
{
    // Figurino e gesto são dados de apresentação. IDs, pool e pacote online
    // são os mesmos: a réplica deriva a aparência só do ID já recebido.
    internal static class CostaPessoasDaRua
    {
        internal const int AtlasCount = 20, CabeloCount = 16;
        internal enum Papel { Morador, Turista, Oficina, Quadra }
        internal enum Gesto { Nenhum, LembrancaDaOrla, ConferirBancada, DespedidaDaQuadra }

        internal static int AtlasIndex(int id) => (id - 1) % AtlasCount;
        internal static Papel Figurino(int id) => (AtlasIndex(id) + 1) switch
        {
            1 or 7 => Papel.Oficina,
            4 or 16 => Papel.Quadra,
            3 or 5 or 6 or 9 or 10 or 12 or 13 or 15 => Papel.Turista,
            _ => Papel.Morador
        };

        // As paletas de cinco e sete tons são reutilizadas por blocos.
        // Cada grupo visita todos os tons antes de repetir, em ordem
        // determinística; IDs e papéis continuam iguais na réplica.
        internal static int TomPorPerfil(int id, int total, int sal)
        {
            if (id < 1 || total is not (5 or 7)) return 0;
            int n = id - 1, grupo = n / total, posicao = n % total;
            uint ordem = CostaCitizenRules.Hash(unchecked(grupo + sal));
            int inicio = (int)(ordem % (uint)total);
            int passo = 1 + (int)((ordem >> 12) % (uint)(total - 1));
            return (inicio + passo * posicao) % total;
        }

        // Apenas perfis pares usam esta capa; dividir por dois evita
        // alias entre a seleção de usuários e a sequência de cores.
        internal static int TomDaCapa(int id) => TomPorPerfil(id > 0 ? (id >> 1) + (id & 1) : 1, 5, 83);

        internal static int Cabelo(int id)
        {
            int n = id - 1;
            return (n * 5 + n / 16) % CabeloCount;
        }

        internal static bool Treino(int id, float hora, bool folga) =>
            id is 4 or 16 && CostaCitizenRules.InWindow(hora,
                folga ? id == 4 ? 14.7f : 15.05f : id == 4 ? 16.2f : 16.55f,
                folga ? id == 4 ? 17.5f : 17.9f : id == 4 ? 17.7f : 18.1f);

        // Âncoras no corredor norte da quadra e na entrada leste coberta da
        // oficina, fora das cestas/elevador, sem Collider ou Raycast novos.
        // Mesmo FindPoint/Plan, mesma prioridade de abrigo e perigo.
        internal static bool PontoSolo(int id, CostaCitizenGoal goal, float hora, bool folga, out float x, out float z)
        {
            if (id is 1 or 7 && goal == CostaCitizenGoal.Work)
            {
                (x, z) = id == 1 ? (-39.4f, 50f) : (-39.4f, 52f);
                return true;
            }
            if (goal == CostaCitizenGoal.Leisure && Treino(id, hora, folga))
            {
                (x, z) = id == 4 ? (-97.45f, -14.35f) : (-94.55f, -14.65f);
                return true;
            }
            x = z = 0f;
            return false;
        }

        internal static Gesto Possivel(int id, CostaCitizenActivity tarefa, float velocidade)
        {
            return Figurino(id) switch
            {
                Papel.Turista when tarefa == CostaCitizenActivity.Leisure &&
                    velocidade <= .08f => Gesto.LembrancaDaOrla,
                Papel.Oficina when tarefa == CostaCitizenActivity.Working &&
                    velocidade <= .08f => Gesto.ConferirBancada,
                Papel.Quadra when (tarefa is CostaCitizenActivity.GoingToLeisure or
                    CostaCitizenActivity.GoingToWork or CostaCitizenActivity.ReturningHome) &&
                    velocidade > .08f => Gesto.DespedidaDaQuadra,
                _ => Gesto.Nenhum
            };
        }

        internal static Gesto Contexto(Gesto gesto, float x, float y, float z)
        {
            if (!(y >= -.35f && y <= 1.25f)) return Gesto.Nenhum;
            return gesto switch
            {
                Gesto.LembrancaDaOrla when x is >= 26f and <= 75f && z is >= 17.7f and <= 66.5f => gesto,
                Gesto.ConferirBancada when x is >= -44f and <= -36.6f && z is >= 47.7f and <= 54.3f => gesto,
                Gesto.DespedidaDaQuadra when x is >= -105f and <= -87f && z is >= -15.6f and <= -6.7f => gesto,
                _ => Gesto.Nenhum
            };
        }
    }
}
