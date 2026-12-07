using System;
using UnityEngine;
using System.Collections;

// tipos de mejora que se pueden comprar en la tienda
public enum UpgradeType
{
    Health,
    Ammo,
    Scythe
}

// resultado de intentar comprar una mejora (la tienda lo usa para mostrar el mensaje correcto)
public enum UpgradePurchaseResult
{
    Success,
    NotEnoughGold,
    AlreadyBought
}

// gestiona la vida, la municion y el oro del jugador
// los valores viven en GameSession.Data (sobreviven entre escenas y se podran guardar) y este script avisa con eventos cuando cambian

//falta el metodo de gastar oro y de implementar bien el recibir daño + la logica de lo que pasa al morir
public class PlayerStats : MonoBehaviour
{
    [Header("Capacidad máxima (base, sin mejoras)")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int maxAmmo = 6; // tambien es el numero de balas que muestra el HUD

    [Header("Valores al empezar una partida nueva")]
    [SerializeField] private int startHealth = 100;
    [SerializeField] private int startAmmo = 6;
    [SerializeField] private int startGold = 0;

    [Header("Mejoras de la tienda (lo que aporta cada compra)")]
    [SerializeField] private int healthUpgradeAmount = 50;
    [SerializeField] private int ammoUpgradeAmount = 3;
    [SerializeField] private int scytheUpgradeAmount = 25;

    [Header("Premios")]
    [SerializeField] private bool collectPickups = true; // si esta activo, escucha los premios recogidos (Pickup.Collected)

    [Header("Pantalla de muerte")]
    [SerializeField] private MenuScreen deathScreen; // pantalla que se abre al morir (DeathScreen)

    [Header("animacion")]
    [SerializeField] private Animator animator;
    [SerializeField] private float DeathAnimationDuration = 2f;
    private int deathHash;

    private PlayerAudio sfx;

    // los eventos avisan al HUD y a cualquier sistema que necesite saber que algo cambio
    public event Action<int, int> HealthChanged; // vida actual, vida maxima
    public event Action<int, int> AmmoChanged;   // municion actual, municion maxima
    public event Action<int> GoldChanged;        // oro actual
    public event Action Died;
    private PlayerMovement playerMovement; //referencia al movimiento del jugador para el agregar los I frames del dodge
    private PlayerInputHandler playerInputHandler;


    public int Health
    {
        get { return GameManager.Data.health; }
    }

    // vida maxima real: la base mas las mejoras compradas en la tienda
    public int MaxHealth
    {
        get { return maxHealth + GameManager.Data.healthUpgrades * healthUpgradeAmount; }
    }

    public int Ammo
    {
        get { return GameManager.Data.ammo; }
    }

    // municion maxima real: la base mas las mejoras compradas en la tienda
    public int MaxAmmo
    {
        get { return maxAmmo + GameManager.Data.ammoUpgrades * ammoUpgradeAmount; }
    }

    // daño extra de la hoz por las mejoras compradas
    public int ScytheDamageBonus
    {
        get { return GameManager.Data.scytheUpgrades * scytheUpgradeAmount; }
    }

    public int Gold
    {
        get { return GameManager.Data.gold; }
    }

    public bool IsDead
    {
        get { return GameManager.Data.health <= 0; }
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        maxAmmo = Mathf.Max(1, maxAmmo);
        startHealth = Mathf.Clamp(startHealth, 1, maxHealth);
        startAmmo = Mathf.Clamp(startAmmo, 0, maxAmmo);
        startGold = Mathf.Max(0, startGold);
    }

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>(); //buscamos la referencia del movimiento del jugador
        sfx = GetComponent<PlayerAudio>();//buscamos la referencia del jugador automaticamente
        playerInputHandler = GetComponent<PlayerInputHandler>();

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
        deathHash = Animator.StringToHash("Death");

        GameData data = GameManager.Data;

        if (!data.statsInitialized)
        {
            // al crear una partida nueva reponemos todos los valores iniciales
            data.statsInitialized = true;
            data.health = startHealth;
            data.ammo = startAmmo;
            data.gold = startGold;
        }
        else
        {
            // por si cambiaste los maximos en el Inspector, o si la escena se carga con 0 de vida (o al  morir) se revive con la vida maxima (incluye las mejoras compradas)
            data.health = data.health <= 0 ? MaxHealth : Mathf.Min(data.health, MaxHealth);
            data.ammo = Mathf.Clamp(data.ammo, 0, MaxAmmo);
        }
    }

