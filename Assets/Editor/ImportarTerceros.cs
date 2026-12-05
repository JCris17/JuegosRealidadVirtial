using UnityEditor;

// Poly Haven: los *_nor_gl_* son normales OpenGL (las que espera Unity) → tipo NormalMap; el HDRI se importa como cubemap.
public class ImportarTerceros : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Terceros/")) return;
        var imp = (TextureImporter)assetImporter;
        if (assetPath.Contains("_nor_gl")) imp.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith(".hdr")) imp.textureShape = TextureImporterShape.TextureCube;
    }

    // Mesh LOD automático: los modelos de Poly Haven traen 5-30k triángulos y el exterior pasaba del millón, demasiado para el Quest
    void OnPreprocessModel()
    {
        if (assetPath.StartsWith("Assets/Terceros/")) ((ModelImporter)assetImporter).generateMeshLods = true;
    }

    public override uint GetVersion() => 2; // reimporta lo ya copiado

    // Para assets copiados antes de que existiera este postprocesador
    [MenuItem("Oruro VR/0b. Reimportar Terceros")]
    public static void Reimportar() =>
        AssetDatabase.ImportAsset("Assets/Terceros", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
}
