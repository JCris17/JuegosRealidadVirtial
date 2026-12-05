using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Management;

// Respaldo sin visor: si no hay HMD activo, teclado/ratón mueven el mismo CharacterController del XR Origin.
// WASD/ratón caminar/mirar · Q/E giro por pasos · Shift correr · clic izq/der adelantar mano y cerrar puño · 1/2 + ratón mover mano · F linterna · Tab menú · Esc salir
// Clic manteniendo la mira sobre una ofrenda: esa mano la agarra; al soltar apuntando a un lugar del altar, la deja ahí.
public class ControlEscritorio : MonoBehaviour
{
    public Transform camara, manoIzq, manoDer;
    public Light linterna;
    public GameObject mira;
    public float alcanceAgarre = 3f;
    public float sensibilidad = 0.12f;
    public float multiplicadorCorrer = 1.8f;

    static readonly Vector3 reposoIzq = new Vector3(-0.22f, -0.28f, 0.4f), reposoDer = new Vector3(0.22f, -0.28f, 0.4f);
    CharacterController cc;
    AjustesJugador ajustes;
    ContinuousMoveProvider mover;
    SnapTurnProvider giro;
    Vector3 libreIzq, libreDer;
    float pitch, velY;
    bool activo;
    Animator animIzq, animDer;
    XRDirectInteractor agarreIzq, agarreDer;
    readonly RaycastHit[] impactos = new RaycastHit[16];

    IEnumerator Start()
    {
        yield return new WaitForSeconds(1f);
        // Nunca en el visor (Quest nativo), ni en PC si OpenXR arrancó aunque el visor tarde en despertar: este modo apaga el seguimiento de la cabeza
        if (Application.isMobilePlatform || XRSettings.isDeviceActive || XRGeneralSettings.Instance?.Manager?.activeLoader != null) yield break;
        cc = GetComponent<CharacterController>();
        ajustes = GetComponent<AjustesJugador>();
        // Velocidad y ángulo salen de los providers XRI, así el menú (H2) afecta a visor y escritorio por igual.
        mover = GetComponentInChildren<ContinuousMoveProvider>(true);
        giro = GetComponentInChildren<SnapTurnProvider>(true);
        // Ojos a 1.65 m sobre el suelo: la cámara cuelga del Camera Offset, que ya sube CameraYOffset (+ ajuste de altura del menú)
        camara.localPosition = new Vector3(0, 1.65f - GetComponent<XROrigin>().CameraYOffset, 0);
        camara.localRotation = Quaternion.identity; // con el menú de inicio abierto el ratón aún no orienta la cámara
        foreach (var t in camara.GetComponents<Behaviour>())
            if (t.GetType().Name.Contains("TrackedPoseDriver")) t.enabled = false;
        // Sin mandos, las manos VR quedarían en el suelo del rig: se ocultan y se usan las de escritorio
        foreach (var h in GetComponentsInChildren<HandAnimation>()) h.gameObject.SetActive(false);
        manoIzq.gameObject.SetActive(true);
        manoDer.gameObject.SetActive(true);
        animIzq = manoIzq.GetComponent<Animator>();
        animDer = manoDer.GetComponent<Animator>();
        agarreIzq = manoIzq.GetComponent<XRDirectInteractor>();
        agarreDer = manoDer.GetComponent<XRDirectInteractor>();
        if (mira != null) mira.SetActive(true);
        libreIzq = reposoIzq; libreDer = reposoDer;
        // Ya en reposo: con el menú de inicio abierto PosarMano aún no corre y las manos quedarían pegadas a la cámara
        manoIzq.localPosition = reposoIzq; manoDer.localPosition = reposoDer;
        Cursor.lockState = CursorLockMode.Locked;
        activo = true;
    }

