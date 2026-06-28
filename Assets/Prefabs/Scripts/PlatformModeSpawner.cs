using UnityEngine;
using UnityEngine.SceneManagement;

public class PlatformModeSpawner : MonoBehaviour
{
    [SerializeField] GameObject playerPrefab;
    [SerializeField] Transform spawnPoint;
    [SerializeField] string platformerSceneName = "platforming mode";

    GameObject spawnedPlayer;

    public GameObject SpawnedPlayer => spawnedPlayer;

    void Start()
    {
        if (!IsPlatformerScene())
            return;

        SpawnPlayer();
    }

    public void SpawnPlayer()
    {
        if (playerPrefab == null)
        {
            Debug.LogWarning($"{nameof(PlatformModeSpawner)}: Player prefab is not assigned.");
            return;
        }

        DestroyExistingPlayer();

        Transform point = spawnPoint != null ? spawnPoint : transform;
        Vector3 position = point.position;
        Quaternion rotation = point.rotation;

        if (PlatformerSession.Instance.TryConsumePlayerRestore(out Vector3 restoredPosition, out Quaternion restoredRotation))
        {
            position = restoredPosition;
            rotation = restoredRotation;
        }

        spawnedPlayer = Instantiate(playerPrefab, position, rotation);
        spawnedPlayer.tag = "Player";
        Enemy.NotifyPlayerSpawned();
    }

    static void DestroyExistingPlayer()
    {
        GameObject existingPlayer = GameObject.FindGameObjectWithTag("Player");
        if (existingPlayer != null)
            Destroy(existingPlayer);
    }

    bool IsPlatformerScene()
    {
        return string.Equals(
            SceneManager.GetActiveScene().name,
            platformerSceneName,
            System.StringComparison.OrdinalIgnoreCase);
    }
}
