using UnityEditor;
using UnityEngine;

namespace CostaLivre.Editor
{
    internal sealed class CostaImportarRostos : AssetPostprocessor
    {
        // Incrementar também ao mudar CostaFormaFacial/CostaGerarRosto.
        public override uint GetVersion() => 1;
        private void OnPostprocessModel(GameObject modelo) => CostaGerarRosto.Importar(assetPath, modelo);
    }
}
