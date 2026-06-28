using UnityEngine;
using UnityEngine.SceneManagement;

public class RPGEnemySpawner : MonoBehaviour
{
    [SerializeField] Transform spawnPoint;

    GameObject spawnedEnemy;

    void Start()
    {
        SpawnEncounterEnemy();
    }

    void OnDestroy()
    {
        DestroySpawnedEnemy();
    }

    public void SpawnEncounterEnemy()
    {
        DestroySpawnedEnemy();

        PlatformerSession.EncounterContext encounter = PlatformerSession.Instance.CurrentEncounter;
        if (encounter == null || encounter.RpgEnemyPrefab == null)
        {
            Debug.LogWarning($"{nameof(RPGEnemySpawner)}: No RPG enemy prefab was saved for the current encounter.");
            return;
        }

        Vector3 position = spawnPoint != null ? spawnPoint.position : transform.position;
        Quaternion rotation = spawnPoint != null ? spawnPoint.rotation : transform.rotation;

        spawnedEnemy = Instantiate(encounter.RpgEnemyPrefab, position, rotation);

        if (spawnedEnemy == null)
            return;

        Scene ownerScene = gameObject.scene;
        if (ownerScene.IsValid())
            SceneManager.MoveGameObjectToScene(spawnedEnemy, ownerScene);
    }

    void DestroySpawnedEnemy()
    {
        if (spawnedEnemy == null)
            return;

        Destroy(spawnedEnemy);
        spawnedEnemy = null;
    }
}
