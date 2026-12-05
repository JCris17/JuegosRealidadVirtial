
using UnityEngine;

public class OcultarRayosMenu : MonoBehaviour
{
    [Header("Rayos de los controles")]
    public Behaviour rayoDerecho;
    public Behaviour rayoIzquierdo;

    public void OcultarRayos()
    {
        if (rayoDerecho != null)
            rayoDerecho.enabled = false;

        if (rayoIzquierdo != null)
            rayoIzquierdo.enabled = false;

        Debug.Log("Rayos del menú desactivados.");
    }
}
