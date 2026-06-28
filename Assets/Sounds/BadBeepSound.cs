using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BadBeepSound : MonoBehaviour
{
    static BadBeepSound instance;

    [SerializeField] AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] float volume = 1f;

    public static BadBeepSound Instance => instance;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureAudioSource();
        audioSource.loop = false;
        audioSource.playOnAwake = false;
    }

    public static void Play()
    {
        if (instance == null)
            return;

        instance.PlayInternal();
    }

    public static void BeginLoop()
    {
        if (instance == null)
            return;

        instance.BeginLoopInternal();
    }

    public static void EndLoop()
    {
        if (instance == null)
            return;

        instance.EndLoopInternal();
    }

    public void Configure(float configuredVolume)
    {
        volume = Mathf.Clamp01(configuredVolume);
    }

    void PlayInternal()
    {
        EnsureAudioSource();

        if (audioSource == null || audioSource.clip == null)
            return;

        audioSource.PlayOneShot(audioSource.clip, volume);
    }

    void BeginLoopInternal()
    {
        EnsureAudioSource();

        if (audioSource == null || audioSource.clip == null)
            return;

        audioSource.loop = true;
        audioSource.volume = volume;

        if (!audioSource.isPlaying)
            audioSource.Play();
    }

    void EndLoopInternal()
    {
        EnsureAudioSource();

        if (audioSource == null)
            return;

        audioSource.Stop();
        audioSource.loop = false;
    }

    void EnsureAudioSource()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }
}
