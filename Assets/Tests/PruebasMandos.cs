using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Usos = UnityEngine.InputSystem.CommonUsages;

// Visor y mandos simulados de XRI (los mismos dispositivos del XR Device Simulator): comprueba que las manos VR
// se ven donde está cada mando, que el grip cierra el puño y que con el grip se agarra una ofrenda y se deja en el altar.
public class PruebasMandos
{
    XRSimulatedHMD visor;
    XRSimulatedController izq, der;

    static void Mando(XRSimulatedController m, Vector3 pos, float grip) => InputSystem.QueueStateEvent(m,
        new XRSimulatedControllerState { devicePosition = pos, deviceRotation = Quaternion.identity, isTracked = true, trackingState = 3, grip = grip }.WithButton(ControllerButton.GripButton, grip > 0.5f)); // eje + botón, como el simulador de XRI

    [UnityTest]
    public IEnumerator ManosVRSeVenYAgarranConElGrip()
    {
        SceneManager.LoadScene("Oruro");
        yield return null;
        var rig = GameObject.Find("XR Origin (XR Rig)");
        // Sin esto, a 1 s arrancaría el modo teclado/ratón (no hay cargador XR en el editor) y ocultaría las manos VR
        Object.Destroy(rig.GetComponent("ControlEscritorio"));

        visor = InputSystem.AddDevice<XRSimulatedHMD>();
        izq = InputSystem.AddDevice<XRSimulatedController>();
        der = InputSystem.AddDevice<XRSimulatedController>();
        InputSystem.SetDeviceUsage(izq, Usos.LeftHand);
        InputSystem.SetDeviceUsage(der, Usos.RightHand);
        var ojos = new Vector3(0, 1.6f, 0);
        InputSystem.QueueStateEvent(visor, new XRSimulatedHMDState { centerEyePosition = ojos, devicePosition = ojos, leftEyePosition = ojos, rightEyePosition = ojos,
            centerEyeRotation = Quaternion.identity, deviceRotation = Quaternion.identity, leftEyeRotation = Quaternion.identity, rightEyeRotation = Quaternion.identity, isTracked = true, trackingState = 3 });
        Mando(izq, new Vector3(-0.2f, 1.35f, 0.4f), 0);
        Mando(der, new Vector3(0.2f, 1.35f, 0.4f), 0);
        yield return new WaitForSeconds(2f);

        var camara = rig.GetComponentInChildren<Camera>();
        var planos = GeometryUtility.CalculateFrustumPlanes(camara);
        foreach (var (nombre, mando) in new[] { ("ManoIzqVR", "Left Controller"), ("ManoDerVR", "Right Controller") })
        {
            var mano = GameObject.Find(nombre);
            Assert.IsNotNull(mano, nombre + " debería estar activa con el visor");
            var control = GameObject.Find(mando).transform;
            Assert.AreEqual(1.35f, control.localPosition.y, 0.01f, mando + " debería seguir al mando simulado");
            var piel = mano.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.IsTrue(piel.enabled && piel.gameObject.activeInHierarchy, nombre + ": malla activa");
            Debug.Log($"[Mandos] {nombre}: centro {piel.bounds.center} tamaño {piel.bounds.size} mando {control.position} capa {piel.gameObject.layer} material {piel.sharedMaterial?.name}");
            Assert.Less(Vector3.Distance(piel.bounds.center, control.position), 0.25f, nombre + " debería estar junto a su mando");
            Assert.IsTrue(GeometryUtility.TestPlanesAABB(planos, piel.bounds), nombre + " debería entrar en la vista de la cámara");
            Assert.AreNotEqual(0, camara.cullingMask & (1 << piel.gameObject.layer), nombre + ": la cámara dibuja su capa");
        }

        // Captura para revisar a ojo
        var dir = System.Environment.GetEnvironmentVariable("CAPTURAS");
        if (!string.IsNullOrEmpty(dir))
        {
            var rt = new RenderTexture(1280, 720, 24);
            var antes = camara.targetTexture;
            camara.targetTexture = rt; camara.Render(); camara.targetTexture = antes;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(dir + "/manos_vr.png", tex.EncodeToPNG());
        }

        // Grip: cierra el puño
        Mando(der, new Vector3(0.2f, 1.35f, 0.4f), 1);
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(GameObject.Find("ManoDerVR").GetComponent<Animator>().GetFloat("Grip"), 0.9f, "el grip debería cerrar la mano");
        Mando(der, new Vector3(0.2f, 1.35f, 0.4f), 0);
        yield return new WaitForSeconds(0.3f);

        // Agarrar una ofrenda con el grip y dejarla en el altar
        var ofrenda = GameObject.Find("Ofrenda_Coca").GetComponent<XRGrabInteractable>();
        var lugar = GameObject.Find("Lugar_1").GetComponent<XRSocketInteractor>();
        var origen = GameObject.Find("Right Controller").transform.parent; // los mandos cuelgan del Camera Offset, no de la raíz del rig
        Vector3 Local(Vector3 mundo) => origen.InverseTransformPoint(mundo);
        Mando(der, Local(ofrenda.transform.position), 0);
        yield return new WaitForSeconds(0.5f);
        Mando(der, Local(ofrenda.transform.position), 1);
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(ofrenda.isSelected, "el grip sobre la ofrenda debería agarrarla");
        Assert.IsFalse(lugar.IsSelecting(ofrenda));

        Mando(der, Local(lugar.transform.position), 1);
        yield return new WaitForSeconds(0.5f);
        Mando(der, Local(lugar.transform.position), 0);
        yield return new WaitForSeconds(1f);
        Assert.IsTrue(lugar.IsSelecting(ofrenda), "al soltar el grip sobre un lugar del altar, la ofrenda se queda ahí");
    }

    [TearDown]
    public void Quitar()
    {
        foreach (var d in new InputDevice[] { visor, izq, der })
            if (d != null && d.added) InputSystem.RemoveDevice(d);
    }
}
