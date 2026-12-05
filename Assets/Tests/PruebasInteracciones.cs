using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Recorre la galería con el CharacterController del jugador y comprueba las 3 interacciones de H4.
// Sin referencias a Assembly-CSharp: se observa el resultado en los GameObjects.
public class PruebasInteracciones
{
    GameObject jugador;
    CharacterController cc;

    IEnumerator Caminar(Vector3 destino)
    {
        for (int i = 0; i < 600; i++)
        {
            var d = destino - jugador.transform.position; d.y = 0;
            if (d.magnitude < 0.15f) yield break;
            cc.Move(d.normalized * 0.05f + Vector3.down * 0.1f);
            yield return new WaitForFixedUpdate();
        }
    }

    [UnityTest]
    public IEnumerator PortonCarretillaYAltar()
    {
        SceneManager.LoadScene("Oruro");
        yield return new WaitForSeconds(1.5f);
        jugador = GameObject.Find("XR Origin (XR Rig)");
        cc = jugador.GetComponent<CharacterController>();
        var reja = GameObject.Find("RejaPorton").transform;
        var luzPorton = GameObject.Find("LuzPorton").GetComponent<Light>();
        var carro = GameObject.Find("Carretilla").transform;
        float yAbierta = reja.position.y, zCarro = carro.position.z;

        cc.enabled = false; jugador.transform.position = new Vector3(0, 2f, 29.5f); cc.enabled = true;
        yield return Caminar(new Vector3(0, 0, 33.5f));
        yield return new WaitForSeconds(1.5f);
        Assert.Less(reja.position.y, yAbierta - 3f, "el portón debería haber bajado");
        Assert.IsTrue(luzPorton.enabled, "luz roja del portón encendida");

        yield return Caminar(new Vector3(0, 0, 40f));
        Assert.Greater(carro.position.z, zCarro + 1f, "la carretilla debería haber avanzado al empujarla");
        Assert.AreEqual(0f, carro.position.x, 0.001f, "la carretilla no se sale de los rieles");

        yield return Caminar(new Vector3(0.5f, 0, 44f));
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(GameObject.Find("Llama") != null, "las velas del Tío deberían estar encendidas");
        yield return new WaitForSeconds(7f);
        Assert.AreEqual(yAbierta, reja.position.y, 0.01f, "el portón se reabre tras encender las velas");
        Assert.IsFalse(luzPorton.enabled, "luz roja apagada al reabrir");
        Assert.LessOrEqual(carro.position.z, 76.5f + 0.01f, "la carretilla respeta el tope del riel");
    }

    [UnityTest]
    public IEnumerator MineroAvisaYSeVa()
    {
        SceneManager.LoadScene("Oruro");
        yield return new WaitForSeconds(1.5f);
        jugador = GameObject.Find("XR Origin (XR Rig)");
        cc = jugador.GetComponent<CharacterController>();
        var minero = GameObject.Find("MineroAviso");
        var texto = minero.GetComponentInChildren<TMPro.TMP_Text>();
        Assert.AreEqual("", texto.text, "callado mientras el jugador está lejos");
        Vector3 antes = minero.transform.position;

        cc.enabled = false; jugador.transform.position = antes + new Vector3(0, 0.5f, -2.5f); cc.enabled = true;
        Time.timeScale = 4f;
        try
        {
            yield return new WaitForSeconds(1f);
            Assert.AreEqual("...", texto.text, "primero se queda callado mirando");
            yield return new WaitForSeconds(7f);
            StringAssert.Contains("travieso", texto.text, "la advertencia");
            Assert.Less(Vector3.Distance(antes, minero.transform.position), 0.1f, "no se mueve mientras habla");
            yield return new WaitForSeconds(30f);
            Assert.IsFalse(minero.activeSelf, "al terminar se va y desaparece dentro de la mina");
        }
        finally { Time.timeScale = 1f; }
    }
}
