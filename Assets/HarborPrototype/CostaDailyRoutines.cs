using UnityEngine;

namespace CostaLivre
{
    internal static class CostaDailyRoutines
    {
        internal readonly struct Profile
        {
            internal readonly int Id, VagaNaCosta;
            internal readonly Vector3 Home, Work, Leisure, Shelter;
            internal readonly bool NightShift;
            internal readonly float Speed;

            internal Profile(int id, Vector3 home, Vector3 work, Vector3 leisure, Vector3 shelter, bool night, int vagaNaCosta = -1)
            {
                Id = id; VagaNaCosta = vagaNaCosta; Home = home; Work = work; Leisure = leisure; Shelter = shelter; NightShift = night;
                Speed = 1.35f + (CostaCitizenRules.Hash(id) % 61) * .01f;
            }

            internal Vector3 Point(CostaCitizenGoal goal) => goal switch
            {
                CostaCitizenGoal.Work => Work, CostaCitizenGoal.Leisure => Leisure,
                CostaCitizenGoal.Shelter => Shelter, _ => Home
            };
        }

        // Cadastro lógico separado das 12/16/22 vagas visuais. A ordem de Active não participa da identidade.
        internal static readonly Profile[] Profiles = BuildProfiles();

        private static Profile[] BuildProfiles()
        {
            var profiles = new Profile[CostaDensidadeDaCidade.PerfisOriginais + CostaDensidadeDaCidade.PerfisExtras];
            Vector3[] services = { CostaCity.Hotel, CostaCity.Jeweler, CostaCity.Museum, CostaCity.Electronics };
            for (int region = 0; region < 4; region++)
                for (int resident = 0; resident < 16; resident++)
                {
                    int id = region * 16 + resident + 1;
                    float offset = (resident % 4 - 1.5f) * 1.1f;
                    Vector3 home, work, leisure, shelter;
                    if (region == 0)
                    {
                        home = CostaCity.Estate[resident % CostaCity.Estate.Length] + new Vector3(offset, .04f, -3.6f);
                        work = services[(resident / 4) % services.Length] + new Vector3(offset, .04f, -3.5f);
                        leisure = resident % 2 == 0 ? CostaCity.ParkGate + new Vector3(offset, .04f, -2f)
                            : CostaInteriorPlan.Cafe + new Vector3(offset, .04f, -3.5f);
                        shelter = services[(resident / 4) % services.Length] + new Vector3(offset, .04f, .9f);
                    }
                    else
                    {
                        float z = CostaCity.Districts[region - 1].Center;
                        bool east = resident >= 8;
                        int block = resident % 3;
                        float x = east ? -4f + block * 16f : -91f + block * 16f;
                        home = new Vector3(x + offset, .04f, z - 46.5f - block);
                        work = east ? new Vector3(9f + block * 9f + offset, .04f, z - 15f)
                            : new Vector3((region == 1 ? -69f : region == 2 ? -73f : -72f) + offset, .04f, z + 5.5f);
                        leisure = east ? new Vector3(39f + offset, .04f, z + 7.4f)
                            : new Vector3(-51f + offset, .04f, z - 7.4f);
                        shelter = east ? new Vector3(x + offset, .04f, home.z + 1.1f)
                            : work + Vector3.forward * 4f;
                    }
                    profiles[id - 1] = new Profile(id, home, work, leisure, shelter, region == 3 && resident % 3 != 0,
                        CostaSantaLuzAgenda.VizinhoCosteiro(id));
                }
            // IDs acima do cadastro histórico são moradores exclusivamente do solo.
            // Os seis núcleos dão origem e destino distintos sem ocupar o asfalto.
            for (int i = 0; i < CostaDensidadeDaCidade.PerfisExtras; ++i)
            {
                int onda = i / 48;
                int grupo = (i / 8) % 6, pessoa = i % 8;
                float faixa = (pessoa % 4 - 1.5f) * .94f + onda * .55f;
                float linha = pessoa / 4 * 2.45f + onda * 1.15f;
                Vector3 casa, trabalho, lazer, abrigo;
                switch (grupo)
                {
                    case 0:
                        casa = new(-120.15f + faixa, .04f, -23.35f + linha);
                        trabalho = new(-120.2f + faixa, .04f, -9.2f + linha);
                        lazer = new(-118.9f + faixa, .04f, -16.8f - linha);
                        abrigo = new(-123f + faixa, .04f, -7f + linha);
                        break;
                    case 1:
                        casa = new(-75f + faixa, 1.24f, -40f + linha * .2f);
                        trabalho = new(-75f + faixa, .04f, -26.5f + linha);
                        lazer = new(-75f + faixa, .04f, -14f + linha);
                        abrigo = new(-75f + faixa, .04f, -21f + linha);
                        break;
                    case 2:
                        casa = CostaCity.Largos[0].Chegada + new Vector3(faixa, .04f, -1.5f - linha);
                        trabalho = CostaInteriorPlan.Cafe + new Vector3(faixa, .04f, -3.5f - linha);
                        lazer = CostaCity.ParkGate + new Vector3(faixa, .04f, -2f - linha);
                        abrigo = trabalho + Vector3.back * 1.45f;
                        break;
                    default:
                        float centro = CostaCity.Districts[grupo - 3].Center;
                        casa = new(-89f + faixa, .04f, centro - 46.5f - linha);
                        trabalho = new(9f + faixa, .04f, centro - 15f - linha);
                        lazer = new(42f + faixa, .04f, centro + 9.2f + linha);
                        abrigo = trabalho + Vector3.back * 1.6f;
                        break;
                }
                int id = CostaDensidadeDaCidade.PerfisOriginais + i + 1;
                profiles[id - 1] = new Profile(id, casa, trabalho, lazer, abrigo, pessoa % 4 == 0, -1);
            }
            return profiles;
        }

