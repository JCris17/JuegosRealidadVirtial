using UnityEngine;
using UnityEngine.SceneManagement;

public class VolverMenu : MonoBehaviour
{
    public string escenaMenu = "MenuPrincipal";

    public void RegresarAlMenu()
    {
        SceneManager.LoadScene(escenaMenu);
    }
}