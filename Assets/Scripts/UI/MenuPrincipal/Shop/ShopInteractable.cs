using UnityEngine;

// objeto del mundo que abre la tienda al interactuar con el (el PlayerInteractor llama a Interact)
public class ShopInteractable : MonoBehaviour
{
    [SerializeField] private MarketScreen marketScreen;

    public void Interact()
    {
        if (marketScreen == null)
        {
            Debug.LogWarning("ShopInteractable: falta asignar la Shop Screen.", this);
            return;
        }

        marketScreen.OpenShop();
    }
}