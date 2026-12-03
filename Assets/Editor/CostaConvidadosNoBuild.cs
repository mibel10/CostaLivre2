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
                Atribuir(dados, "modeloDio", "DioBrando");
                Atribuir(dados, "modeloManon", "Manon");
                Atribuir(dados, "modeloDaniela", "Daniela");
                dados.ApplyModifiedPropertiesWithoutUndo();
            }

        void Atribuir(SerializedObject dados, string campo, string arquivo)
        {
            SerializedProperty propriedade = dados.FindProperty(campo);
            if (propriedade == null)
                throw new BuildFailedException($"Campo ausente para convidado: {campo}.");
            GameObject modelo = desenvolvimento ? AssetDatabase.LoadAssetAtPath<GameObject>(Pasta + arquivo + ".fbx") : null;
            if (desenvolvimento && modelo == null)
                throw new BuildFailedException($"FBX ausente ou inválido: {Pasta}{arquivo}.fbx.");
            propriedade.objectReferenceValue = modelo;
        }
    }
}
