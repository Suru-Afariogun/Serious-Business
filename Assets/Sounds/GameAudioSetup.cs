using UnityEngine;

[DefaultExecutionOrder(-600)]
public class GameAudioSetup : MonoBehaviour
{
    [SerializeField] AudioClip musicClip;
    [SerializeField] AudioClip goodBeepClip;
    [SerializeField] AudioClip badBeepClip;
    [SerializeField] AudioClip textBoxTypingClip;
    [SerializeField] [Range(0f, 1f)] float goodBeepVolume = 1f;
    [SerializeField] [Range(0f, 1f)] float badBeepVolume = 1f;
    [SerializeField] [Range(0f, 1f)] float textBoxTypingVolume = 1f;

    void Awake()
    {
        EnsureMusic();
        EnsureGoodBeep();
        EnsureBadBeep();
        EnsureTextBoxTypingSound();
    }

    void EnsureMusic()
    {
        if (GameMusicPlayer.Instance != null)
            return;

        if (musicClip == null)
        {
            Debug.LogWarning($"{nameof(GameAudioSetup)}: Music clip is not assigned.", this);
            return;
        }

        var musicObject = new GameObject("Game Music");
        AudioSource source = musicObject.AddComponent<AudioSource>();
        source.clip = musicClip;
        source.loop = true;
        source.playOnAwake = false;
        musicObject.AddComponent<GameMusicPlayer>();
    }

    void EnsureGoodBeep()
    {
        if (GoodBeepSound.Instance != null)
            return;

        if (goodBeepClip == null)
        {
            Debug.LogWarning($"{nameof(GameAudioSetup)}: Good beep clip is not assigned.", this);
            return;
        }

        var beepObject = new GameObject("Good Beep");
        AudioSource source = beepObject.AddComponent<AudioSource>();
        source.clip = goodBeepClip;
        source.loop = false;
        source.playOnAwake = false;

        GoodBeepSound goodBeep = beepObject.AddComponent<GoodBeepSound>();
        goodBeep.Configure(goodBeepVolume);
    }

    void EnsureBadBeep()
    {
        if (BadBeepSound.Instance != null)
            return;

        if (badBeepClip == null)
        {
            Debug.LogWarning($"{nameof(GameAudioSetup)}: Bad beep clip is not assigned.", this);
            return;
        }

        var beepObject = new GameObject("Bad Beep");
        AudioSource source = beepObject.AddComponent<AudioSource>();
        source.clip = badBeepClip;
        source.loop = false;
        source.playOnAwake = false;

        BadBeepSound badBeep = beepObject.AddComponent<BadBeepSound>();
        badBeep.Configure(badBeepVolume);
    }

    void EnsureTextBoxTypingSound()
    {
        if (TextBoxTypingSound.Instance != null)
            return;

        if (textBoxTypingClip == null)
        {
            Debug.LogWarning($"{nameof(GameAudioSetup)}: Text box typing clip is not assigned.", this);
            return;
        }

        var typingObject = new GameObject("Text Box Typing Sound");
        AudioSource source = typingObject.AddComponent<AudioSource>();
        source.clip = textBoxTypingClip;
        source.loop = true;
        source.playOnAwake = false;

        TextBoxTypingSound typingSound = typingObject.AddComponent<TextBoxTypingSound>();
        typingSound.Configure(textBoxTypingVolume);
    }
}
