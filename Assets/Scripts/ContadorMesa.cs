
using System.Collections.Generic;
using UnityEngine;

public class ContadorMesa : MonoBehaviour
{
    private HashSet<GameObject> macetas =
        new HashSet<GameObject>();

    public int CantidadMacetas
    {
        get { return macetas.Count; }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Maceta"))
        {
            macetas.Add(other.gameObject);
            MostrarCantidad();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Maceta"))
        {
            macetas.Remove(other.gameObject);
            MostrarCantidad();
        }
    }

    public void ReiniciarConteo()
    {
        macetas.Clear();
        MostrarCantidad();
    }

    private void MostrarCantidad()
    {
        Debug.Log(
            gameObject.name +
            " tiene " + CantidadMacetas +
            " macetas."
        );
    }
}
