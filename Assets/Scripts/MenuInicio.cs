using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menú de inicio (Jugar / Ajustes / Salir). Mientras está abierto el modo teclado deja libre el cursor; la misión empieza al pulsar Jugar.
// Al completar la misión vuelve a aparecer frente al jugador con el resultado y "Jugar de nuevo".
public class MenuInicio : MonoBehaviour
{
    public MisionOfrendas mision;
    public TMP_Text titulo, descripcion, textoJugar;

    public static bool Abierto { get; private set; }

    bool final;

    void Awake() => Abierto = true;

    public void Jugar()
    {
        if (final) { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); return; }
        Abierto = false;
        gameObject.SetActive(false);
        mision.Empezar();
    }

    public void MostrarFinal(string resumen)
    {
        final = true;
        Abierto = true;
        titulo.text = "¡Ch'alla completa!";
        descripcion.text = resumen;
        textoJugar.text = "Jugar de nuevo";
        // 1 m delante de la cabeza, a la altura de los ojos (como el menú de ajustes)
        var cam = Camera.main.transform;
        var frente = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        transform.SetPositionAndRotation(cam.position + frente, Quaternion.LookRotation(frente));
        gameObject.SetActive(true);
    }

    public void Salir() => Application.Quit();
}
