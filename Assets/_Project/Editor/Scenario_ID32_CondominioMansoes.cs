using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using CostaLivre.Scenarios;

namespace CostaLivre.Scenarios.Editor
{
    public static class Scenario_ID32_CondominioMansoes
    {
        const int ID = 32;
        const string Folder = "Assets/_Project/Scenarios/ID_32_CondominioMansoes";

        [MenuItem("Costa Livre/Scenarios/Generate ID 32 - Condominio Mansoes")]
        public static void Generate()
        {
            ScenarioBuilder.EnsureFolder(Folder);
            ScenarioBuilder.EnsureFolder(Folder + "/Scripts");
            ScenarioBuilder.EnsureFolder(Folder + "/Prefabs");
            ScenarioBuilder.EnsureFolder(Folder + "/Materials");
            ScenarioBuilder.EnsureFolder(Folder + "/Scenes");

            var root = new GameObject("ID32_CondominioMansoes");
            root.transform.position = Vector3.zero;

            // Materials
            var matGrass = ScenarioBuilder.Mat("M_Grass", new Color(0.18f, 0.32f, 0.16f), 0f, 0.35f);
            var matConcrete = ScenarioBuilder.Mat("M_Concrete", new Color(0.55f, 0.55f, 0.58f), 0f, 0.6f);
            var matAsphalt = ScenarioBuilder.Mat("M_Asphalt", new Color(0.12f, 0.12f, 0.13f), 0f, 0.45f);
            var matGlass = ScenarioBuilder.Mat("M_Glass", new Color(0.6f, 0.75f, 0.85f), 0.1f, 0.95f, null, true);
            var matWhite = ScenarioBuilder.Mat("M_WhiteWall", new Color(0.92f, 0.9f, 0.86f), 0f, 0.5f);
            var matWood = ScenarioBuilder.Mat("M_Wood", new Color(0.35f, 0.22f, 0.12f), 0f, 0.4f);
            var matPool = ScenarioBuilder.Mat("M_Pool", new Color(0.1f, 0.45f, 0.75f), 0.2f, 0.9f, new Color(0.05f, 0.2f, 0.4f));
            var matMetal = ScenarioBuilder.Mat("M_Metal", new Color(0.7f, 0.72f, 0.75f), 0.9f, 0.85f);
            var matNeon = ScenarioBuilder.Mat("M_Neon", new Color(0.1f, 0.1f, 0.12f), 0f, 0.2f, new Color(0.2f, 0.6f, 1f) * 2f);
            var matFence = ScenarioBuilder.Mat("M_Fence", new Color(0.08f, 0.08f, 0.09f), 0.6f, 0.7f);
            var matLeaf = ScenarioBuilder.Mat("M_Leaf", new Color(0.15f, 0.4f, 0.18f), 0f, 0.3f);

            // Save materials
            SaveMat(matGrass, Folder + "/Materials/M_Grass.mat");
            SaveMat(matConcrete, Folder + "/Materials/M_Concrete.mat");
            SaveMat(matAsphalt, Folder + "/Materials/M_Asphalt.mat");
            SaveMat(matGlass, Folder + "/Materials/M_Glass.mat");
            SaveMat(matWhite, Folder + "/Materials/M_WhiteWall.mat");
            SaveMat(matWood, Folder + "/Materials/M_Wood.mat");
            SaveMat(matPool, Folder + "/Materials/M_Pool.mat");
            SaveMat(matMetal, Folder + "/Materials/M_Metal.mat");
            SaveMat(matNeon, Folder + "/Materials/M_Neon.mat");
            SaveMat(matFence, Folder + "/Materials/M_Fence.mat");
            SaveMat(matLeaf, Folder + "/Materials/M_Leaf.mat");

            // Terrain hill (slope)
            var hill = ScenarioBuilder.Box("Hill", new Vector3(0f, -2f, 0f), new Vector3(120f, 4f, 120f), matGrass, root.transform);
            hill.isStatic = true;

            // Perimeter wall
            BuildPerimeter(root.transform, matFence);

            // Gatehouse
            BuildGatehouse(root.transform, matConcrete, matWhite, matGlass, matMetal, matNeon);

            // 6 mansions along slope
            float[] xs = { -35f, -15f, 5f, 25f, -25f, 15f };
            float[] zs = { 20f, 22f, 24f, 26f, -10f, -8f };
            for (int i = 0; i < xs.Length; i++)
            {
                BuildMansion(root.transform, i, new Vector3(xs[i], 0f, zs[i]), matWhite, matGlass, matConcrete, matWood, matPool, matMetal, matNeon, matAsphalt, matLeaf);
            }

            // Roads / driveways
            BuildRoads(root.transform, matAsphalt);

            // Street lights
            BuildStreetLights(root.transform, matMetal, matNeon);

            // Guard posts
            BuildGuardPosts(root.transform, matConcrete, matMetal);

            // NavMesh surface
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            // Lighting volume
            BuildLighting(root.transform);

            // Save scene
            string scenePath = Folder + "/Scenes/ID32_CondominioMansoes.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // move root into scene
            EditorSceneManager.MoveGameObjectToScene(root, scene);
            if (!EditorSceneManager.SaveScene(scene, scenePath))
            {
                Debug.LogError("[ID32] Falha ao salvar a cena ID32_CondominioMansoes.");
                return;
            }

            // Save prefab of root
            ScenarioBuilder.SavePrefab(root, Folder + "/Prefabs/ID32_CondominioMansoes.prefab");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Prefabs/ID32_CondominioMansoes.prefab") == null)
            {
                Debug.LogError("[ID32] Falha ao salvar o prefab ID32_CondominioMansoes.");
                return;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ID32] Condominio de mansoes gerado.");
        }

