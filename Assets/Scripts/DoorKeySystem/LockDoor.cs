using UnityEngine;

// Logica de puerta que requiere llaves para abrirse
public class LockDoor : MonoBehaviour
{
    [Header("Animación")]
    [SerializeField] private Animator doorAnimator;
    [SerializeField] private string openTriggerName = "Open";

    private bool isOpen = false;
    private void Start() {
        if (GameManager.Instance != null && GameManager.Instance.puertaBosqueAbierta)
        {
            isOpen = true;

            // 1. Desactivar el collider para que no bloquee al jugador
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            // 2. Mostrar la puerta visualmente abierta
            if (doorAnimator != null)
            {
                doorAnimator.SetTrigger(openTriggerName);
                // O si prefieres que aparezca abierta de inmediato sin reproducir la animación:
                // doorAnimator.Play("NombreEstadoAbierto", 0, 1f);
            }
        }
    }
        
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            TryOpenDoor(other.gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Player"))
        {
            TryOpenDoor(collision.collider.gameObject);
        }
    }

    private void TryOpenDoor(GameObject playerObject)
    {
        // Si ya está abierta, no hacemos nada
        if (isOpen) return;

        // Buscamos el inventario en el jugador o en sus hijos
        KeyInventory playerInventory = playerObject.GetComponentInParent<KeyInventory>();

        if (playerInventory != null && playerInventory.HasKey())
        {
            playerInventory.RemoveKey();
            isOpen = true;
            GameManager.Instance.puertaBosqueAbierta = true;
            // Ejecutamos la animación
            if (doorAnimator != null)
            {
                doorAnimator.SetTrigger(openTriggerName);
            }

            /*Collider[] collidersDeLaPuerta = GetComponentsInChildren<Collider>();
            foreach (Collider col in collidersDeLaPuerta)
            {
                if (!col.isTrigger)
                {
                    col.enabled = false;
                }
            }*/
            Collider collider = GetComponent<Collider>();
            if(collider != null)
                collider.enabled = false;
        }
    }
}