/*using System;
using UnityEngine;

[RequireComponent(typeof(NpcDialog))]
public class Novia : MonoBehaviour
{
    [SerializeField] private ConversationTemplate conversationBosqueGuarida;
    [SerializeField] private ConversationTemplate conversationMisionPihuchen;
    [SerializeField] private ConversationTemplate conversationBosqueAccesoATemplo;

    [Header("Animator")]
    [SerializeField] private Animator animator;
    private int isTalkingHash;
    private int hasGreetedHash;

    private NpcDialog npcDialog;
    private ConversationTemplate currentConversation;

    private bool hasGreetedPlayer = false;

    public static event Action<ConversationTemplate> OnHabladoConNovia;

    private NpcDialog DialogComponent
    {
        get
        {
            if (npcDialog == null)
                npcDialog = GetComponent<NpcDialog>();
            return npcDialog;
        }
    }

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        isTalkingHash = Animator.StringToHash("IsTalking");
        hasGreetedHash = Animator.StringToHash("HasGreeted");
    }

    private void OnEnable()
    {
        DialogComponent.OnDialogFinished += HandleDialogFinished;
        DialogComponent.OnDialogStarted += HandleDialogStarted;
        UpdateConversation();
    }

    private void OnDisable()
    {
        if (npcDialog != null)
        {
            npcDialog.OnDialogFinished -= HandleDialogFinished;
            npcDialog.OnDialogStarted -= HandleDialogStarted;
        }
    }

    public void UpdateConversation()
    {
        if (GameManager.Instance == null) return;

        switch (GameManager.Instance.MisionesState)
        {
            case Misiones.guadridaCuatreros:
                currentConversation = conversationBosqueGuarida;
                break;
            case Misiones.BusquedaPihuchen:
                currentConversation = conversationMisionPihuchen;
                break;
            case Misiones.MisionPihuchen:
                currentConversation = conversationBosqueAccesoATemplo;
                break;
            default:
                currentConversation = conversationBosqueGuarida;
                break;
        }

        DialogComponent.conversation = currentConversation;
    }

    private void HandleDialogStarted()
    {
        if (animator == null) return;

        if (!hasGreetedPlayer)
        {
            // Primera vez: Le decimos que no ha saludado y marcamos que ya lo hizo
            animator.SetBool(hasGreetedHash, false);
            hasGreetedPlayer = true;
        }
        else
        {
            // Si ya habló antes, va directo al Talk
            animator.SetBool(hasGreetedHash, true);
        }

        animator.SetBool(isTalkingHash, true);
    }

    private void HandleDialogFinished()
    {
        OnHabladoConNovia?.Invoke(currentConversation);
        UpdateConversation();

        if (animator != null) animator.SetBool(isTalkingHash, false);
    }
}*/
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(NpcDialog))]
public class Novia : MonoBehaviour
{
    [SerializeField] private ConversationTemplate conversationBosqueGuarida;
    [SerializeField] private ConversationTemplate conversationMisionPihuchen;
    [SerializeField] private ConversationTemplate conversationBosqueAccesoATemplo;

    [Header("Animator")]
    [SerializeField] private Animator animator;
    private int isTalkingHash;
    private int hasGreetedHash;

    [Header("Ruta de Movimiento")]
    [SerializeField] private List<Transform> waypoints = new List<Transform>();
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float waitTimeAtPoint = 0f;

    private Coroutine moveCoroutine;

    private NpcDialog npcDialog;
    private ConversationTemplate currentConversation;

    private bool hasGreetedPlayer = false;

    public static event Action<ConversationTemplate> OnHabladoConNovia;

    private NpcDialog DialogComponent
    {
        get
        {
            if (npcDialog == null)
                npcDialog = GetComponent<NpcDialog>();
            return npcDialog;
        }
    }

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        isTalkingHash = Animator.StringToHash("IsTalking");
        hasGreetedHash = Animator.StringToHash("HasGreeted");
    }

    private void OnEnable()
    {
        DialogComponent.OnDialogFinished += HandleDialogFinished;
        DialogComponent.OnDialogStarted += HandleDialogStarted;
        UpdateConversation();

        StartRoute();
    }

    private void OnDisable()
    {
        if (npcDialog != null)
        {
            npcDialog.OnDialogFinished -= HandleDialogFinished;
            npcDialog.OnDialogStarted -= HandleDialogStarted;
        }

        StopRoute();
    }

    public void StartRoute()
    {
        if (waypoints == null || waypoints.Count == 0) return;

        StopRoute();
        moveCoroutine = StartCoroutine(FollowRouteRoutine());
    }

    public void StopRoute()
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }
    }

    private IEnumerator FollowRouteRoutine()
    {
        int currentIndex = 0;

        while (true)
        {
            Transform target = waypoints[currentIndex];

            if (target != null)
            {
                while ((transform.position - target.position).sqrMagnitude > 0.001f)
                {
                    // Rotar suavemente hacia la dirección de avance (solo en el plano horizontal)
                    Vector3 flatDirection = target.position - transform.position;
                    flatDirection.y = 0f;

                    if (flatDirection.sqrMagnitude > 0.001f)
                    {
                        Quaternion targetRotation = Quaternion.LookRotation(flatDirection);
                        transform.rotation = Quaternion.Slerp(
                            transform.rotation,
                            targetRotation,
                            rotationSpeed * Time.deltaTime
                        );
                    }

                    // Mover hacia el waypoint
                    transform.position = Vector3.MoveTowards(
                        transform.position,
                        target.position,
                        moveSpeed * Time.deltaTime
                    );

                    yield return null;
                }

                transform.position = target.position;

                if (waitTimeAtPoint > 0f)
                {
                    yield return new WaitForSeconds(waitTimeAtPoint);
                }
            }

            // Avanza al siguiente punto; al llegar al último vuelve a 0
            currentIndex = (currentIndex + 1) % waypoints.Count;
            yield return null;
        }
    }

    public void UpdateConversation()
    {
        if (GameManager.Instance == null) return;

        switch (GameManager.Instance.MisionesState)
        {
            case Misiones.guadridaCuatreros:
                currentConversation = conversationBosqueGuarida;
                break;
            case Misiones.BusquedaPihuchen:
                currentConversation = conversationMisionPihuchen;
                break;
            case Misiones.MisionPihuchen:
                currentConversation = conversationBosqueAccesoATemplo;
                break;
            default:
                currentConversation = conversationBosqueGuarida;
                break;
        }

        DialogComponent.conversation = currentConversation;
    }

    private void HandleDialogStarted()
    {
        if (animator == null) return;

        if (!hasGreetedPlayer)
        {
            // Primera vez: Le decimos que no ha saludado y marcamos que ya lo hizo
            animator.SetBool(hasGreetedHash, false);
            hasGreetedPlayer = true;
        }
        else
        {
            // Si ya habló antes, va directo al Talk
            animator.SetBool(hasGreetedHash, true);
        }

        animator.SetBool(isTalkingHash, true);
    }

    private void HandleDialogFinished()
    {
        OnHabladoConNovia?.Invoke(currentConversation);
        UpdateConversation();

        if (animator != null) animator.SetBool(isTalkingHash, false);
    }
}