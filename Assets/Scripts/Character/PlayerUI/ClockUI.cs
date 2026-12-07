using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ClockUI : MonoBehaviour
{
    [Header("Pivotes (objetos vacíos en el centro del reloj)")]
    [SerializeField] private RectTransform mainPivot;
    [SerializeField] private RectTransform smallPivot1;
    [SerializeField] private RectTransform smallPivot2;

    [Header("Grados que recorre cada manecilla en UNA fase (positivo = horario)")]
    [SerializeField] private float mainDegrees = 360f;
    [SerializeField] private float smallDegrees1 = 180f;
    [SerializeField] private float smallDegrees2 = -90f;

    [Header("Suavizado al cambiar de fase")]
    [Tooltip("Segundos que tarda la manecilla en volver a su posición inicial al cambiar de fase.")]
    [SerializeField, Min(0f)] private float resetDuration = 0.75f;

    [Header("Referencias Visuales - Iconos")]
    [SerializeField] private Image dayIconImage;
    [SerializeField] private Image nightIconImage;

    [Header("Visibilidad por Escena")]
    [SerializeField] private string[] hiddenInScenes;

    private static readonly Color Dim = new Color(1f, 1f, 1f, 0.3f);
    private bool iconHiddenInCurrentScene;

    // Estado del suavizado
    private readonly float[] shownAngles = new float[3]; // último ángulo mostrado
    private readonly float[] startAngles = new float[3]; // ángulo al momento del cambio de fase
    private bool initialized;
    private bool lastIsDay;
    private float resetTimer;
    private bool resetting;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        EvaluateIconVisibility(SceneManager.GetActiveScene().name);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EvaluateIconVisibility(scene.name);
    }

    private void EvaluateIconVisibility(string sceneName)
    {
        iconHiddenInCurrentScene = false;
        if (hiddenInScenes != null)
        {
            for (int i = 0; i < hiddenInScenes.Length; i++)
            {
                if (hiddenInScenes[i] == sceneName)
                {
                    iconHiddenInCurrentScene = true;
                    break;
                }
            }
        }

        if (dayIconImage != null) dayIconImage.gameObject.SetActive(!iconHiddenInCurrentScene);
        if (nightIconImage != null) nightIconImage.gameObject.SetActive(!iconHiddenInCurrentScene);
    }

    private void Update()
    {
        DayNightController controller = DayNightController.Instance;
        if (controller == null) return;

        float progress = controller.TimeProgress; // 0 a 1 dentro de la fase actual
        bool isDay = controller.IsDayTime;

        // Detectar cambio de fase para iniciar el rebobinado suave
        if (!initialized)
        {
            lastIsDay = isDay;
            initialized = true;
        }
        else if (isDay != lastIsDay)
        {
            lastIsDay = isDay;
            for (int i = 0; i < shownAngles.Length; i++) startAngles[i] = shownAngles[i];
            resetTimer = 0f;
            resetting = resetDuration > 0f;
        }

        // Factor de mezcla entre "donde estaba" y "donde debe estar ahora"
        float k = 1f;
        if (resetting)
        {
            resetTimer += Time.deltaTime;
            float t = Mathf.Clamp01(resetTimer / resetDuration);
            k = Mathf.SmoothStep(0f, 1f, t);
            if (t >= 1f) resetting = false;
        }

        UpdateHand(0, mainPivot, progress * mainDegrees, k);
        UpdateHand(1, smallPivot1, progress * smallDegrees1, k);
        UpdateHand(2, smallPivot2, progress * smallDegrees2, k);

        if (!iconHiddenInCurrentScene)
        {
            if (dayIconImage != null) dayIconImage.color = isDay ? Color.white : Dim;
            if (nightIconImage != null) nightIconImage.color = isDay ? Dim : Color.white;
        }
    }

    private void UpdateHand(int index, RectTransform pivot, float targetAngle, float k)
    {
        float angle = targetAngle;

        if (resetting)
        {
            // Camino más corto entre el ángulo previo y el objetivo actual.
            // Si la manecilla terminó en una vuelta completa (360°) no rebobina.
            float delta = Mathf.DeltaAngle(startAngles[index], targetAngle);
            angle = startAngles[index] + delta * k;
        }

        shownAngles[index] = angle;

        if (pivot == null) return;
        // Unity rota antihorario con Z positivo, por eso el signo negativo
        pivot.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }
}