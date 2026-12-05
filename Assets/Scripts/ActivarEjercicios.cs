
using UnityEngine;

public class ActivarEjercicios : MonoBehaviour
{
    [SerializeField] private GameObject canvasEjercicios;
    [SerializeField] private GestorEjercicios gestor;

    private void Start()
    {
        if (canvasEjercicios != null)
            canvasEjercicios.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (canvasEjercicios != null)
            canvasEjercicios.SetActive(true);

        if (gestor != null)
            gestor.IniciarEjercicio();
    }
}
