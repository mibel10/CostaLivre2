using System;
using UnityEngine;

namespace CostaLivre.Scenarios
{
    [CreateAssetMenu(fileName = "WorldScenarioMasterRegistry", menuName = "Costa Livre/World Scenario Master Registry")]
    public sealed class WorldScenarioMasterRegistry : ScriptableObject
    {
        [Serializable]
        public struct ScenarioEntry
        {
            public int id;
            public string name;
            public string folder;
            public bool generated;
            public string notes;
        }

        public ScenarioEntry[] scenarios = new ScenarioEntry[]
        {
            new ScenarioEntry { id = 32, name = "Condominio de mansoes na encosta", folder = "ID_32_CondominioMansoes" },
            new ScenarioEntry { id = 33, name = "Conjunto habitacional com passarelas", folder = "ID_33_ConjuntoHabitacional" },
            new ScenarioEntry { id = 34, name = "Favela em morro com vielas e lajes", folder = "ID_34_FavelaMorro" },
            new ScenarioEntry { id = 37, name = "Estadio de futebol com estacionamento", folder = "ID_37_EstadioFutebol" },
            new ScenarioEntry { id = 39, name = "Shopping center com praca de alimentacao", folder = "ID_39_Shopping" },
            new ScenarioEntry { id = 51, name = "Praia badalada com quiosques", folder = "ID_51_PraiaQuiosques" },
            new ScenarioEntry { id = 151, name = "Boate VIP com fila e camarote", folder = "ID_151_BoateVIP" },
            new ScenarioEntry { id = 152, name = "Clube de strip-tease com neon", folder = "ID_152_ClubeStripTease" },
            new ScenarioEntry { id = 153, name = "Cassino clandestino em restaurante", folder = "ID_153_CassinoClandestino" },
            new ScenarioEntry { id = 173, name = "Estudio de emissora de TV", folder = "ID_173_EstudioTV" },
            new ScenarioEntry { id = 175, name = "Mansao de influenciador com festa", folder = "ID_175_MansaoInfluencer" },
            new ScenarioEntry { id = 207, name = "Evento dinamico carro em chamas", folder = "ID_207_CarroEmChamas" },
            new ScenarioEntry { id = 252, name = "Cobertura de luxo com garagem", folder = "ID_252_CoberturaLuxo" },
            new ScenarioEntry { id = 256, name = "Supermercado com corredores destrutiveis", folder = "ID_256_Supermercado" },
        };

        public static WorldScenarioMasterRegistry LoadOrCreate()
        {
            const string path = "Assets/_Project/Data/WorldScenarioMasterRegistry.asset";
            var reg = UnityEditor.AssetDatabase.LoadAssetAtPath<WorldScenarioMasterRegistry>(path);
            if (reg == null)
            {
                reg = CreateInstance<WorldScenarioMasterRegistry>();
                System.IO.Directory.CreateDirectory("Assets/_Project/Data");
                UnityEditor.AssetDatabase.CreateAsset(reg, path);
                UnityEditor.AssetDatabase.SaveAssets();
            }
            return reg;
        }
    }
}
