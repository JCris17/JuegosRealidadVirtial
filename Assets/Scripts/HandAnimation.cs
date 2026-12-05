using UnityEngine;
using UnityEngine.InputSystem;

// Script de referencia del equipo: lee grip y gatillo del mando y los pasa al Animator de la mano (blend tree Grip × Pinch).
// Grip = "XRI <Lado> Interaction/Select Value", gatillo = ".../Activate Value" (XRI Default Input Actions).
public class HandAnimation : MonoBehaviour
{
    [SerializeField] private InputActionReference gripActionRefrerence;
    [SerializeField] private InputActionReference triggerActionRefrerence;
    private Animator animator;
    private string gripActionName = "Grip";
    private string triggerActionName = "Pinch";

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError("No existen animaciones.");
        }
    }

    void Update()
    {
        if (animator == null)
        {
            return; // Exit if animator is not set
        }
        float gripValue = gripActionRefrerence.action.ReadValue<float>();
        float triggerValue = triggerActionRefrerence.action.ReadValue<float>();
        animator.SetFloat(gripActionName, gripValue);
        animator.SetFloat(triggerActionName, triggerValue);
    }
}
