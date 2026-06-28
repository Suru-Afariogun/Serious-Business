using System;
using UnityEngine;

public enum RPGItemPreferenceTier
{
    None,
    Like,
    ReallyLike
}

public static class RPGEnemyItemPreferences
{
    public static bool IsDollarBill(Inventory.ItemType itemType)
    {
        return itemType == Inventory.ItemType.OneDollarBill ||
               itemType == Inventory.ItemType.FiveDollarBill ||
               itemType == Inventory.ItemType.TenDollarBill;
    }

    public static bool CanDistractWith(Inventory.ItemType itemType)
    {
        return itemType != Inventory.ItemType.XSign;
    }

    public static float GetDollarSellSeconds(Inventory.ItemType itemType)
    {
        return itemType switch
        {
            Inventory.ItemType.OneDollarBill => 1f,
            Inventory.ItemType.FiveDollarBill => 5f,
            Inventory.ItemType.TenDollarBill => 10f,
            _ => 0f
        };
    }

    public static RPGItemPreferenceTier GetPreferenceTier(string enemyTypeId, Inventory.ItemType itemType)
    {
        if (IsDollarBill(itemType))
            return RPGItemPreferenceTier.Like;

        EnemyType enemyType = ResolveEnemyType(enemyTypeId);

        return enemyType switch
        {
            EnemyType.ConeKid => itemType switch
            {
                Inventory.ItemType.Scouter => RPGItemPreferenceTier.ReallyLike,
                Inventory.ItemType.Candy => RPGItemPreferenceTier.Like,
                _ => RPGItemPreferenceTier.None
            },
            EnemyType.AppleGal => itemType switch
            {
                Inventory.ItemType.Emerald => RPGItemPreferenceTier.ReallyLike,
                Inventory.ItemType.BananaPhone => RPGItemPreferenceTier.Like,
                _ => RPGItemPreferenceTier.None
            },
            EnemyType.PlaceHolderDude => itemType switch
            {
                Inventory.ItemType.Bomb => RPGItemPreferenceTier.ReallyLike,
                Inventory.ItemType.XSign => RPGItemPreferenceTier.Like,
                _ => RPGItemPreferenceTier.None
            },
            _ => RPGItemPreferenceTier.None
        };
    }

    public static bool WillAcceptSale(string enemyTypeId, Inventory.ItemType itemType)
    {
        if (IsDollarBill(itemType))
            return true;

        return GetPreferenceTier(enemyTypeId, itemType) != RPGItemPreferenceTier.None;
    }

    public static float GetSellTimeBonus(string enemyTypeId, Inventory.ItemType itemType)
    {
        if (IsDollarBill(itemType))
            return GetDollarSellSeconds(itemType);

        return GetPreferenceTier(enemyTypeId, itemType) switch
        {
            RPGItemPreferenceTier.ReallyLike => 10f,
            RPGItemPreferenceTier.Like => 5f,
            _ => 0f
        };
    }

    static EnemyType ResolveEnemyType(string enemyTypeId)
    {
        if (string.IsNullOrWhiteSpace(enemyTypeId))
            return EnemyType.PlaceHolderDude;

        if (enemyTypeId.Equals("Cone Kid", StringComparison.OrdinalIgnoreCase))
            return EnemyType.ConeKid;

        if (enemyTypeId.Equals("Apple Gal", StringComparison.OrdinalIgnoreCase))
            return EnemyType.AppleGal;

        if (enemyTypeId.Equals("Place Holder Dude", StringComparison.OrdinalIgnoreCase))
            return EnemyType.PlaceHolderDude;

        return EnemyType.PlaceHolderDude;
    }
}
