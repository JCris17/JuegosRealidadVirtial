using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

[RequireComponent(typeof(CharacterController))]
public class PlayerTeletransporte : MonoBehaviour
{
    [Header("Referencias")]
    public Transform camara;

    [Tooltip("Objeto visual del punto que crecerá mientras mantienes la mirada.")]
    public Transform indicadorMirada;


    [Header("Prueba en PC con mouse")]
    public bool usarMouseEnEditor = true;

    [Tooltip("Sensibilidad del mouse solamente para probar en PC.")]
    public float sensibilidadMouse = 0.12f;

    public float limiteVertical = 75f;


    [Header("Teletransporte")]
    public LayerMask capaTeleportable;

    [Tooltip("Distancia máxima para teletransportarse.")]
    public float distanciaMaxima = 15f;

    [Tooltip("Tiempo que debes mantener la mirada fija.")]
    public float tiempoParaTeleportar = 1.5f;

    [Tooltip("Altura adicional al aparecer sobre el suelo.")]
    public float alturaDestino = 0.1f;


    [Header("Indicador de mirada")]
    public float multiplicadorEscala = 2.5f;

    [Tooltip("Qué tan diferente puede ser el punto antes de considerar que moviste la mirada.")]
    public float toleranciaPunto = 0.35f;


    [Header("Cooldown")]
    public float tiempoCooldown = 5f;

    public Image circuloCooldown;

    public TMP_Text textoCooldown;


    private CharacterController controlador;

    private Vector3 escalaOriginalIndicador;

    private float tiempoMirando = 0f;

    private float tiempoCooldownActual = 0f;

    private bool cooldownActivo = false;

    private Vector3 ultimoPuntoMirado;

    private Collider ultimoCollider;

    private bool teniaObjetivo = false;


    // Rotación de prueba en PC
    private float rotacionX;
    private float rotacionY;


    private void Awake()
    {
        controlador = GetComponent<CharacterController>();


        if (camara == null)
        {
            Debug.LogError(
                "PlayerTeletransporte: debes asignar la Main Camera.",
                this
            );
        }


        if (indicadorMirada != null)
        {
            escalaOriginalIndicador =
                indicadorMirada.localScale;
        }


        if (camara != null)
        {
            rotacionY = camara.localEulerAngles.y;

            rotacionX = Mathf.DeltaAngle(
                0f,
                camara.localEulerAngles.x
            );
        }


        if (circuloCooldown != null)
        {
            circuloCooldown.fillAmount = 1f;
        }


        if (textoCooldown != null)
        {
            textoCooldown.text = "LISTO";
        }
    }


