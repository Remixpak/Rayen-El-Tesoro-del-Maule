using UnityEngine;

public class DayNightController : MonoBehaviour
{
    public static DayNightController Instance { get; private set; }

    [Header("Configuraci�n de Tiempos")]
    [Tooltip("Duraci�n en minutos de la fase diurna")]
    [SerializeField] private float dayDurationMinutes = 10f;
    [Tooltip("Duraci�n en minutos de la fase nocturna")]
    [SerializeField] private float nightDurationMinutes = 10f;

    [Header("Referencias Visuales")]
    //[SerializeField] private Light directionalLight;

    [Header("Configuraci�n de Rotaci�n")]
    [Tooltip("Si est� activo, toma exactamente la rotaci�n (X, Y, Z) que tenga la luz en el Inspector al iniciar como su punto de partida.")]
    [SerializeField] private bool usarRotacionInicialDelEditor = true;
    [Tooltip("Si desactivas la opci�n de arriba, puedes escribir los �ngulos base aqu� manualmente.")]
    [SerializeField] private Vector3 rotacionPersonalizadaBase;

    [Header("Shader Día / Noche")]
    [SerializeField] private Material[] targetMaterials;
    [SerializeField][Range(0f, 0.5f)] private float transitionWindow = 0.1f;

    private static readonly int DayNightBlendID = Shader.PropertyToID("_DayNightBlend");

    // Estados internos
    private float currentTime;
    private float currentPhaseDuration;
    private bool isDayTime = true;
    private Vector3 baseRotation;

    //cositas que agregue para hacer la conexion con el CLOCKUI 
    public bool IsDayTime => isDayTime; //propiedad para que otros scripts puedan consultar si es dia o noceh
    public float TimeProgress => currentPhaseDuration > 0 ? (currentTime / currentPhaseDuration) : 0f;
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(this.gameObject);
        }
    }

    private void Start()
    {
        currentPhaseDuration = dayDurationMinutes * 60f;
        currentTime = 0f;

        /*if (directionalLight != null)
        {
            // Guardamos la rotaci�n con la que empieza el objeto en la escena (X, Y y Z)
            if (usarRotacionInicialDelEditor)
            {
                baseRotation = directionalLight.transform.eulerAngles;
            }
            else
            {
                baseRotation = rotacionPersonalizadaBase;
            }
        }*/
    }

    private void Update()
    {
        ManejarTiempo();
    }

    private void ManejarTiempo()
    {
        currentTime += Time.deltaTime;
        float progress = currentTime / currentPhaseDuration;

        //ActualizarIluminacion(progress);
        ActualizarShaderColor(progress);

        if (currentTime >= currentPhaseDuration)
        {
            CambiarFase();
        }
    }

    private void CambiarFase()
    {
        isDayTime = !isDayTime;
        currentTime = 0f;

        if (isDayTime)
        {
            currentPhaseDuration = dayDurationMinutes * 60f;
            GameManager.Instance.currentTimeOfDay = TimeofDay.Day;
            Debug.Log("Ha comenzado el D�A");
        }
        else
        {
            currentPhaseDuration = nightDurationMinutes * 60f;
            GameManager.Instance.currentTimeOfDay = TimeofDay.Night;
            Debug.Log("Ha comenzado la NOCHE");
        }
    }

    private void ActualizarIluminacion(float progress)
    {
        //if (directionalLight == null) return;

        // Calculamos cu�nto debe avanzar el eje X seg�n el progreso (0 a 180 para el d�a, 180 a 360 para la noche)
        float targetAngleX = isDayTime ? Mathf.Lerp(0f, 180f, progress) : Mathf.Lerp(180f, 360f, progress);

        // Sumamos el desplazamiento del tiempo a la rotaci�n base en X, respetando los ejes Y y Z originales
        float finalX = baseRotation.x + targetAngleX;

        //directionalLight.transform.rotation = Quaternion.Euler(new Vector3(finalX, baseRotation.y, baseRotation.z));
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    private void ActualizarShaderColor(float progress)
    {
        if (targetMaterials == null || targetMaterials.Length == 0) return;

        float window = Mathf.Clamp(transitionWindow, 0.0001f, 1f);
        progress = Mathf.Clamp01(progress);

        float blend;

        if (isDayTime)
        {
            // Día: 0 la mayor parte del tiempo; sube a 1 al final.
            float startTransition = 1f - window;
            blend = Mathf.InverseLerp(startTransition, 1f, progress);
        }
        else
        {
            // Noche: empieza en 1; baja a 0 al final.
            float startTransition = 1f - window;
            blend = 1f - Mathf.InverseLerp(startTransition, 1f, progress);
        }

        // Suaviza el cambio de transición.
        blend = Mathf.SmoothStep(0f, 1f, blend);

        foreach (Material material in targetMaterials)
        {
            if (material != null && material.HasProperty(DayNightBlendID))
                material.SetFloat(DayNightBlendID, blend);
        }
    }
}