        static void BuildPerimeter(Transform parent, Material mat)
        {
            float s = 58f;
            // four walls with gaps for gate
            ScenarioBuilder.Box("Wall_N", new Vector3(0f, 1.5f, s), new Vector3(120f, 3f, 0.4f), mat, parent);
            ScenarioBuilder.Box("Wall_S", new Vector3(0f, 1.5f, -s), new Vector3(120f, 3f, 0.4f), mat, parent);
            ScenarioBuilder.Box("Wall_E", new Vector3(s, 1.5f, 0f), new Vector3(0.4f, 3f, 120f), mat, parent);
            // west wall with gate gap
            ScenarioBuilder.Box("Wall_Wa", new Vector3(-s, 1.5f, 23f), new Vector3(0.4f, 3f, 34f), mat, parent);
            ScenarioBuilder.Box("Wall_Wb", new Vector3(-s, 1.5f, -23f), new Vector3(0.4f, 3f, 34f), mat, parent);
        }

        static void BuildGatehouse(Transform parent, Material concrete, Material white, Material glass, Material metal, Material neon)
        {
            var g = new GameObject("Gatehouse");
            g.transform.SetParent(parent, false);
            g.transform.position = new Vector3(-52f, 0f, 0f);
            ScenarioBuilder.Box("Guarita", new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 4f), concrete, g.transform);
            ScenarioBuilder.Box("GuaritaRoof", new Vector3(0f, 3.2f, 0f), new Vector3(4.6f, 0.4f, 4.6f), concrete, g.transform);
            // glass windows
            ScenarioBuilder.Box("Win_F", new Vector3(0f, 1.6f, 2.05f), new Vector3(3f, 1.6f, 0.1f), glass, g.transform, false);
            ScenarioBuilder.Box("Win_L", new Vector3(-2.05f, 1.6f, 0f), new Vector3(0.1f, 1.6f, 3f), glass, g.transform, false);
            // boom gate
            var boom = ScenarioBuilder.Cylinder("BoomGate", new Vector3(3f, 1f, 0f), 0.08f, 6f, metal, g.transform, false);
            boom.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            // light
            ScenarioBuilder.AddLight("GateLight", g.transform, new Vector3(0f, 3.6f, 0f), LightType.Point, new Color(1f, 0.85f, 0.6f), 3f, 15f, true);
            // neon sign
            ScenarioBuilder.Box("NeonSign", new Vector3(0f, 3.6f, 2.1f), new Vector3(3f, 0.4f, 0.1f), neon, g.transform, false);
        }

