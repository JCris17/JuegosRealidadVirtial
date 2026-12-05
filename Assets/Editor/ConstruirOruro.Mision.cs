using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Mecánica de agarrar y colocar: 3 ofrendas repartidas por el recorrido y 3 lugares (sockets) en el altar del Tío.
public static partial class ConstruirOruro
{
    public const string Exe = "Builds/Windows/ElTioDeOruro.exe", Apk = "Builds/Quest/ElTioDeOruro.apk";

    static void Mision(Transform camara, ControlEscritorio escritorio)
    {
        var t = Object.FindFirstObjectByType<Terrain>();
        var mision = new GameObject("Mision").AddComponent<MisionOfrendas>();
        var coca = AssetDatabase.LoadAssetAtPath<Material>(CarpetaMat + "/Coca.mat");

        // Ofrendas (modelos CC0 de Poly Haven): se sueltan unos cm sobre su apoyo y la física las asienta al empezar
        var botellas = Modelo("wine_bottles_01", null, Vector3.zero, 1f, 0, false);
        PrefabUtility.UnpackPrefabInstance(botellas, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var botella = botellas.transform.childCount > 0 ? botellas.transform.GetChild(0).gameObject : botellas; // una sola botella del juego de vinos
        botella.transform.SetParent(null);
        if (botella != botellas) Object.DestroyImmediate(botellas);
        Ofrenda("Ofrenda_Alcohol", EnSuelo(t, Sendero(-18f) + 1.4f, -18f, 0.3f), botella);

        var cuenco = Modelo("wooden_bowl_02", null, Vector3.zero, 1f, 0, false);
        var b = cuenco.GetComponentInChildren<Renderer>().bounds;
        // Se emparenta después de escalar: la raíz del FBX trae escala propia
        Prim(PrimitiveType.Sphere, "Hojas", null, b.center + Vector3.up * b.extents.y * 0.3f, new Vector3(b.size.x * 0.8f, b.size.y * 0.5f, b.size.z * 0.8f), coca, false).transform.SetParent(cuenco.transform, true);
        Ofrenda("Ofrenda_Coca", new Vector3(-2.7f, Piso + 1.3f, Boca - 2.1f), cuenco);

        Ofrenda("Ofrenda_Cigarros", new Vector3(1.35f, Piso + 1.3f, 70f), Modelo("cigarette_pack", null, Vector3.zero, 1.5f, 0, false)); // ×1.5: una cajetilla real es difícil de ver y agarrar en VR

        // Lugares del altar: dos a los lados del Tío sobre el banco y uno en el suelo frente a él
        var marca = Mat("LugarOfrenda", new Color(0.5f, 0.4f, 0.15f), null, 1, new Color(0.35f, 0.25f, 0.05f));
        var posiciones = new[] { new Vector3(3.05f, Piso + 0.62f, Nicho - 0.62f), new Vector3(3.05f, Piso + 0.62f, Nicho + 0.62f), new Vector3(2.45f, Piso + 0.02f, Nicho) };
        var lugares = new XRSocketInteractor[posiciones.Length];
        for (int i = 0; i < posiciones.Length; i++)
        {
            var go = new GameObject("Lugar_" + (i + 1));
            go.transform.position = posiciones[i] + Vector3.up * 0.1f;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.25f;
            lugares[i] = go.AddComponent<XRSocketInteractor>();
            Prim(PrimitiveType.Cylinder, "Marca", go.transform, posiciones[i], new Vector3(0.24f, 0.005f, 0.24f), marca, false).isStatic = false;
        }

        // Aviso de la misión pegado a la vista (abajo, sin tapar el centro)
        var aviso = new GameObject("AvisoMision").AddComponent<TextMeshPro>();
        aviso.transform.SetParent(camara, false);
        aviso.transform.localPosition = new Vector3(0, -0.12f, 0.6f);
        aviso.fontSize = 0.22f;
        aviso.alignment = TextAlignmentOptions.Center;
        aviso.color = new Color(0.95f, 0.88f, 0.7f);
        aviso.outlineWidth = 0.2f;
        aviso.rectTransform.sizeDelta = new Vector2(0.6f, 0.2f);
        aviso.textWrappingMode = TextWrappingModes.NoWrap;
        aviso.text = "";

        var so = new SerializedObject(mision);
        so.FindProperty("aviso").objectReferenceValue = aviso;
        so.FindProperty("tio").objectReferenceValue = Object.FindFirstObjectByType<TioVivo>();
        so.FindProperty("hud").objectReferenceValue = CrearHud(camara);
        var lista = so.FindProperty("lugares");
        lista.arraySize = lugares.Length;
        for (int i = 0; i < lugares.Length; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = lugares[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        // Escritorio: mira en el centro e interactores XRI en las manos para agarrar con clic
        var mira = new GameObject("Mira").AddComponent<TextMeshPro>();
        mira.transform.SetParent(camara, false);
        mira.transform.localPosition = new Vector3(0, 0, 0.5f);
        mira.fontSize = 0.25f;
        mira.alignment = TextAlignmentOptions.Center;
        mira.text = "+";
        mira.gameObject.SetActive(false);
        escritorio.mira = mira.gameObject;
        escritorio.manoIzq.gameObject.AddComponent<XRDirectInteractor>();
        escritorio.manoDer.gameObject.AddComponent<XRDirectInteractor>();
    }

    // Ofrenda agarrable: el modelo se centra bajo una raíz con Rigidbody y una caja de colisión de su tamaño
    static void Ofrenda(string nombre, Vector3 pos, GameObject visual)
    {
        var go = new GameObject(nombre);
        go.transform.position = pos;
        var b = visual.GetComponentInChildren<Renderer>().bounds;
        foreach (var r in visual.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        visual.transform.SetParent(go.transform, true);
        visual.transform.position += pos - b.center;
        foreach (var tr in go.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;
        go.AddComponent<BoxCollider>().size = b.size;
        go.AddComponent<Rigidbody>().mass = 0.4f;
        go.AddComponent<XRGrabInteractable>();
        Debug.Log($"[Oruro] {nombre}: {b.size.x:0.00} × {b.size.y:0.00} × {b.size.z:0.00} m");
    }

    [MenuItem("Oruro VR/4. Compilar Windows (.exe)")]
    public static void CompilarWindows() => Compilar(Exe, BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone);

    [MenuItem("Oruro VR/5. Compilar Quest (.apk)")]
    public static void CompilarQuest() => Compilar(Apk, BuildTarget.Android, BuildTargetGroup.Android);

    static void Compilar(string salida, BuildTarget target, BuildTargetGroup grupo)
    {
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Escena }, locationPathName = salida, target = target, targetGroup = grupo });
        Debug.Log($"[Oruro] Build {target}: {r.summary.result} errores={r.summary.totalErrors}");
        if (Application.isBatchMode && r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
