using UnityEngine;
using System;

public enum WeaponType { Scythe, gun } // Enumerator con los dos tipos de armas

[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerWeapons : MonoBehaviour
{
    [Header("Armas")]
    [SerializeField] private WeaponType startWeapon = WeaponType.Scythe; // Iniciamos con la hoz
    [SerializeField] private GameObject ScytheModel;
    [SerializeField] private GameObject gunModel;

    [Header("Animación")]
    [SerializeField] private Animator animator;
    [SerializeField] private string drawScytheTrigger = "DrawScythe";
    [SerializeField] private string drawShotgunTrigger = "DrawShotgun";

    private PlayerInputHandler inputs;
    private PlayerAttack scythe;
    private PlayerShooting gun;
    private PlayerAudio sfx;

    private int scytheHash;
    private int shotgunHash;

    public WeaponType Current { get; private set; }

    // Para que el UI o las animaciones sepan del cambio de arma
    public event Action<WeaponType> WeaponChanged;

    private void Awake()
    {
        sfx = GetComponent<PlayerAudio>();

        // Tomamos las referencias a los scripts en el mismo gameobject
        inputs = GetComponent<PlayerInputHandler>();
        scythe = GetComponent<PlayerAttack>();
        gun = GetComponent<PlayerShooting>();

        // Si no asignaste el Animator en el Inspector, lo busca automáticamente
        if (animator == null) animator = GetComponent<Animator>();

        // Calculamos los hashes de los triggers una sola vez para mejor rendimiento
        scytheHash = Animator.StringToHash(drawScytheTrigger);
        shotgunHash = Animator.StringToHash(drawShotgunTrigger);
    }

    private void Start()
    {
        // Verificamos de forma segura si el GameManager ya se inicializó
        if (GameManager.Instance != null)
        {
            SetWeapon(GameManager.Instance.weapon, false); // false = no animar al inicio
        }
        else
        {
            SetWeapon(startWeapon, false); // false = no animar al inicio
        }
    }

    private void Update()
    {
        if (inputs.swtichWeapon) // Si el jugador presiona el botón cambia el arma 
        {
            inputs.swtichWeapon = false;

            if (scythe == null || !scythe.isAttacking) // Solo permitimos cambiar si no está atacando
            {
                SwitchWeapon();
            }
        }

        if (inputs.attack) // Si el jugador ataca se consume el input
        {
            inputs.attack = false;

            switch (Current) // Según el arma actual, se ataca de una forma u otra
            {
                case WeaponType.Scythe:
                    scythe?.TryAttack();
                    break;
                case WeaponType.gun:
                    gun?.TryShoot();
                    break;
            }
        }
    }

    // Cambia el arma 
    private void SwitchWeapon()
    {
        if (sfx != null)
        {
            sfx.SwitchWeapon();
        }

        // Al cambiar, pasamos 'true' para que reproduzca la animación
        SetWeapon(Current == WeaponType.Scythe ? WeaponType.gun : WeaponType.Scythe, true);
    }

    // Aplica el arma nueva, cambia su modelo y avisa a quien escuche el evento
    private void SetWeapon(WeaponType type, bool playAnimation = false)
    {
        Current = type; 

        if (ScytheModel != null)
        {
            ScytheModel.SetActive(type == WeaponType.Scythe);
            GameManager.Instance.weapon = WeaponType.Scythe;
        }

        if (gunModel != null)
        {
            gunModel.SetActive(type == WeaponType.gun);
            GameManager.Instance.weapon = WeaponType.gun;
        }

        //mantenemos el estado del arma al entrar o salir de una escena
        if(GameManager.Instance != null)
        {
            GameManager.Instance.weapon = type;
        }


        if (playAnimation && animator != null)
        {
            if (type == WeaponType.Scythe)
            {
                animator.SetTrigger(scytheHash);
            }
            else if (type == WeaponType.gun)
            {
                animator.SetTrigger(shotgunHash);
            }
        }

        // Lanzamos el evento para que otros scripts (como la UI) lo escuchen 
        WeaponChanged?.Invoke(type);
    }
}