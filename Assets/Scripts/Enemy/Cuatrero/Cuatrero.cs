using System.Collections;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

public enum CuatreroState
{
    Approach,   // Se acerca si el jugador está muy lejos
    Attack,     // Ataca al jugador con el raycast
    Reload,     // Se aleja para recargar si no tiene munición
    Surround,   // Rodea al jugador si el jugador apunta a otro enemigo
    Patrol      // Patrulla por los puntos asignados si no ve al jugador
}

[RequireComponent(typeof(CharacterController))]
public class Cuatrero : MonoBehaviour
{
    [Header("Configuración de Data")]
    [SerializeField] private CuatreroData cuatreroData;

    [Header("Detección")]
    [SerializeField] private float sightRange = 15f;

    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform muzzle;

    [Header("Disparo Visual")]
    [SerializeField] private LineRenderer shootLine;
    [SerializeField] private float shootDuration = 0.05f;

    [Header("Animación")]
    [SerializeField] private Animator animator;
    [SerializeField] private string shootTrigger = "Shoot";
    
    private int isMovingHash;

    [Header("Lista de posiciones para patrullaje")]
    [SerializeField] private Transform[] patrolPoints;
    private int currentPatrolIndex = 0;
    [SerializeField] private float waypointTolerance = 0.5f;
    private EnemyAudio sfx;

    private CuatreroState currentState;
    private int currentAmmo;
    private bool isReloading = false;
    private float attackTimer = 0f;
    private int triggerHash;
    private Coroutine shotRoutine;

    private CharacterController controller;
    private TargetLock playerTargetLock;

    private Transform lastPlayerTransform;

    public int Ajuste = 100;

    private void Awake()
    {
        sfx = GetComponent<EnemyAudio>();
        controller = GetComponent<CharacterController>();

        if (cuatreroData != null)
        {
            currentAmmo = cuatreroData.maxAmmo;
        }

        // Inicializamos los hashes de las animaciones
        triggerHash = Animator.StringToHash(shootTrigger);
        isMovingHash = Animator.StringToHash("IsMoving"); 

        if (shootLine != null)
        {
            shootLine.useWorldSpace = true;
            shootLine.positionCount = 2;
            shootLine.enabled = false;
        }

        if (player != null)
        {
            playerTargetLock = player.GetComponent<TargetLock>();
            if (playerTargetLock == null)
            {
                UnityEngine.Debug.LogWarning($"El objeto jugador '{player.name}' no tiene el script TargetLock acoplado.", this);
            }
        }
    }

    private void Start()
    {
        if (GameManager.Instance.player)
        {
            player = GameManager.Instance.player.transform;
        }
        SyncPlayerReference();
    }

    private void Update()
    {
        SyncPlayerReference();

        if (player == null || cuatreroData == null) return;

        attackTimer += Time.deltaTime;

        DetermineState();
        ExecuteState();

        if (animator != null)
        {
            bool isMoving = currentState == CuatreroState.Approach ||
                            currentState == CuatreroState.Surround ||
                            currentState == CuatreroState.Reload ||
                            currentState == CuatreroState.Patrol;

            animator.SetBool(isMovingHash, isMoving);
        }
        UnityEngine.Debug.Log("Estado actual: " + currentState);
    }

    private void SyncPlayerReference()
    {
        if (GameManager.Instance != null && GameManager.Instance.player != null)
        {
            player = GameManager.Instance.player.transform;
        }

        if (player != null && (player != lastPlayerTransform || playerTargetLock == null))
        {
            lastPlayerTransform = player;
            playerTargetLock = player.GetComponent<TargetLock>();
        }
    }

    private void DetermineState()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        bool playerInSight = distanceToPlayer <= sightRange;

