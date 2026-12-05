using System.Collections;
using UnityEngine;

// Interacción 3 (trigger): al adentrarse en la galería, el portón de la bocamina baja detrás del jugador y se enciende una luz roja.
// Lo vuelve a abrir AltarTio cuando se encienden las velas.
[RequireComponent(typeof(Collider))]
public class PortonBocamina : MonoBehaviour
{
    public Transform reja;
    public Light luzRoja;
    public float recorrido = 3.1f, duracion = 1.2f;

    bool cerrado, usado;
    Vector3 abierta;

    void Start() => abierta = reja.position;

    void OnTriggerEnter(Collider other)
    {
        if (usado || !(other is CharacterController)) return;
        usado = true; // solo se cierra una vez
        cerrado = true;
        luzRoja.enabled = true;
        StopAllCoroutines();
        StartCoroutine(Mover(abierta + Vector3.down * recorrido, duracion));
    }

    public void Abrir()
    {
        if (!cerrado) return;
        cerrado = false;
        luzRoja.enabled = false;
        StopAllCoroutines();
        StartCoroutine(Mover(abierta, duracion * 2f));
    }

    IEnumerator Mover(Vector3 fin, float t)
    {
        Vector3 ini = reja.position;
        for (float k = 0; k < 1; k += Time.deltaTime / t)
        {
            reja.position = Vector3.Lerp(ini, fin, k * k); // acelera al caer
            yield return null;
        }
        reja.position = fin;
    }

    void Update()
    {
        if (cerrado) luzRoja.intensity = 2f + Mathf.Sin(Time.time * 3f);
    }
}
