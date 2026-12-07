using JetBrains.Annotations;
using System;
using UnityEngine;

public class NpcDialog : MonoBehaviour
{
    [SerializeField] public ConversationTemplate conversation;

    private DialogManager dialogManager;

    public event Action OnDialogFinished;

    public event Action OnDialogStarted; // nuevo evento que podemos usar para poder asignar animaciones al inicio de una conversa o mas

    public ConversationTemplate Conversation => conversation;

    private void OnEnable()
    {
        if (dialogManager == null)
            dialogManager = FindFirstObjectByType<DialogManager>(FindObjectsInactive.Include);

        if (dialogManager != null)
            dialogManager.ConversationEnded += HandleConversationEnded;
    }

    private void OnDisable()
    {
        if (dialogManager != null)
            dialogManager.ConversationEnded -= HandleConversationEnded;
    }

    public void StartDialog()
    {
        OnDialogStarted?.Invoke();
    }



    private void HandleConversationEnded()
    {
        Debug.Log($"[NpcDialog] {name} comparando: Current={(dialogManager.CurrentConversation != null ? dialogManager.CurrentConversation.name : "NULL")} vs Mia={(conversation != null ? conversation.name : "NULL")}");

        if (dialogManager.CurrentConversation == conversation)
        {
            OnDialogFinished?.Invoke();
        }
}
}