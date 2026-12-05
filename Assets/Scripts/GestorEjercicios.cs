
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GestorEjercicios : MonoBehaviour
{
    [Header("Contadores de las tres mesas")]
    [SerializeField] private ContadorMesa mesa1;
    [SerializeField] private ContadorMesa mesa2;
    [SerializeField] private ContadorMesa mesa3;

    [Header("Macetas del juego")]
    [SerializeField] private GameObject[] macetas;

    [Header("Puntos de colocacion")]
    [SerializeField] private Transform puntoMesa1;
    [SerializeField] private Transform puntoMesa2;
    [SerializeField] private Transform puntoMesa3;
    [SerializeField] private Transform puntoReserva;

    [Header("Interfaz principal")]
    [SerializeField] private TMP_Text textoOperacion;
    [SerializeField] private TMP_Text textoProgreso;
    [SerializeField] private Image barraProgreso;

    [Header("Mensajes de respuesta")]
    [SerializeField] private TMP_Text textoFeedback;
    [SerializeField] private Transform objetoAnimacionFeedback;

    [Header("Colores de mensajes")]
    [SerializeField]
    private Color colorCorrecto =
        new Color(0.1f, 0.85f, 0.25f);

    [SerializeField]
    private Color colorIncorrecto =
        new Color(1f, 0.2f, 0.2f);

    [Header("Sonidos")]
    [SerializeField] private AudioSource reproductorAudio;
    [SerializeField] private AudioClip sonidoCorrecto;
    [SerializeField] private AudioClip sonidoIncorrecto;

    [Header("Configuracion de macetas")]
    [SerializeField] private float espacioMacetas = 0.30f;
    [SerializeField] private float alturaSobreMesa = 0.12f;
    [SerializeField] private float espacioReserva = 0.40f;

    [Header("Configuracion de ejercicios")]
    [SerializeField] private int totalEjercicios = 4;
    [SerializeField] private float tiempoSiguienteEjercicio = 2f;

    private int cantidadA;
    private int cantidadB;
    private int resultado;

    private int ejerciciosCompletados;

    private bool esSuma;
    private bool iniciado;
    private bool listoParaComprobar;
    private bool ejercicioResuelto;
    private bool sesionFinalizada;

    private bool[] secuenciaEjercicios;

    private Coroutine animacionActual;

    private Vector3 escalaOriginalFeedback;
    private bool escalaGuardada;

    private void Awake()
    {
        if (textoFeedback != null)
        {
            textoFeedback.gameObject.SetActive(false);
        }

        if (objetoAnimacionFeedback == null &&
            textoFeedback != null)
        {
            objetoAnimacionFeedback = textoFeedback.transform;
        }

        GuardarEscalaFeedback();
    }

    private void Update()
    {
        if (!listoParaComprobar ||
            ejercicioResuelto ||
            sesionFinalizada)
            return;

        if (mesa1 == null ||
            mesa2 == null ||
            mesa3 == null)
            return;

        ActualizarTexto();

        int cantidad1 = mesa1.CantidadMacetas;
        int cantidad2 = mesa2.CantidadMacetas;
        int cantidad3 = mesa3.CantidadMacetas;

        if (RespuestaEsCorrecta(
            cantidad1,
            cantidad2,
            cantidad3))
        {
            RespuestaCorrecta();
        }
    }

    // ==========================================
    // INICIAR LOS EJERCICIOS
    // ==========================================

    public void IniciarEjercicio()
    {
        if (iniciado)
            return;

        if (!ReferenciasCorrectas())
            return;

        iniciado = true;

        ejerciciosCompletados = 0;
        sesionFinalizada = false;

        CrearSecuenciaEjercicios();

        ActualizarProgreso();

        StartCoroutine(PrepararEjercicio());
    }

    // ==========================================
    // COMPROBAR REFERENCIAS
    // ==========================================

    private bool ReferenciasCorrectas()
    {
        if (mesa1 == null ||
            mesa2 == null ||
            mesa3 == null ||
            puntoMesa1 == null ||
            puntoMesa2 == null ||
            puntoMesa3 == null ||
            puntoReserva == null ||
            textoOperacion == null ||
            macetas == null ||
            macetas.Length < 10 ||
            totalEjercicios < 1)
        {
            Debug.LogError(
                "GestorEjercicios: Revisa el Inspector. " +
                "Necesitas tres contadores, cuatro puntos, " +
                "un texto y diez macetas."
            );

            return false;
        }

        return true;
    }

    // ==========================================
    // CREAR SECUENCIA DE EJERCICIOS
    // ==========================================

    private void CrearSecuenciaEjercicios()
    {
        secuenciaEjercicios = new bool[totalEjercicios];

        // La mitad seran sumas y la otra mitad restas.
        for (int i = 0; i < totalEjercicios; i++)
        {
            secuenciaEjercicios[i] =
                i < totalEjercicios / 2;
        }

        // Mezclar el orden aleatoriamente.
        for (int i = secuenciaEjercicios.Length - 1;
             i > 0;
             i--)
        {
            int aleatorio = Random.Range(0, i + 1);

            bool temporal = secuenciaEjercicios[i];

            secuenciaEjercicios[i] =
                secuenciaEjercicios[aleatorio];

            secuenciaEjercicios[aleatorio] =
                temporal;
        }
    }

    // ==========================================
    // PREPARAR CADA EJERCICIO
    // ==========================================

    private IEnumerator PrepararEjercicio()
    {
        listoParaComprobar = false;
        ejercicioResuelto = false;

        OcultarFeedback();

        // Reiniciar los tres contadores.
        mesa1.ReiniciarConteo();
        mesa2.ReiniciarConteo();
        mesa3.ReiniciarConteo();

        // Llevar todas las macetas a la reserva.
        MoverTodasALaReserva();

        // Elegir el tipo de operacion.
        esSuma = secuenciaEjercicios[ejerciciosCompletados];

        if (esSuma)
        {
            GenerarSuma();
        }
        else
        {
            GenerarResta();
        }

        Physics.SyncTransforms();

        yield return new WaitForFixedUpdate();
        yield return new WaitForSeconds(0.3f);

        listoParaComprobar = true;

        ActualizarTexto();
        ActualizarProgreso();
    }

    // ==========================================
    // GENERAR SUMAS
    // ==========================================

    private void GenerarSuma()
    {
        cantidadA = Random.Range(1, 5);
        cantidadB = Random.Range(1, 5);

        resultado = cantidadA + cantidadB;

        // Primera cantidad en la mesa 1.
        ColocarMacetas(
            puntoMesa1,
            cantidadA,
            0
        );

        // Segunda cantidad en la mesa 2.
        ColocarMacetas(
            puntoMesa2,
            cantidadB,
            cantidadA
        );

        Debug.Log(
            "Suma generada: " +
            cantidadA + " + " +
            cantidadB + " = " +
            resultado
        );
    }

    // ==========================================
    // GENERAR RESTAS
    // ==========================================

    private void GenerarResta()
    {
        cantidadA = Random.Range(4, 10);
        cantidadB = Random.Range(1, cantidadA);

        resultado = cantidadA - cantidadB;

        // Todas las macetas iniciales aparecen
        // en la primera mesa.
        ColocarMacetas(
            puntoMesa1,
            cantidadA,
            0
        );

        Debug.Log(
            "Resta generada: " +
            cantidadA + " - " +
            cantidadB + " = " +
            resultado
        );
    }

    // ==========================================
    // MOVER TODAS LAS MACETAS A LA RESERVA
    // ==========================================

    private void MoverTodasALaReserva()
    {
        for (int i = 0; i < macetas.Length; i++)
        {
            GameObject maceta = macetas[i];

            if (maceta == null)
                continue;

            maceta.SetActive(true);

            Vector3 posicion =
                puntoReserva.position +
                puntoReserva.right *
                (i * espacioReserva);

            Rigidbody rb =
                maceta.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;

                rb.position = posicion;
                rb.rotation = puntoReserva.rotation;
            }
            else
            {
                maceta.transform.SetPositionAndRotation(
                    posicion,
                    puntoReserva.rotation
                );
            }
        }

        Physics.SyncTransforms();
    }

    // ==========================================
    // COLOCAR MACETAS EN UNA MESA
    // ==========================================

    private void ColocarMacetas(
        Transform punto,
        int cantidad,
        int indiceInicio)
    {
        for (int i = 0; i < cantidad; i++)
        {
            int indice = indiceInicio + i;

            if (indice >= macetas.Length)
            {
                Debug.LogWarning(
                    "No hay suficientes macetas."
                );

                break;
            }

            GameObject maceta = macetas[indice];

            if (maceta == null)
                continue;

            maceta.SetActive(true);

            int columna = i % 3;
            int fila = i / 3;

            Vector3 desplazamiento =
                punto.right *
                ((columna - 1) * espacioMacetas) +
                punto.forward *
                (fila * espacioMacetas) +
                punto.up *
                alturaSobreMesa;

            Vector3 posicion =
                punto.position + desplazamiento;

            Rigidbody rb =
                maceta.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;

                rb.position = posicion;
                rb.rotation = punto.rotation;
            }
            else
            {
                maceta.transform.SetPositionAndRotation(
                    posicion,
                    punto.rotation
                );
            }
        }

        Physics.SyncTransforms();
    }

    // ==========================================
    // ACTUALIZAR TEXTO DEL EJERCICIO
    // ==========================================

    private void ActualizarTexto()
    {
        if (textoOperacion == null ||
            mesa1 == null ||
            mesa2 == null ||
            mesa3 == null ||
            !iniciado ||
            sesionFinalizada)
            return;

        string operacion;
        string instruccion;

        if (esSuma)
        {
            operacion =
                cantidadA + " + " +
                cantidadB + " = ?";

            instruccion =
                "Junta las macetas de las mesas 1 y 2. " +
                "Coloca todas en la mesa 3.";
        }
        else
        {
            operacion =
                cantidadA + " - " +
                cantidadB + " = ?";

            instruccion =
                "Retira " + cantidadB +
                " macetas de la mesa 1 y colocalas " +
                "en la mesa 2. Despues lleva las " +
                "restantes a la mesa 3.";
        }

        textoOperacion.text =
            "<size=120%><b>RETO MATEMATICO</b></size>\n\n" +
            "<size=150%>" + operacion + "</size>\n\n" +
            instruccion + "\n\n" +
            "Mesa 1: " + mesa1.CantidadMacetas + "\n" +
            "Mesa 2: " + mesa2.CantidadMacetas + "\n" +
            "Mesa 3: " + mesa3.CantidadMacetas;
    }

    // ==========================================
    // COMPROBAR RESPUESTAS
    // ==========================================

    private bool RespuestaEsCorrecta(
        int cantidad1,
        int cantidad2,
        int cantidad3)
    {
        // SUMA:
        // Las dos primeras mesas deben quedar vacias.
        // El resultado debe estar en la tercera mesa.

        if (esSuma)
        {
            return cantidad1 == 0 &&
                   cantidad2 == 0 &&
                   cantidad3 == resultado;
        }

        // RESTA:
        // La primera mesa queda vacia.
        // La segunda contiene las macetas retiradas.
        // La tercera contiene el resultado.

        return cantidad1 == 0 &&
               cantidad2 == cantidadB &&
               cantidad3 == resultado;
    }

    // ==========================================
    // COMPROBAR RESPUESTA MANUALMENTE
    // ==========================================

    // Puedes conectar esta funcion a un boton
    // COMPROBAR si deseas usarlo.

    public void ComprobarRespuesta()
    {
        if (!listoParaComprobar ||
            ejercicioResuelto ||
            sesionFinalizada)
            return;

        int cantidad1 = mesa1.CantidadMacetas;
        int cantidad2 = mesa2.CantidadMacetas;
        int cantidad3 = mesa3.CantidadMacetas;

        if (RespuestaEsCorrecta(
            cantidad1,
            cantidad2,
            cantidad3))
        {
            RespuestaCorrecta();
        }
        else
        {
            RespuestaIncorrecta();
        }
    }

    // ==========================================
    // RESPUESTA CORRECTA
    // ==========================================

    private void RespuestaCorrecta()
    {
        if (ejercicioResuelto)
            return;

        ejercicioResuelto = true;
        listoParaComprobar = false;

        ejerciciosCompletados++;

        ActualizarProgreso();

        if (ejerciciosCompletados >= totalEjercicios)
        {
            sesionFinalizada = true;

            MostrarFeedback(
                "¡RETO COMPLETADO!",
                colorCorrecto,
                sonidoCorrecto
            );

            textoOperacion.text =
                "<size=150%><b>¡FELICIDADES!</b></size>\n\n" +
                "Has completado todos los ejercicios.\n\n" +
                "¡Excelente trabajo!";

            Debug.Log(
                "Todos los ejercicios han sido completados."
            );

            return;
        }

        MostrarFeedback(
            "¡MUY BIEN!\n¡Respuesta correcta!",
            colorCorrecto,
            sonidoCorrecto
        );

        StartCoroutine(SiguienteEjercicio());
    }

    // ==========================================
    // RESPUESTA INCORRECTA
    // ==========================================

    private void RespuestaIncorrecta()
    {
        MostrarFeedback(
            "¡CASI LO LOGRAS!\nIntentalo otra vez.",
            colorIncorrecto,
            sonidoIncorrecto
        );

        // No se mueven ni reinician las macetas.
        // El jugador puede corregir su respuesta.
    }

    // ==========================================
    // MENSAJES Y ANIMACIONES
    // ==========================================

    private void GuardarEscalaFeedback()
    {
        if (objetoAnimacionFeedback == null)
            return;

        escalaOriginalFeedback =
            objetoAnimacionFeedback.localScale;

        escalaGuardada = true;
    }

    private void MostrarFeedback(
        string mensaje,
        Color color,
        AudioClip sonido)
    {
        if (textoFeedback == null)
            return;

        textoFeedback.gameObject.SetActive(true);

        textoFeedback.text = mensaje;
        textoFeedback.color = color;

        if (objetoAnimacionFeedback == null)
        {
            objetoAnimacionFeedback =
                textoFeedback.transform;
        }

        if (!escalaGuardada)
        {
            GuardarEscalaFeedback();
        }

        if (animacionActual != null)
        {
            StopCoroutine(animacionActual);
        }

        animacionActual =
            StartCoroutine(AnimarFeedback());

        if (reproductorAudio != null &&
            sonido != null)
        {
            reproductorAudio.PlayOneShot(sonido);
        }
    }

    private IEnumerator AnimarFeedback()
    {
        if (objetoAnimacionFeedback == null)
            yield break;

        float duracion = 0.30f;
        float tiempo = 0f;

        Vector3 escalaInicial =
            escalaOriginalFeedback * 0.55f;

        objetoAnimacionFeedback.localScale =
            escalaInicial;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;

            float progreso =
                Mathf.Clamp01(tiempo / duracion);

            progreso =
                Mathf.SmoothStep(0f, 1f, progreso);

            objetoAnimacionFeedback.localScale =
                Vector3.Lerp(
                    escalaInicial,
                    escalaOriginalFeedback,
                    progreso
                );

            yield return null;
        }

        objetoAnimacionFeedback.localScale =
            escalaOriginalFeedback;

        animacionActual = null;
    }

    private void OcultarFeedback()
    {
        if (textoFeedback != null)
        {
            textoFeedback.gameObject.SetActive(false);
        }

        if (animacionActual != null)
        {
            StopCoroutine(animacionActual);
            animacionActual = null;
        }

        if (objetoAnimacionFeedback != null &&
            escalaGuardada)
        {
            objetoAnimacionFeedback.localScale =
                escalaOriginalFeedback;
        }
    }

    // ==========================================
    // ACTUALIZAR PROGRESO
    // ==========================================

    private void ActualizarProgreso()
    {
        if (textoProgreso != null)
        {
            textoProgreso.text =
                "PROGRESO: " +
                ejerciciosCompletados + " / " +
                totalEjercicios;
        }

        if (barraProgreso != null)
        {
            barraProgreso.fillAmount =
                (float)ejerciciosCompletados /
                totalEjercicios;
        }
    }

    // ==========================================
    // SIGUIENTE EJERCICIO
    // ==========================================

    private IEnumerator SiguienteEjercicio()
    {
        yield return new WaitForSeconds(
            tiempoSiguienteEjercicio
        );

        if (!sesionFinalizada)
        {
            StartCoroutine(PrepararEjercicio());
        }
    }

    // ==========================================
    // REINICIAR LA SESION
    // ==========================================

    public void ReiniciarSesion()
    {
        StopAllCoroutines();

        iniciado = false;
        listoParaComprobar = false;
        ejercicioResuelto = false;
        sesionFinalizada = false;

        ejerciciosCompletados = 0;

        if (mesa1 != null)
            mesa1.ReiniciarConteo();

        if (mesa2 != null)
            mesa2.ReiniciarConteo();

        if (mesa3 != null)
            mesa3.ReiniciarConteo();

        OcultarFeedback();

        IniciarEjercicio();
    }
}
