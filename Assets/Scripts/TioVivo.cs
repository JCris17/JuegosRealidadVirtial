using TMPro;
using UnityEngine;

// La estatua del Tío reacciona: sigue al jugador con la cabeza (despacio), los ojos brillan más cuando hay alguien cerca,
// destellan con cada ofrenda y arden cuando acepta la ch'alla.
public class TioVivo : MonoBehaviour
{
    public Transform cabeza;
    public Renderer ojos;        // malla de la cabeza: uno de sus materiales es Tio_Ojos
    public Light luz;
    public TMP_Text texto;
    public Vector3 frente = Vector3.left;   // hacia dónde mira la estatua en reposo
    public float distancia = 6f;

    Transform cam;
    Quaternion inicial;
    Material matOjos;
    Color colorOjos;
    float giro, brillo = 0.3f, destello;
    bool aceptado;

    void Start()
    {
        cam = Camera.main.transform;
        inicial = cabeza.rotation;
        foreach (var m in ojos.materials) // .materials crea copias propias: no toca el asset
            if (m.name.StartsWith("Tio_Ojos")) matOjos = m;
        colorOjos = matOjos.GetColor("_EmissionColor");
    }

    void Update()
    {
        var hacia = Vector3.ProjectOnPlane(cam.position - cabeza.position, Vector3.up);
        bool cerca = hacia.magnitude < distancia;
        float objetivo = cerca ? Mathf.Clamp(Vector3.SignedAngle(frente, hacia, Vector3.up), -60f, 60f) : 0f;
        giro = Mathf.MoveTowards(giro, objetivo, 25f * Time.deltaTime); // lento: inquieta más que un giro brusco
        cabeza.rotation = Quaternion.AngleAxis(giro, Vector3.up) * inicial;

        destello = Mathf.MoveTowards(destello, 0f, 0.7f * Time.deltaTime);
        float meta = aceptado ? 1.6f + 0.4f * Mathf.Sin(Time.time * 3f) : cerca ? 0.8f : 0.3f;
        brillo = Mathf.MoveTowards(brillo, meta, Time.deltaTime);
        float total = brillo + destello * 2f;
        matOjos.SetColor("_EmissionColor", colorOjos * total);
        luz.intensity = total * 0.8f;
    }

    // Una ofrenda entró o salió del altar
    public void Pulso() => destello = 1f;

    public void Aceptar(string frase)
    {
        aceptado = true;
        destello = 1f;
        texto.text = frase;
    }
}
