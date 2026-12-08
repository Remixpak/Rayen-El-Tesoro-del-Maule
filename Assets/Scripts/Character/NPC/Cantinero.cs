using UnityEngine;
using System.Collections;

public class Cantinero : MonoBehaviour
{
    private NpcDialog dialog;

    [Header("Conversaciones")]
    [SerializeField] private ConversationTemplate conversation1;
    [SerializeField] private ConversationTemplate conversation2;
    [SerializeField] private ConversationTemplate conversation3;

    [Header("Animator")]
    [SerializeField] private Animator animator;
    private int isTalkingHash;
    private int playStayIdleHash;

    [Header("Comportamiento Idle")]
    [SerializeField] private float minIdleTime = 5f; // Tiempo mínimo antes de limpiar el vaso (el aburrir es direcamtente que limpie la barra)
    [SerializeField] private float maxIdleTime = 12f; // Tiempo máximo antes de limpiar el vaso

    private ConversationTemplate currentConversation;
    private float idleTimer;
    private float nextStayIdleTime;
    private bool isTalking = false;

    void Start()
    {
        dialog = GetComponent<NpcDialog>();

        // Protección por si se olvidan de poner el NpcDialog
        if (dialog == null)
        {
            Debug.LogError($"¡El NPC {name} no tiene el componente NpcDialog asignado!", this);
            enabled = false;
            return;
        }

        if (animator == null) animator = GetComponent<Animator>();

        isTalkingHash = Animator.StringToHash("IsTalking");
        playStayIdleHash = Animator.StringToHash("PlayStayIdle");

        // Nos suscribimos a los eventos del NpcDialog
        dialog.OnDialogStarted += HandleDialogStarted;
        dialog.OnDialogFinished += HandleDialogFinished;

        UpdateConversation();

        // Inicializamos el primer temporizador aleatorio
        ResetIdleTimer();
    }

    private void OnDestroy()
    {
        if (dialog != null)
        {
            dialog.OnDialogStarted -= HandleDialogStarted;
            dialog.OnDialogFinished -= HandleDialogFinished;
        }
    }

    private void Update()
    {
        // Si está hablando o no tiene animator, no hacemos nada
        if (isTalking || animator == null) return;

        idleTimer += Time.deltaTime;

        // Si pasa el tiempo aleatorio, hace la animación de StayIdle (limpiar vaso)
        if (idleTimer >= nextStayIdleTime)
        {
            // Protección para evitar errores si el estado no existe en el Animator
            if (animator.HasState(0, Animator.StringToHash("StayIdle")))
            {
                animator.SetTrigger(playStayIdleHash);
            }
            ResetIdleTimer();
        }
    }

    private void ResetIdleTimer()
    {
        idleTimer = 0f;
        nextStayIdleTime = Random.Range(minIdleTime, maxIdleTime);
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

        isTalking = true; // Bloquea el temporizador de StayIdle
        animator.SetBool(isTalkingHash, true);
    }

    private void HandleDialogFinished()
    {
        if (animator == null) return;

        isTalking = false; // Vuelve a permitir que se aburra
        animator.SetBool(isTalkingHash, false);
        ResetIdleTimer(); // Reinicia el contador para que no empiece a limpiar justo al cerrar el diálogo
    }
}