        if (currentAmmo <= 0 || isReloading)
        {
            currentState = CuatreroState.Reload;
        }
        else if (!playerInSight && patrolPoints != null && patrolPoints.Length > 0)
        {
            currentState = CuatreroState.Patrol;
        }
        else
        {
            bool playerIsLockedOnSomeoneElse = playerTargetLock != null &&
                                               playerTargetLock.IsLocked &&
                                               playerTargetLock.CurrentTargetTransform != transform;

            if (playerIsLockedOnSomeoneElse)
            {
                currentState = CuatreroState.Surround;
            }
            else if (distanceToPlayer > cuatreroData.attackRange)
            {
                currentState = CuatreroState.Approach;
            }
            else
            {
                currentState = CuatreroState.Attack;
            }
        }
    }

    private void ExecuteState()
    {
        switch (currentState)
        {
            case CuatreroState.Approach:
                ApproachPlayer();
                break;
            case CuatreroState.Attack:
                Attack();
                break;
            case CuatreroState.Reload:
                TakeDistanceAndReload();
                break;
            case CuatreroState.Surround:
                Surround();
                break;
            case CuatreroState.Patrol:
                Patrol();
                break;
        }
    }

    private void ApproachPlayer()
    {
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        directionToPlayer.y = 0;

        if (directionToPlayer != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(directionToPlayer);

        Vector3 move = directionToPlayer * cuatreroData.moveSpeed;
        move.y = -9.81f;
        controller.Move(move * Time.deltaTime);
    }

    private void Attack()
    {
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        directionToPlayer.y = 0;
        if (directionToPlayer != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(directionToPlayer);

        if (attackTimer >= cuatreroData.attackCooldown)
        {
            attackTimer = 0f;
            FireShot();
        }
    }

    private void FireShot()
    {
        if (muzzle == null) return;

        if (animator != null)
        {
            animator.SetTrigger(triggerHash); // Dispara la animación de Shoot
        }

        if (sfx != null)
        {
            sfx.PlayAttackRanged();
        }

        Vector3 origin = muzzle.position;
        Vector3 direction = muzzle.forward;

        float range = cuatreroData.attackRange * 1.5f;
        Vector3 endPoint = origin + direction * range;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, range, cuatreroData.hitMask, QueryTriggerInteraction.Ignore))
        {
            endPoint = hit.point;

            bool isPlayerHit = hit.collider.CompareTag("Player") || hit.collider.transform.root.CompareTag("Player");
            if (isPlayerHit)
            {
                PlayerStats playerStats = hit.collider.GetComponentInParent<PlayerStats>();
                if (playerStats != null)
                {
                    playerStats.TakeDamage((int)cuatreroData.damage);
                }
            }
        }

        currentAmmo--;
        ShowShootEffect(origin, endPoint);

        if (currentAmmo <= 0 && !isReloading)
        {
            StartCoroutine(ReloadRoutine());
        }
    }

    private void ShowShootEffect(Vector3 start, Vector3 end)
    {
        if (shootLine == null) return;

        shootLine.SetPosition(0, start);
        shootLine.SetPosition(1, end);
        shootLine.enabled = true;

        if (shotRoutine != null) StopCoroutine(shotRoutine);
        shotRoutine = StartCoroutine(HideShootEffect());
    }

    private IEnumerator HideShootEffect()
    {
        yield return new WaitForSeconds(shootDuration);
        shootLine.enabled = false;
    }

    private void Surround()
    {
        Vector3 directionToPlayer = transform.position - player.position;
        Vector3 sideDirection = Vector3.Cross(directionToPlayer, Vector3.up).normalized;

        Vector3 move = sideDirection * cuatreroData.moveSpeed;
        move.y = -9.81f;
        controller.Move(move * Time.deltaTime);

        transform.LookAt(new Vector3(player.position.x, transform.position.y, player.position.z));
    }

    private void TakeDistanceAndReload()
    {
        Vector3 runDirection = (transform.position - player.position).normalized;
        runDirection.y = 0;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer < cuatreroData.safeDistance)
        {
            if (runDirection != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(runDirection);

            Vector3 move = runDirection * cuatreroData.moveSpeed;
            move.y = -9.81f;
            controller.Move(move * Time.deltaTime);
        }
    }

    private void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Transform targetPoint = patrolPoints[currentPatrolIndex];
        if (targetPoint == null) return;

        Vector3 directionToPoint = (targetPoint.position - transform.position).normalized;
        directionToPoint.y = 0;

        if (directionToPoint != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(directionToPoint);
        }

        Vector3 move = directionToPoint * cuatreroData.moveSpeed;
        move.y = -9.81f;
        controller.Move(move * Time.deltaTime);

        if (Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z),
                             new Vector3(targetPoint.position.x, 0, targetPoint.position.z)) < 0.5f)
        {
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
        }
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        yield return new WaitForSeconds(cuatreroData.reloadTime);
        currentAmmo = cuatreroData.maxAmmo;
        isReloading = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (muzzle != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawRay(muzzle.position, muzzle.forward * (cuatreroData != null ? cuatreroData.attackRange : 10f));
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
    }
}