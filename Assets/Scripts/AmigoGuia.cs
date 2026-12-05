using UnityEngine;

// El amigo minero espera en un punto; cuando el jugador se le acerca y luego aparta la mirada, ya está en el siguiente.
public class AmigoGuia : MonoBehaviour
{
    public Transform[] puntos;
    public float distancia = 3.5f;
    int actual;
    bool alcanzado;
    Transform cam;

    void Start()
    {
        cam = Camera.main.transform;
        Ir(0);
    }

    void Update()
    {
        var hacia = transform.position - cam.position;
        if (actual < puntos.Length - 1)
        {
            if (hacia.magnitude < distancia) alcanzado = true;
            // Solo se mueve fuera de la vista (cono de ~80° al frente)
            if (alcanzado && Vector3.Dot(cam.forward, hacia.normalized) < 0.2f) { Ir(actual + 1); alcanzado = false; }
        }
        var mirar = Vector3.ProjectOnPlane(-hacia, Vector3.up);
        if (mirar.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(mirar);
    }

    void Ir(int n)
    {
        actual = n;
        transform.position = puntos[n].position;
    }
}
