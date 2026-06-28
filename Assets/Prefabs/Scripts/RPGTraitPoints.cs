using System;
using System.Collections.Generic;
using UnityEngine;

public enum RPGTraitType
{
    Charm,
    Grit,
    Wit
}

public class RPGTraitPoints : MonoBehaviour
{
    static RPGTraitPoints instance;

    readonly Dictionary<RPGTraitType, int> segmentPoints = new();

    public static RPGTraitPoints Instance
    {
        get
        {
            if (instance == null)
                CreateInstance();

            return instance;
        }
    }

    public static IReadOnlyList<RPGTraitType> AllTraits { get; } = (RPGTraitType[])Enum.GetValues(typeof(RPGTraitType));

    static void CreateInstance()
    {
        var pointsObject = new GameObject(nameof(RPGTraitPoints));
        instance = pointsObject.AddComponent<RPGTraitPoints>();
        DontDestroyOnLoad(pointsObject);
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
        ResetSegmentPoints();
    }

    public int GetPoints(RPGTraitType traitType)
    {
        EnsureTraitExists(traitType);
        return segmentPoints[traitType];
    }

    public void SetPoints(RPGTraitType traitType, int points)
    {
        EnsureTraitExists(traitType);
        segmentPoints[traitType] = Mathf.Max(0, points);
    }

    public void ResetSegmentPoints()
    {
        segmentPoints.Clear();

        foreach (RPGTraitType traitType in AllTraits)
            segmentPoints[traitType] = 0;
    }

    void EnsureTraitExists(RPGTraitType traitType)
    {
        if (!segmentPoints.ContainsKey(traitType))
            segmentPoints[traitType] = 0;
    }
}
