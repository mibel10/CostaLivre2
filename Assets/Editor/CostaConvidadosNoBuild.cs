using CostaLivre;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class CostaConvidadosNoBuild : IProcessSceneWithReport
{
    private const string Pasta = "Assets/HarborPrototype/ArteConvidados/";
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null)
            return;

        bool desenvolvimento = (report.summary.options & BuildOptions.Development) != 0;
        foreach (GameObject raiz in scene.GetRootGameObjects())
            foreach (HarborRun jogo in raiz.GetComponentsInChildren<HarborRun>(true))
            {
                var dados = new SerializedObject(jogo);
                Atribuir<GameObject>(dados, "modeloDio", "DioBrando.fbx");
                Atribuir<GameObject>(dados, "modeloManon", "Manon.fbx");
                Atribuir<GameObject>(dados, "modeloDaniela", "Daniela.fbx");
                Atribuir<AudioClip>(dados, "faixaPose", "GoldenWind.mp3");
                Atribuir<AudioClip>(dados, "faixaRefrao", "Gnarly.mp3");
                dados.ApplyModifiedPropertiesWithoutUndo();
            }

        void Atribuir<T>(SerializedObject dados, string campo, string arquivo) where T : Object
        {
            SerializedProperty propriedade = dados.FindProperty(campo);
            if (propriedade == null)
                throw new BuildFailedException($"Campo ausente para convidado: {campo}.");
            T recurso = desenvolvimento ? AssetDatabase.LoadAssetAtPath<T>(Pasta + arquivo) : null;
            if (desenvolvimento && recurso == null)
                throw new BuildFailedException($"Recurso de prévia ausente ou inválido: {Pasta}{arquivo}.");
            propriedade.objectReferenceValue = recurso;
        }
    }
}
