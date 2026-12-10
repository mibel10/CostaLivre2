using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using CostaLivre.Scenarios;

namespace CostaLivre.Scenarios.Editor
{
    public static class Scenario_Generators_Remaining
    {
        static Material M(string n, Color c, float met = 0f, float sm = 0.5f, Color? em = null, bool transparent = false)
            => ScenarioBuilder.Mat(n, c, met, sm, em, transparent);

        static void SaveMat(Material m, string folder) { ScenarioBuilder.EnsureFolder(folder + "/Materials"); AssetDatabase.CreateAsset(m, folder + "/Materials/" + m.name + ".mat"); }

        static void Finish(string folder, GameObject root, string sceneName)
        {
            ScenarioBuilder.EnsureFolder(folder + "/Scenes");
            ScenarioBuilder.EnsureFolder(folder + "/Prefabs");
            var surf = root.GetComponent<NavMeshSurface>();
            if (surf == null) { surf = root.AddComponent<NavMeshSurface>(); surf.collectObjects = CollectObjects.All; surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.MoveGameObjectToScene(root, scene);
            if (!EditorSceneManager.SaveScene(scene, folder + "/Scenes/" + sceneName + ".unity"))
            {
                Debug.LogError("[Scenario] Falha ao salvar a cena: " + sceneName);
                return;
            }
            string prefabPath = folder + "/Prefabs/" + sceneName + ".prefab";
            ScenarioBuilder.SavePrefab(root, prefabPath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogError("[Scenario] Falha ao salvar o prefab: " + sceneName);
                return;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Scenario] " + sceneName + " gerado.");
        }

        // ============ ID 33 - Conjunto habitacional ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 33 - Conjunto Habitacional")]
        public static void Gen33()
        {
            string folder = "Assets/_Project/Scenarios/ID_33_ConjuntoHabitacional";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID33_ConjuntoHabitacional");
            var concrete = M("M_Concrete", new Color(0.6f,0.6f,0.62f));
            var brick = M("M_Brick", new Color(0.55f,0.35f,0.25f));
            var metal = M("M_Metal", new Color(0.6f,0.62f,0.65f),0.8f,0.8f);
            var asphalt = M("M_Asphalt", new Color(0.12f,0.12f,0.13f));
            var glass = M("M_Glass", new Color(0.6f,0.75f,0.85f),0.1f,0.95f,null,true);
            SaveMat(concrete,folder); SaveMat(brick,folder); SaveMat(metal,folder); SaveMat(asphalt,folder); SaveMat(glass,folder);

            // ground
            ScenarioBuilder.Plane("Ground", Vector3.zero, new Vector3(80,1,80), concrete, root.transform);
            // 4 apartment blocks
            Vector3[] blockPos = { new Vector3(-20,0,-20), new Vector3(20,0,-20), new Vector3(-20,0,20), new Vector3(20,0,20) };
            for (int b=0;b<blockPos.Length;b++)
            {
                var blk = new GameObject("Block_"+b);
                blk.transform.SetParent(root.transform,false);
                blk.transform.position = blockPos[b];
                // 4 floors
                for (int f=0;f<4;f++)
                {
                    float y = f*3f + 1.5f;
                    ScenarioBuilder.Box("Floor"+f, new Vector3(0,y,0), new Vector3(18,0.3f,12), concrete, blk.transform);
                    // walls
                    ScenarioBuilder.Box("WallN_"+f, new Vector3(0,y+1.5f,6), new Vector3(18,3,0.3f), brick, blk.transform);
                    ScenarioBuilder.Box("WallS_"+f, new Vector3(0,y+1.5f,-6), new Vector3(18,3,0.3f), brick, blk.transform);
                    ScenarioBuilder.Box("WallE_"+f, new Vector3(9,y+1.5f,0), new Vector3(0.3f,3,12), brick, blk.transform);
                    ScenarioBuilder.Box("WallW_"+f, new Vector3(-9,y+1.5f,0), new Vector3(0.3f,3,12), brick, blk.transform);
                    // windows
                    for (int w=0;w<4;w++)
                        ScenarioBuilder.Box("Win_"+f+"_"+w, new Vector3(-6f+w*4f, y+1.5f, 6.1f), new Vector3(1.5f,1.2f,0.1f), glass, blk.transform, false);
                }
                // internal courtyard (hole) represented by central open space - add stairs
                ScenarioBuilder.Box("Stairs", new Vector3(0,6,0), new Vector3(2,12,8), concrete, blk.transform);
                // laundry lines (cylinders)
                for (int l=0;l<3;l++)
                    ScenarioBuilder.Cylinder("Line_"+l, new Vector3(-7f+l*5f, 2.5f, 7f), 0.03f, 3f, metal, blk.transform, false);
            }
            // central courtyard
            ScenarioBuilder.Box("Courtyard", new Vector3(0,0.05f,0), new Vector3(20,0.1f,20), asphalt, root.transform, false);
            // walkways connecting blocks (bridges)
            ScenarioBuilder.Box("Bridge_NS", new Vector3(0,4f,0), new Vector3(4,0.3f,40), concrete, root.transform);
            ScenarioBuilder.Box("Bridge_EW", new Vector3(0,7f,0), new Vector3(40,0.3f,4), concrete, root.transform);
            // rooftops tactical
            for (int b=0;b<blockPos.Length;b++)
            {
                ScenarioBuilder.Box("RoofTop_"+b, blockPos[b]+new Vector3(0,12.3f,0), new Vector3(18,0.3f,12), concrete, root.transform);
            }
            // street lights
            for (int i=-3;i<=3;i++)
            {
                var p = new GameObject("Lamp_"+i); p.transform.SetParent(root.transform,false); p.transform.position=new Vector3(i*12f,0,-35f);
                ScenarioBuilder.Cylinder("Pole", Vector3.zero,0.1f,5f,metal,p.transform,false);
                ScenarioBuilder.AddLight("L", p.transform, new Vector3(0,5.2f,0), LightType.Point, new Color(1f,0.9f,0.7f), 2.5f, 16f, true);
            }
            // audio reverb zone
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.City; rv.minDistance=5; rv.maxDistance=40;
            Finish(folder, root, "ID33_ConjuntoHabitacional");
        }

        // ============ ID 34 - Favela ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 34 - Favela Morro")]
        public static void Gen34()
        {
            string folder = "Assets/_Project/Scenarios/ID_34_FavelaMorro";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID34_FavelaMorro");
            var brick = M("M_Brick", new Color(0.5f,0.32f,0.22f));
            var concrete = M("M_Concrete", new Color(0.55f,0.55f,0.58f));
            var metal = M("M_Metal", new Color(0.4f,0.4f,0.42f));
            var wood = M("M_Wood", new Color(0.3f,0.2f,0.12f));
            var asphalt = M("M_Asphalt", new Color(0.12f,0.12f,0.13f));
            var tarp = M("M_Tarp", new Color(0.2f,0.35f,0.55f),0f,0.3f,null,true);
            SaveMat(brick,folder); SaveMat(concrete,folder); SaveMat(metal,folder); SaveMat(wood,folder); SaveMat(asphalt,folder); SaveMat(tarp,folder);

            // hill terrain (stacked boxes)
            for (int t=0;t<6;t++)
                ScenarioBuilder.Box("HillTier_"+t, new Vector3(0, t*1.2f - 2f, -t*4f), new Vector3(60 - t*3f, 2.4f, 12f), concrete, root.transform);
            // houses labyrinth
            System.Random rnd = new System.Random(34);
            for (int i=0;i<45;i++)
            {
                float x = (float)(rnd.NextDouble()*50 - 25);
                float z = (float)(rnd.NextDouble()*40 - 10);
                float y = Mathf.Clamp(( -z)/4f, 0f, 5f);
                float w = 2f + (float)rnd.NextDouble()*2f;
                float h = 2f + (float)rnd.NextDouble()*1.5f;
                var house = new GameObject("House_"+i);
                house.transform.SetParent(root.transform,false);
                house.transform.position = new Vector3(x,y,z);
                ScenarioBuilder.Box("Body", Vector3.zero, new Vector3(w,h,w), brick, house.transform);
                ScenarioBuilder.Box("Roof", new Vector3(0,h/2f+0.1f,0), new Vector3(w+0.3f,0.2f,w+0.3f), concrete, house.transform);
                if (rnd.NextDouble() > 0.5)
                    ScenarioBuilder.Box("Laje", new Vector3(0,h/2f+0.6f,0), new Vector3(w+1f,0.15f,w+1f), concrete, house.transform, false);
                // door
                ScenarioBuilder.Box("Door", new Vector3(0,-h/2f+0.5f,w/2f+0.05f), new Vector3(0.8f,1.0f,0.1f), wood, house.transform, false);
            }
            // alleys (narrow boxes as walls already form them)
            // wiring (cylinders)
            for (int w=0;w<25;w++)
            {
                var wire = new GameObject("Wire_"+w); wire.transform.SetParent(root.transform,false);
                wire.transform.position = new Vector3((float)(rnd.NextDouble()*40-20), 4f+(float)rnd.NextDouble()*2f, (float)(rnd.NextDouble()*30-15));
                ScenarioBuilder.Cylinder("Cable", Vector3.zero, 0.03f, (float)(3+ rnd.NextDouble()*6), metal, wire.transform, false);
                wire.transform.rotation = Quaternion.Euler((float)rnd.NextDouble()*30, (float)rnd.NextDouble()*360, (float)rnd.NextDouble()*30);
            }
            // commerce points
            for (int c=0;c<4;c++)
            {
                var shop = new GameObject("Shop_"+c); shop.transform.SetParent(root.transform,false);
                shop.transform.position = new Vector3(-15f+c*10f, 0.5f, 5f);
                ScenarioBuilder.Box("Counter", Vector3.zero, new Vector3(3,1,1.2f), wood, shop.transform);
                ScenarioBuilder.AddLight("ShopLight", shop.transform, new Vector3(0,2,0), LightType.Point, new Color(1f,0.8f,0.5f), 2f, 8f, false);
            }
            // audio
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Alley; rv.minDistance=3; rv.maxDistance=25;
            Finish(folder, root, "ID34_FavelaMorro");
        }

        // ============ ID 37 - Estadio ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 37 - Estadio Futebol")]
        public static void Gen37()
        {
            string folder = "Assets/_Project/Scenarios/ID_37_EstadioFutebol";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID37_EstadioFutebol");
            var concrete = M("M_Concrete", new Color(0.7f,0.7f,0.72f));
            var grass = M("M_Grass", new Color(0.15f,0.45f,0.18f));
            var asphalt = M("M_Asphalt", new Color(0.12f,0.12f,0.13f));
            var metal = M("M_Metal", new Color(0.5f,0.5f,0.52f),0.9f,0.8f);
            var neon = M("M_Neon", new Color(0.1f,0.1f,0.12f),0f,0.2f,new Color(1f,0.9f,0.7f)*2f);
            var line = M("M_Line",Color.white);
            SaveMat(concrete,folder); SaveMat(grass,folder); SaveMat(asphalt,folder); SaveMat(metal,folder); SaveMat(neon,folder); SaveMat(line,folder);

            // field
            ScenarioBuilder.Plane("Field", Vector3.zero, new Vector3(105,1,68), grass, root.transform);
            // pitch lines
            ScenarioBuilder.Box("CenterCircle", new Vector3(0,0.02f,0), new Vector3(18.3f,0.05f,18.3f), line, root.transform, false);
            ScenarioBuilder.Box("MidLine", new Vector3(0,0.02f,0), new Vector3(0.2f,0.05f,68f), line, root.transform, false);
            // stands (4 sides, tiered)
            BuildStands(root.transform, concrete, 1, new Vector3(0,0,40)); // north
            BuildStands(root.transform, concrete, 1, new Vector3(0,0,-40)); // south
            BuildStandsSide(root.transform, concrete, new Vector3(60,0,0)); // east
            BuildStandsSide(root.transform, concrete, new Vector3(-60,0,0)); // west
            // floodlights
            Vector3[] fl = { new Vector3(0,0,45), new Vector3(0,0,-45), new Vector3(55,0,0), new Vector3(-55,0,0) };
            for (int i=0;i<fl.Length;i++)
            {
                var tower = new GameObject("FloodlightTower_"+i); tower.transform.SetParent(root.transform,false); tower.transform.position = fl[i];
                ScenarioBuilder.Cylinder("Pole", Vector3.zero, 0.6f, 25f, metal, tower.transform);
                ScenarioBuilder.Box("Head", new Vector3(0,13f,0), new Vector3(4,1.5f,2), metal, tower.transform);
                ScenarioBuilder.AddLight("Spot", tower.transform, new Vector3(0,13f,0), LightType.Spot, Color.white, 8f, 80f, true);
            }
            // tunnels
            ScenarioBuilder.Box("Tunnel_N", new Vector3(0,1.5f,36), new Vector3(6,3,8), concrete, root.transform);
            ScenarioBuilder.Box("Tunnel_S", new Vector3(0,1.5f,-36), new Vector3(6,3,8), concrete, root.transform);
            // ticket booths
            for (int i=0;i<4;i++)
            {
                float a = i*90f*Mathf.Deg2Rad;
                ScenarioBuilder.Box("Booth_"+i, new Vector3(Mathf.Cos(a)*70f,1f,Mathf.Sin(a)*50f), new Vector3(3,2,2), concrete, root.transform);
            }
            // parking lot
            ScenarioBuilder.Plane("Parking", new Vector3(0,0.01f,-90), new Vector3(120,1,80), asphalt, root.transform);
            // parking lines
            for (int r=0;r<6;r++)
                for (int c=0;c<12;c++)
                    ScenarioBuilder.Box("Slot_"+r+"_"+c, new Vector3(-60+c*11f,0.02f,-120+r*12f), new Vector3(2.2f,0.02f,4.5f), line, root.transform, false);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Arena; rv.minDistance=10; rv.maxDistance=80;
            Finish(folder, root, "ID37_EstadioFutebol");
        }

        static void BuildStands(Transform parent, Material mat, int tier, Vector3 pos)
        {
            for (int t=0;t<4;t++)
                ScenarioBuilder.Box("StandT"+t, pos + new Vector3(0, t*1.2f+0.6f, -t*1.5f), new Vector3(80,1.2f,3), mat, parent);
        }
        static void BuildStandsSide(Transform parent, Material mat, Vector3 pos)
        {
            for (int t=0;t<4;t++)
                ScenarioBuilder.Box("StandSideT"+t, pos + new Vector3(-t*1.5f, t*1.2f+0.6f, 0), new Vector3(3,1.2f,70), mat, parent);
        }

        // ============ ID 39 - Shopping ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 39 - Shopping")]
        public static void Gen39()
        {
            string folder = "Assets/_Project/Scenarios/ID_39_Shopping";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID39_Shopping");
            var tile = M("M_Tile", new Color(0.85f,0.82f,0.78f));
            var glass = M("M_Glass", new Color(0.6f,0.75f,0.85f),0.1f,0.95f,null,true);
            var concrete = M("M_Concrete", new Color(0.6f,0.6f,0.62f));
            var metal = M("M_Metal", new Color(0.5f,0.5f,0.52f),0.9f,0.8f);
            var neon = M("M_Neon", new Color(0.1f,0.1f,0.12f),0f,0.2f,new Color(0.2f,0.8f,1f)*2f);
            var screen = M("M_Screen", Color.black,0f,0.1f,new Color(0.2f,0.4f,0.8f));
            SaveMat(tile,folder); SaveMat(glass,folder); SaveMat(concrete,folder); SaveMat(metal,folder); SaveMat(neon,folder); SaveMat(screen,folder);

            // 3 floors
            for (int f=0;f<3;f++)
            {
                float y = f*4f;
                ScenarioBuilder.Plane("Floor_"+f, new Vector3(0,y,0), new Vector3(60,1,40), tile, root.transform);
                // ceiling
                ScenarioBuilder.Box("Ceiling_"+f, new Vector3(0,y+3.9f,0), new Vector3(60,0.2f,40), concrete, root.transform);
                // escalators
                ScenarioBuilder.Box("Escalator_"+f, new Vector3(20,y+0.5f,0), new Vector3(4,1,12), metal, root.transform, false);
                // shopfronts
                for (int s=0;s<8;s++)
                {
                    float x = -25f + s*7f;
                    ScenarioBuilder.Box("Shop_"+f+"_"+s, new Vector3(x, y+1.5f, 18), new Vector3(6,3,0.2f), glass, root.transform, false);
                    ScenarioBuilder.Box("ShopBack_"+f+"_"+s, new Vector3(x, y+1.5f, 15), new Vector3(6,3,4), concrete, root.transform);
                    ScenarioBuilder.AddLight("ShopLight", root.transform, new Vector3(x,y+3f,16), LightType.Point, Color.white, 2f, 8f, false);
                }
            }
            // food court (ground floor center)
            ScenarioBuilder.Box("FoodCourt", new Vector3(0,0.05f,0), new Vector3(20,0.1f,15), tile, root.transform, false);
            for (int t=0;t<6;t++)
                ScenarioBuilder.Cylinder("Table_"+t, new Vector3(-8f+t*3f,0.4f,0), 0.6f, 0.8f, concrete, root.transform, false);
            // cinema
            ScenarioBuilder.Box("Cinema", new Vector3(-22,1.5f,-15), new Vector3(12,3,8), concrete, root.transform);
            ScenarioBuilder.Box("Screen", new Vector3(-22,2f,-11), new Vector3(10,4,0.2f), screen, root.transform, false);
            // skylight
            ScenarioBuilder.Box("Skylight", new Vector3(0,12,0), new Vector3(20,0.2f,10), glass, root.transform, false);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Hallway; rv.minDistance=5; rv.maxDistance=40;
            Finish(folder, root, "ID39_Shopping");
        }

        // ============ ID 51 - Praia ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 51 - Praia")]
        public static void Gen51()
        {
            string folder = "Assets/_Project/Scenarios/ID_51_PraiaQuiosques";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID51_Praia");
            var sand = M("M_Sand", new Color(0.85f,0.78f,0.55f));
            var water = M("M_Water", new Color(0.1f,0.4f,0.7f),0.3f,0.95f,null,true);
            var concrete = M("M_Concrete", new Color(0.7f,0.7f,0.72f));
            var wood = M("M_Wood", new Color(0.4f,0.25f,0.12f));
            var fabric = M("M_Fabric", new Color(0.9f,0.3f,0.2f),0f,0.3f);
            var metal = M("M_Metal", new Color(0.6f,0.6f,0.62f));
            var wetSand = M("M_WetSand", new Color(0.6f,0.55f,0.4f));
            SaveMat(sand,folder); SaveMat(water,folder); SaveMat(concrete,folder); SaveMat(wood,folder); SaveMat(fabric,folder); SaveMat(metal,folder); SaveMat(wetSand,folder);

            // sand plane
            ScenarioBuilder.Plane("Sand", new Vector3(0,0,0), new Vector3(120,1,60), sand, root.transform);
            // water
            ScenarioBuilder.Plane("Water", new Vector3(0,-0.1f,40), new Vector3(120,1,40), water, root.transform, false);
            // boardwalk
            ScenarioBuilder.Box("Boardwalk", new Vector3(0,0.15f,-25), new Vector3(100,0.3f,6), wood, root.transform);
            // kiosks
            for (int k=0;k<6;k++)
            {
                float x = -40f + k*16f;
                var kio = new GameObject("Kiosk_"+k); kio.transform.SetParent(root.transform,false); kio.transform.position = new Vector3(x,0,-25);
                ScenarioBuilder.Box("Body", Vector3.zero, new Vector3(4,2.5f,3), wood, kio.transform);
                ScenarioBuilder.Box("Roof", new Vector3(0,1.5f,0), new Vector3(4.5f,0.3f,3.5f), fabric, kio.transform);
                ScenarioBuilder.AddAudio("Music", kio.transform, new Vector3(0,1.5f,0), null, true, 0.6f, 3f, 25f);
                ScenarioBuilder.AddLight("KioskLight", kio.transform, new Vector3(0,2.2f,0), LightType.Point, new Color(1f,0.9f,0.7f), 2f, 10f, false);
            }
            // umbrellas & chairs
            for (int u=0;u<20;u++)
            {
                float x = (u%5)*6f - 12f;
                float z = (u/5)*6f - 8f;
                var umb = new GameObject("Umbrella_"+u); umb.transform.SetParent(root.transform,false); umb.transform.position = new Vector3(x,0,z);
                ScenarioBuilder.Cylinder("Pole", Vector3.zero, 0.05f, 2f, metal, umb.transform, false);
                ScenarioBuilder.Cylinder("Canopy", new Vector3(0,2f,0), 1.2f, 0.15f, fabric, umb.transform, false);
                ScenarioBuilder.Box("Chair", new Vector3(0.6f,0.2f,0), new Vector3(0.5f,0.4f,0.5f), wood, umb.transform, false);
            }
            // showers
            for (int s=0;s<4;s++)
                ScenarioBuilder.Cylinder("Shower_"+s, new Vector3(-30f+s*20f,1f,-20f), 0.08f, 2f, metal, root.transform, false);
            // lifeguard post
            var lg = new GameObject("Lifeguard"); lg.transform.SetParent(root.transform,false); lg.transform.position = new Vector3(0,0,-22);
            ScenarioBuilder.Box("Post", Vector3.zero, new Vector3(3,3,3), wood, lg.transform);
            ScenarioBuilder.Box("Platform", new Vector3(0,1.8f,0), new Vector3(4,0.3f,4), wood, lg.transform);
            // wet transition (darker sand strip)
            ScenarioBuilder.Box("WetSand", new Vector3(0,0.01f,5), new Vector3(120,0.02f,10), wetSand, root.transform, false);
            // sun
            var sun = new GameObject("Sun"); sun.transform.SetParent(root.transform,false); sun.transform.rotation = Quaternion.Euler(60f,-30f,0f);
            var l = sun.AddComponent<Light>(); l.type=LightType.Directional; l.color=new Color(1f,0.95f,0.8f); l.intensity=1.4f; l.shadows=LightShadows.Soft;
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Plain; rv.minDistance=5; rv.maxDistance=40;
            Finish(folder, root, "ID51_PraiaQuiosques");
        }

        // ============ ID 151 - Boate VIP ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 151 - Boate VIP")]
        public static void Gen151()
        {
            string folder = "Assets/_Project/Scenarios/ID_151_BoateVIP";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID151_BoateVIP");
            var concrete = M("M_Concrete", new Color(0.15f,0.15f,0.18f));
            var neon = M("M_Neon", new Color(0.05f,0.05f,0.08f),0f,0.1f,new Color(1f,0.2f,0.6f)*3f);
            var neon2 = M("M_Neon2", new Color(0.05f,0.05f,0.08f),0f,0.1f,new Color(0.2f,0.6f,1f)*3f);
            var glass = M("M_Glass", new Color(0.2f,0.3f,0.4f),0.2f,0.9f,null,true);
            var metal = M("M_Metal", new Color(0.3f,0.3f,0.32f),0.9f,0.85f);
            var wood = M("M_Wood", new Color(0.2f,0.12f,0.08f));
            var danceFloor = M("M_Floor", new Color(0.05f,0.05f,0.08f),0.3f,0.9f,new Color(0.8f,0.2f,0.6f));
            var bouncer = M("M_Bouncer", new Color(0.1f,0.1f,0.12f));
            SaveMat(concrete,folder); SaveMat(neon,folder); SaveMat(neon2,folder); SaveMat(glass,folder); SaveMat(metal,folder); SaveMat(wood,folder); SaveMat(danceFloor,folder); SaveMat(bouncer,folder);

            // building shell
            ScenarioBuilder.Box("Shell", new Vector3(0,2.5f,0), new Vector3(30,5,24), concrete, root.transform);
            // dance floor
            ScenarioBuilder.Plane("DanceFloor", new Vector3(0,0.05f,0), new Vector3(18,1,14), danceFloor, root.transform);
            // bar
            ScenarioBuilder.Box("Bar", new Vector3(-12,0.6f,8), new Vector3(8,1.2f,2), wood, root.transform);
            ScenarioBuilder.Box("BarTop", new Vector3(-12,1.25f,8), new Vector3(8.2f,0.1f,2.2f), metal, root.transform);
            // VIP balcony
            ScenarioBuilder.Box("VIPBalcony", new Vector3(0,3.5f,8), new Vector3(20,0.3f,6), concrete, root.transform);
            ScenarioBuilder.Box("VIPRail", new Vector3(0,4.2f,5), new Vector3(20,1.4f,0.2f), glass, root.transform, false);
            // entrance / queue
            ScenarioBuilder.Box("Entrance", new Vector3(0,1.5f,-13), new Vector3(6,3,2), concrete, root.transform);
            // rope line
            for (int i=0;i<8;i++)
            {
                ScenarioBuilder.Cylinder("Post_"+i, new Vector3(-8+i*2f,0.5f,-10), 0.05f, 1f, metal, root.transform, false);
                if (i>0) ScenarioBuilder.Box("Rope_"+i, new Vector3(-9+i*2f,0.7f,-10), new Vector3(2f,0.05f,0.05f), neon, root.transform, false);
            }
            // bouncers
            for (int b=0;b<2;b++)
                ScenarioBuilder.Capsule("Bouncer_"+b, new Vector3(-3+b*6f,1f,-12f), 0.4f, 1.8f, bouncer, root.transform, false);
            // volumetric lights / strobe
            for (int l=0;l<6;l++)
            {
                float a = l*Mathf.PI*2/6f;
                ScenarioBuilder.AddLight("Strobe_"+l, root.transform, new Vector3(Mathf.Cos(a)*6f, 4.5f, Mathf.Sin(a)*4f), LightType.Spot, new Color(1f,0.2f,0.6f), 4f, 12f, false);
            }
            // particle (smoke / haze)
            ScenarioBuilder.AddParticles("Haze", root.transform, new Vector3(0,0.5f,0), 30, new Color(0.8f,0.8f,0.9f,0.2f), 0.5f, 4f, true);
            // neon signs
            ScenarioBuilder.Box("NeonSign1", new Vector3(-14,3.5f,0), new Vector3(0.2f,1.5f,6), neon, root.transform, false);
            ScenarioBuilder.Box("NeonSign2", new Vector3(14,3.5f,0), new Vector3(0.2f,1.5f,6), neon2, root.transform, false);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Drugged; rv.minDistance=3; rv.maxDistance=20;
            Finish(folder, root, "ID151_BoateVIP");
        }

        // ============ ID 152 - Strip club ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 152 - Clube Strip Tease")]
        public static void Gen152()
        {
            string folder = "Assets/_Project/Scenarios/ID_152_ClubeStripTease";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID152_ClubeStripTease");
            var concrete = M("M_Concrete", new Color(0.12f,0.1f,0.14f));
            var neonPink = M("M_NeonPink", new Color(0.05f,0.05f,0.08f),0f,0.1f,new Color(1f,0.1f,0.5f)*4f);
            var neonBlue = M("M_NeonBlue", new Color(0.05f,0.05f,0.08f),0f,0.1f,new Color(0.1f,0.4f,1f)*4f);
            var metal = M("M_Metal", new Color(0.25f,0.25f,0.28f),0.9f,0.85f);
            var wood = M("M_Wood", new Color(0.18f,0.1f,0.06f));
            var glass = M("M_Glass", new Color(0.3f,0.2f,0.3f),0.2f,0.9f,null,true);
            SaveMat(concrete,folder); SaveMat(neonPink,folder); SaveMat(neonBlue,folder); SaveMat(metal,folder); SaveMat(wood,folder); SaveMat(glass,folder);

            ScenarioBuilder.Box("Shell", new Vector3(0,2f,0), new Vector3(26,4,20), concrete, root.transform);
            // stage
            ScenarioBuilder.Cylinder("Stage", new Vector3(0,0.3f,0), 3f, 0.6f, wood, root.transform);
            ScenarioBuilder.Cylinder("Pole", new Vector3(0,2f,0), 0.08f, 3.4f, metal, root.transform, false);
            // spotlights
            for (int s=0;s<4;s++)
            {
                float a = s*Mathf.PI/2f;
                ScenarioBuilder.AddLight("Spot_"+s, root.transform, new Vector3(Mathf.Cos(a)*4f, 3.8f, Mathf.Sin(a)*4f), LightType.Spot, new Color(1f,0.3f,0.6f), 5f, 8f, false);
            }
            // seating
            for (int r=0;r<3;r++)
                for (int c=0;c<6;c++)
                    ScenarioBuilder.Box("Seat_"+r+"_"+c, new Vector3(-8f+c*3f, 0.3f*r+0.2f, 6f+r*1.5f), new Vector3(1.2f,0.4f,1f), wood, root.transform, false);
            // bar
            ScenarioBuilder.Box("Bar", new Vector3(10,0.6f,0), new Vector3(4,1.2f,12), wood, root.transform);
            // backstage doors
            ScenarioBuilder.Box("BackstageDoor1", new Vector3(-12,1.5f,-8), new Vector3(1.2f,3,0.2f), metal, root.transform, false);
            ScenarioBuilder.Box("BackstageDoor2", new Vector3(12,1.5f,-8), new Vector3(1.2f,3,0.2f), metal, root.transform, false);
            // dressing rooms
            for (int d=0;d<3;d++)
            {
                ScenarioBuilder.Box("DressingRoom_"+d, new Vector3(-10+d*4f,1.5f,-12), new Vector3(3,3,4), concrete, root.transform);
                ScenarioBuilder.Box("Mirror_"+d, new Vector3(-10+d*4f,1.5f,-9.9f), new Vector3(2.5f,2,0.1f), glass, root.transform, false);
            }
            // neon strips
            ScenarioBuilder.Box("NeonStrip1", new Vector3(-13,3.5f,0), new Vector3(0.2f,0.4f,18), neonPink, root.transform, false);
            ScenarioBuilder.Box("NeonStrip2", new Vector3(13,3.5f,0), new Vector3(0.2f,0.4f,18), neonBlue, root.transform, false);
            ScenarioBuilder.AddParticles("Smoke", root.transform, new Vector3(0,0.5f,0), 20, new Color(0.6f,0.6f,0.7f,0.3f), 0.4f, 5f, true);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Drugged; rv.minDistance=3; rv.maxDistance=18;
            Finish(folder, root, "ID152_ClubeStripTease");
        }

        // ============ ID 153 - Cassino clandestino ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 153 - Cassino Clandestino")]
        public static void Gen153()
        {
            string folder = "Assets/_Project/Scenarios/ID_153_CassinoClandestino";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID153_CassinoClandestino");
            var concrete = M("M_Concrete", new Color(0.55f,0.5f,0.45f));
            var wood = M("M_Wood", new Color(0.3f,0.2f,0.12f));
            var red = M("M_Red", new Color(0.6f,0.1f,0.1f));
            var gold = M("M_Gold", new Color(0.85f,0.7f,0.2f),0.9f,0.9f);
            var metal = M("M_Metal", new Color(0.4f,0.4f,0.42f),0.9f,0.8f);
            var glass = M("M_Glass", new Color(0.5f,0.5f,0.5f),0.2f,0.9f,null,true);
            var carpet = M("M_Carpet", new Color(0.3f,0.1f,0.1f));
            var felt = M("M_Felt", new Color(0.1f,0.35f,0.15f));
            var guard = M("M_Guard", new Color(0.1f,0.1f,0.12f));
            var neonGold = M("M_NeonGold", new Color(0.1f,0.1f,0.12f),0f,0.1f,new Color(1f,0.85f,0.3f)*2f);
            SaveMat(concrete,folder); SaveMat(wood,folder); SaveMat(red,folder); SaveMat(gold,folder); SaveMat(metal,folder); SaveMat(glass,folder); SaveMat(carpet,folder); SaveMat(felt,folder); SaveMat(guard,folder); SaveMat(neonGold,folder);

            // restaurant facade
            ScenarioBuilder.Box("RestaurantFacade", new Vector3(0,1.5f,8), new Vector3(12,3,0.3f), concrete, root.transform);
            ScenarioBuilder.Box("RestaurantBody", new Vector3(0,1.5f,5), new Vector3(12,3,6), concrete, root.transform);
            // dining tables
            for (int t=0;t<4;t++)
                ScenarioBuilder.Cylinder("RestTable_"+t, new Vector3(-4f+t*2.5f,0.4f,5), 0.6f, 0.8f, wood, root.transform, false);
            // hidden door (back)
            ScenarioBuilder.Box("HiddenDoor", new Vector3(0,1.5f,-1), new Vector3(1.2f,3,0.2f), wood, root.transform, false);
            // secret room
            ScenarioBuilder.Box("SecretRoom", new Vector3(0,1.5f,-8), new Vector3(14,3,12), concrete, root.transform);
            ScenarioBuilder.Box("SecretFloor", new Vector3(0,0.05f,-8), new Vector3(14,0.1f,12), carpet, root.transform, false);
            // poker tables
            for (int p=0;p<3;p++)
            {
                ScenarioBuilder.Cylinder("PokerTable_"+p, new Vector3(-4f+p*4f,0.4f,-6), 1.2f, 0.8f, wood, root.transform, false);
                ScenarioBuilder.Cylinder("PokerFelt_"+p, new Vector3(-4f+p*4f,0.82f,-6), 1.1f, 0.05f, felt, root.transform, false);
            }
            // roulette
            ScenarioBuilder.Cylinder("Roulette", new Vector3(4,0.4f,-10), 1f, 0.8f, wood, root.transform, false);
            // safe
            ScenarioBuilder.Box("Safe", new Vector3(6,0.6f,-12), new Vector3(1.2f,1.2f,1.2f), metal, root.transform);
            // guards
            for (int g=0;g<3;g++)
                ScenarioBuilder.Capsule("Guard_"+g, new Vector3(-6+g*6f,1f,-10f), 0.35f, 1.8f, guard, root.transform, false);
            // neon (subtle)
            ScenarioBuilder.Box("NeonBar", new Vector3(0,3.5f,-8), new Vector3(8,0.3f,0.2f), neonGold, root.transform, false);
            ScenarioBuilder.AddLight("Ambient", root.transform, new Vector3(0,2.5f,-8), LightType.Point, new Color(1f,0.85f,0.6f), 2f, 15f, false);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Room; rv.minDistance=3; rv.maxDistance=15;
            Finish(folder, root, "ID153_CassinoClandestino");
        }

        // ============ ID 173 - Estudio TV ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 173 - Estudio TV")]
        public static void Gen173()
        {
            string folder = "Assets/_Project/Scenarios/ID_173_EstudioTV";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID173_EstudioTV");
            var concrete = M("M_Concrete", new Color(0.75f,0.75f,0.78f));
            var glass = M("M_Glass", new Color(0.6f,0.7f,0.8f),0.1f,0.9f,null,true);
            var metal = M("M_Metal", new Color(0.4f,0.4f,0.42f),0.9f,0.8f);
            var wood = M("M_Wood", new Color(0.3f,0.2f,0.12f));
            var fabric = M("M_Fabric", new Color(0.2f,0.2f,0.25f));
            var stage = M("M_Stage", new Color(0.15f,0.15f,0.18f));
            SaveMat(concrete,folder); SaveMat(glass,folder); SaveMat(metal,folder); SaveMat(wood,folder); SaveMat(fabric,folder); SaveMat(stage,folder);

            // reception
            ScenarioBuilder.Box("Reception", new Vector3(0,1.5f,12), new Vector3(16,3,8), concrete, root.transform);
            ScenarioBuilder.Box("ReceptionDesk", new Vector3(0,0.6f,10), new Vector3(6,1.2f,2), wood, root.transform);
            // corridors
            ScenarioBuilder.Box("Corridor", new Vector3(0,1.5f,0), new Vector3(6,3,20), concrete, root.transform);
            // main studio
            ScenarioBuilder.Box("Studio", new Vector3(0,1.5f,-12), new Vector3(24,3,16), concrete, root.transform);
            ScenarioBuilder.Box("Stage", new Vector3(0,0.3f,-12), new Vector3(20,0.6f,12), stage, root.transform);
            // anchor desk
            ScenarioBuilder.Box("AnchorDesk", new Vector3(0,0.6f,-8), new Vector3(6,1.2f,2), wood, root.transform);
            // cameras
            for (int c=0;c<3;c++)
            {
                var cam = new GameObject("Camera_"+c); cam.transform.SetParent(root.transform,false);
                cam.transform.position = new Vector3(-8+c*8f, 1.2f, -2);
                ScenarioBuilder.Box("Body", Vector3.zero, new Vector3(0.8f,0.6f,1.2f), metal, cam.transform);
                ScenarioBuilder.Cylinder("Tripod", new Vector3(0,-0.8f,0), 0.05f, 1.6f, metal, cam.transform, false);
            }
            // control room
            ScenarioBuilder.Box("ControlRoom", new Vector3(14,1.5f,-12), new Vector3(8,3,8), concrete, root.transform);
            for (int m=0;m<4;m++)
                ScenarioBuilder.Box("Monitor_"+m, new Vector3(12,1.5f+m*0.6f,-12), new Vector3(1.5f,0.4f,0.1f), glass, root.transform, false);
            // lighting truss
            ScenarioBuilder.Box("Truss", new Vector3(0,3.2f,-12), new Vector3(20,0.3f,0.3f), metal, root.transform);
            for (int l=0;l<6;l++)
                ScenarioBuilder.AddLight("KeyLight_"+l, root.transform, new Vector3(-8f+l*3f,3f,-12), LightType.Spot, Color.white, 4f, 12f, true);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Auditorium; rv.minDistance=5; rv.maxDistance=30;
            Finish(folder, root, "ID173_EstudioTV");
        }

        // ============ ID 175 - Mansao influencer ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 175 - Mansao Influencer")]
        public static void Gen175()
        {
            string folder = "Assets/_Project/Scenarios/ID_175_MansaoInfluencer";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID175_MansaoInfluencer");
            var glass = M("M_Glass", new Color(0.6f,0.75f,0.85f),0.1f,0.95f,null,true);
            var concrete = M("M_Concrete", new Color(0.85f,0.85f,0.88f));
            var metal = M("M_Metal", new Color(0.7f,0.72f,0.75f),0.9f,0.85f);
            var water = M("M_Pool", new Color(0.1f,0.45f,0.75f),0.2f,0.9f,new Color(0.05f,0.2f,0.4f));
            var wood = M("M_Wood", new Color(0.35f,0.22f,0.12f));
            var neon = M("M_Neon", new Color(0.1f,0.1f,0.12f),0f,0.1f,new Color(0.3f,0.8f,1f)*3f);
            SaveMat(glass,folder); SaveMat(concrete,folder); SaveMat(metal,folder); SaveMat(water,folder); SaveMat(wood,folder); SaveMat(neon,folder);

            // modern glass house
            ScenarioBuilder.Box("Foundation", new Vector3(0,0.3f,0), new Vector3(22,0.6f,18), concrete, root.transform);
            ScenarioBuilder.Box("Floor1", new Vector3(0,2f,0), new Vector3(22,3,18), glass, root.transform, false);
            ScenarioBuilder.Box("Floor2", new Vector3(0,5f,0), new Vector3(20,3,16), glass, root.transform, false);
            ScenarioBuilder.Box("Roof", new Vector3(0,6.8f,0), new Vector3(21,0.4f,17), concrete, root.transform);
            // pool deck
            ScenarioBuilder.Box("Pool", new Vector3(6,0.1f,12), new Vector3(10,0.2f,6), water, root.transform, false);
            ScenarioBuilder.Box("Deck", new Vector3(6,0.05f,12), new Vector3(12,0.1f,8), wood, root.transform, false);
            // DJ booth
            ScenarioBuilder.Box("DJBooth", new Vector3(-8,0.6f,10), new Vector3(4,1.2f,2), wood, root.transform);
            // party lights
            for (int l=0;l<8;l++)
            {
                float a = l*Mathf.PI/4f;
                ScenarioBuilder.AddLight("PartyLight_"+l, root.transform, new Vector3(Mathf.Cos(a)*8f, 4f, Mathf.Sin(a)*6f), LightType.Spot, new Color(0.3f,0.8f,1f), 3f, 12f, false);
            }
            // cars at entrance
            for (int c=0;c<3;c++)
                ScenarioBuilder.Box("Car_"+c, new Vector3(-15+c*3f,0.5f,-12), new Vector3(4.5f,1f,2f), metal, root.transform, false);
            // drones (capsules)
            for (int d=0;d<2;d++)
                ScenarioBuilder.Capsule("Drone_"+d, new Vector3(5+d*3f, 6f, 0), 0.3f, 0.2f, metal, root.transform, false);
            // cameras
            for (int c=0;c<3;c++)
                ScenarioBuilder.Box("Cam_"+c, new Vector3(8,3.5f,6+c*2f), new Vector3(0.4f,0.3f,0.6f), metal, root.transform, false);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Drugged; rv.minDistance=5; rv.maxDistance=25;
            Finish(folder, root, "ID175_MansaoInfluencer");
        }

        // ============ ID 207 - Carro em chamas ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 207 - Carro em Chamas")]
        public static void Gen207()
        {
            string folder = "Assets/_Project/Scenarios/ID_207_CarroEmChamas";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID207_CarroEmChamas");
            var asphalt = M("M_Asphalt", new Color(0.12f,0.12f,0.13f));
            var metal = M("M_Metal", new Color(0.4f,0.4f,0.42f),0.9f,0.8f);
            var glass = M("M_Glass", new Color(0.3f,0.3f,0.35f),0.2f,0.9f,null,true);
            var fire = M("M_Fire", new Color(0.1f,0.1f,0.1f),0f,0.1f,new Color(1f,0.5f,0.1f)*3f);
            var cone = M("M_Cone", new Color(1f,0.5f,0f));
            SaveMat(asphalt,folder); SaveMat(metal,folder); SaveMat(glass,folder); SaveMat(fire,folder); SaveMat(cone,folder);

            // road
            ScenarioBuilder.Plane("Road", Vector3.zero, new Vector3(10,1,40), asphalt, root.transform);
            // car (simple)
            var car = new GameObject("Car"); car.transform.SetParent(root.transform,false); car.transform.position = new Vector3(0,0.5f,0);
            ScenarioBuilder.Box("Body", new Vector3(0,0.4f,0), new Vector3(2,0.8f,4.5f), metal, car.transform);
            ScenarioBuilder.Box("Cabin", new Vector3(0,1.0f,0), new Vector3(1.8f,0.7f,2.5f), glass, car.transform, false);
            ScenarioBuilder.Cylinder("Wheel_FL", new Vector3(-1.1f,0,1.5f), 0.35f, 0.3f, metal, car.transform, false);
            ScenarioBuilder.Cylinder("Wheel_FR", new Vector3(1.1f,0,1.5f), 0.35f, 0.3f, metal, car.transform, false);
            ScenarioBuilder.Cylinder("Wheel_RL", new Vector3(-1.1f,0,-1.5f), 0.35f, 0.3f, metal, car.transform, false);
            ScenarioBuilder.Cylinder("Wheel_RR", new Vector3(1.1f,0,-1.5f), 0.35f, 0.3f, metal, car.transform, false);
            // fire & smoke
            ScenarioBuilder.AddParticles("Fire", root.transform, new Vector3(0,0.8f,0), 60, new Color(1f,0.5f,0.1f), 0.6f, 1.5f, true);
            ScenarioBuilder.AddParticles("Smoke", root.transform, new Vector3(0,1.5f,0), 40, new Color(0.3f,0.3f,0.35f,0.6f), 1.2f, 4f, true);
            ScenarioBuilder.AddLight("FireLight", root.transform, new Vector3(0,1f,0), LightType.Point, new Color(1f,0.5f,0.1f), 6f, 20f, false);
            // debris
            for (int d=0;d<6;d++)
                ScenarioBuilder.Box("Debris_"+d, new Vector3((d-3)*0.6f,0.05f,3f+(d%2)), new Vector3(0.4f,0.1f,0.4f), metal, root.transform, false);
            // traffic cones
            for (int c=0;c<4;c++)
                ScenarioBuilder.Cylinder("Cone_"+c, new Vector3(-3+c*2f,0.3f,6f), 0.2f, 0.6f, cone, root.transform, false);
            // event marker (empty GO with tag placeholder)
            var marker = new GameObject("EventMarker_CarOnFire"); marker.transform.SetParent(root.transform,false); marker.transform.position = new Vector3(0,0,0);
            marker.tag = "Untagged";
            Finish(folder, root, "ID207_CarroEmChamas");
        }

        // ============ ID 252 - Cobertura luxo ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 252 - Cobertura Luxo")]
        public static void Gen252()
        {
            string folder = "Assets/_Project/Scenarios/ID_252_CoberturaLuxo";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID252_CoberturaLuxo");
            var glass = M("M_Glass", new Color(0.6f,0.75f,0.85f),0.1f,0.95f,null,true);
            var concrete = M("M_Concrete", new Color(0.85f,0.85f,0.88f));
            var metal = M("M_Metal", new Color(0.7f,0.72f,0.75f),0.9f,0.85f);
            var wood = M("M_Wood", new Color(0.35f,0.22f,0.12f));
            var mark = M("M_Mark", new Color(1f,1f,1f));
            SaveMat(glass,folder); SaveMat(concrete,folder); SaveMat(metal,folder); SaveMat(wood,folder); SaveMat(mark,folder);

            // elevator shaft
            ScenarioBuilder.Cylinder("ElevatorShaft", new Vector3(0,0,0), 2f, 30f, concrete, root.transform);
            // penthouse floor
            ScenarioBuilder.Box("PenthouseFloor", new Vector3(0,30,0), new Vector3(20,0.3f,16), concrete, root.transform);
            // glass walls floor-to-ceiling
            ScenarioBuilder.Box("GlassWall_N", new Vector3(0,32f,8), new Vector3(20,4,0.1f), glass, root.transform, false);
            ScenarioBuilder.Box("GlassWall_S", new Vector3(0,32f,-8), new Vector3(20,4,0.1f), glass, root.transform, false);
            ScenarioBuilder.Box("GlassWall_E", new Vector3(10,32f,0), new Vector3(0.1f,4,16), glass, root.transform, false);
            ScenarioBuilder.Box("GlassWall_W", new Vector3(-10,32f,0), new Vector3(0.1f,4,16), glass, root.transform, false);
            // roof
            ScenarioBuilder.Box("Roof", new Vector3(0,34.2f,0), new Vector3(21,0.4f,17), concrete, root.transform);
            // helipad terrace
            ScenarioBuilder.Cylinder("Helipad", new Vector3(0,34.6f,0), 6f, 0.4f, concrete, root.transform);
            ScenarioBuilder.Box("HelipadMark", new Vector3(0,34.85f,0), new Vector3(8,0.05f,1), mark, root.transform, false);
            // car elevator (platform)
            ScenarioBuilder.Box("CarElevator", new Vector3(6,0.5f,0), new Vector3(6,1,8), metal, root.transform, false);
            // living room
            ScenarioBuilder.Box("Sofa", new Vector3(-5,30.6f,0), new Vector3(4,0.8f,2), wood, root.transform, false);
            ScenarioBuilder.Box("Table", new Vector3(-5,30.4f,3), new Vector3(2,0.4f,2), wood, root.transform, false);
            // panoramic view light
            ScenarioBuilder.AddLight("Ambient", root.transform, new Vector3(0,33f,0), LightType.Point, new Color(1f,0.95f,0.85f), 3f, 25f, false);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Livingroom; rv.minDistance=5; rv.maxDistance=25;
            Finish(folder, root, "ID252_CoberturaLuxo");
        }

        // ============ ID 256 - Supermercado ============
        [MenuItem("Costa Livre/Scenarios/Generate ID 256 - Supermercado")]
        public static void Gen256()
        {
            string folder = "Assets/_Project/Scenarios/ID_256_Supermercado";
            ScenarioBuilder.EnsureFolder(folder);
            var root = ScenarioBuilder.Root("ID256_Supermercado");
            var tile = M("M_Tile", new Color(0.8f,0.78f,0.75f));
            var metal = M("M_Metal", new Color(0.6f,0.6f,0.62f),0.9f,0.8f);
            var cardboard = M("M_Cardboard", new Color(0.7f,0.6f,0.4f));
            var glass = M("M_Glass", new Color(0.7f,0.8f,0.9f),0.1f,0.9f,null,true);
            var concrete = M("M_Concrete", new Color(0.6f,0.6f,0.62f));
            SaveMat(tile,folder); SaveMat(metal,folder); SaveMat(cardboard,folder); SaveMat(glass,folder); SaveMat(concrete,folder);

            // building
            ScenarioBuilder.Box("Shell", new Vector3(0,2f,0), new Vector3(40,4,30), concrete, root.transform);
            ScenarioBuilder.Plane("Floor", new Vector3(0,0.05f,0), new Vector3(38,1,28), tile, root.transform);
            // aisles (gondolas)
            for (int a=0;a<6;a++)
            {
                float x = -15f + a*6f;
                ScenarioBuilder.Box("GondolaL_"+a, new Vector3(x,1f,-5), new Vector3(1.2f,2f,20), metal, root.transform);
                ScenarioBuilder.Box("GondolaR_"+a, new Vector3(x+2.5f,1f,-5), new Vector3(1.2f,2f,20), metal, root.transform);
                // items (small boxes)
                for (int i=0;i<8;i++)
                    ScenarioBuilder.Box("Item_"+a+"_"+i, new Vector3(x+0.6f, 0.6f+i*0.25f, -14+i*2.5f), new Vector3(0.4f,0.2f,0.3f), cardboard, root.transform, false);
            }
            // checkout
            for (int c=0;c<4;c++)
            {
                ScenarioBuilder.Box("Checkout_"+c, new Vector3(-12+c*6f,0.6f,10), new Vector3(3,1.2f,1.5f), metal, root.transform);
                ScenarioBuilder.Box("Register_"+c, new Vector3(-12+c*6f,1.25f,10), new Vector3(1,0.3f,0.8f), glass, root.transform, false);
            }
            // storage (back)
            ScenarioBuilder.Box("Storage", new Vector3(0,1.5f,-18), new Vector3(30,3,8), concrete, root.transform);
            for (int s=0;s<6;s++)
                ScenarioBuilder.Box("Shelf_"+s, new Vector3(-12+s*5f,1f,-18), new Vector3(4,2,1), metal, root.transform);
            // security cameras
            for (int c=0;c<4;c++)
                ScenarioBuilder.Box("Cam_"+c, new Vector3(-18+c*12f,3.8f,14), new Vector3(0.3f,0.3f,0.5f), metal, root.transform, false);
            // entrance
            ScenarioBuilder.Box("Entrance", new Vector3(0,1.5f,15), new Vector3(6,3,0.2f), glass, root.transform, false);
            var rv = root.AddComponent<AudioReverbZone>(); rv.reverbPreset = AudioReverbPreset.Room; rv.minDistance=5; rv.maxDistance=30;
            Finish(folder, root, "ID256_Supermercado");
        }

        // Master generator
        [MenuItem("Costa Livre/Scenarios/Generate ALL Scenarios")]
        public static void GenerateAll()
        {
            Gen32Wrapper();
            Gen33(); Gen34(); Gen37(); Gen39(); Gen51();
            Gen151(); Gen152(); Gen153(); Gen173(); Gen175();
            Gen207(); Gen252(); Gen256();
            Debug.Log("[Scenarios] Todos os 14 cenarios gerados.");
        }

        static void Gen32Wrapper()
        {
            // delegate to the dedicated ID32 generator
            Scenario_ID32_CondominioMansoes.Generate();
        }
    }
}
