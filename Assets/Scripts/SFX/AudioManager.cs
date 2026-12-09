using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer Groups (Opcional)")]
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup musicGroup;

    [Header("Configuración SFX")]
    [SerializeField, Min(1)] private int voices = 12;

    private AudioSource[] sfxSources;
    private AudioSource musicSource;
    private int next;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Canal dedicado para música
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.loop = true;
        musicSource.ignoreListenerPause = true;
        musicSource.outputAudioMixerGroup = musicGroup;

        // Pool de canales para SFX simultáneos
        sfxSources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = sfxGroup;
            sfxSources[i] = s;
        }
    }

    // --- SFX (funciona igual con SfxCue) ---
    public static void Play(SfxCue cue)
    {
        if (Instance == null || cue == null) return;
        if (!cue.TryGet(out var clip, out var vol, out var pitch) || clip == null) return;

        var s = Instance.sfxSources[Instance.next];
        Instance.next = (Instance.next + 1) % Instance.sfxSources.Length;

        s.clip = clip;
        s.volume = vol;
        s.pitch = pitch;
        s.Play();
    }

    // --- MÚSICA (funciona directo con AudioClip) ---
    public static void PlayMusic(AudioClip clip, float volume = 1f)
    {
        if (Instance == null || clip == null) return;

        // Si ya está sonando la misma canción, sigue reproduciéndose
        if (Instance.musicSource.isPlaying && Instance.musicSource.clip == clip)
        {
            return;
        }

        Instance.musicSource.Stop();
        Instance.musicSource.clip = clip;
        Instance.musicSource.volume = Mathf.Clamp01(volume);
        Instance.musicSource.pitch = 1f;
        Instance.musicSource.Play();
    }

    public static void StopMusic()
    {
        if (Instance == null || Instance.musicSource == null) return;
        Instance.musicSource.Stop();
    }

    public static void StopAllSfx()
    {
        if (Instance == null || Instance.sfxSources == null) return;

        foreach (var src in Instance.sfxSources)
        {
            if (src.isPlaying) src.Stop();
        }
    }
}