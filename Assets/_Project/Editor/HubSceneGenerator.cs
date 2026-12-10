using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using CostaLivre.Scenarios;

namespace CostaLivre.Scenarios.Editor
{
    public static class HubSceneGenerator
    {
        [MenuItem("Costa Livre/Scenarios/Generate Hub Scene")]
        public static void Generate()
        {
            string folder = "Assets/_Project/Scenes";
            ScenarioBuilder.EnsureFolder(folder);
            ScenarioBuilder.EnsureFolder("Assets/_Project/Materials");
            var matGround = ScenarioBuilder.Mat("M_Ground", new Color(0.2f,0.2f,0.22f));
            var matPortal = ScenarioBuilder.Mat("M_Portal", new Color(0.1f, 0.1f, 0.15f), 0.5f, 0.9f, new Color(0.2f, 0.6f, 1f) * 2f);
            var matLabel = ScenarioBuilder.Mat("M_Label", Color.white);
            var matOrb = ScenarioBuilder.Mat("M_Orb", new Color(0.1f,0.1f,0.12f),0.5f,0.9f,new Color(1f,0.8f,0.3f)*3f);
            AssetDatabase.CreateAsset(matGround, "Assets/_Project/Materials/M_Ground.mat");
            AssetDatabase.CreateAsset(matPortal, "Assets/_Project/Materials/M_Portal.mat");
            AssetDatabase.CreateAsset(matLabel, "Assets/_Project/Materials/M_Label.mat");
            AssetDatabase.CreateAsset(matOrb, "Assets/_Project/Materials/M_Orb.mat");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("AAA_Scenarios_Showcase");
            EditorSceneManager.MoveGameObjectToScene(root, scene);

            // ground
            var ground = ScenarioBuilder.Plane("Ground", Vector3.zero, new Vector3(200,1,200), matGround, root.transform);
            // portals for each scenario
            string[] names = { "ID32 Condominio", "ID33 Conjunto", "ID34 Favela", "ID37 Estadio", "ID39 Shopping", "ID51 Praia", "ID151 Boate", "ID152 Strip", "ID153 Cassino", "ID173 TV", "ID175 Mansao", "ID207 CarroFogo", "ID252 Cobertura", "ID256 Supermercado" };
            for (int i = 0; i < names.Length; i++)
            {
                float a = i * (360f / names.Length) * Mathf.Deg2Rad;
                float r = 60f;
                Vector3 portalPos = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                var portal = new GameObject("Portal_" + i);
                portal.transform.SetParent(root.transform, false);
                portal.transform.localPosition = portalPos;
                ScenarioBuilder.Box("Frame", new Vector3(0f, 2.5f, 0f), new Vector3(4f, 5f, 0.5f), matPortal, portal.transform, false);
                ScenarioBuilder.Box("Label", new Vector3(0f, 3f, -0.3f), new Vector3(3.5f, 0.6f, 0.1f), matLabel, portal.transform, false);
                var labelText = new GameObject("LabelText");
                labelText.transform.SetParent(portal.transform, false);
                labelText.transform.localPosition = new Vector3(0f, 3f, -0.36f);
                labelText.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var text = labelText.AddComponent<TextMesh>();
                text.text = names[i];
                text.fontSize = 48;
                text.characterSize = 0.18f;
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.color = Color.black;
                text.richText = false;
                ScenarioBuilder.AddLight("Light", portal.transform, new Vector3(0f, 2.5f, 0f), LightType.Point, new Color(0.2f, 0.6f, 1f), 2f, 8f, false);
            }
            // center showcase
            ScenarioBuilder.Sphere("CenterOrb", new Vector3(0,3,0), 1.5f, matOrb, root.transform, false);
            ScenarioBuilder.AddLight("CenterLight", root.transform, new Vector3(0,3,0), LightType.Point, new Color(1f,0.8f,0.3f), 4f, 20f, false);

            if (!EditorSceneManager.SaveScene(scene, folder + "/AAA_Scenarios_Showcase.unity"))
            {
                Debug.LogError("[Hub] Falha ao salvar a cena AAA_Scenarios_Showcase.");
                return;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Hub] AAA_Scenarios_Showcase gerado.");
        }
    }
}
