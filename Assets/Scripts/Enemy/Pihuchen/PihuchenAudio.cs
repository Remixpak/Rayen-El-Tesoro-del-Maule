using UnityEngine;
using System.Collections;

public class PihuchenAudio : MonoBehaviour
{
    [Header("Voces del Dragón")]
    [SerializeField] private SfxCue death;
    [SerializeField] private SfxCue hurt;
    [SerializeField] private SfxCue laugh;
    [SerializeField] private SfxCue refly;

    [Header("Acciones")]
    [SerializeField] private SfxCue fire;
    [SerializeField] private SfxCue wind;

    [Header("Vuelo")]
    [SerializeField] private SfxCue fly;

    [Header("Risa Aleatoria")]
    [SerializeField] private float laughCheckInterval = 5f; // Cada cuántos segundos comprueba si se ríe
    [Range(0, 100)][SerializeField] private float laughChance = 30f; // Probabilidad de risa (ej. 30%)

    private AudioSource flySource;
    private Coroutine fadeCoroutine;
    private Coroutine laughRoutine;
    private bool isDead = false; // Para detener la risa si el jefe muere

    private void Awake()
    {
        // Configuramos el AudioSource para el sonido de vuelo
        flySource = gameObject.AddComponent<AudioSource>();
        flySource.loop = true;
        flySource.playOnAwake = false;
        flySource.spatialBlend = 1f; // Sonido 3D
    }

    private void Start()
    {
        //risa inicial
        PlayLaugh();
        // Iniciamos el temporizador para las risas aleatorias
        laughRoutine = StartCoroutine(RandomLaughRoutine());
    }

    private void OnDestroy()
    {
        // Si el jefe es destruido, detenemos la corrutina para que no intente reírse en el vacío
        isDead = true;
        if (laughRoutine != null) StopCoroutine(laughRoutine);
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
    }

    // --- Métodos para llamar desde Pihuchen.cs ---

    public void PlayDeath()
    {
        isDead = true;
        AudioManager.Play(death);
    }

    public void PlayHurt() => AudioManager.Play(hurt);
    public void PlayLaugh() => AudioManager.Play(laugh);
    public void PlayRefly() => AudioManager.Play(refly);
    public void PlayFire() => AudioManager.Play(fire);
    public void PlayWind() => AudioManager.Play(wind);

    public void PlayFlySound()
    {
        if (fly == null || flySource.isPlaying) return;

        // Extraemos el clip del SfxCue
        if (fly.TryGet(out AudioClip clip, out float vol, out float pitch))
        {
            flySource.clip = clip;
            flySource.volume = vol;
            flySource.pitch = pitch;
            flySource.Play();
        }
    }

    public void StopFlySound()
    {
        if (flySource != null && flySource.isPlaying)
        {
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            // Desvanecemos el sonido en 1.5 segundos (igual que el tiempo de caída)
            fadeCoroutine = StartCoroutine(FadeOutFly(1.5f));
        }
    }

    private IEnumerator FadeOutFly(float duration)
    {
        float startVolume = flySource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            flySource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }

        flySource.Stop();
        flySource.volume = startVolume; // Restauramos el volumen original
        fadeCoroutine = null;
    }

    //corrutina para risa
    private IEnumerator RandomLaughRoutine()
    {
        while (!isDead)
        {
            // Espera el tiempo establecido
            yield return new WaitForSeconds(laughCheckInterval);

            // Si el jefe murió mientras esperaba, rompemos el bucle
            if (isDead) yield break;

            // Tira el dado (Random.value va de 0.0 a 1.0)
            // Si saca un número menor a la probabilidad, se ríe.
            if (Random.Range(0f, 100f) < laughChance)
            {
                PlayLaugh();
            }
        }
    }
}