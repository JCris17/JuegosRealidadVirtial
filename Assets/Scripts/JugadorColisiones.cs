using UnityEngine;

// Va en el XR Origin (mismo objeto que el CharacterController): reenvía los choques del jugador.
public class JugadorColisiones : MonoBehaviour
{
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var carretilla = hit.collider.GetComponentInParent<Carretilla>();
        if (carretilla != null) carretilla.Empujar(hit.moveDirection);
    }
}