    private void OnEnable()
    {
        // Queremos que el mouse siempre permanezca visible.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }


    private void Update()
    {
        // =====================================================
        // PRUEBA EN PC
        // =====================================================

#if UNITY_EDITOR || UNITY_STANDALONE
        if (usarMouseEnEditor)
        {
            MoverCamaraConMouse();
        }
#endif


        // =====================================================
        // TELETRANSPORTE
        // =====================================================

        ActualizarCooldown();


        if (!cooldownActivo)
        {
            DetectarDestino();
        }
        else
        {
            ReiniciarMirada();
        }
    }


    // =========================================================
    // MOVER CAMARA CON MOUSE SOLAMENTE EN PC
    // =========================================================

    private void MoverCamaraConMouse()
    {
        if (camara == null)
            return;


        if (Mouse.current == null)
            return;


        // Comprobamos que el mouse esté dentro de la ventana.
        Vector2 posicionMouse =
            Mouse.current.position.ReadValue();


        bool mouseDentro =
            posicionMouse.x >= 0f &&
            posicionMouse.x < Screen.width &&
            posicionMouse.y >= 0f &&
            posicionMouse.y < Screen.height;


        if (!mouseDentro)
            return;


        Vector2 delta =
            Mouse.current.delta.ReadValue();


        rotacionY +=
            delta.x * sensibilidadMouse;


        rotacionX -=
            delta.y * sensibilidadMouse;


        rotacionX = Mathf.Clamp(
            rotacionX,
            -limiteVertical,
            limiteVertical
        );


        camara.localRotation = Quaternion.Euler(
            rotacionX,
            rotacionY,
            0f
        );


        // Nunca bloquear ni ocultar el cursor.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }


    // =========================================================
    // DETECTAR A DÓNDE ESTÁ MIRANDO EL USUARIO
    // =========================================================

    private void DetectarDestino()
    {
        if (camara == null)
            return;


        Ray rayo = new Ray(
            camara.position,
            camara.forward
        );


        RaycastHit hit;


        if (Physics.Raycast(
            rayo,
            out hit,
            distanciaMaxima,
            capaTeleportable
        ))
        {
            ProcesarMirada(hit);
        }
        else
        {
            ReiniciarMirada();
        }
    }


    // =========================================================
    // COMPROBAR SI SIGUE MIRANDO EL MISMO PUNTO
    // =========================================================

    private void ProcesarMirada(RaycastHit hit)
    {
        bool mismoObjeto =
            ultimoCollider == hit.collider;


        bool mismoPunto =
            Vector3.Distance(
                ultimoPuntoMirado,
                hit.point
            ) <= toleranciaPunto;


        if (!teniaObjetivo)
        {
            IniciarNuevoObjetivo(hit);
            return;
        }


        if (mismoObjeto && mismoPunto)
        {
            tiempoMirando += Time.deltaTime;


            float progreso = Mathf.Clamp01(
                tiempoMirando /
                tiempoParaTeleportar
            );


            ActualizarIndicadorMirada(
                progreso
            );


            if (tiempoMirando >=
                tiempoParaTeleportar)
            {
                Teletransportar(
                    hit.point
                );
            }
        }
        else
        {
            IniciarNuevoObjetivo(hit);
        }
    }


    // =========================================================
    // NUEVO PUNTO DE MIRADA
    // =========================================================

    private void IniciarNuevoObjetivo(
        RaycastHit hit
    )
    {
        ultimoCollider =
            hit.collider;


        ultimoPuntoMirado =
            hit.point;


        tiempoMirando = 0f;

        teniaObjetivo = true;


        ActualizarIndicadorMirada(
            0f
        );
    }


    // =========================================================
    // CRECER RETÍCULA
    // =========================================================

    private void ActualizarIndicadorMirada(
        float progreso
    )
    {
        if (indicadorMirada == null)
            return;


        Vector3 escalaFinal =
            escalaOriginalIndicador *
            multiplicadorEscala;


        indicadorMirada.localScale =
            Vector3.Lerp(
                escalaOriginalIndicador,
                escalaFinal,
                progreso
            );
    }


    // =========================================================
    // TELETRANSPORTAR PLAYER
    // =========================================================

    private void Teletransportar(
        Vector3 punto
    )
    {
        Vector3 destino =
            punto;


        destino.y +=
            alturaDestino;


        controlador.enabled =
            false;


        transform.position =
            destino;


        controlador.enabled =
            true;


        cooldownActivo =
            true;


        tiempoCooldownActual =
            0f;


        if (circuloCooldown != null)
        {
            circuloCooldown.fillAmount =
                0f;
        }


        ReiniciarMirada();
    }


    // =========================================================
    // COOLDOWN
    // =========================================================

    private void ActualizarCooldown()
    {
        if (!cooldownActivo)
            return;


        tiempoCooldownActual +=
            Time.deltaTime;


        float progreso =
            Mathf.Clamp01(
                tiempoCooldownActual /
                tiempoCooldown
            );


        if (circuloCooldown != null)
        {
            circuloCooldown.fillAmount =
                progreso;
        }


        if (textoCooldown != null)
        {
            float segundosRestantes =
                tiempoCooldown -
                tiempoCooldownActual;


            segundosRestantes =
                Mathf.Max(
                    segundosRestantes,
                    0f
                );


            textoCooldown.text =
                Mathf.CeilToInt(
                    segundosRestantes
                ).ToString();
        }


        if (tiempoCooldownActual >=
            tiempoCooldown)
        {
            cooldownActivo =
                false;


            tiempoCooldownActual =
                0f;


            if (circuloCooldown != null)
            {
                circuloCooldown.fillAmount =
                    1f;
            }


            if (textoCooldown != null)
            {
                textoCooldown.text =
                    "LISTO";
            }
        }
    }


    // =========================================================
    // REINICIAR PROGRESO DE MIRADA
    // =========================================================

    private void ReiniciarMirada()
    {
        tiempoMirando =
            0f;


        teniaObjetivo =
            false;


        ultimoCollider =
            null;


        if (indicadorMirada != null)
        {
            indicadorMirada.localScale =
                escalaOriginalIndicador;
        }
    }


    private void OnDisable()
    {
        // Mantener cursor visible.
        Cursor.lockState =
            CursorLockMode.None;

        Cursor.visible =
            true;
    }
}