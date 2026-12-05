using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMando : MonoBehaviour
{
    [Header("Referencias")]
    public Transform camara;
    public InputActionReference accionMover;


    [Header("Prueba en PC con mouse")]
    [Tooltip("Actívalo para mover la cámara con el mouse mientras pruebas en Unity.")]
    public bool usarMouseEnEditor = true;

    [Tooltip("Sensibilidad del mouse solamente para las pruebas en PC.")]
    public float sensibilidadMouse = 0.12f;

    [Tooltip("Máximo ángulo vertical de la cámara.")]
    public float limiteVertical = 75f;


    [Header("Movimiento con mando")]
    public float velocidad = 2.5f;

    [Range(0f, 1f)]
    public float zonaMuerta = 0.15f;


    [Header("Gravedad")]
    public float gravedad = -9.81f;


    private CharacterController controlador;

    private float velocidadVertical;

    // Rotación utilizada solamente para probar con mouse en PC.
    private float rotacionX;
    private float rotacionY;


    private void Awake()
    {
        controlador = GetComponent<CharacterController>();


        if (camara == null)
        {
            Debug.LogError(
                "PlayerMando: Debes asignar la Main Camera.",
                this
            );
        }


        if (accionMover == null)
        {
            Debug.LogError(
                "PlayerMando: Debes asignar Player/Move.",
                this
            );
        }


        // Guardamos la rotación inicial de la cámara.
        if (camara != null)
        {
            rotacionY = camara.localEulerAngles.y;

            rotacionX = Mathf.DeltaAngle(
                0f,
                camara.localEulerAngles.x
            );
        }
    }


    private void OnEnable()
    {
        if (accionMover != null)
        {
            accionMover.action.Enable();
        }


        // El cursor nunca desaparece ni se bloquea.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }


    private void Update()
    {
        if (camara == null || accionMover == null)
            return;


        // =====================================================
        // MOUSE SOLAMENTE PARA PROBAR EN PC
        // =====================================================

#if UNITY_EDITOR || UNITY_STANDALONE

        if (usarMouseEnEditor)
        {
            MoverCamaraConMouse();
        }

#endif


        // =====================================================
        // MOVIMIENTO DEL PLAYER CON MANDO / WASD
        // =====================================================

        MoverConMando();
    }


    // =========================================================
    // CAMARA CON MOUSE - SOLO PC
    // =========================================================

    private void MoverCamaraConMouse()
    {
        if (camara == null)
            return;


        if (Mouse.current == null)
            return;


        // Comprobar si el mouse está dentro de la ventana del juego.
        Vector2 posicionMouse =
            Mouse.current.position.ReadValue();


        bool mouseDentro =
            posicionMouse.x >= 0f &&
            posicionMouse.x < Screen.width &&
            posicionMouse.y >= 0f &&
            posicionMouse.y < Screen.height;


        if (!mouseDentro)
            return;


        // Leer movimiento relativo del mouse.
        Vector2 delta =
            Mouse.current.delta.ReadValue();


        // Movimiento horizontal.
        rotacionY +=
            delta.x * sensibilidadMouse;


        // Movimiento vertical.
        rotacionX -=
            delta.y * sensibilidadMouse;


        // Evitar dar una vuelta completa verticalmente.
        rotacionX = Mathf.Clamp(
            rotacionX,
            -limiteVertical,
            limiteVertical
        );


        // SOLAMENTE mueve la cámara.
        // No gira el Player.
        camara.localRotation =
            Quaternion.Euler(
                rotacionX,
                rotacionY,
                0f
            );


        // Mantener cursor visible.
        Cursor.lockState =
            CursorLockMode.None;

        Cursor.visible =
            true;
    }


    // =========================================================
    // MOVIMIENTO DEL PLAYER CON MANDO
    // =========================================================

    private void MoverConMando()
    {
        // Leer Player/Move.
        //
        // Puede venir de:
        // - Gamepad
        // - Joystick
        // - WASD para pruebas en PC

        Vector2 entrada =
            accionMover.action.ReadValue<Vector2>();


        // Zona muerta para evitar pequeños movimientos
        // accidentales del joystick.
        if (entrada.magnitude < zonaMuerta)
        {
            entrada = Vector2.zero;
        }


        /*
         * IMPORTANTE:
         *
         * EL MANDO NO GIRA LA CAMARA.
         *
         * La cámara únicamente obtiene su dirección de:
         *
         * PC:
         *      Mouse
         *
         * Android:
         *      movimiento físico del celular
         *      mediante Google Cardboard.
         *
         * Aquí solamente usamos la dirección actual
         * de la cámara para determinar hacia dónde
         * debe desplazarse el Player.
         */


        // -----------------------------------------------------
        // ADELANTE SEGÚN DONDE MIRA LA CÁMARA
        // -----------------------------------------------------

        Vector3 adelante =
            camara.forward;


        // Quitamos movimiento vertical.
        adelante.y = 0f;


        if (adelante.sqrMagnitude > 0.001f)
        {
            adelante.Normalize();
        }


        // -----------------------------------------------------
        // DERECHA SEGÚN LA CÁMARA
        // -----------------------------------------------------

        Vector3 derecha =
            camara.right;


        derecha.y = 0f;


        if (derecha.sqrMagnitude > 0.001f)
        {
            derecha.Normalize();
        }


        /*
         * entrada.y
         *
         *  1 = avanzar
         * -1 = retroceder
         *
         * entrada.x
         *
         *  1 = derecha
         * -1 = izquierda
         */


        Vector3 direccion =
            adelante * entrada.y +
            derecha * entrada.x;


        // Evitar que diagonal sea más rápida.
        if (direccion.sqrMagnitude > 1f)
        {
            direccion.Normalize();
        }


        Vector3 movimiento =
            direccion * velocidad;


        // -----------------------------------------------------
        // GRAVEDAD
        // -----------------------------------------------------

        if (controlador.isGrounded &&
            velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }


        velocidadVertical +=
            gravedad * Time.deltaTime;


        movimiento.y =
            velocidadVertical;


        // -----------------------------------------------------
        // MOVER PLAYER
        // -----------------------------------------------------

        controlador.Move(
            movimiento * Time.deltaTime
        );
    }


    private void OnDisable()
    {
        if (accionMover != null)
        {
            accionMover.action.Disable();
        }


        Cursor.lockState =
            CursorLockMode.None;

        Cursor.visible =
            true;
    }
}