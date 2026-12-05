using UnityEngine;

// Interacción 2 (colisión): el jugador empuja la carretilla al chocar con ella (OnControllerColliderHit en JugadorColisiones).
// Rueda solo a lo largo de los rieles (eje z), con velocidad máxima y recorrido limitado.
[RequireComponent(typeof(Rigidbody))]
public class Carretilla : MonoBehaviour
{
    public float empuje = 0.6f, velocidadMax = 2.5f, zMin = 28.5f, zMax = 76f;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
        rb.useGravity = false;
        rb.linearDamping = 0.8f;
    }

    public void Empujar(Vector3 direccion)
    {
        float sentido = Mathf.Sign(direccion.z);
        if (Mathf.Abs(direccion.z) < 0.2f) return; // golpe lateral: no empuja
        rb.AddForce(Vector3.forward * sentido * empuje, ForceMode.VelocityChange);
    }

    void FixedUpdate()
    {
        var v = rb.linearVelocity;
        v.z = Mathf.Clamp(v.z, -velocidadMax, velocidadMax);
        var p = rb.position;
        // Topes al final del riel: se detiene en seco
        if ((p.z <= zMin && v.z < 0) || (p.z >= zMax && v.z > 0)) v.z = 0;
        rb.linearVelocity = v;
        rb.position = new Vector3(p.x, p.y, Mathf.Clamp(p.z, zMin, zMax));
    }
}
