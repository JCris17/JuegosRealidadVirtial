using System.Collections.Generic;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

// Ajustes de locomoción guardados en PlayerPrefs y menú world-space (botón Menú del mando izq. con visor, Tab sin visor).
public class AjustesJugador : MonoBehaviour
{
    public GameObject menu, vineta;
    public Slider velocidad, angulo, altura;
    public Toggle giroSuave, teleport, conVineta;
    public TMP_Text textoVelocidad, textoAngulo, textoAltura;

    public static bool MenuAbierto { get; private set; }

    XROrigin origen;
    ContinuousMoveProvider mover;
    SnapTurnProvider giroPasos;
    TeleportationProvider teleportador;
    ControllerInputActionManager[] mandos;
    InputAction botonMenu;
    readonly List<InputAction> accionesTeleport = new List<InputAction>();

    void Start()
    {
        origen = GetComponent<XROrigin>();
        mover = GetComponentInChildren<ContinuousMoveProvider>(true);
        giroPasos = GetComponentInChildren<SnapTurnProvider>(true);
        teleportador = GetComponentInChildren<TeleportationProvider>(true);
        mandos = GetComponentsInChildren<ControllerInputActionManager>(true);
        foreach (var asset in GetComponent<InputActionManager>().actionAssets)
            foreach (var nombre in new[] { "XRI Left Locomotion/Teleport Mode", "XRI Right Locomotion/Teleport Mode" })
                if (asset.FindAction(nombre) is { } a) accionesTeleport.Add(a);

        velocidad.value = PlayerPrefs.GetFloat("velocidad", 2f);
        angulo.value = PlayerPrefs.GetInt("anguloPasos", 3); // pasos de 15°: 3 = 45°
        altura.value = PlayerPrefs.GetFloat("altura", 0f);
        giroSuave.isOn = PlayerPrefs.GetInt("giroSuave", 0) == 1;
        teleport.isOn = PlayerPrefs.GetInt("teleport", 1) == 1;
        conVineta.isOn = PlayerPrefs.GetInt("vineta", 1) == 1;
        foreach (var s in new[] { velocidad, angulo, altura }) s.onValueChanged.AddListener(_ => Aplicar());
        foreach (var t in new[] { giroSuave, teleport, conVineta }) t.onValueChanged.AddListener(_ => Aplicar());
        Aplicar();

        botonMenu = new InputAction(binding: "<XRController>{LeftHand}/{MenuButton}");
        botonMenu.performed += _ => AlternarMenu();
        botonMenu.Enable();
        menu.SetActive(false);
        MenuAbierto = false; // estático: sin domain reload sobreviviría a la partida anterior
    }

    void OnDestroy() => botonMenu?.Dispose();

    void Aplicar()
    {
        mover.moveSpeed = velocidad.value;
        giroPasos.turnAmount = angulo.value * 15f;
        foreach (var m in mandos) m.smoothTurnEnabled = giroSuave.isOn;
        teleportador.enabled = teleport.isOn;
        vineta.SetActive(conVineta.isOn);
        textoVelocidad.text = $"Velocidad: {velocidad.value:0.0} m/s";
        textoAngulo.text = $"Ángulo de giro por pasos: {giroPasos.turnAmount:0}°";
        textoAltura.text = $"Ajuste de altura: {altura.value * 100:+0;-0;0} cm";

        PlayerPrefs.SetFloat("velocidad", velocidad.value);
        PlayerPrefs.SetInt("anguloPasos", (int)angulo.value);
        PlayerPrefs.SetFloat("altura", altura.value);
        PlayerPrefs.SetInt("giroSuave", giroSuave.isOn ? 1 : 0);
        PlayerPrefs.SetInt("teleport", teleport.isOn ? 1 : 0);
        PlayerPrefs.SetInt("vineta", conVineta.isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    void LateUpdate()
    {
        // Misma regla que XROrigin (suelo = 0, dispositivo = CameraYOffset) más el ajuste del jugador; se reaplica porque XROrigin la reescribe al cambiar de modo
        float baseY = origen.CurrentTrackingOriginMode == UnityEngine.XR.TrackingOriginModeFlags.Floor ? 0f : origen.CameraYOffset;
        origen.CameraFloorOffsetObject.transform.localPosition = new Vector3(0, baseY + altura.value, 0);

        // ControllerInputActionManager reactiva el modo teleport en varios eventos; si está apagado lo volvemos a apagar
        if (!teleport.isOn)
            foreach (var a in accionesTeleport)
                if (a.enabled) a.Disable();
    }

    public void AlternarMenu()
    {
        MenuAbierto = !MenuAbierto;
        if (MenuAbierto)
        {
            // Aparece 1.2 m delante de la cabeza, a la altura de los ojos
            var cam = origen.Camera.transform;
            var frente = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            menu.transform.SetPositionAndRotation(cam.position + frente * 1.2f, Quaternion.LookRotation(frente));
        }
        menu.SetActive(MenuAbierto);
    }
}
