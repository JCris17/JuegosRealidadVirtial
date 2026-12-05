using UnityEngine;

// Luz de lámpara de aceite: la intensidad tiembla con ruido suave (solo en luces en tiempo real).
[RequireComponent(typeof(Light))]
public class Parpadeo : MonoBehaviour
{
    Light luz;
    float intensidad, semilla;

    void Start()
    {
        luz = GetComponent<Light>();
        intensidad = luz.intensity;
        semilla = Random.value * 100f;
    }

    void Update() => luz.intensity = intensidad * (0.7f + 0.6f * Mathf.PerlinNoise(semilla, Time.time * 6f));
}
