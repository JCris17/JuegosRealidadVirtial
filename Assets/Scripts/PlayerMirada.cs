using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

using XRDevices = UnityEngine.XR.InputDevices;
using XRUsages = UnityEngine.XR.CommonUsages;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CharacterController))]
public class PlayerMirada : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform camara;
    [SerializeField] private InputActionReference accionMirar;

    [Header("Mouse: solo para computadora")]
    [SerializeField] private bool usarMouse = true;
    [SerializeField] private float sensibilidad = 0.12f;

    [Header("Movimiento")]
    [SerializeField] private float velocidad = 1.5f;
    [SerializeField] private float anguloParaAvanzar = 12f;
    [SerializeField] private float anguloParaDetener = 7f;
    [SerializeField] private float gravedad = -9.81f;

    private CharacterController controlador;

    private readonly List<XRNodeState> estadosXR =
        new List<XRNodeState>();

    private bool modoMouse;
    private bool accionActivadaAqui;
    private bool avanzando;
    private bool seguimientoDisponible;
    private bool pausado;

    private float inclinacionMouse;
    private float velocidadVertical;

    private void Awake()
    {
        controlador = GetComponent<CharacterController>();

#if UNITY_EDITOR
        modoMouse = usarMouse;
#elif UNITY_ANDROID || UNITY_IOS
        modoMouse = false;
#else
        modoMouse = usarMouse;
#endif

        PrepararObjetosParaCardboard();
    }

    private void OnEnable()
    {
        if (camara == null)
        {
            Debug.LogError(
                "PlayerMirada: asigna la cámara de Cardboard.",
                this
            );

            enabled = false;
            return;
        }

        if (modoMouse &&
            (accionMirar == null || accionMirar.action == null))
        {
            Debug.LogError(
                "PlayerMirada: asigna la acción Look del mouse.",
                this
            );

            enabled = false;
            return;
        }

        inclinacionMouse = Mathf.DeltaAngle(
            0f,
            camara.localEulerAngles.x
        );

        if (modoMouse)
        {
            accionActivadaAqui = !accionMirar.action.enabled;

            if (accionActivadaAqui)
            {
                accionMirar.action.Enable();
            }
        }

        avanzando = false;
        seguimientoDisponible = false;
        velocidadVertical = 0f;

        Application.onBeforeRender += AntesDeRenderizar;
    }

    private void Update()
    {
        if (pausado || camara == null)
        {
            return;
        }

        if (modoMouse)
        {
            ActualizarMouse();
            seguimientoDisponible = true;
        }
        else
        {
            seguimientoDisponible = AplicarOrientacionXR();
        }
    }

    private void LateUpdate()
    {
        if (pausado || camara == null)
        {
            return;
        }

        if (!modoMouse)
        {
            seguimientoDisponible = AplicarOrientacionXR();
        }

        ActualizarMovimiento();
    }

    private void ActualizarMouse()
    {
        Vector2 delta =
            accionMirar.action.ReadValue<Vector2>();

        transform.Rotate(
            Vector3.up,
            delta.x * sensibilidad,
            Space.World
        );

        inclinacionMouse -= delta.y * sensibilidad;

        inclinacionMouse = Mathf.Clamp(
            inclinacionMouse,
            -75f,
            75f
        );

        camara.localRotation = Quaternion.Euler(
            inclinacionMouse,
            0f,
            0f
        );
    }

    private bool AplicarOrientacionXR()
    {
        Quaternion rotacion;

        // Primera opción: centro de los ojos.
        if (LeerDispositivo(XRNode.CenterEye, out rotacion))
        {
            camara.localRotation = rotacion;
            return true;
        }

        // Segunda opción: dispositivo de la cabeza.
        if (LeerDispositivo(XRNode.Head, out rotacion))
        {
            camara.localRotation = rotacion;
            return true;
        }

        // Alternativa: estados de los nodos XR.
        InputTracking.GetNodeStates(estadosXR);

        if (LeerEstado(XRNode.CenterEye, out rotacion))
        {
            camara.localRotation = rotacion;
            return true;
        }

        if (LeerEstado(XRNode.Head, out rotacion))
        {
            camara.localRotation = rotacion;
            return true;
        }

        return false;
    }

    private bool LeerDispositivo(
        XRNode nodo,
        out Quaternion rotacion)
    {
        rotacion = Quaternion.identity;

        UnityEngine.XR.InputDevice dispositivo =
            XRDevices.GetDeviceAtXRNode(nodo);

        if (!dispositivo.isValid)
        {
            return false;
        }

        if (dispositivo.TryGetFeatureValue(
                XRUsages.isTracked,
                out bool rastreado) && !rastreado)
        {
            return false;
        }

        bool disponible = dispositivo.TryGetFeatureValue(
            XRUsages.centerEyeRotation,
            out rotacion
        );

        if (!disponible)
        {
            disponible = dispositivo.TryGetFeatureValue(
                XRUsages.deviceRotation,
                out rotacion
            );
        }

        return disponible && NormalizarRotacion(ref rotacion);
    }

    private bool LeerEstado(
        XRNode nodo,
        out Quaternion rotacion)
    {
        rotacion = Quaternion.identity;

        foreach (XRNodeState estado in estadosXR)
        {
            if (estado.nodeType != nodo)
            {
                continue;
            }

            if (estado.TryGetRotation(out rotacion) &&
                NormalizarRotacion(ref rotacion))
            {
                return true;
            }
        }

        return false;
    }

    private bool NormalizarRotacion(ref Quaternion rotacion)
    {
        float magnitudCuadrada =
            rotacion.x * rotacion.x +
            rotacion.y * rotacion.y +
            rotacion.z * rotacion.z +
            rotacion.w * rotacion.w;

        if (float.IsNaN(magnitudCuadrada) ||
            float.IsInfinity(magnitudCuadrada) ||
            magnitudCuadrada < 0.0001f)
        {
            return false;
        }

        float inversa = 1f / Mathf.Sqrt(magnitudCuadrada);

        rotacion = new Quaternion(
            rotacion.x * inversa,
            rotacion.y * inversa,
            rotacion.z * inversa,
            rotacion.w * inversa
        );

        return true;
    }

    private void ActualizarMovimiento()
    {
        if (!controlador.enabled)
        {
            avanzando = false;
            return;
        }

        float anguloActual = Mathf.Asin(
            Mathf.Clamp(-camara.forward.y, -1f, 1f)
        ) * Mathf.Rad2Deg;

        if (!seguimientoDisponible)
        {
            avanzando = false;
        }
        else if (anguloActual >= anguloParaAvanzar)
        {
            avanzando = true;
        }
        else if (anguloActual <= anguloParaDetener)
        {
            avanzando = false;
        }

        Vector3 direccion = Vector3.ProjectOnPlane(
            camara.forward,
            Vector3.up
        ).normalized;

        Vector3 movimiento = avanzando
            ? direccion * velocidad
            : Vector3.zero;

        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }

        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    private void AntesDeRenderizar()
    {
        if (!isActiveAndEnabled ||
            modoMouse ||
            pausado ||
            camara == null)
        {
            return;
        }

        // Actualizar únicamente la orientación antes de dibujar.
        AplicarOrientacionXR();
    }

    public void PrepararObjetosParaCardboard()
    {
        Collider[] colliders = Object.FindObjectsByType<Collider>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Collider col in colliders)
        {
            if (col == null)
            {
                continue;
            }

            AgregarReceptor(col.gameObject);

            if (col.attachedRigidbody != null)
            {
                AgregarReceptor(
                    col.attachedRigidbody.gameObject
                );
            }
        }
    }

    private void AgregarReceptor(GameObject objeto)
    {
        if (objeto.GetComponent<ReceptorCardboardMirada>() == null)
        {
            objeto.AddComponent<ReceptorCardboardMirada>();
        }
    }

    private void OnApplicationPause(bool pausa)
    {
        pausado = pausa;
        avanzando = false;
        seguimientoDisponible = false;
        velocidadVertical = 0f;
    }

    private void OnDisable()
    {
        Application.onBeforeRender -= AntesDeRenderizar;

        if (accionActivadaAqui &&
            accionMirar != null &&
            accionMirar.action != null)
        {
            accionMirar.action.Disable();
        }

        accionActivadaAqui = false;
        avanzando = false;
        seguimientoDisponible = false;
        velocidadVertical = 0f;
    }

    private void OnValidate()
    {
        sensibilidad = Mathf.Max(0f, sensibilidad);
        velocidad = Mathf.Max(0f, velocidad);
        gravedad = Mathf.Min(0f, gravedad);

        anguloParaAvanzar = Mathf.Clamp(
            anguloParaAvanzar,
            1f,
            75f
        );

        anguloParaDetener = Mathf.Clamp(
            anguloParaDetener,
            0f,
            anguloParaAvanzar - 0.5f
        );
    }
}

// Esta clase permanece dentro del mismo archivo PlayerMirada.cs.
public class ReceptorCardboardMirada : MonoBehaviour
{
    public void OnPointerEnter() { }

    public void OnPointerExit() { }

    public void OnPointerClick() { }
}