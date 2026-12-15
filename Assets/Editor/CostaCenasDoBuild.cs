using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
#endif

namespace CostaLivre.Editor
{
    internal static class CostaCenasDoBuild
    {
        internal const string Inicial = "Assets/Scenes/HarborRun.unity";

#if UNITY_EDITOR
        internal static string[] Habilitadas() => Validar(
            EditorBuildSettings.scenes.Where(cena => cena.enabled).Select(cena => cena.path),
            caminho => AssetDatabase.LoadAssetAtPath<SceneAsset>(caminho) != null);
#endif

        // Não filtrar a primeira cena com erro: a próxima pode ser apenas um
        // cenário de autoria. Nunca reordenar os índices de cenas no build.
        internal static string[] Validar(IEnumerable<string> caminhos, Func<string, bool> existe)
        {
            var cenas = new List<string>();
            var vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string caminho in caminhos)
            {
                if (string.IsNullOrWhiteSpace(caminho) || !existe(caminho))
                    throw new InvalidOperationException($"Cena habilitada ausente ou inválida: {caminho}");
                if (!vistas.Add(caminho))
                    throw new InvalidOperationException($"Cena habilitada mais de uma vez: {caminho}");
                cenas.Add(caminho);
            }
            if (cenas.Count == 0 || cenas[0] != Inicial)
                throw new InvalidOperationException($"Habilite {Inicial} em primeiro lugar no Build Settings.");
            return cenas.ToArray();
        }
    }
}
