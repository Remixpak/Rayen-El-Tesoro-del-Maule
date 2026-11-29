using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// pantalla de la tienda: tres cuadrados con mejoras que se compran con oro
// hereda de MenuScreen: el MenuManager congela el juego, libera el cursor y deja navegar con mando, teclado o raton
public class MarketScreen : MenuScreen
{
    [System.Serializable]
    public class UpgradeOption
    {
        public UpgradeType type;               // que mejora es (Health, Ammo o Scythe)
        public string title = "Mejora";
        [Min(1)] public int price = 100;
        [Min(1)] public int maxPurchases = 1;  // cuantas veces se puede comprar
        public Button button;                  // el cuadrado
        public TMP_Text label;                 // texto del cuadrado (nombre, cantidad y precio)
    }

    [Header("Referencias")]
    [SerializeField] private PlayerStats stats;   // si esta vacio, lo busca en la escena
    [SerializeField] private TMP_Text goldText;   // oro actual
    [SerializeField] private TMP_Text messageText; // mensajes de compra

    [Header("Mejoras")]
    [SerializeField] private UpgradeOption[] options;

    [Header("Textos")]
    [SerializeField] private string goldFormat = "Oro: {0}";
    [SerializeField] private string priceFormat = "{0} de oro";
    [SerializeField] private string boughtText = "COMPRADO";
    [SerializeField] private string successMessage = "¡Mejora comprada!";
    [SerializeField] private string notEnoughGoldMessage = "No tienes suficiente oro";
    [SerializeField] private string alreadyBoughtMessage = "Ya compraste esta mejora";
    [SerializeField, Min(0.5f)] private float messageSeconds = 2f;

    private Coroutine messageRoutine;


    // quitamos el backdrop (fondo oscuro) ya que no lo necesiaremos
    public override bool ShowsBackdrop
    {
        get { return false; }
    }



    private void Awake()
    {
        if (options == null || options.Length == 0)
        {
            Debug.LogError("ShopScreen: faltan las mejoras en el Inspector.", this);
            return;
        }

        foreach (UpgradeOption option in options)
        {
            if (option.button == null || option.label == null)
            {
                Debug.LogError("ShopScreen: una mejora no tiene Button o Label asignado.", this);
                continue;
            }

            UpgradeOption captured = option;
            option.button.onClick.AddListener(() => OnOptionClicked(captured));
        }
    }

    // lo llama el objeto de la tienda del mundo (ShopInteractable)
    public void OpenShop()
    {
        if (Manager == null)
        {
            Debug.LogError("ShopScreen: no encuentra el MenuManager. La pantalla debe colgar del canvas que lo lleva.", this);
            return;
        }

        Manager.Open(this); // congela el juego, cambia al mapa UI y libera el cursor
    }

    // para probar la pantalla sin acercarte a la tienda (menu ⋮ del componente, con Play activo)
    [ContextMenu("Probar: abrir tienda")]
    private void TestOpen()
    {
        OpenShop();
    }

    public override void OnShown()
    {
        if (stats == null)
        {
            stats = FindFirstObjectByType<PlayerStats>();
        }

        if (stats == null)
        {
            Debug.LogError("ShopScreen: no hay PlayerStats en la escena.", this);
            return;
        }

        HideMessage();
        Refresh();
    }

    public override GameObject GetFirstSelected()
    {
        if (options == null || options.Length == 0 || options[0].button == null)
        {
            return null;
        }

        return options[0].button.gameObject;
    }

    private void OnOptionClicked(UpgradeOption option)
    {
        if (stats == null)
        {
            return;
        }

        UpgradePurchaseResult result = stats.TryBuyUpgrade(option.type, option.price, option.maxPurchases);

        switch (result)
        {
            case UpgradePurchaseResult.Success:
                ShowMessage(successMessage);
                break;
            case UpgradePurchaseResult.NotEnoughGold:
                ShowMessage(notEnoughGoldMessage);
                break;
            case UpgradePurchaseResult.AlreadyBought:
                ShowMessage(alreadyBoughtMessage);
                break;
        }

        Refresh();
    }

    // actualiza el oro y el texto de cada cuadrado
    private void Refresh()
    {
        if (goldText != null)
        {
            goldText.text = string.Format(goldFormat, stats.Gold);
        }

        foreach (UpgradeOption option in options)
        {
            if (option.label == null)
            {
                continue;
            }

            bool bought = stats.GetUpgradeCount(option.type) >= option.maxPurchases;
            string priceLine = bought ? boughtText : string.Format(priceFormat, option.price);

            option.label.text = "<b>" + option.title + "</b>\n+" + stats.GetUpgradeAmount(option.type) + "\n" + priceLine;
        }
    }

    private void ShowMessage(string text)
    {
        if (messageText == null)
        {
            return;
        }

        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
        }

        messageText.text = text;
        messageText.gameObject.SetActive(true);
        messageRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    // el juego esta congelado (timeScale = 0): hay que esperar en tiempo real
    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(messageSeconds);
        HideMessage();
    }

    private void HideMessage()
    {
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
            messageRoutine = null;
        }

        if (messageText != null)
        {
            messageText.gameObject.SetActive(false);
        }
    }
}