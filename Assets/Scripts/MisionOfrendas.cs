using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Misión principal (agarrar, transportar y colocar): llevar las 3 ofrendas de la ch'alla al altar del Tío.
// Cada lugar del altar es un XRSocketInteractor; la misión se cumple cuando los 3 tienen una ofrenda.
public class MisionOfrendas : MonoBehaviour
{
    [SerializeField] XRSocketInteractor[] lugares;
    [SerializeField] TMP_Text aviso, hud;
    [SerializeField] TioVivo tio;
    [SerializeField] MenuInicio menu;
    [SerializeField] float segundosAviso = 7f;

    float ocultarEn, inicio;
    bool cumplida, empezada;

    void Start()
    {
        foreach (var l in lugares)
        {
            l.selectEntered.AddListener(_ => Contar());
            l.selectExited.AddListener(_ => Contar());
        }
    }

    // La llama el menú de inicio al pulsar Jugar: el tiempo cuenta desde aquí
    public void Empezar()
    {
        inicio = Time.time;
        empezada = true;
        hud.transform.parent.gameObject.SetActive(true);
        Mostrar("Misión: lleva al Tío sus 3 ofrendas\n(alcohol, coca y cigarros) y déjalas en su altar.\nBúscalas en el sendero, en la bocamina y en la galería.");
    }

    void Contar()
    {
        if (cumplida) return;
        tio.Pulso();
        int colocadas = lugares.Count(l => l.hasSelection);
        if (colocadas < lugares.Length) { Mostrar($"Ofrendas para el Tío: {colocadas}/{lugares.Length}"); return; }
        cumplida = true;
        hud.transform.parent.gameObject.SetActive(false); // el aviso final ya muestra el tiempo
        int s = Mathf.FloorToInt(Time.time - inicio);
        string tiempo = $"{s / 60}:{s % 60:00}";
        aviso.text = $"¡Ch'alla completa!\nEl Tío aceptó tus ofrendas.\nTiempo: {tiempo}";
        tio.Aceptar("El Tío recibe tu ch'alla.\nAnda tranquilo... por hoy.");
        StartCoroutine(Final(tiempo));
    }

    // Deja ver la reacción del Tío y después ofrece jugar de nuevo
    System.Collections.IEnumerator Final(string tiempo)
    {
        yield return new WaitForSeconds(8f);
        aviso.text = "";
        menu.MostrarFinal($"El Tío aceptó tus ofrendas y te deja salir de la mina.\nTiempo: {tiempo}");
    }

    void Mostrar(string texto)
    {
        aviso.text = texto;
        ocultarEn = Time.time + segundosAviso;
    }

    void Update()
    {
        if (!cumplida && aviso.text.Length > 0 && Time.time > ocultarEn) aviso.text = "";
        if (empezada && !cumplida)
        {
            int s = Mathf.FloorToInt(Time.time - inicio);
            hud.text = $"Ofrendas {lugares.Count(l => l.hasSelection)}/{lugares.Length}   {s / 60}:{s % 60:00}";
        }
    }
}
