using UnityEditor;

namespace VrBento.EditorTools
{
    /// <summary>
    /// Modelos da pasta Resources/Kenney: malhas legíveis (o cenário é combinado em tempo de execução
    /// com StaticBatchingUtility) e sem animações, câmeras ou luzes.
    /// </summary>
    public sealed class KenneyImport : AssetPostprocessor
    {
        // Mudar este número refaz a importação de todos os modelos.
        public override uint GetVersion() => 2;

        private void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Resources/Kenney/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            // Normais recalculadas e suavizadas: sem isso cada face aparece como um polígono chapado.
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
            importer.normalSmoothingAngle = 75f;
        }
    }
}
