using System.Collections;
using UnityEngine;

// Interacción 1 (trigger): al acercarse al nicho del Tío se encienden las velas, las serpentinas empiezan a moverse
// y, unos segundos después, el portón de la bocamina se vuelve a abrir (nunca queda el jugador encerrado).
[RequireComponent(typeof(Collider))]
public class AltarTio : MonoBehaviour
{
    public GameObject[] llamas;
    public Light[] luces;
    public Transform serpentinas;   // cada hijo es un pivote en el extremo superior de una serpentina
    public PortonBocamina porton;
    public float esperaReabrir = 4f;

    bool encendido;
    float amplitud;

    void OnTriggerEnter(Collider other)
    {
        if (encendido || !(other is CharacterController)) return;
        encendido = true;
        foreach (var l in llamas) l.SetActive(true);
        foreach (var l in luces) l.enabled = true;
        StartCoroutine(Reabrir());
    }

    IEnumerator Reabrir()
    {
        yield return new WaitForSeconds(esperaReabrir);
        if (porton != null) porton.Abrir();
    }

    void Update()
    {
        if (!encendido) return;
        amplitud = Mathf.MoveTowards(amplitud, 14f, 6f * Time.deltaTime);
        for (int i = 0; i < serpentinas.childCount; i++)
            serpentinas.GetChild(i).localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f + i * 0.9f) * amplitud, 0, Mathf.Sin(Time.time * 2.3f + i) * amplitud * 0.5f);
        for (int i = 0; i < luces.Length; i++)
            luces[i].intensity = 1.4f * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 7f, i * 3.1f));
    }
}
