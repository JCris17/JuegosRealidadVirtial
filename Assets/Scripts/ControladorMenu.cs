
using UnityEngine;

public class ControladorMenu : MonoBehaviour
{
    [Header("Canvas principal")]
    public Canvas canvasMenu;

    [Header("Paneles")]
    public GameObject panelMenuPrincipal;
    public GameObject panelComoJugar;

    [Header("Movimiento del jugador")]
    public Behaviour proveedorMovimiento;
    public Behaviour proveedorGiro;

    private void Awake()
    {
        // Bloquear el movimiento al iniciar
        BloquearMovimiento();
    }

    private void BloquearMovimiento()
    {
        if (proveedorMovimiento != null)
            proveedorMovimiento.enabled = false;

        if (proveedorGiro != null)
            proveedorGiro.enabled = false;
    }

    private void DesbloquearMovimiento()
    {
        if (proveedorMovimiento != null)
            proveedorMovimiento.enabled = true;

        if (proveedorGiro != null)
            proveedorGiro.enabled = true;
    }

    // BOTON JUGAR
    public void Jugar()
    {
        Debug.Log("Comenzando aventura...");

        // Permitir el movimiento
        DesbloquearMovimiento();

        // Ocultar el Canvas
        canvasMenu.enabled = false;
    }

    // BOTON COMO JUGAR
    public void ComoJugar()
    {
        panelMenuPrincipal.SetActive(false);
        panelComoJugar.SetActive(true);
    }

    // BOTON VOLVER
    public void Volver()
    {
        panelComoJugar.SetActive(false);
        panelMenuPrincipal.SetActive(true);
    }

    // BOTON SALIR
    public void Salir()
    {
        Debug.Log("Saliendo del juego...");
        Application.Quit();
    }
}
