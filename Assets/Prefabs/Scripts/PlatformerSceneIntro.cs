using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class PlatformerSceneIntro : MonoBehaviour
{
    public static bool IsBlockingGameplay { get; private set; }

    [SerializeField] string platformerSceneName = "platforming mode";
    [SerializeField] float fadeDuration = 0.5f;
    [SerializeField] float groundedCheckInterval = 0.05f;
    [SerializeField] float maxGroundedWaitSeconds = 5f;

    bool introCompleted;

    public static void ResetForNewRun()
    {
        IsBlockingGameplay = false;
    }

    void Awake()
    {
        if (!IsPlatformerScene())
            return;

        ScreenFade.Instance.SetBlackImmediate();
    }

    void Start()
    {
        if (!IsPlatformerScene() || introCompleted)
            return;

        StartCoroutine(IntroRoutine());
    }

    IEnumerator IntroRoutine()
    {
        IsBlockingGameplay = true;
        PauseClock();

        float waited = 0f;
        while (!AreAllCharactersGrounded() && waited < maxGroundedWaitSeconds)
        {
            yield return new WaitForSeconds(groundedCheckInterval);
            waited += groundedCheckInterval;
        }

        ScreenFade fade = ScreenFade.Instance;
        yield return fade.FadeFromBlackRoutine(fadeDuration);

        introCompleted = true;
        IsBlockingGameplay = false;
        ResumeClock();
        PlatformerSlideBar.NotifyIntroFinished();
    }

    static bool AreAllCharactersGrounded()
    {
        PlatformerPlayerControls[] players =
            FindObjectsByType<PlatformerPlayerControls>(FindObjectsSortMode.None);

        if (players == null || players.Length == 0)
            return false;

        foreach (PlatformerPlayerControls player in players)
        {
            if (player != null && !player.IsGrounded)
                return false;
        }

        ParameterAnimatedEnemy[] enemies =
            FindObjectsByType<ParameterAnimatedEnemy>(FindObjectsSortMode.None);

        foreach (ParameterAnimatedEnemy enemy in enemies)
        {
            if (enemy == null || !enemy.isActiveAndEnabled)
                continue;

            if (!enemy.IsGroundedNow)
                return false;
        }

        return true;
    }

    static void PauseClock()
    {
        Clock clock = FindClock();
        if (clock != null)
            clock.SetRunning(false);
    }

    static void ResumeClock()
    {
        Clock clock = FindClock();
        if (clock != null)
            clock.SetRunning(true);
    }

    static Clock FindClock()
    {
        Clock[] clocks = FindObjectsByType<Clock>(FindObjectsSortMode.None);
        return clocks != null && clocks.Length > 0 ? clocks[0] : null;
    }

    bool IsPlatformerScene()
    {
        return string.Equals(
            SceneManager.GetActiveScene().name,
            platformerSceneName,
            System.StringComparison.OrdinalIgnoreCase);
    }
}
