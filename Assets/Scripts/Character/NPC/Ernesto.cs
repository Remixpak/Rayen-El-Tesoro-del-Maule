using UnityEngine;

public class Ernesto : MonoBehaviour
{
    private NpcDialog dialog;

    [Header("Conversaciones")]
    [SerializeField] private ConversationTemplate conversation1;
    [SerializeField] private ConversationTemplate conversation2;
    [SerializeField] private ConversationTemplate conversation3;

    [Header("Animator")]
    [SerializeField] private Animator animator;
    private int isTalkingHash;
    private int hasGreetedHash;

    private ConversationTemplate currentConversation;
    private bool hasGreetedPlayer = false;

    void Start()
    {
        dialog = GetComponent<NpcDialog>();

        if (animator == null) animator = GetComponent<Animator>();

        isTalkingHash = Animator.StringToHash("IsTalking");
        hasGreetedHash = Animator.StringToHash("HasGreeted");

        // Nos suscribimos a los eventos del NpcDialog
        dialog.OnDialogStarted += HandleDialogStarted;
        dialog.OnDialogFinished += HandleDialogFinished;

        UpdateConversation();
    }

    private void OnDestroy()
    {
        if (dialog != null)
        {
            dialog.OnDialogStarted -= HandleDialogStarted;
            dialog.OnDialogFinished -= HandleDialogFinished;
        }
    }

    public void UpdateConversation()
    {
        if (GameManager.Instance == null) return;

        switch (GameManager.Instance.MisionesState)
        {
            case Misiones.sinMision:
                currentConversation = conversation1;
                break;
            case Misiones.guadridaCuatreros:
                currentConversation = conversation2;
                break;
            default:
                currentConversation = conversation3;
                break;
        }

        dialog.conversation = currentConversation;
    }

    private void HandleDialogStarted()
    {
        if (animator == null) return;

        if (!hasGreetedPlayer)
        {
            animator.SetBool(hasGreetedHash, false); // Va a Greet
            hasGreetedPlayer = true;
        }
        else
        {
            animator.SetBool(hasGreetedHash, true); // Va directo a Talk
        }

        animator.SetBool(isTalkingHash, true); // Enciende Talk
    }

    private void HandleDialogFinished()
    {
        if (animator == null) return;
        animator.SetBool(isTalkingHash, false);
    }
}