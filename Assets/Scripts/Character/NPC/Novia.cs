using System;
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
}