        static void BuildMansion(Transform parent, int idx, Vector3 pos, Material white, Material glass, Material concrete, Material wood, Material pool, Material metal, Material neon, Material asphalt, Material leaf)
        {
            var m = new GameObject("Mansion_" + idx);
            m.transform.SetParent(parent, false);
            m.transform.position = pos;

            // foundation / garage
            ScenarioBuilder.Box("Foundation", new Vector3(0f, 0.3f, 0f), new Vector3(16f, 0.6f, 14f), concrete, m.transform);
            ScenarioBuilder.Box("Garage", new Vector3(0f, 1.5f, -5f), new Vector3(14f, 3f, 4f), concrete, m.transform);
            ScenarioBuilder.Box("GarageDoor", new Vector3(0f, 1.5f, -7.05f), new Vector3(12f, 2.6f, 0.15f), metal, m.transform, false);

            // main volume two floors
            ScenarioBuilder.Box("Floor1", new Vector3(0f, 2.0f, 2f), new Vector3(16f, 3f, 10f), white, m.transform);
            ScenarioBuilder.Box("Floor2", new Vector3(0f, 5.0f, 2f), new Vector3(14f, 3f, 9f), white, m.transform);
            // roof slab
            ScenarioBuilder.Box("Roof", new Vector3(0f, 6.8f, 2f), new Vector3(15f, 0.4f, 10f), concrete, m.transform);

            // glass facade panels
            ScenarioBuilder.Box("GlassFront", new Vector3(0f, 3.5f, 7.05f), new Vector3(12f, 5f, 0.1f), glass, m.transform, false);
            ScenarioBuilder.Box("GlassSide", new Vector3(8.05f, 3.5f, 2f), new Vector3(0.1f, 5f, 8f), glass, m.transform, false);

            // balcony
            ScenarioBuilder.Box("Balcony", new Vector3(0f, 5.0f, 7.5f), new Vector3(12f, 0.3f, 2f), concrete, m.transform);

            // pool (infinity)
            var poolObject = ScenarioBuilder.Box("Pool", new Vector3(6f, 0.1f, 9f), new Vector3(8f, 0.2f, 4f), pool, m.transform, false);
            ScenarioBuilder.Box("PoolEdge", new Vector3(6f, 0.2f, 11.1f), new Vector3(8.2f, 0.4f, 0.2f), concrete, m.transform);

            // driveway
            ScenarioBuilder.Box("Driveway", new Vector3(0f, 0.05f, -10f), new Vector3(6f, 0.1f, 8f), asphalt, m.transform, false);

            // lights
            ScenarioBuilder.AddLight("FacadeLight", m.transform, new Vector3(0f, 6f, 8f), LightType.Spot, new Color(1f, 0.9f, 0.7f), 4f, 25f, true);
            ScenarioBuilder.AddLight("PoolLight", m.transform, new Vector3(6f, 0.5f, 9f), LightType.Point, new Color(0.3f, 0.6f, 1f), 2f, 12f, false);
            ScenarioBuilder.AddLight("InteriorWarm", m.transform, new Vector3(0f, 3f, 2f), LightType.Point, new Color(1f, 0.85f, 0.6f), 2.5f, 14f, false);

            // vegetation (cylinders as palms)
            for (int v = 0; v < 3; v++)
            {
                ScenarioBuilder.Cylinder("Palm_" + v, new Vector3(-9f + v * 2f, 2f, 8f), 0.15f, 4f, wood, m.transform, false);
                ScenarioBuilder.Sphere("PalmCrown_" + v, new Vector3(-9f + v * 2f, 4.5f, 8f), 1.2f, leaf, m.transform, false);
            }
        }

        static void BuildRoads(Transform parent, Material asphalt)
        {
            // main spine road
            ScenarioBuilder.Box("Road_Main", new Vector3(0f, 0.02f, -30f), new Vector3(8f, 0.05f, 60f), asphalt, parent, false);
            ScenarioBuilder.Box("Road_Branch", new Vector3(-25f, 0.02f, 5f), new Vector3(6f, 0.05f, 40f), asphalt, parent, false);
        }

        static void BuildStreetLights(Transform parent, Material metal, Material neon)
        {
            for (int i = -2; i <= 2; i++)
            {
                var pole = new GameObject("StreetLight_" + i);
                pole.transform.SetParent(parent, false);
                pole.transform.position = new Vector3(-4f, 0f, -30f + i * 12f);
                ScenarioBuilder.Cylinder("Pole", Vector3.zero, 0.12f, 6f, metal, pole.transform, false);
                ScenarioBuilder.Box("Lamp", new Vector3(0f, 6.2f, 0f), new Vector3(0.6f, 0.2f, 0.6f), neon, pole.transform, false);
                ScenarioBuilder.AddLight("Light", pole.transform, new Vector3(0f, 6.2f, 0f), LightType.Point, new Color(1f, 0.9f, 0.65f), 3.5f, 18f, true);
            }
        }

        static void BuildGuardPosts(Transform parent, Material concrete, Material metal)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -52f : -52f;
                float z = i == 0 ? 12f : -12f;
                var gp = new GameObject("GuardPost_" + i);
                gp.transform.SetParent(parent, false);
                gp.transform.position = new Vector3(x, 0f, z);
                ScenarioBuilder.Box("Post", new Vector3(0f, 1f, 0f), new Vector3(1.2f, 2f, 1.2f), concrete, gp.transform);
                ScenarioBuilder.Cylinder("Barrier", new Vector3(1.5f, 0.8f, 0f), 0.08f, 2.5f, metal, gp.transform, false);
            }
        }

        static void BuildLighting(Transform parent)
        {
            var go = new GameObject("Lighting");
            go.transform.SetParent(parent, false);
            var sun = new GameObject("Sun");
            sun.transform.SetParent(go.transform, false);
            sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            var l = sun.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.95f, 0.85f);
            l.intensity = 1.2f;
            l.shadows = LightShadows.Soft;
        }

        static void SaveMat(Material m, string path)
        {
            System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.CreateAsset(m, path);
        }
    }
}