    private void OnEnable()
    {
        if (collectPickups)
        {
            Pickup.Collected += OnPickupCollected;
        }
    }

    private void OnDisable()
    {
        Pickup.Collected -= OnPickupCollected;
    }

    // se llama cuando el jugador recoge un premio
    private void OnPickupCollected(PickupType type, int amount)
    {
        if (sfx != null)
        {
            sfx.Pickup();
        }

        switch (type)
        {
            case PickupType.Gold:
                AddGold(amount);
                break;
            case PickupType.Health:
                Heal(amount);
                break;
            case PickupType.Ammo:
                AddAmmo(amount);
                break;
            case PickupType.Key:
                key();
                break;
        }
    }


    // los enemigos llamaran a este metodo para hacer daño al jugador
    public void TakeDamage(int amount)
    {
        GameData data = GameManager.Data;

        if (amount <= 0 || data.health <= 0)
        {
            return;
        }

        //si el jugador esta en I frames no recibe daño
        if (playerMovement != null && playerMovement.IsInvulnerable())
        {
            return;
        }

        data.health = Mathf.Max(0, data.health - amount);
        HealthChanged?.Invoke(data.health, MaxHealth);

        if (data.health <= 0)
        {
            Debug.Log("[Player] La vida llegó a 0: el jugador ha muerto.", this);

            if (animator != null)
            {
                animator.SetTrigger(deathHash);
            }
            if (playerMovement != null)
            {
                playerMovement.enabled = false;
            }

            //detenemos toda accion del jugador cuando este muere (asi evitamos que al presionar alguna accion se evite la muerte)
            if (playerInputHandler != null)
            {
                playerInputHandler.SetMenuMode(true);
            }


            Died?.Invoke();
            StartCoroutine(DeathRoutine());
        }
        else if (sfx != null)
        {
            sfx.Hurt();
        }
    }

    // espera a que termine la animacion de muerte y luego abre la pantalla
    private IEnumerator DeathRoutine()
    {
        yield return new WaitForSecondsRealtime(DeathAnimationDuration);

        ShowDeathScreen();
    }

    //metodo de para curarse 
    public void Heal(int amount)
    {
        GameData data = GameManager.Data;

        // un jugador muerto se cura
        if (amount <= 0 || data.health <= 0)
        {
            return;
        }

        data.health = Mathf.Min(MaxHealth, data.health + amount);
        HealthChanged?.Invoke(data.health, MaxHealth);
    }
    public void key()
    {
        this.GetComponent<KeyInventory>().AddKey();
    }
    // 

    // metodo para gastar la municion 
    public bool TryUseAmmo(int amount = 1)
    {
        GameData data = GameManager.Data; // guardamos la referencia para cuando hagamos el guardado

        if (amount <= 0 || data.ammo < amount)
        {
            return false;
        }

        data.ammo -= amount;
        AmmoChanged?.Invoke(data.ammo, MaxAmmo);
        return true;
    }

    //metodo para agregar municion 
    public void AddAmmo(int amount)
    {
        GameData data = GameManager.Data;

        if (amount <= 0)
        {
            return;
        }

        data.ammo = Mathf.Min(MaxAmmo, data.ammo + amount); // lo que sobra de la capacidad maxima se pierde
        AmmoChanged?.Invoke(data.ammo, MaxAmmo);
    }

    // metodo para agregar oro

    public void AddGold(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        GameManager.Data.gold += amount;
        GoldChanged?.Invoke(GameManager.Data.gold);
    }

