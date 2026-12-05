using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

public class ControlVR : MonoBehaviour
{
    public static ControlVR instancia;

    private bool cambiandoEscena = false;


    private void Awake()
    {
        if (instancia == null)
        {
            instancia = this;

            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }


    // =========================================================
    // ENTRAR A UNA ESCENA VR
    // =========================================================

    public void EntrarVR(string nombreEscena)
    {
        if (cambiandoEscena)
            return;

        StartCoroutine(
            CargarEscenaVR(nombreEscena)
        );
    }


    private IEnumerator CargarEscenaVR(
        string nombreEscena
    )
    {
        cambiandoEscena = true;


        Debug.Log(
            "Cargando escena VR: " +
            nombreEscena
        );


        // =====================================================
        // EN EL EDITOR NO NECESITAMOS INICIAR XR
        // =====================================================

#if UNITY_EDITOR

        SceneManager.LoadScene(
            nombreEscena
        );

        cambiandoEscena = false;

        yield break;

#else

        // =====================================================
        // ANDROID / DISPOSITIVO
        // =====================================================

        // Comprobar que XR exista antes de utilizarlo.
        if (XRGeneralSettings.Instance != null &&
            XRGeneralSettings.Instance.Manager != null)
        {
            XRManagerSettings manager =
                XRGeneralSettings.Instance.Manager;


            // Si XR todavía no está iniciado,
            // intentamos inicializarlo.
            if (manager.activeLoader == null)
            {
                Debug.Log(
                    "Inicializando Google Cardboard / XR..."
                );


                yield return manager.InitializeLoader();
            }


            // Si consiguió cargar el loader,
            // iniciamos los subsistemas.
            if (manager.activeLoader != null)
            {
                manager.StartSubsystems();

                Debug.Log(
                    "Google Cardboard / XR iniciado correctamente."
                );
            }
            else
            {
                Debug.LogWarning(
                    "No se encontró un XR Loader. " +
                    "La escena se cargará igualmente."
                );
            }
        }
        else
        {
            Debug.LogWarning(
                "XRGeneralSettings no está configurado. " +
                "La escena se cargará igualmente."
            );
        }


        // Finalmente cargar la escena.
        SceneManager.LoadScene(
            nombreEscena
        );


        cambiandoEscena = false;

#endif
    }


    // =========================================================
    // VOLVER AL MENU
    // =========================================================

    public void VolverAlMenu()
    {
        if (cambiandoEscena)
            return;


        StartCoroutine(
            CargarMenu()
        );
    }


    private IEnumerator CargarMenu()
    {
        cambiandoEscena = true;


#if !UNITY_EDITOR

        // Detener XR antes de regresar al menú normal.
        if (XRGeneralSettings.Instance != null &&
            XRGeneralSettings.Instance.Manager != null)
        {
            XRManagerSettings manager =
                XRGeneralSettings.Instance.Manager;


            if (manager.activeLoader != null)
            {
                Debug.Log(
                    "Desactivando Google Cardboard / XR..."
                );


                manager.StopSubsystems();

                manager.DeinitializeLoader();
            }
        }

#endif


        // Esperar un frame.
        yield return null;


        SceneManager.LoadScene(
            "MenuPrincipal"
        );


        cambiandoEscena = false;
    }
}