        internal static Vector3 ActivitySpot(Profile p, CostaCitizenGoal goal, float hour, bool weekend)
        {
            if (p.Id > CostaDensidadeDaCidade.PerfisOriginais) return p.Point(goal);
            int region = (p.Id - 1) / 16;
            float offset = ((p.Id - 1) % 4 - 1.5f) * 1.15f;
            // A Linha 02 mantém os destinos do porto. No intervalo da tarde,
            // os demais moradores podem ocupar os três largos sem novas vagas.
            if (region == 0 && goal == CostaCitizenGoal.Leisure && !CostaVidaDaOrla.Morador(p.Id) &&
                hour >= 12f && hour < (weekend ? 19f : 16f))
            {
                // Não usar id % 3: o comércio já desvia esses perfis para lojas.
                int praca = ((p.Id - 1) / 4) % CostaCity.Largos.Length;
                // O quarto grupo regressa à fonte. Usa o filete externo,
                // sem reivindicar o mesmo ponto dos quatro primeiros.
                float deslocamento = p.Id > 12 ? (offset < 0 ? -3.52f : 3.52f) + offset*.78f : offset;
                return CostaCity.Largos[praca].Chegada + new Vector3(deslocamento,.04f,1.20f);
            }
            if (region == 1 && (p.Id % 3 != 0))
            {
                float z = CostaCity.Districts[0].Center;
                if (goal == CostaCitizenGoal.Leisure && hour >= 9f && hour < 18f && (weekend || p.Id % 2 == 0))
                    return new Vector3(42f + offset, .04f, z + 17.5f + p.Id % 3 * 3.2f);
                if (goal == CostaCitizenGoal.Leisure && CostaCitizenRules.InWindow(hour, 18f, 1f))
                    return new Vector3(-51f + offset, .04f, z + 6.5f);
                if (goal == CostaCitizenGoal.Work && hour > 6f && hour < 11f && p.Id % 4 == 0)
                    return new Vector3(-66f + offset, .04f, z + 5.2f);
            }
            if (goal == CostaCitizenGoal.Leisure && weekend && region > 0 &&
                CostaCitizenRules.InWindow(hour, 10f, 18f))
                return p.Leisure + new Vector3(offset, 0f, region == 3 ? -2.6f : 2.8f);
            return p.Point(goal);
        }

        internal static Vector3 Endereco(Profile p, CostaCompromisso turno, float hora, bool fimDeSemana)
        {
            // Distribuir o lazer por calçadas existentes, fora dos canteiros,
            // chafarizes e letreiros. A chegada precisa passar por FindPoint/Plan.
            if (p.Id > CostaDensidadeDaCidade.PerfisOriginais) return p.Point(turno.Meta);
            int bairro = (p.Id - 1) / 16;
            int indice = (p.Id - 1) % 16;
            float lado = (indice % 4 - 1.5f) * 1.12f;
            if (turno.Periodo == CostaPeriodo.Passeio)
            {
                if (bairro == 0) return CostaCity.ParkGate + new Vector3(lado, .04f, -2f - indice / 4 * 1.2f);
                float z = CostaCity.Districts[bairro - 1].Center;
                // Calado tem orla, enquanto Vértice e Costa Rosa possuem alamedas.
                if (bairro == 1) return new Vector3(44.7f + indice % 2 * 1.2f, .08f, z + 7f + indice / 2 * 2.6f);
                return new Vector3(42f + indice % 2, .04f, z + 14f + indice / 2 * 4.8f);
            }
            if (turno.Periodo == CostaPeriodo.Praca)
            {
                if (bairro == 0)
                    return CostaCity.Largos[indice % CostaCity.Largos.Length].Chegada +
                        new Vector3((indice / 3 - 2.5f) * 1.12f, .04f, .22f);
                float z = CostaCity.Districts[bairro - 1].Center;
                if (bairro == 1) return new Vector3(9f + indice % 4 * 4.5f, .04f, z - 7.4f - indice / 4);
                return new Vector3(12f + lado * 2f, .08f, z - 10f - indice / 4 * .95f);
            }
            return ActivitySpot(p, turno.Meta, hora, fimDeSemana);
        }

        internal static Vector3 TarefaLocal(Profile perfil, CostaCompromisso turno, int visita,
            Vector3 ponto, bool linha02)
        {
            int parte = (visita + perfil.Id) & 3;
            if (parte == 0) return ponto;
            float lado = parte == 1 ? 1f : parte == 3 ? -1f : 0f;
            if (linha02) return ponto + new Vector3(lado * .34f, 0f, .12f);
            if (turno.Periodo == CostaPeriodo.Passeio)
                return ponto + new Vector3(0f, 0f, (parte == 2 ? 1 : parte == 1 ? 2 : -1) * 1.35f);
            float alcance = turno.Meta == CostaCitizenGoal.Work ? .64f : 1.12f;
            return ponto + new Vector3(lado * alcance, 0f, parte == 2 ? -alcance : .45f);
        }

        internal static Vector3 PreferredSpot(int npcIndex, float hour)
        {
            Profile profile = Profiles[(int)((uint)npcIndex % (uint)Profiles.Length)];
            return profile.Point(CostaCitizenRules.ScheduledGoal(profile.Id, hour, profile.NightShift));
        }

        internal static void Tick(System.Collections.Generic.List<CostaNpcReactions> npcs, float hour)
        {
            // Compatibilidade com HarborRun antigo. Nunca mover a lista global: contém polícia,
            // reféns e gangues. LivingWorld consulta a agenda dos seus próprios cidadãos.
        }
    }
}
