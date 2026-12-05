using System.Collections;
using TMPro;
using UnityEngine;

// Minero: cuando el jugador se acerca lo sigue con la mirada y dice sus líneas; si tiene destino, después se va caminando y desaparece.
public class MineroAviso : MonoBehaviour
{
    public TMP_Text texto;
    public Transform destino;   // opcional
    public string[] lineas;
    public float distancia = 4.5f, velocidad = 1.3f;

    Transform cam;
    Animation anim;

    IEnumerator Start()
    {
        cam = Camera.main.transform;
        anim = GetComponentInChildren<Animation>();
        while (Plano(cam.position - transform.position).magnitude > distancia) yield return null;

        foreach (var linea in lineas) yield return Decir(linea, Mathf.Max(2.5f, linea.Length * 0.08f));
        texto.text = "";
        if (destino == null) yield break;

        foreach (AnimationState s in anim)
            if (s.name.EndsWith("Walk")) anim.CrossFade(s.name, 0.3f);
        Vector3 falta;
        while ((falta = Plano(destino.position - transform.position)).magnitude > 0.3f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(falta), 240f * Time.deltaTime);
            var p = transform.position + falta.normalized * velocidad * Time.deltaTime;
            // Pegado al suelo (terreno fuera, piso dentro); el minero no tiene collider, así que el rayo no le da a él
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var suelo, 5f, ~0, QueryTriggerInteraction.Ignore)) p.y = suelo.point.y;
            transform.position = p;
            yield return null;
        }
        gameObject.SetActive(false); // ya dentro, en la oscuridad
    }

    // Muestra una línea mientras sigue al jugador con la mirada
    IEnumerator Decir(string linea, float segundos)
    {
        texto.text = linea;
        for (float t = 0; t < segundos; t += Time.deltaTime)
        {
            var hacia = Plano(cam.position - transform.position);
            if (hacia.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(hacia), 240f * Time.deltaTime);
            yield return null;
        }
    }

    static Vector3 Plano(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
}