    // para la "tienda" que tendremos en un futuro con los santos del mar
    public bool TrySpendGold(int amount)
    {
        GameData data = GameManager.Data;

        if (amount <= 0 || data.gold < amount)
        {
            return false;
        }

        data.gold -= amount;
        GoldChanged?.Invoke(data.gold);
        return true;
    }

    // ---- Mejoras de la tienda ----

    // cuantas veces se ha comprado una mejora
    public int GetUpgradeCount(UpgradeType type)
    {
        GameData data = GameManager.Data;

        switch (type)
        {
            case UpgradeType.Health:
                return data.healthUpgrades;
            case UpgradeType.Ammo:
                return data.ammoUpgrades;
            case UpgradeType.Scythe:
                return data.scytheUpgrades;
        }

        return 0;
    }

    // cuanto aporta cada compra de una mejora (50 de vida, 3 de municion, 25 de daño...)
    public int GetUpgradeAmount(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.Health:
                return healthUpgradeAmount;
            case UpgradeType.Ammo:
                return ammoUpgradeAmount;
            case UpgradeType.Scythe:
                return scytheUpgradeAmount;
        }

        return 0;
    }

    // compra una mejora: comprueba el limite de compras, descuenta el oro y la aplica
    public UpgradePurchaseResult TryBuyUpgrade(UpgradeType type, int price, int maxPurchases)
    {
        if (GetUpgradeCount(type) >= maxPurchases)
        {
            return UpgradePurchaseResult.AlreadyBought;
        }

        if (!TrySpendGold(price))
        {
            return UpgradePurchaseResult.NotEnoughGold;
        }

        ApplyUpgrade(type);
        return UpgradePurchaseResult.Success;
    }

    private void ApplyUpgrade(UpgradeType type)
    {
        GameData data = GameManager.Data;

        switch (type)
        {
            case UpgradeType.Health:
                data.healthUpgrades++;
                // sube el maximo y tambien la vida actual en esa cantidad
                data.health = Mathf.Min(MaxHealth, data.health + healthUpgradeAmount);
                HealthChanged?.Invoke(data.health, MaxHealth);
                break;

            case UpgradeType.Ammo:
                data.ammoUpgrades++;
                // sube el maximo y tambien la municion actual en esa cantidad
                data.ammo = Mathf.Min(MaxAmmo, data.ammo + ammoUpgradeAmount);
                AmmoChanged?.Invoke(data.ammo, MaxAmmo);
                break;

            case UpgradeType.Scythe:
                data.scytheUpgrades++; // el daño de la hoz lo lee PlayerAttack con ScytheDamageBonus
                break;
        }
    }

    // abre la pantalla de muerte a traves del MenuManager (congela el juego y bloquea el input de gameplay)
    private void ShowDeathScreen()
    {
        if (deathScreen == null)
        {
            Debug.LogWarning("PlayerStats: falta asignar la Death Screen en el Inspector.", this);
            return;
        }

        MenuManager manager = deathScreen.GetComponentInParent<MenuManager>(true);

        if (manager == null)
        {
            Debug.LogError("PlayerStats: la Death Screen no cuelga del canvas que lleva el MenuManager.", this);
            return;
        }

        manager.Open(deathScreen);
    }

    // ---- Pruebas rapidas (menu ⋮ del componente, con Play activo) ---- LUEGO BORRAR

    [ContextMenu("Probar: recibir 20 de daño")]
    private void TestDamage()
    {
        TakeDamage(1000);
    }

    [ContextMenu("Probar: curar 20")]
    private void TestHeal()
    {
        Heal(20);
    }

    [ContextMenu("Probar: gastar 1 bala")]
    private void TestUseAmmo()
    {
        TryUseAmmo();
    }

    [ContextMenu("Probar: sumar 10 de oro")]
    private void TestGold()
    {
        AddGold(10);
    }

    [ContextMenu("Probar: sumar 500 de oro")]
    private void TestGold500()
    {
        AddGold(500);
    }
}