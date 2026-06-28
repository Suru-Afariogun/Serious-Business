using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[DefaultExecutionOrder(-500)]
public class GameMusicPlayer : MonoBehaviour
{
    static GameMusicPlayer instance;

    [SerializeField] AudioSource audioSource;

    public static GameMusicPlayer Instance => instance;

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

        if (!audioSource.isPlaying && audioSource.clip != null)
            audioSource.Play();
    }

    void EnsureAudioSource()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }
}
