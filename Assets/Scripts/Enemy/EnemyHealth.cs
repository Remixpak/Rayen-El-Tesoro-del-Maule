using UnityEngine;
using System.Collections;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Configuración")]
    [SerializeField] private EnemyData enemyData;
    [SerializeField] private Animator animator;
    [Header("Muerte")]
    [SerializeField] private float deathAnimationDuration = 2f;
    private EnemyAudio sfx; // declaramos sfx para poder llamar al enemyaudio

    private float currentHealth;
    private Color baseColor;
    private Coroutine hitCoroutine;
    private Material mat;
    private Renderer rend;
    private bool isDead = false;
    private DropTable dropTable;
    private int hurtHash;
    private int deathHash;

    // Propiedad pública por si otros scripts necesitan consultar los datos
    public EnemyData Data => enemyData; 

    private void Awake()
    {
        sfx = GetComponent<EnemyAudio>();//buscamos su referencia automaticamente 

        dropTable = GetComponent<DropTable>();

        if(animator == null)
        {
            animator = GetComponent<Animator>();
        }

        hurtHash = Animator.StringToHash("Hurt");
        deathHash = Animator.StringToHash("Death");

        if (enemyData == null)
        {
            Debug.LogError($"¡El enemigo {name} no tiene asignado un EnemyData!");
            return;
        }

        // Inicializar vida con los datos del ScriptableObject
        currentHealth = enemyData.maxHealth;

        // Configuración del Renderer y Material
        if (rend == null) rend = GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            mat = rend.material;
            baseColor = mat.color;
        }
    }

    public void TakeDamage(float amount, Vector3 hitDirection)
    {

        if (isDead)
        {
            return;
        }

        currentHealth -= amount;
        Debug.Log($"{enemyData.enemyName} recibió {amount} de daño. Vida: {currentHealth}/{enemyData.maxHealth}");

        // Feedback visual usando los datos del SO
        if (rend != null)
        {
            if (hitCoroutine != null)
            {
                StopCoroutine(hitCoroutine);
                hitCoroutine = null;
            }
            hitCoroutine = StartCoroutine(HitFeedback());
        }

        if (currentHealth <= 0)
        {
            Die();
        }

        else
        {
            sfx.PlayHurt();


            if(animator != null)
            {
                animator.SetTrigger(hurtHash);
            }
        }
    }

    private IEnumerator HitFeedback()
    {
        mat.color = enemyData.hitColor;
        yield return new WaitForSeconds(enemyData.hitDuration);
        mat.color = baseColor;
        hitCoroutine = null;
    }

    private void Die()
    {
        isDead = true;

        // 1. Reproducimos la animación de muerte
        if (animator != null)
        {
            animator.SetTrigger(deathHash);
        }

        if(sfx != null)
        {
            sfx.PlayDeath();
        }


        // 2. Desactivamos la IA para que deje de disparar y moverse
        Cuatrero ia = GetComponent<Cuatrero>();
        if (ia != null)
        {
            ia.enabled = false;
        }

        // 3. Desactivamos el CharacterController para que no estorbe
        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.enabled = false;
        }

        // 4. Soltamos el loot
        if (dropTable != null)
        {
            dropTable.Drop(transform.position);
        }

        // 5. En lugar de destruirlo de golpe, esperamos a que termine la animación
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        // Esperamos el tiempo configurado (ej. 2 segundos)
        yield return new WaitForSeconds(deathAnimationDuration);

        // Ahora sí, lo destruimos
        Destroy(gameObject);
    }
}