using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlatformerSession : MonoBehaviour
{
    public static PlatformerSession Instance
    {
        get
        {
            if (instance == null)
                CreateInstance();

            return instance;
        }
    }

    public static bool IsTransitioning { get; private set; }

    static PlatformerSession instance;

    [SerializeField] string platformerSceneName = "Platforming mode";
    [SerializeField] string rpgSceneName = "RPG mode";
    [SerializeField] float encounterFadeDuration = 0.5f;
    [SerializeField] float returnFadeDuration = 0.5f;

    readonly Dictionary<int, Enemy.EnemyState> savedEnemyStates = new();
    readonly Dictionary<int, Inventory.ItemType> satisfiedSaleItems = new();
    readonly HashSet<int> satisfiedPatrolEnemyIds = new();
    EncounterContext currentEncounter;
    Enemy lastEncounterEnemy;
    bool platformerScenePaused;
    float savedClockRemainingTime = -1f;
    float pendingClockBonus;
    bool hasSavedClockTime;
    bool hasPendingClockRestore;
    float pendingClockRestoreAbsolute;
    bool pendingPlatformerFadeIn;

    public EncounterContext CurrentEncounter => currentEncounter;

    public static void ResetAllPersistedRunState()
    {
        Inventory.Instance.ResetInventory();
        RPGTraitPoints.Instance.ResetSegmentPoints();
        PlatformerSlideBar.ResetForNewRun();
        PlatformerSceneIntro.ResetForNewRun();
        Enemy.ResetStaticStateForNewRun();
        Instance.ResetForNewRun();
        Time.timeScale = 1f;
        ScreenFade.Instance.SetClearImmediate();
    }

    public void ResetForNewRun()
    {
        StopAllCoroutines();
        savedEnemyStates.Clear();
        satisfiedSaleItems.Clear();
        satisfiedPatrolEnemyIds.Clear();
        currentEncounter = null;
        lastEncounterEnemy = null;
        platformerScenePaused = false;
        IsTransitioning = false;
        pendingPlatformerFadeIn = false;
        ClearPendingClockRestoreState();
    }

    static void CreateInstance()
    {
        var sessionObject = new GameObject(nameof(PlatformerSession));
        instance = sessionObject.AddComponent<PlatformerSession>();
        DontDestroyOnLoad(sessionObject);
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public bool TryGetSavedState(int stableEnemyId, out Enemy.EnemyState state)
    {
        return savedEnemyStates.TryGetValue(stableEnemyId, out state);
    }

    public bool TryGetSatisfyingSoldItem(int stableEnemyId, out Inventory.ItemType itemType)
    {
        return satisfiedSaleItems.TryGetValue(stableEnemyId, out itemType);
    }

    public bool ShouldUseSatisfiedPatrol(int stableEnemyId)
    {
        return stableEnemyId != 0 && satisfiedPatrolEnemyIds.Contains(stableEnemyId);
    }

    public void MarkSatisfiedPatrol(int stableEnemyId)
    {
        if (stableEnemyId == 0)
            return;

        satisfiedPatrolEnemyIds.Add(stableEnemyId);
    }

    public bool TryConsumePlayerRestore(out Vector3 position, out Quaternion rotation)
    {
        position = default;
        rotation = Quaternion.identity;
        return false;
    }

    public void BeginEncounter(Enemy enemy)
    {
        if (enemy == null || IsTransitioning || !enemy.CanInteract)
            return;

        StartCoroutine(BeginEncounterRoutine(enemy));
    }

    IEnumerator BeginEncounterRoutine(Enemy enemy)
    {
        IsTransitioning = true;

        lastEncounterEnemy = enemy;

        currentEncounter = new EncounterContext
        {
            EnemyStableId = enemy.StableId,
            EnemyInstanceId = enemy.InstanceId,
            EnemyTypeId = enemy.EnemyTypeId,
            RpgEnemyPrefab = enemy.RpgEnemyPrefab
        };

        ScreenFade fade = ScreenFade.Instance;
        yield return fade.FadeToBlackRoutine(encounterFadeDuration);

        CaptureClockTime();
        PausePlatformerScene();

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(rpgSceneName, LoadSceneMode.Additive);
        while (!loadOperation.isDone)
            yield return null;

        Scene rpgScene = SceneManager.GetSceneByName(rpgSceneName);
        if (rpgScene.IsValid())
            SceneManager.SetActiveScene(rpgScene);

        ConfigureRpgCameras();
        IsTransitioning = false;
    }

    public void CompleteEncounterSatisfied(float fadeToBlackDuration = -1f, Inventory.ItemType? soldItem = null)
    {
        MaybeMarkConeKidPatrolOnSatisfaction();
        MaybeMarkAppleGalPatrolOnSatisfaction(soldItem);
        ResolveEncounter(Enemy.EnemyState.Satisfied, fadeToBlackDuration, soldItem);
    }

    public void CompleteEncounterPlaceHolderReject(float fadeToBlackDuration = -1f)
    {
        if (currentEncounter != null && currentEncounter.EnemyStableId != 0)
        {
            MarkSatisfiedPatrol(currentEncounter.EnemyStableId);
            savedEnemyStates[currentEncounter.EnemyStableId] = Enemy.EnemyState.Satisfied;
        }

        BeginReturnToPlatformer(fadeToBlackDuration);
    }

    void MaybeMarkConeKidPatrolOnSatisfaction()
    {
        if (currentEncounter == null ||
            string.IsNullOrWhiteSpace(currentEncounter.EnemyInstanceId) ||
            !currentEncounter.EnemyTypeId.Equals("Cone Kid", System.StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (Random.value < 0.5f)
            MarkSatisfiedPatrol(currentEncounter.EnemyStableId);
    }

    void MaybeMarkAppleGalPatrolOnSatisfaction(Inventory.ItemType? soldItem)
    {
        if (currentEncounter == null ||
            !currentEncounter.EnemyTypeId.Equals("Apple Gal", System.StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (soldItem.HasValue && soldItem.Value == Inventory.ItemType.BananaPhone)
            return;

        if (Random.value < 0.8f)
            MarkSatisfiedPatrol(currentEncounter.EnemyStableId);
    }

    public void CompleteEncounterDistracted(float fadeToBlackDuration = -1f)
    {
        ResolveEncounter(Enemy.EnemyState.Distracted, fadeToBlackDuration);
    }

    void ResolveEncounter(Enemy.EnemyState resultState, float fadeToBlackDuration = -1f, Inventory.ItemType? soldItem = null)
    {
        if (currentEncounter != null && currentEncounter.EnemyStableId != 0)
        {
            savedEnemyStates[currentEncounter.EnemyStableId] = resultState;

            if (resultState == Enemy.EnemyState.Satisfied && soldItem.HasValue)
                satisfiedSaleItems[currentEncounter.EnemyStableId] = soldItem.Value;
        }

        BeginReturnToPlatformer(fadeToBlackDuration);
    }

    public void AddClockBonus(float seconds)
    {
        pendingClockBonus += seconds;
    }

    public void AddClockPenalty(float seconds)
    {
        pendingClockBonus -= Mathf.Max(0f, seconds);
    }

    public void ReturnToPlatformer()
    {
        BeginReturnToPlatformer();
    }

    public void BeginReturnToPlatformer(float fadeToBlackDuration = -1f)
    {
        StartCoroutine(ReturnToPlatformerRoutine(fadeToBlackDuration));
    }

    IEnumerator ReturnToPlatformerRoutine(float fadeToBlackDuration)
    {
        IsTransitioning = true;

        ScreenFade fade = ScreenFade.Instance;
        float toBlackDuration = fadeToBlackDuration >= 0f ? fadeToBlackDuration : returnFadeDuration;

        if (!fade.IsBlack)
            yield return fade.FadeToBlackRoutine(toBlackDuration);

        PreparePendingClockForPlatformerLoad();

        Scene rpgScene = SceneManager.GetSceneByName(rpgSceneName);
        if (rpgScene.isLoaded)
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(rpgScene);
            while (!unloadOperation.isDone)
                yield return null;
        }

        ApplyEncounterResultsToPlatformer();
        DestroyStrayRpgEnemiesInPlatformerScene();
        UnpausePlatformerScene();

        Scene platformerScene = SceneManager.GetSceneByName(platformerSceneName);
        if (platformerScene.IsValid())
            SceneManager.SetActiveScene(platformerScene);

        RefreshPlatformerCameraFollow();

        currentEncounter = null;
        pendingPlatformerFadeIn = true;
        yield return FadeInAfterPlatformerLoad();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;

        if (IsRpgScene(scene.name))
        {
            RPGTraitPoints.Instance.ResetSegmentPoints();
            IsTransitioning = false;
            return;
        }

        if (!IsPlatformerScene(scene.name))
            return;

        if (platformerScenePaused)
            return;
    }

    IEnumerator FadeInAfterPlatformerLoad()
    {
        pendingPlatformerFadeIn = false;

        ScreenFade fade = ScreenFade.Instance;
        fade.SetBlackImmediate();
        SetClockRunningInPlatformerScene(false);
        yield return null;
        yield return fade.FadeFromBlackRoutine(returnFadeDuration);

        ResumePlatformerClock();
        IsTransitioning = false;
    }

    void ResumePlatformerClock()
    {
        Scene platformerScene = SceneManager.GetSceneByName(platformerSceneName);
        if (!platformerScene.IsValid() || !platformerScene.isLoaded)
            return;

        SetClockRunningInScene(platformerScene, true);
    }

    static void SetClockRunningInPlatformerScene(bool running)
    {
        if (instance == null)
            return;

        Scene platformerScene = SceneManager.GetSceneByName(instance.platformerSceneName);
        SetClockRunningInScene(platformerScene, running);
    }

    void PausePlatformerScene()
    {
        if (platformerScenePaused)
            return;

        Scene platformerScene = SceneManager.GetSceneByName(platformerSceneName);
        if (!platformerScene.IsValid() || !platformerScene.isLoaded)
            return;

        SetClockRunningInScene(platformerScene, false);

        foreach (GameObject rootObject in platformerScene.GetRootGameObjects())
            rootObject.SetActive(false);

        platformerScenePaused = true;
    }

    void UnpausePlatformerScene()
    {
        if (!platformerScenePaused)
            return;

        Scene platformerScene = SceneManager.GetSceneByName(platformerSceneName);
        if (!platformerScene.IsValid() || !platformerScene.isLoaded)
            return;

        foreach (GameObject rootObject in platformerScene.GetRootGameObjects())
            rootObject.SetActive(true);

        platformerScenePaused = false;
        RestoreClockTime();
        StartCoroutine(RestoreClockTimeDeferred());
        StartCoroutine(RefreshPlayerPhaseThroughAfterUnpause());
    }

    IEnumerator RefreshPlayerPhaseThroughAfterUnpause()
    {
        yield return null;
        Enemy.RefreshAllPlayerPhaseThrough();
    }

    void ApplyEncounterResultsToPlatformer()
    {
        if (lastEncounterEnemy != null &&
            savedEnemyStates.TryGetValue(lastEncounterEnemy.StableId, out Enemy.EnemyState encounterState))
        {
            lastEncounterEnemy.SetState(encounterState);
        }

        Scene platformerScene = SceneManager.GetSceneByName(platformerSceneName);
        if (!platformerScene.IsValid() || !platformerScene.isLoaded)
        {
            StartCoroutine(RefreshPlayerPhaseThroughAfterUnpause());
            return;
        }

        foreach (GameObject rootObject in platformerScene.GetRootGameObjects())
        {
            Enemy[] enemies = rootObject.GetComponentsInChildren<Enemy>(true);
            foreach (Enemy enemy in enemies)
            {
                if (enemy == null || enemy == lastEncounterEnemy)
                    continue;

                if (savedEnemyStates.TryGetValue(enemy.StableId, out Enemy.EnemyState savedState))
                    enemy.SetState(savedState);
            }
        }

        StartCoroutine(RefreshPlayerPhaseThroughAfterUnpause());
    }

    static void RefreshPlatformerCameraFollow()
    {
        CameraFollow[] cameraFollows = FindObjectsByType<CameraFollow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (CameraFollow cameraFollow in cameraFollows)
        {
            if (cameraFollow != null && cameraFollow.isActiveAndEnabled)
                cameraFollow.RefreshTarget();
        }
    }

    static void DestroyStrayRpgEnemiesInPlatformerScene()
    {
        if (instance == null)
            return;

        Scene platformerScene = SceneManager.GetSceneByName(instance.platformerSceneName);
        if (!platformerScene.IsValid() || !platformerScene.isLoaded)
            return;

        foreach (GameObject rootObject in platformerScene.GetRootGameObjects())
        {
            RPGEnemy[] rpgEnemies = rootObject.GetComponentsInChildren<RPGEnemy>(true);
            foreach (RPGEnemy rpgEnemy in rpgEnemies)
            {
                if (rpgEnemy != null)
                    Destroy(rpgEnemy.gameObject);
            }
        }
    }

    static void ConfigureRpgCameras()
    {
        CameraFollow[] cameraFollows = FindObjectsByType<CameraFollow>(FindObjectsSortMode.None);
        foreach (CameraFollow cameraFollow in cameraFollows)
        {
            if (cameraFollow != null && cameraFollow.isActiveAndEnabled)
                cameraFollow.ConfigureRpgCamera();
        }
    }

    static void SetClockRunningInScene(Scene scene, bool running)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            Clock[] clocks = rootObject.GetComponentsInChildren<Clock>(true);
            foreach (Clock clock in clocks)
            {
                if (clock != null)
                    clock.SetRunning(running);
            }
        }
    }

    void CaptureClockTime()
    {
        Clock clock = FindClockInPlatformerScene();
        if (clock == null)
            return;

        savedClockRemainingTime = clock.RemainingTime;
        hasSavedClockTime = true;
    }

    Clock FindClockInPlatformerScene()
    {
        Scene platformerScene = SceneManager.GetSceneByName(platformerSceneName);
        if (!platformerScene.IsValid() || !platformerScene.isLoaded)
            return null;

        foreach (GameObject rootObject in platformerScene.GetRootGameObjects())
        {
            Clock clock = rootObject.GetComponentInChildren<Clock>(true);
            if (clock != null)
                return clock;
        }

        return null;
    }

    void PreparePendingClockForPlatformerLoad()
    {
        if (!hasSavedClockTime)
            return;

        hasPendingClockRestore = true;
        pendingClockRestoreAbsolute = ComputeClockRestoreTarget();
    }

    public bool TryRestoreClockOnLoad(Clock clock)
    {
        if (clock == null || !hasPendingClockRestore)
            return false;

        clock.SetRemainingTime(pendingClockRestoreAbsolute);
        ClearPendingClockRestoreState();
        return true;
    }

    public void ApplyPendingClockRestore(Clock clock)
    {
        if (clock == null)
            return;

        if (TryRestoreClockOnLoad(clock))
            return;

        if (pendingClockBonus > 0f)
        {
            clock.AddTime(pendingClockBonus);
            pendingClockBonus = 0f;
            return;
        }

        if (pendingClockBonus < 0f)
        {
            clock.SetRemainingTime(Mathf.Max(0f, clock.RemainingTime + pendingClockBonus));
            pendingClockBonus = 0f;
        }
    }

    void RestoreClockTime()
    {
        if (!IsPlatformerSceneLoaded())
            return;

        if (!HasPendingClockChanges())
            return;

        Clock clock = FindClockInPlatformerScene();
        if (clock == null)
        {
            QueuePendingClockRestore();
            return;
        }

        ApplyClockRestoreTo(clock);
    }

    IEnumerator RestoreClockTimeDeferred()
    {
        yield return null;

        if (!IsPlatformerSceneLoaded())
            yield break;

        if (!HasPendingClockChanges())
            yield break;

        RestoreClockTime();
    }

    bool IsPlatformerSceneLoaded()
    {
        Scene platformerScene = SceneManager.GetSceneByName(platformerSceneName);
        return platformerScene.IsValid() && platformerScene.isLoaded;
    }

    bool HasPendingClockChanges()
    {
        return hasPendingClockRestore || hasSavedClockTime || pendingClockBonus != 0f;
    }

    void QueuePendingClockRestore()
    {
        pendingClockRestoreAbsolute = ComputeClockRestoreTarget();
        hasPendingClockRestore = true;
    }

    float ComputeClockRestoreTarget()
    {
        return Mathf.Max(0f, savedClockRemainingTime + pendingClockBonus);
    }

    void ApplyClockRestoreTo(Clock clock)
    {
        if (hasSavedClockTime || hasPendingClockRestore)
        {
            float targetTime = hasPendingClockRestore
                ? pendingClockRestoreAbsolute
                : ComputeClockRestoreTarget();

            clock.SetRemainingTime(targetTime);
            clock.SetRunning(false);
            ClearPendingClockRestoreState();
            return;
        }

        if (pendingClockBonus > 0f)
            clock.AddTime(pendingClockBonus);
        else if (pendingClockBonus < 0f)
            clock.SetRemainingTime(Mathf.Max(0f, clock.RemainingTime + pendingClockBonus));

        clock.SetRunning(false);
        ClearPendingClockRestoreState();
    }

    void ClearPendingClockRestoreState()
    {
        pendingClockBonus = 0f;
        hasSavedClockTime = false;
        savedClockRemainingTime = -1f;
        hasPendingClockRestore = false;
        pendingClockRestoreAbsolute = 0f;
    }

    bool IsPlatformerScene(string sceneName)
    {
        return string.Equals(sceneName, platformerSceneName, System.StringComparison.OrdinalIgnoreCase);
    }

    bool IsRpgScene(string sceneName)
    {
        return string.Equals(sceneName, rpgSceneName, System.StringComparison.OrdinalIgnoreCase);
    }

    [System.Serializable]
    public class EncounterContext
    {
        public int EnemyStableId;
        public string EnemyInstanceId;
        public string EnemyTypeId;
        public GameObject RpgEnemyPrefab;
    }
}
