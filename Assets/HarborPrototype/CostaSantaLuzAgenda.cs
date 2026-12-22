namespace CostaLivre
{
    // Agenda determinística: os IDs, slots e snapshots continuam sendo os da população existente.
    // O host decide os passos online; a réplica só recebe a posição e a atividade antigas.
    internal static class CostaSantaLuzAgenda
    {
        internal enum Cena { Nenhuma, Praia, Orla, Recolhimento, Feira }

        internal static int VizinhoCosteiro(int id) => id switch
        {
            3 => 0, 5 => 1, 6 => 2, 9 => 3, 10 => 4, 12 => 5, 13 => 6, 15 => 7,
            _ => -1
        };

        internal static Cena Agenda(int id, float hora, bool folga, bool chuvaNaCosta, ref CostaCompromisso turno)
        {
            int vaga = VizinhoCosteiro(id);
            if (vaga < 0) return Cena.Nenhuma;
            float atraso = (vaga % 4) * .16f;
            // Horários escalonados: frequentadores locais não viram a mesma multidão a cada hora.
            bool vaiAPraia = folga
                ? CostaCitizenRules.InWindow(hora, 9.4f + atraso, 16.8f - atraso * .4f)
                : (vaga is 0 or 3 or 5 || turno.Periodo == CostaPeriodo.Intervalo) &&
                    CostaCitizenRules.InWindow(hora, 12f + atraso, 15.7f - atraso * .4f);
            if (vaiAPraia)
            {
                turno = new(chuvaNaCosta ? CostaPeriodo.Intervalo : CostaPeriodo.Passeio);
                return chuvaNaCosta ? Cena.Recolhimento : Cena.Praia;
            }
            bool vaiAOrla = (vaga != 2 && vaga != 6 || folga) &&
                CostaCitizenRules.InWindow(hora, 17.9f + atraso, (folga ? 1.3f : 23.7f) - atraso);
            if (vaiAOrla)
            {
                turno = new(chuvaNaCosta ? CostaPeriodo.Intervalo : CostaPeriodo.Praca);
                return chuvaNaCosta ? Cena.Recolhimento : Cena.Orla;
            }
            return Cena.Nenhuma;
        }

        internal static bool IrAFeira(int vaga, Cena costa, bool feiraAtiva, bool chuvaNaCosta,
            float chuvaNaRua, bool perigo) => feiraAtiva && !chuvaNaCosta && chuvaNaRua < .42f &&
            !perigo && vaga is 4 or 5 or 6 && costa is Cena.Nenhuma or Cena.Orla;

        internal static (float x, float z) NaFeira(int vaga) => (60.96f + (vaga % 2) * .60f, 63.55f + (vaga - 4) * 1.15f);

        // Âncoras no areal (fora da passadeira central, balizas, sombrinhas e do futebol).
        internal static (float x, float z) Praia(int vaga) => vaga switch
        {
            0 => (43.85f, 18.95f), 1 => (48.9f, 19.7f), 2 => (52.4f, 18.15f),
            3 => (55.3f, 19.8f), 4 => (58.95f, 19.3f), 5 => (63.65f, 18.8f),
            6 => (71.25f, 20.25f), _ => (74.65f, 19.45f)
        };

        internal static (float x, float z) Calcada(int vaga) => vaga < 4
            ? (39.2f + vaga * 3.1f, 37.45f)
            : (60.65f - (vaga % 2) * .66f, 53.55f + (vaga - 4) * 2.45f);

        internal static (float x, float z) Abrigo(int vaga, bool segundoTeto = false)
        {
            // Teto com collider da Linha 02 e sala da Sede. Não usar a marquise
            // de cenografia da entrega (apenas visual), nem a fila de uma missão.
            bool sede = (vaga >= 4) != segundoTeto;
            return sede ? (36.70f + (vaga % 4) * .86f, 43.64f)
                : (26.85f + (vaga % 4) * 1.30f, 36.49f);
        }

        internal static (float x, float z) Posto(int vaga) => vaga < 4
            ? (33.05f + vaga * 3.74f, 37.3f)
            : (60.57f - (vaga % 2) * .47f, 49.9f + (vaga - 4) * 1.91f);

        internal static (float x, float z) Residencia(int vaga) => (55.3f + vaga % 4 * 1.02f, 69.4f + vaga / 4 * 1.22f);

        internal static float RitmoDeAbrigo(bool veioDaPraia) => veioDaPraia ? 1.58f : 1.12f;

        internal struct TempoDaCosta
        {
            private bool molhado;
            private double secoDesde;
            private bool começouASecar;

            internal bool Atualizar(float chuva, double agora)
            {
                if (!CostaCitizenRules.Finite(chuva) || !CostaCitizenRules.Finite(agora)) return molhado;
                if (chuva >= .44f)
                {
                    molhado = true;
                    começouASecar = false;
                }
                else if (molhado)
                {
                    if (chuva >= .26f)
                        começouASecar = false;
                    else if (!começouASecar)
                    {
                        secoDesde = agora;
                        começouASecar = true;
                    }
                    else if (agora - secoDesde >= 6d)
                        molhado = começouASecar = false;
                }
                return molhado;
            }
        }

        internal enum FaseDeComercio { Fechado, Abrindo, Aberto, Fechando, Plantao }

        internal struct FasePorHora
        {
            private bool valida;
            private int bits,abre,fecha;
            private FaseDeComercio fase;
            internal FaseDeComercio Ler(float hora,int abertura,int fechamento)
            {
                int valor=System.BitConverter.SingleToInt32Bits(hora);
                if(!valida || bits!=valor || abre!=abertura || fecha!=fechamento)
                {
                    fase=Comercio(hora,abertura,fechamento);
                    (bits,abre,fecha,valida)=(valor,abertura,fechamento,true);
                }
                return fase;
            }
        }

        // Temperatura de cor por tipo de balcão; nenhum ponto de luz adicional.
        internal static (float R,float G,float B) CorDePendente(int local)=>local switch
        {
            0 => (1f,.80f,.60f), // hotel, acolhedor
            1 => (1f,.94f,.83f), // joalheria
            2 => (1f,.85f,.69f), // museu
            3 => (.83f,.93f,1f), // eletrônicos, neutro-frio
            4 => (.94f,.96f,1f), // atendimento público
            5 => (1f,.76f,.52f), // café
            _ => (1f,.80f,.60f)
        };

        internal static FaseDeComercio Comercio(float hora, int abre, int fecha)
        {
            if (abre == fecha) return FaseDeComercio.Plantao;
            if (!CostaCitizenRules.InWindow(hora, abre, fecha)) return FaseDeComercio.Fechado;
            float h = CostaCitizenRules.Hour(hora);
            if (CostaCitizenRules.Hour(h - abre) < .6f) return FaseDeComercio.Abrindo;
            if (CostaCitizenRules.Hour(fecha - h) <= .45f) return FaseDeComercio.Fechando;
            return FaseDeComercio.Aberto;
        }
    }
}
