using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class TextBoxTypingSound : MonoBehaviour
{
    static TextBoxTypingSound instance;

    [SerializeField] AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] float volume = 1f;

    public static TextBoxTypingSound Instance => instance;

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
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = volume;
    }

    public void Configure(float configuredVolume)
    {
        volume = Mathf.Clamp01(configuredVolume);
        EnsureAudioSource();
        audioSource.volume = volume;
    }

    public static void BeginLine()
    {
        if (instance == null)
            return;

        instance.EnsureAudioSource();

        if (instance.audioSource == null || instance.audioSource.clip == null)
            return;

        if (!instance.audioSource.isPlaying)
            instance.audioSource.Play();
    }

    public static void EndLine()
    {
        if (instance == null)
            return;

        instance.EnsureAudioSource();

        if (instance.audioSource == null || !instance.audioSource.isPlaying)
            return;

        instance.audioSource.Stop();
    }

    void EnsureAudioSource()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }
}
