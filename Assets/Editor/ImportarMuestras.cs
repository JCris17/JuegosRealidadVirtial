using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;

// Importa el sample HandVisualizer de XR Hands (mallas de manos riggeadas). Uso en batch: -executeMethod ImportarMuestras.Manos
public static class ImportarMuestras
{
    [MenuItem("Oruro VR/0. Importar manos (XR Hands)")]
    public static void Manos()
    {
        var s = Sample.FindByPackage("com.unity.xr.hands", null).FirstOrDefault(x => x.displayName.Contains("Visualizer"));
        if (string.IsNullOrEmpty(s.displayName)) { Debug.LogError("No se encontró el sample HandVisualizer de com.unity.xr.hands"); return; }
        if (!s.isImported) s.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports);
        AssetDatabase.Refresh();
        Debug.Log("HandVisualizer en: " + s.importPath);
    }

    // Samples de XRI que pide la consigna. Uso en batch: -executeMethod ImportarMuestras.XRI
    [MenuItem("Oruro VR/0. Importar samples de XRI")]
    public static void XRI()
    {
        foreach (var nombre in new[] { "Starter Assets", "XR Interaction Simulator", "XR Device Simulator" })
        {
            var s = Sample.FindByPackage("com.unity.xr.interaction.toolkit", null).FirstOrDefault(x => x.displayName == nombre);
            if (string.IsNullOrEmpty(s.displayName)) throw new System.Exception("No se encontró el sample de XRI: " + nombre);
            if (!s.isImported) s.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports);
            Debug.Log($"[Oruro] Sample {nombre}: {s.importPath}");
        }
        AssetDatabase.Refresh();
    }
}
