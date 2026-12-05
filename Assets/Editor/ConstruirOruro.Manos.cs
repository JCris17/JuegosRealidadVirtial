using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;

// Manos del sample HandVisualizer (XR Hands) con Animator Grip × Pinch para HandAnimation.cs.
// Las mallas no traen clips: se generan 4 poses doblando las falanges sobre su eje X local.
public static partial class ConstruirOruro
{
    const string CarpetaManos = "Assets/Samples/XR Hands/1.9.0/HandVisualizer/Models/";
    const string CarpetaAnim = "Assets/Animaciones";
    const string AccionesXRI = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/XRI Default Input Actions.inputactions";

    static readonly string[] Dedos = { "Index", "Middle", "Ring", "Little" };

    // Grados de flexión (proximal, intermedia, distal) por dedo, y (metacarpo, proximal, distal) del pulgar
    struct Pose { public float indice, resto, pulgar; }

    // lado: "Left"/"Right". Devuelve la mano instanciada (inactiva si es de escritorio la decide quien llama).
    static GameObject CrearMano(string lado, Transform padre, Material piel, bool conInput)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaManos + lado + "Hand.fbx");
        var mano = (GameObject)PrefabUtility.InstantiatePrefab(fbx, padre);
        mano.name = "Mano" + (lado == "Left" ? "Izq" : "Der") + (conInput ? "VR" : "");
        foreach (var r in mano.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = piel; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        if (!mano.TryGetComponent(out Animator anim)) anim = mano.AddComponent<Animator>();
        anim.runtimeAnimatorController = ControladorMano(lado, fbx.transform);
        anim.applyRootMotion = false;

        if (conInput)
        {
            var refs = AssetDatabase.LoadAllAssetsAtPath(AccionesXRI).OfType<InputActionReference>().ToArray();
            InputActionReference Ref(string accion) => refs.First(x => x.action.actionMap.name == $"XRI {lado} Interaction" && x.action.name == accion);
            var so = new SerializedObject(mano.AddComponent<HandAnimation>());
            so.FindProperty("gripActionRefrerence").objectReferenceValue = Ref("Select Value");
            so.FindProperty("triggerActionRefrerence").objectReferenceValue = Ref("Activate Value");
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return mano;
    }

    // Uno por lado y por generación de escena: la mano VR y la de escritorio lo comparten (recrearlo dejaba a la VR sin animación)
    static readonly System.Collections.Generic.Dictionary<string, AnimatorController> controladores = new System.Collections.Generic.Dictionary<string, AnimatorController>();

    static AnimatorController ControladorMano(string lado, Transform modelo)
    {
        if (controladores.TryGetValue(lado, out var hecho) && hecho != null) return hecho;
        Directory.CreateDirectory(CarpetaAnim);
        string ruta = $"{CarpetaAnim}/Mano{lado}.controller";
        AssetDatabase.DeleteAsset(ruta);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        ctrl.AddParameter("Grip", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Pinch", AnimatorControllerParameterType.Float);
        ctrl.CreateBlendTreeInController("Mano", out var arbol);
        arbol.blendType = BlendTreeType.FreeformCartesian2D;
        arbol.blendParameter = "Grip";
        arbol.blendParameterY = "Pinch";
        // (grip, gatillo): abierta · agarre (índice libre, como al sujetar el mando) · pinza · puño
        arbol.AddChild(ClipMano(ctrl, lado, modelo, "Abierta", new Pose { indice = 8, resto = 10, pulgar = 5 }), new Vector2(0, 0));
        arbol.AddChild(ClipMano(ctrl, lado, modelo, "Agarre", new Pose { indice = 20, resto = 85, pulgar = 30 }), new Vector2(1, 0));
        arbol.AddChild(ClipMano(ctrl, lado, modelo, "Pinza", new Pose { indice = 60, resto = 15, pulgar = 35 }), new Vector2(0, 1));
        arbol.AddChild(ClipMano(ctrl, lado, modelo, "Puno", new Pose { indice = 85, resto = 90, pulgar = 45 }), new Vector2(1, 1));
        AssetDatabase.SaveAssets();
        return controladores[lado] = ctrl;
    }

    // Clip de una sola pose guardado dentro del .controller
    static AnimationClip ClipMano(AnimatorController ctrl, string lado, Transform modelo, string nombre, Pose p)
    {
        var clip = new AnimationClip { name = nombre };
        string L = lado == "Left" ? "L_" : "R_";
        void Doblar(string hueso, float grados)
        {
            var t = modelo.GetComponentsInChildren<Transform>().First(x => x.name == L + hueso);
            string camino = AnimationUtility.CalculateTransformPath(t, modelo);
            var q = t.localRotation * Quaternion.Euler(grados, 0, 0);
            string[] comp = { "x", "y", "z", "w" };
            for (int i = 0; i < 4; i++)
                clip.SetCurve(camino, typeof(Transform), "m_LocalRotation." + comp[i], AnimationCurve.Constant(0, 1f / 30, q[i]));
        }
        foreach (var d in Dedos)
        {
            float g = d == "Index" ? p.indice : p.resto;
            Doblar(d + "Proximal", g * 0.8f);
            Doblar(d + "Intermediate", g);
            Doblar(d + "Distal", g * 0.6f);
        }
        Doblar("ThumbMetacarpal", p.pulgar * 0.4f);
        Doblar("ThumbProximal", p.pulgar * 0.7f);
        Doblar("ThumbDistal", p.pulgar);
        AssetDatabase.AddObjectToAsset(clip, ctrl);
        return clip;
    }
}
