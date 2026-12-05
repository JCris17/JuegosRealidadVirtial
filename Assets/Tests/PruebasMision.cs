using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Misión de agarrar y colocar: las ofrendas reposan en su sitio y, al dejarlas en los 3 lugares del altar, se cumple la ch'alla.
public class PruebasMision
{
    [UnityTest]
    public IEnumerator OfrendasEnElAltarCumplenLaMision()
    {
        SceneManager.LoadScene("Oruro");
        yield return new WaitForSeconds(2f);
        var aviso = GameObject.Find("AvisoMision").GetComponent<TMP_Text>();
        // Menú de inicio: abierto al cargar; el botón Jugar lo cierra y arranca la misión
        var menu = GameObject.Find("MenuInicio");
        Assert.AreEqual("", aviso.text, "sin instrucciones hasta pulsar Jugar");
        GameObject.Find("BotonJugar").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Assert.IsFalse(menu.activeSelf, "Jugar debería cerrar el menú");
        StringAssert.Contains("3 ofrendas", aviso.text, "instrucciones al empezar");

        var nombres = new[] { "Ofrenda_Alcohol", "Ofrenda_Coca", "Ofrenda_Cigarros" };
        var inicio = new[] { -18f, 23.9f, 70f };
        for (int i = 0; i < nombres.Length; i++)
        {
            var o = GameObject.Find(nombres[i]).GetComponent<Rigidbody>();
            Assert.Less(o.linearVelocity.magnitude, 0.05f, nombres[i] + " debería estar quieta tras asentarse");
            Assert.AreEqual(inicio[i], o.position.z, 0.5f, nombres[i] + " no debería haberse caído de su apoyo");
        }

        for (int i = 0; i < nombres.Length; i++)
        {
            GameObject.Find(nombres[i]).transform.position = GameObject.Find("Lugar_" + (i + 1)).transform.position;
            yield return new WaitForSeconds(0.5f);
            if (i < nombres.Length - 1) StringAssert.Contains($"{i + 1}/3", aviso.text, "progreso tras colocar " + nombres[i]);
        }
        StringAssert.Contains("Ch'alla completa", aviso.text, "misión cumplida con las 3 ofrendas");
        StringAssert.Contains("recibe tu ch'alla", GameObject.Find("VozTio").GetComponent<TMP_Text>().text, "el Tío responde");
        yield return new WaitForSeconds(9f);
        Assert.IsTrue(menu.activeSelf, "tras el final vuelve el menú con Jugar de nuevo");
    }

    // Mismo camino que el clic de ControlEscritorio: selección manual con la mano de escritorio y soltar sobre un lugar
    [UnityTest]
    public IEnumerator ManoDeEscritorioAgarraYSuelta()
    {
        SceneManager.LoadScene("Oruro");
        yield return new WaitForSeconds(2f);
        var mano = GameObject.Find("ManoDer").GetComponent<XRDirectInteractor>();
        var ofrenda = GameObject.Find("Ofrenda_Coca").GetComponent<XRGrabInteractable>();
        var lugar = GameObject.Find("Lugar_1").GetComponent<XRSocketInteractor>();

        mano.StartManualInteraction((IXRSelectInteractable)ofrenda);
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(mano.IsSelecting(ofrenda), "la mano sostiene la ofrenda");
        Assert.Less(Vector3.Distance(ofrenda.transform.position, mano.transform.position), 0.2f, "la ofrenda sigue a la mano");

        ofrenda.transform.position = lugar.transform.position;
        mano.EndManualInteraction();
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(lugar.IsSelecting(ofrenda), "el lugar del altar toma la ofrenda al soltarla encima");
    }
}
