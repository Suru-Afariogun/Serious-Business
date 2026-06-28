using System.Collections.Generic;
using UnityEngine;

public static class RPGEnemyDialogue
{
    public const string OpeningMessage = "Who is this?!";
    public const string OutOfItemsMessage = "You're out of items, good luck";

    public static string GetIntroMessage(string enemyTypeId)
    {
        if (string.IsNullOrWhiteSpace(enemyTypeId))
            return "Something is staring at you.";

        if (enemyTypeId.Equals("Cone Kid", System.StringComparison.OrdinalIgnoreCase))
            return "The master of the cone looks deep into your soul (he wonders if you like oranges)";

        if (enemyTypeId.Equals("Apple Gal", System.StringComparison.OrdinalIgnoreCase))
            return "The apple fanatic looks at you with a sour face, (it seems that her phone is troubling her)";

        if (enemyTypeId.Equals("Place Holder Dude", System.StringComparison.OrdinalIgnoreCase))
            return "The thing looks at you, it is ...amused...?";

        return "Something is staring at you.";
    }

    public static IReadOnlyList<string> GetRejectedSaleLines(string enemyName, string itemName)
    {
        return new[]
        {
            $"{enemyName} doesn't want the {itemName}.",
            "They slide it right back to you."
        };
    }

    public const string AppleGalSecondRejectMessage =
        "Apple Gal does not think your brain is very ripe...";

    public const string ConeKidSecondRejectMessage =
        "Cone kid feels for you, he knows how it feels to be absent in the head...(what is he trying to say?)";

    public static IReadOnlyList<string> GetPlaceHolderSecondRejectLines()
    {
        return new[]
        {
            "It looks into your soul...",
            "It decided to stop as there was nothing to see",
            "The thing is no longer interested in your items",
            "The thing scurries away"
        };
    }

    public static IReadOnlyList<string> GetIgnoreLines(string enemyName)
    {
        return new[]
        {
            $"You ignored {enemyName}.",
            "Rude move."
        };
    }

    public static string GetClockBonusMessage(float seconds)
    {
        if (seconds <= 0f)
            return string.Empty;

        int whole = Mathf.Max(1, Mathf.RoundToInt(seconds));
        return whole == 1
            ? "+1 second added to the clock!"
            : $"+{whole} seconds added to the clock!";
    }

    public static string GetClockPenaltyMessage(float seconds)
    {
        if (seconds <= 0f)
            return string.Empty;

        int whole = Mathf.Max(1, Mathf.CeilToInt(seconds));
        return whole == 1
            ? "1 second lost on the clock!"
            : $"{whole} seconds lost on the clock!";
    }

    public static IReadOnlyList<string> GetDistractLines(string enemyName, Inventory.ItemType itemType)
    {
        if (RPGEnemyItemPreferences.IsDollarBill(itemType))
        {
            return new[]
            {
                $"You pretended to throw money at {enemyName}.",
                "You managed to escape."
            };
        }

        return itemType switch
        {
            Inventory.ItemType.Scouter => new[]
            {
                "Scanning Power levels...",
                "...100",
                "...450",
                "...67...6700",
                "...8999... wait",
                "YOUR POWER LEVEL IS... under 9000",
                "You walk away in shame"
            },
            Inventory.ItemType.Emerald => new[]
            {
                "You pointed the emerald at the sun.",
                "Its beauty shined brightly.",
                "...maybe too bright.",
                $"{enemyName} has been blinded!",
                "You escaped."
            },
            Inventory.ItemType.Candy => new[]
            {
                $"You waved the candy in front of {enemyName}.",
                $"{enemyName} has been hypnotized!",
                "You escaped!"
            },
            Inventory.ItemType.Bomb => new[]
            {
                "You us- WAIT ARE YOU CRAZY?!",
                BombDistractBoomLine,
                "....",
                ".....",
                "...you...escaped."
            },
            Inventory.ItemType.BananaPhone => new[]
            {
                "You used the phone.",
                "...ring...ring...ring",
                "You called....who did you call?",
                $"{enemyName} looks around to see who you called...",
                "You escaped!"
            },
            _ => new[]
            {
                $"You tried to distract {enemyName}.",
                "You managed to escape."
            }
        };
    }

