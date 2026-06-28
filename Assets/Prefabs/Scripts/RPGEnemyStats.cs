using UnityEngine;

public class RPGEnemyStats : MonoBehaviour
{
    [SerializeField] int charm;
    [SerializeField] int smarts;
    [SerializeField] int goof;
    [SerializeField] bool randomizeOnAwake = true;

    public int Charm => charm;
    public int Smarts => smarts;
    public int Goof => goof;

    void Awake()
    {
        if (randomizeOnAwake)
            Randomize();
    }

    public void Randomize()
    {
        charm = Random.Range(0, 11);
        smarts = Random.Range(0, 11);
        goof = Random.Range(0, 11);
    }

    public static RPGEnemyStats GetActive()
    {
        return FindFirstObjectByType<RPGEnemyStats>();
    }
}
