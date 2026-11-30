using UnityEngine;
using System.Collections.Generic;

public class PlayerAttack : MonoBehaviour
{
    [Header("Ataque")]
    [SerializeField] private float damage = 10f; // Cantidad de daño que el ataque inflige
    [SerializeField] private float cooldown = 0.1f;// Tiempo de enfriamiento entre ataques
    [SerializeField] private LayerMask hitMask = ~0; // LayerMask para determinar qué capas pueden ser golpeadas

    [Header("Zona de golpe")]
    [SerializeField] private Transform hitbox; // Transform que representa la zona del golpe

    [Header("Timing (version prototipo pq faltan animaciones dou)")]
    [SerializeField] private bool useAnimationEvents = false;
    [SerializeField] private float windupTime = 0.15f; // Tiempo de preparación antes de que el ataque se active
    [SerializeField] private float activeTime = 0.15f; // Tiempo durante el cual el ataque puede golpear
    [SerializeField] private float recoveryTime = 0.25f; // Tiempo de recuperación después del ataque

    [Header("Combo")]
    [SerializeField] private float comboResetTime = 1.5f; // Tiempo entre golpes para mantener el combo

    [Header("Animator")]
    [SerializeField] private Animator animator; // Referencia al Animator

    private enum State { Idle, Windup, Active, Recovery }
    private State state = State.Idle;
    private float StateTimer = 0f;
    private float nextAttackTime = 0f;

    // Variables del Combo
    private int comboStep = 0;
    private bool HitConnected = false;
    private float LastAttackTime = 0;

    private int[] attackHashes;

    private readonly Collider[] buffer = new Collider[16];
    private readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();

    public bool isAttacking => state != State.Idle;

    private PlayerAudio sfx;

    private PlayerStats stats;

    private void Awake()
    {
        sfx = GetComponent<PlayerAudio>();
        stats = GetComponent<PlayerStats>();

        // Calculamos los hashes de los 3 triggers del combo
        attackHashes = new int[] {
            Animator.StringToHash("Attack1"),
            Animator.StringToHash("Attack2"),
            Animator.StringToHash("Attack3")
        };

        if (hitbox != null)
        {
            hitbox.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (state != State.Idle && !useAnimationEvents)
        {
            TickTimers();
        }

        if (state == State.Active)
        {
            DoHitCheck();
        }

        // Si pasa mucho tiempo sin atacar, el combo se reinicia a 0
        if (Time.time - LastAttackTime > comboResetTime && state == State.Idle)
        {
            comboStep = 0;
        }
    }


    // daño base mas el bonus de las mejoras compradas en la tienda
    private float GetDamage()
    {
        float bonus = stats != null ? stats.ScytheDamageBonus : 0f;
        return damage + bonus;
    }


    public void TryAttack()
    {
        if (state == State.Idle && Time.time >= nextAttackTime)
        {
            StartAttack();
        }
    }

    // Función que se encarga de iniciar un nuevo ataque 
    private void StartAttack()
    {
        state = State.Windup;
        StateTimer = 0f;
        alreadyHit.Clear();

        HitConnected = false; // Reseteamos el impacto al empezar un nuevo golpe
        LastAttackTime = Time.time; // Guardamos el tiempo para el reseteo del combo

        if (sfx != null)
        {
            sfx.AttackSwing();
        }

        if (animator != null)
        {
            // Limitamos el índice para que no se salga del array (0, 1 o 2)
            int animationIndex = Mathf.Clamp(comboStep, 0, 2);
            animator.SetTrigger(attackHashes[animationIndex]);
        }
    }

    private void TickTimers()
    {
        StateTimer += Time.deltaTime;

        switch (state)
        {
            case State.Windup when StateTimer >= windupTime:
                AttackHitStart();
                break;
            case State.Active when StateTimer >= activeTime:
                AttackHitEnd();
                break;
            case State.Recovery when StateTimer >= recoveryTime:
                AttackEnd();
                break;
        }
    }

    // Función que empieza la fase de golpe 
    public void AttackHitStart()
    {
        state = State.Active;
        StateTimer = 0f;
        if (hitbox != null)
        {
            hitbox.gameObject.SetActive(true);
        }
    }

    // Función que se llama al terminar la fase del golpe 
    public void AttackHitEnd()
    {
        state = State.Recovery;
        StateTimer = 0f;
        if (hitbox != null)
        {
            hitbox.gameObject.SetActive(false);
        }
    }

    // Función para manejar el final del ataque y la lógica del combo
    public void AttackEnd()
    {
        state = State.Idle;
        nextAttackTime = Time.time + cooldown;

        if (HitConnected)
        {
            comboStep++; // Avanzamos el combo si el golpe conectó
            if (comboStep > 3)
            {
                comboStep = 0; // Si supera el tercer golpe, vuelve al inicio
            }
        }
        else
        {
            comboStep = 0; // Si fallaste el golpe, el combo se reinicia
        }
    }

    // Función que comprueba si hay enemigos dentro del hitbox y les aplica el daño
    private void DoHitCheck()
    {
        if (hitbox == null) return;

        int count = Physics.OverlapBoxNonAlloc(
            hitbox.position, hitbox.lossyScale * 0.5f, buffer, hitbox.rotation,
            hitMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            IDamageable target = buffer[i].GetComponentInParent<IDamageable>();

            if (target == null || !alreadyHit.Add(target))
            {
                continue;
            }

            Vector3 dir = buffer[i].transform.position - transform.position;
            dir.y = 0f;

            HitConnected = true; // Registramos que el golpe conectó

            if (sfx != null) sfx.AttackSwing(); // Sonido de impacto en el enemigo

            target.TakeDamage(GetDamage(), dir.normalized);
        }
    }

    // Dibuja la hitbox en el editor cuando el objeto está seleccionado (solo para depurar)
    private void OnDrawGizmosSelected()
    {
        if (hitbox == null)
        {
            return;
        }
        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.TRS(hitbox.position, hitbox.rotation, hitbox.lossyScale);
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
    }
}