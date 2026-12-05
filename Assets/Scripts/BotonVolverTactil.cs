using UnityEngine;
using UnityEngine.EventSystems;

public class BotonVolverTactil : MonoBehaviour, IPointerDownHandler
{
    private bool usado = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (usado)
            return;

        usado = true;

        if (ControlVR.instancia != null)
        {
            ControlVR.instancia.VolverAlMenu();
        }
        else
        {
            Debug.LogError("No existe ControlVR.");
        }
    }
}