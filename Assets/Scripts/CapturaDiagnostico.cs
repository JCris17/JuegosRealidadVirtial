using System.Collections;
using UnityEngine;

// Solo diagnóstico: "ElTioDeOruro.exe -captura C:\ruta\base" guarda base_menu.png y base_juego.png (tras pulsar Jugar) y cierra.
// Sirve para comprobar un build sin visor ni ratón; sin el argumento no hace nada.
public class CapturaDiagnostico : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-captura");
        if (i < 0 || i + 1 >= args.Length) return;
        new GameObject("CapturaDiagnostico").AddComponent<CapturaDiagnostico>().StartCoroutine(Capturar(args[i + 1]));
    }

    static IEnumerator Capturar(string ruta)
    {
        yield return new WaitForSeconds(6f);
        ScreenCapture.CaptureScreenshot(ruta + "_menu.png");
        yield return new WaitForSeconds(1f);
        Object.FindFirstObjectByType<MenuInicio>().Jugar();
        yield return new WaitForSeconds(3f);
        ScreenCapture.CaptureScreenshot(ruta + "_juego.png");
        yield return new WaitForSeconds(1f);
        // Opcional: -capturaEn "x,y,z,giro;x,y,z,giro" lleva al jugador a cada punto y guarda base_1.png, base_2.png...
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-capturaEn");
        var cc = Object.FindFirstObjectByType<CharacterController>();
        var puntos = i >= 0 && i + 1 < args.Length ? args[i + 1].Split(';') : new string[0];
        for (int n = 0; n < puntos.Length; n++)
        {
            var v = System.Array.ConvertAll(puntos[n].Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
            cc.enabled = false;
            cc.transform.SetPositionAndRotation(new Vector3(v[0], v[1], v[2]), Quaternion.Euler(0, v[3], 0));
            cc.enabled = true;
            yield return new WaitForSeconds(3f);
            ScreenCapture.CaptureScreenshot($"{ruta}_{n + 1}.png");
            yield return new WaitForSeconds(0.5f);
        }
        // Opcional: -capturaFinal coloca las 3 ofrendas y guarda base_tio.png (reacción) y base_final.png (menú final)
        if (System.Array.IndexOf(args, "-capturaFinal") >= 0)
        {
            var ofrendas = new[] { "Ofrenda_Alcohol", "Ofrenda_Coca", "Ofrenda_Cigarros" };
            for (int n = 0; n < 3; n++)
            {
                GameObject.Find(ofrendas[n]).transform.position = GameObject.Find("Lugar_" + (n + 1)).transform.position;
                yield return new WaitForSeconds(0.7f);
            }
            yield return new WaitForSeconds(2.5f);
            ScreenCapture.CaptureScreenshot(ruta + "_tio.png");
            yield return new WaitForSeconds(7f);
            ScreenCapture.CaptureScreenshot(ruta + "_final.png");
            yield return new WaitForSeconds(0.5f);
        }
        Application.Quit();
    }
}