    public const string BombDistractBoomLine = "BOOOOOOOOOOM!!!!!!";

    public static bool IsBombDistractBoomLine(string line)
    {
        return !string.IsNullOrEmpty(line) &&
               line.Equals(BombDistractBoomLine, System.StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<string> GetExhaustedDistractLines(Inventory.ItemType itemType)
    {
        if (RPGEnemyItemPreferences.IsDollarBill(itemType))
        {
            return new[]
            {
                "You flutter bills like a magician with no new tricks.",
                "The money lands with a sad little slap.",
                "Even Monopoly players would call that overplayed.",
                "That distraction bounced. Try something else."
            };
        }

        return itemType switch
        {
            Inventory.ItemType.Scouter => new[]
            {
                "Scanning Power levels...",
                "...ERROR",
                "...REPEAT SCAN DENIED",
                "The Scouter beeps: PLEASE, THAT JOKE IS DEAD.",
                "You walk away in shame before anyone asks again."
            },
            Inventory.ItemType.Emerald => new[]
            {
                "You lift the Emerald toward the light...",
                "No beam. No blinding flash.",
                "Even the shiny rock is embarrassed for you.",
                "That sparkle routine is spent."
            },
            Inventory.ItemType.Candy => new[]
            {
                "You waggle the Candy in slow circles...",
                "No hypnotic twinkle. No awe.",
                "Sugar cannot save a repeated bit.",
                "Pick a fresher sweet move."
            },
            Inventory.ItemType.Bomb => new[]
            {
                "You reach for the Bomb again...",
                "Your survival instinct slaps your hand away.",
                "Even chaos needs a cooldown.",
                "That boom bit is retired."
            },
            Inventory.ItemType.BananaPhone => new[]
            {
                "...ring...",
                "...ring...",
                "Dead line. Dead gag.",
                "The Banana Phone will not dial that trick again."
            },
            _ => GetExhaustedDistractLinesGeneric()
        };
    }

    public static IReadOnlyList<string> GetExhaustedDistractLinesGeneric()
    {
        return new[]
        {
            "You try to pull the same distraction one more time.",
            "Your imagination sends back an out-of-office reply.",
            "That bit is retired. Give it a funeral and move on.",
            "Pick a new plan before the universe sighs at you."
        };
    }

    public static IReadOnlyList<string> GetDistractDepletedLines(Inventory.ItemType itemType)
    {
        if (RPGEnemyItemPreferences.IsDollarBill(itemType))
        {
            return new[]
            {
                "The bills fold themselves shut.",
                "You officially ran out of fake generosity.",
                "That money-throwing gag won't work again this run."
            };
        }

        return itemType switch
        {
            Inventory.ItemType.Scouter => new[]
            {
                "The Scouter screen cracks from overuse.",
                "ERROR: POWER LEVEL STILL UNDER 9000.",
                "No more scans until you start over."
            },
            Inventory.ItemType.Emerald => new[]
            {
                "The Emerald dims to a polite little pebble.",
                "You blinded that trick for the last time.",
                "No more solar-flare distractions this run."
            },
            Inventory.ItemType.Candy => new[]
            {
                "The wrapper crinkles one last defeated time.",
                "That hypnosis routine has gone stale.",
                "No more candy distractions until a fresh start."
            },
            Inventory.ItemType.Bomb => new[]
            {
                "The fuse smells like regret.",
                "You used up every boom this run had budgeted.",
                "Chaos quota met. Bomb gag retired."
            },
            Inventory.ItemType.BananaPhone => new[]
            {
                "The line goes dead with a soft banana sigh.",
                "Whoever you called won't pick up that gag again.",
                "That phone bit is off the contact list."
            },
            _ => GetDistractDepletedLinesGeneric()
        };
    }

    public static IReadOnlyList<string> GetDistractDepletedLinesGeneric()
    {
        return new[]
        {
            "That distraction has no juice left.",
            "You squeezed every drop of chaos out of it.",
            "That trick is off the menu until you start over."
        };
    }
}
