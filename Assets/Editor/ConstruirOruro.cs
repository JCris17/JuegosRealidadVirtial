using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

// Genera la escena "Oruro" y configura OpenXR (Quest nativo .apk y PC vía Link/Air Link).
// Uso: menú "Oruro VR" o en batch: -executeMethod ConstruirOruro.ConfigurarXR / CrearEscena
public static partial class ConstruirOruro
{
    const string Escena = "Assets/Scenes/Oruro.unity";
    const string CarpetaMat = "Assets/Materiales";
    const string Vineta = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/TunnelingVignette/TunnelingVignette.prefab";
    const string Rig ="Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

    [MenuItem("Oruro VR/1. Configurar OpenXR")]
    public static void ConfigurarXR()
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget porTarget))
        {
            Directory.CreateDirectory("Assets/XR");
            porTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(porTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, porTarget, true);
        }
        foreach (var grupo in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
        {
            if (!BuildPipeline.IsBuildTargetSupported(grupo, grupo == BuildTargetGroup.Android ? BuildTarget.Android : BuildTarget.StandaloneWindows64))
            {
                Debug.LogWarning($"[Oruro] Módulo de {grupo} no instalado: se omite");
                continue;
            }
            if (!porTarget.HasManagerSettingsForBuildTarget(grupo)) porTarget.CreateDefaultManagerSettingsForBuildTarget(grupo);
            porTarget.SettingsForBuildTarget(grupo).InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(porTarget.ManagerSettingsForBuildTarget(grupo), typeof(OpenXRLoader).FullName, grupo);

            // Sin RefreshFeatures los perfiles aún no existen, GetFeature devuelve null y los mandos quedan sin enlazar (así falló la primera prueba con el visor)
            FeatureHelpers.RefreshFeatures(grupo);
            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(grupo);
            var features = new List<OpenXRFeature> { openxr.GetFeature<OculusTouchControllerProfile>(), openxr.GetFeature<MetaQuestTouchPlusControllerProfile>(), openxr.GetFeature<MetaQuestTouchProControllerProfile>() };
            if (grupo == BuildTargetGroup.Android) features.Add(openxr.GetFeature<MetaQuestFeature>());
            foreach (var f in features)
            {
                if (f == null) throw new System.Exception($"[Oruro] Falta una feature de OpenXR en {grupo}: los mandos no funcionarían");
                f.enabled = true;
                EditorUtility.SetDirty(f);
            }
            EditorUtility.SetDirty(openxr);
        }

        // Quest nativo: IL2CPP + ARM64 son obligatorios en el visor
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.equipovr.eltiodeoruro");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;

        PlayerSettings.companyName = "Equipo VR";
        PlayerSettings.productName = "El Tio de Oruro";
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.runInBackground = true;
        // Solo Direct3D 11: por defecto Unity 6 arranca en DX12, menos probado con el runtime de Oculus (sospechoso de la pantalla negra)
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });

        // El simulador de XRI tapa al visor real si se instancia solo: nunca automático (aviso del ingeniero)
        var sim = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset")); // la clase es internal: se carga por ruta
        sim.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab").boolValue = false;
        sim.FindProperty("m_AutomaticallyInstantiateInEditorOnly").boolValue = true;
        sim.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(porTarget);
        AssetDatabase.SaveAssets();
        Debug.Log("[Oruro] OpenXR configurado");
    }

    [MenuItem("Oruro VR/2. Crear escena")]
    public static void CrearEscena()
    {
        Directory.CreateDirectory(CarpetaMat);
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        controladores.Clear();
        matsPersonaje.Clear();
        var piel = Mat("Mano", new Color(0.75f, 0.55f, 0.42f));
        var inicio = CrearEscenario();

        // Jugador VR: CharacterController del rig; XRBodyTransformer sincroniza altura/centro con la cabeza y GravityProvider aplica gravedad
        var jugador = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Rig));
        jugador.transform.position = inicio;
        var cc = jugador.GetComponent<CharacterController>();
        cc.stepOffset = 0.3f;
        cc.slopeLimit = 45f;
        var camara = jugador.GetComponentInChildren<Camera>().transform;
        jugador.tag = "Player"; // EsJugador() de los scripts del equipo (ZonaAudioVR) exige CharacterController + tag Player

        // Manos VR: sustituyen al modelo genérico de mando; HandAnimation lee grip/gatillo
        foreach (var lado in new[] { "Left", "Right" })
        {
            var control = jugador.GetComponentsInChildren<Transform>(true).First(t => t.name == lado + " Controller");
            control.GetComponentsInChildren<Transform>(true).First(t => t.name == lado + " Controller Visual").gameObject.SetActive(false);
            var m = CrearMano(lado, control, piel, true).transform;
            // Palma hacia dentro, pulgar arriba (agarrando el mando); la muñeca queda detrás del grip
            m.localPosition = new Vector3(lado == "Left" ? -0.01f : 0.01f, -0.02f, -0.05f);
            m.localRotation = Quaternion.Euler(0, 0, lado == "Left" ? 90 : -90);
        }

        jugador.AddComponent<JugadorColisiones>();
        var escritorio = jugador.AddComponent<ControlEscritorio>();
        escritorio.camara = camara;
        escritorio.manoIzq = Mano("Left", camara, piel);
        escritorio.manoDer = Mano("Right", camara, piel);
        var luz = new GameObject("Linterna").AddComponent<Light>();
        luz.transform.SetParent(camara, false);
        luz.type = LightType.Spot; luz.range = 15; luz.spotAngle = 50; luz.intensity = 3;
        luz.shadows = LightShadows.None; luz.enabled = false;
        escritorio.linterna = luz;
        Mision(camara, escritorio);

        // Viñeta de confort de Starter Assets: solo en movimiento y giro continuos (los saltos no la necesitan)
        var vineta = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Vineta), camara);
        var controlVineta = vineta.GetComponent<TunnelingVignetteController>();
        foreach (LocomotionProvider p in new LocomotionProvider[] { jugador.GetComponentInChildren<ContinuousMoveProvider>(true), jugador.GetComponentInChildren<ContinuousTurnProvider>(true) })
            controlVineta.locomotionVignetteProviders.Add(new LocomotionVignetteProvider { locomotionProvider = p, enabled = true });

        new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
        var ajustes = CrearMenu(jugador.AddComponent<AjustesJugador>(), camara.GetComponent<Camera>());
        ajustes.vineta = vineta;
        CrearMenuInicio(ajustes, camara.GetComponent<Camera>(), inicio);

        EditorSceneManager.SaveScene(escena, Escena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Escena, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[Oruro] Escena creada");
    }

    [MenuItem("Oruro VR/3. Hornear luz")]
    public static void HornearLuz()
    {
        EditorSceneManager.OpenScene(Escena);
        bool ok = Lightmapping.Bake();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[Oruro] Luz horneada: " + ok);
    }

    // Menú world-space 0.6 × 0.6 m: rayo XRI con visor (TrackedDeviceGraphicRaycaster), ratón sin visor (GraphicRaycaster)
    static AjustesJugador CrearMenu(AjustesJugador a, Camera camara)
    {
        var res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
        };
        var menu = new GameObject("MenuAjustes", typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster), typeof(Image), typeof(VerticalLayoutGroup));
        var canvas = menu.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camara;
        ((RectTransform)menu.transform).sizeDelta = new Vector2(640, 660);
        menu.transform.localScale = Vector3.one * 0.001f;
        Piel(menu.GetComponent<Image>(), "Panel", 24);
        var vl = menu.GetComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(60, 60, 50, 50);
        vl.spacing = 12;
        vl.childControlHeight = vl.childControlWidth = true;
        vl.childForceExpandHeight = false;

        Texto("Ajustes", menu.transform, 44);
        a.textoVelocidad = Texto("", menu.transform, 28);
        a.velocidad = Deslizador(res, menu.transform, 1f, 4f, false);
        a.giroSuave = Interruptor(res, menu.transform, "Giro suave (si no, por pasos)");
        a.textoAngulo = Texto("", menu.transform, 28);
        a.angulo = Deslizador(res, menu.transform, 1, 6, true);
        a.teleport = Interruptor(res, menu.transform, "Teletransporte (stick der. arriba)");
        a.conVineta = Interruptor(res, menu.transform, "Viñeta de confort");
        a.textoAltura = Texto("", menu.transform, 28);
        a.altura = Deslizador(res, menu.transform, -0.4f, 0.4f, false);

        Boton(res, menu.transform, "Cerrar", 60, 30, a.AlternarMenu);

        a.menu = menu;
        return a;
    }

    // Menú de inicio fijo frente al punto de partida: mismo sistema que el de ajustes (rayo del mando con visor, ratón sin visor)
    static void CrearMenuInicio(AjustesJugador ajustes, Camera camara, Vector3 inicio)
    {
        var res = new DefaultControls.Resources { standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd") };
        var menu = new GameObject("MenuInicio", typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster), typeof(Image), typeof(VerticalLayoutGroup));
        var canvas = menu.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camara;
        ((RectTransform)menu.transform).sizeDelta = new Vector2(1000, 900);
        menu.transform.localScale = Vector3.one * 0.001f;
        menu.transform.position = inicio + new Vector3(0, 1.5f, 1.6f); // el jugador nace mirando a +z
        Piel(menu.GetComponent<Image>(), "Panel", 24);
        var vl = menu.GetComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(70, 70, 55, 55);
        vl.spacing = 14;
        vl.childControlHeight = vl.childControlWidth = true;
        vl.childForceExpandHeight = false;

        var titulo = Texto("El Tío de Oruro", menu.transform, 68);
        titulo.alignment = TextAlignmentOptions.Center;
        titulo.color = new Color(0.94f, 0.8f, 0.45f);
        titulo.fontStyle = FontStyles.Bold | FontStyles.SmallCaps;
        var descripcion = Texto("Misión: busca las 3 ofrendas de la ch'alla (alcohol, coca y cigarros) en el sendero, la bocamina y la galería, y déjalas en el altar del Tío.", menu.transform, 30);
        Texto("<b>Con visor:</b> stick izq. caminar · stick der. girar / teletransporte · grip agarrar y soltar · gatillo pulsar botones · botón Menú: ajustes", menu.transform, 26);
        Texto("<b>Sin visor:</b> WASD + ratón · Shift correr · clic sobre una ofrenda la agarra, soltar sobre el disco dorado la coloca · F linterna · Tab ajustes · Esc salir", menu.transform, 26);

        var m = menu.AddComponent<MenuInicio>();
        m.mision = Object.FindFirstObjectByType<MisionOfrendas>();
        m.titulo = titulo;
        m.descripcion = descripcion;
        m.textoJugar = Boton(res, menu.transform, "Jugar", 80, 38, m.Jugar).GetComponentInChildren<TMP_Text>();
        Boton(res, menu.transform, "Ajustes", 80, 38, ajustes.AlternarMenu);
        Boton(res, menu.transform, "Salir", 80, 38, m.Salir);
        var so = new SerializedObject(m.mision);
        so.FindProperty("menu").objectReferenceValue = m;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Sprite 9-slice de Assets/UI (los genera el script de Python del equipo); borde en píxeles
    static Sprite SpriteUI(string nombre, int borde)
    {
        string ruta = $"Assets/UI/{nombre}.png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        if (imp.textureType != TextureImporterType.Sprite || imp.spriteBorder.x != borde)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = Vector4.one * borde;
            imp.mipmapEnabled = true; // en VR el menú se ve a distancia: sin mipmaps el borde parpadea
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    // Marco de mina (madera oscura y borde dorado) para paneles y botones
    static void Piel(Image img, string sprite, int borde)
    {
        img.sprite = SpriteUI(sprite, borde);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 0.5f; // borde el doble de grueso: a escala 0.001 se perdería
        img.color = Color.white;
    }

    static GameObject Boton(DefaultControls.Resources res, Transform padre, string nombre, float alto, float tam, UnityEngine.Events.UnityAction accion)
    {
        var boton = DefaultControls.CreateButton(res);
        boton.name = "Boton" + nombre;
        boton.transform.SetParent(padre, false);
        boton.AddComponent<LayoutElement>().preferredHeight = alto;
        Piel(boton.GetComponent<Image>(), "Boton", 14);
        CambiarATMP(boton.transform.GetChild(0).gameObject, nombre, tam, TextAlignmentOptions.Center).color = new Color(1f, 0.93f, 0.8f);
        UnityEventTools.AddPersistentListener(boton.GetComponent<Button>().onClick, accion);
        return boton;
    }

    // HUD pegado a la vista (arriba a la izquierda): ofrendas colocadas y tiempo. Lo enciende la misión al pulsar Jugar.
    static TMP_Text CrearHud(Transform camara)
    {
        var hud = new GameObject("Hud", typeof(Canvas), typeof(Image));
        hud.transform.SetParent(camara, false);
        hud.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        ((RectTransform)hud.transform).sizeDelta = new Vector2(250, 56);
        hud.transform.localScale = Vector3.one * 0.0007f;
        hud.transform.localPosition = new Vector3(-0.17f, 0.13f, 0.6f);
        Piel(hud.GetComponent<Image>(), "Hud", 14);
        var t = Texto("", hud.transform, 22);
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        hud.SetActive(false);
        return t;
    }

    static TMP_Text Texto(string s, Transform padre, float tam)
    {
        var go = new GameObject("Texto", typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = s; t.fontSize = tam; t.color = new Color(1f, 0.93f, 0.8f);
        return t;
    }

    static Slider Deslizador(DefaultControls.Resources res, Transform padre, float min, float max, bool enteros)
    {
        var go = DefaultControls.CreateSlider(res);
        go.transform.SetParent(padre, false);
        go.AddComponent<LayoutElement>().preferredHeight = 36;
        var s = go.GetComponent<Slider>();
        s.minValue = min; s.maxValue = max; s.wholeNumbers = enteros;
        return s;
    }

    static Toggle Interruptor(DefaultControls.Resources res, Transform padre, string etiqueta)
    {
        var go = DefaultControls.CreateToggle(res);
        go.transform.SetParent(padre, false);
        go.AddComponent<LayoutElement>().preferredHeight = 44;
        var fondo = go.transform.GetChild(0);
        ((RectTransform)fondo).sizeDelta = new Vector2(40, 40);
        ((RectTransform)fondo.GetChild(0)).sizeDelta = new Vector2(40, 40); // Checkmark
        fondo.GetChild(0).GetComponent<Image>().color = new Color(0.15f, 0.1f, 0.05f);
        var etiquetaGo = go.transform.GetChild(1).gameObject;
        ((RectTransform)etiquetaGo.transform).offsetMin = new Vector2(56, 0);
        CambiarATMP(etiquetaGo, etiqueta, 28, TextAlignmentOptions.MidlineLeft).color = new Color(1f, 0.93f, 0.8f);
        return go.GetComponent<Toggle>();
    }

    // DefaultControls crea Text heredado (borroso en world-space); lo sustituimos por TextMeshPro
    static TMP_Text CambiarATMP(GameObject go, string s, float tam, TextAlignmentOptions alin)
    {
        Object.DestroyImmediate(go.GetComponent<Text>());
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = s; t.fontSize = tam; t.alignment = alin;
        return t;
    }

    // Mano de escritorio: trigger + Rigidbody cinemático para que las zonas de H4 la detecten. Inactiva hasta que ControlEscritorio confirma que no hay visor.
    static Transform Mano(string lado, Transform camara, Material mat)
    {
        var go = CrearMano(lado, camara, mat, false);
        go.transform.localRotation = Quaternion.Euler(0, 0, lado == "Left" ? 60 : -60);
        var col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(0.09f, 0.04f, 0.18f);
        col.isTrigger = true;
        go.AddComponent<Rigidbody>().isKinematic = true;
        go.SetActive(false);
        return go.transform;
    }

    static Material Mat(string nombre, Color c, Texture2D tex = null, float repetir = 1, Color? emision = null)
    {
        var ruta = $"{CarpetaMat}/{nombre}.mat";
        AssetDatabase.DeleteAsset(ruta);
        var m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")) { color = c, mainTexture = tex, mainTextureScale = Vector2.one * repetir };
        if (emision.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    static GameObject Caja(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre);
        go.transform.position = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var mf = go.GetComponent<MeshFilter>();
        mf.sharedMesh = MallaCaja(mf.sharedMesh, escala);
        // Piezas delgadas (vigas, rieles, tablones) reciben menos de 1 texel de lightmap y salen negras: mejor las sondas de luz
        if (escala.x + escala.y + escala.z - Mathf.Max(escala.x, Mathf.Max(escala.y, escala.z)) - Mathf.Min(escala.x, Mathf.Min(escala.y, escala.z)) < 0.5f) go.GetComponent<MeshRenderer>().receiveGI = UnityEngine.ReceiveGI.LightProbes;
        go.isStatic = true;
        return go;
    }
}
