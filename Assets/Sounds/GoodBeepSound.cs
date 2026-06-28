using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GoodBeepSound : MonoBehaviour
{
    static GoodBeepSound instance;

    [SerializeField] AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] float volume = 1f;

    public static GoodBeepSound Instance => instance;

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

    void EnsureAudioSource()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }
}