    void Update()
    {
        if (!activo) return;
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (kb == null || mouse == null) return;
        if (kb.escapeKey.wasPressedThisFrame) Application.Quit();
        if (kb.tabKey.wasPressedThisFrame) ajustes.AlternarMenu();
        // Cada frame, porque el menú también se cierra con su botón "Cerrar"
        bool enMenu = AjustesJugador.MenuAbierto || MenuInicio.Abierto;
        Cursor.lockState = enMenu ? CursorLockMode.None : CursorLockMode.Locked;
        // Misma fórmula que CharacterControllerBodyManipulator de XRI (cápsula hasta la cabeza), que no corre porque aquí movemos el CC directamente
        cc.height = transform.InverseTransformPoint(camara.position).y;
        cc.center = new Vector3(0, cc.height * 0.5f + cc.skinWidth, 0);
        if (enMenu) return;
        if (kb.fKey.wasPressedThisFrame) linterna.enabled = !linterna.enabled;

        // Ratón: mira, salvo que 1/2 estén pulsadas (entonces mueve esa mano en el plano de la cámara)
        Vector2 d = mouse.delta.ReadValue() * sensibilidad;
        bool mueveIzq = kb.digit1Key.isPressed, mueveDer = kb.digit2Key.isPressed;
        if (mueveIzq) libreIzq = MoverMano(libreIzq, d);
        if (mueveDer) libreDer = MoverMano(libreDer, d);
        if (!mueveIzq && !mueveDer)
        {
            transform.Rotate(0, d.x, 0);
            pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
            camara.localRotation = Quaternion.Euler(pitch, 0, 0);
        }
        // Soltar 1/2 deja la mano donde estaba; clic la adelanta 0.3 m mientras se mantiene
        PosarMano(manoIzq, animIzq, libreIzq, mouse.leftButton.isPressed);
        PosarMano(manoDer, animDer, libreDer, mouse.rightButton.isPressed);
        Agarrar(agarreIzq, mouse.leftButton);
        Agarrar(agarreDer, mouse.rightButton);

        float angulo = giro != null ? giro.turnAmount : 45f;
        if (kb.qKey.wasPressedThisFrame) transform.Rotate(0, -angulo, 0);
        if (kb.eKey.wasPressedThisFrame) transform.Rotate(0, angulo, 0);

        Vector2 m = Vector2.zero;
        if (kb.wKey.isPressed) m.y += 1; if (kb.sKey.isPressed) m.y -= 1;
        if (kb.dKey.isPressed) m.x += 1; if (kb.aKey.isPressed) m.x -= 1;
        float vel = (mover != null ? mover.moveSpeed : 2f) * (kb.leftShiftKey.isPressed ? multiplicadorCorrer : 1f);
        velY = cc.isGrounded ? -1f : velY - 9.81f * Time.deltaTime;
        Vector3 dir = transform.TransformDirection(new Vector3(m.x, 0, m.y).normalized) * vel;
        cc.Move((dir + Vector3.up * velY) * Time.deltaTime);
    }

    // Selección manual de XRI: el socket del altar y la física del objeto se comportan igual que con los mandos
    void Agarrar(XRDirectInteractor mano, ButtonControl boton)
    {
        if (mano == null) return;
        if (boton.wasPressedThisFrame && !mano.hasSelection
            && Physics.Raycast(camara.position, camara.forward, out var hit, alcanceAgarre, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<XRGrabInteractable>() is XRGrabInteractable objeto)
            mano.StartManualInteraction((IXRSelectInteractable)objeto);

        if (boton.wasReleasedThisFrame && mano.isPerformingManualInteraction)
        {
            // Apuntando a un lugar del altar: la ofrenda se deja caer en su centro y el socket la toma
            int n = Physics.RaycastNonAlloc(camara.position, camara.forward, impactos, alcanceAgarre, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
                if (impactos[i].collider.GetComponent<XRSocketInteractor>() is XRSocketInteractor lugar && !lugar.hasSelection)
                {
                    mano.interactablesSelected[0].transform.position = lugar.transform.position;
                    break;
                }
            mano.EndManualInteraction();
        }
    }

    static Vector3 MoverMano(Vector3 p, Vector2 d)
    {
        p += new Vector3(d.x, d.y, 0) * 0.01f;
        return new Vector3(Mathf.Clamp(p.x, -0.5f, 0.5f), Mathf.Clamp(p.y, -0.5f, 0.3f), p.z);
    }

    // Clic: adelanta la mano y cierra el puño (mismos parámetros Grip/Pinch que HandAnimation en VR)
    static void PosarMano(Transform mano, Animator anim, Vector3 libre, bool alcanzar)
    {
        var objetivo = libre + (alcanzar ? Vector3.forward * 0.3f : Vector3.zero);
        mano.localPosition = Vector3.Lerp(mano.localPosition, objetivo, 15f * Time.deltaTime);
        float cierre = Mathf.MoveTowards(anim.GetFloat("Grip"), alcanzar ? 1f : 0f, 6f * Time.deltaTime);
        anim.SetFloat("Grip", cierre);
        anim.SetFloat("Pinch", cierre);
    }
}
