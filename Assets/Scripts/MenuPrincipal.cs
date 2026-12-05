using UnityEngine;

public class MenuPrincipal : MonoBehaviour
{
    public void AbrirVista()
    {
        if (ControlVR.instancia != null)
        {
            ControlVR.instancia.EntrarVR(
                "Slavica Free 2022 Version"
            );
        }
        else
        {
            Debug.LogError(
                "No existe ControlVR en la escena MenuPrincipal."
            );
        }
    }


    public void AbrirMando()
    {
        if (ControlVR.instancia != null)
        {
            ControlVR.instancia.EntrarVR(
                "VR_Mando"
            );
        }
        else
        {
            Debug.LogError(
                "No existe ControlVR en la escena MenuPrincipal."
            );
        }
    }


    public void AbrirTeletransporte()
    {
        if (ControlVR.instancia != null)
        {
            ControlVR.instancia.EntrarVR(
                "VR_Teletransporte"
            );
        }
        else
        {
            Debug.LogError(
                "No existe ControlVR en la escena MenuPrincipal."
            );
        }
    }


    public void Salir()
    {
        Application.Quit();
    }
}