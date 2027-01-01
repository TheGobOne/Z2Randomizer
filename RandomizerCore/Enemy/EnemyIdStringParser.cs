using System;
using Z2Randomizer.RandomizerCore.Sidescroll.Palace;

namespace Z2Randomizer.RandomizerCore.Enemy;

/// <summary>Resolves string palace enemy names to IDs.</summary>
public static class EnemyIdStringParser
{
    /// <summary>Looks up a named enemy's ID in the destination palace group.</summary>
    public static byte? FromString(PalaceGrouping group, string? name, bool useFallback = true)
    {
        switch (group)
        {
            case PalaceGrouping.Palace125:
                if (useFallback)
                {
                    if (string.Equals(name, nameof(EnemiesPalace346.BLUE_DRAGON_HEAD_GENERATOR), StringComparison.OrdinalIgnoreCase))
                        return (byte)EnemiesPalace125.BLUE_DRAGON_HEAD_GENERATOR_P125;

                    return (byte?)FromString<EnemiesPalace125>(name) ?? PalaceSharedId(name);
                }

                return (byte?)FromString<EnemiesPalace125>(name);
            case PalaceGrouping.Palace346:
                return (byte?)FromString<EnemiesPalace346>(name) ?? (useFallback ? PalaceSharedId(name) : null);
            case PalaceGrouping.PalaceGp:
                return (byte?)FromString<EnemiesGreatPalace>(name) ?? (useFallback ? PalaceSharedId(name) : null);
            default:
                throw new ArgumentOutOfRangeException(nameof(group));
        }
    }

    /// <summary>Looks up a named enemy's ID in the specified enemy group.</summary>
    public static byte? FromString(EnemyGroup enemyGroup, string? name) => enemyGroup switch
    {
        // Use the combined name set while reading rooms; placement resolves destination-specific IDs.
        EnemyGroup.PalaceRegular => FromString(PalaceGrouping.Palace125, name, useFallback: false) ?? FromString(PalaceGrouping.Palace346, name),
        EnemyGroup.Palace125 => FromString(PalaceGrouping.Palace125, name),
        EnemyGroup.Palace346 => FromString(PalaceGrouping.Palace346, name),
        EnemyGroup.PalaceGp => FromString(PalaceGrouping.PalaceGp, name),
        _ => throw new ArgumentOutOfRangeException(nameof(enemyGroup)),
    };

    // P346 and Great Palace give the shared jar ID longer, palace-specific names.
    private static byte? PalaceSharedId(string? name)
    {
        if (string.Equals(name, nameof(EnemiesPalaceShared.STRIKE_FOR_RED_JAR), StringComparison.OrdinalIgnoreCase))
        {
            return EnemiesPalaceShared.STRIKE_FOR_RED_JAR;
        }
        else
        {
            return null;
        }
    }

    private static T? FromString<T>(string? name) where T : struct, Enum
    {
        // Require a single name. Enum.TryParse also accepts numbers and comma-separated names.
        return Enum.TryParse<T>(name, ignoreCase: true, out var enemy) &&
            string.Equals(name, Enum.GetName(enemy), StringComparison.OrdinalIgnoreCase) ? enemy : null;
    }

    public static bool IsStrikeForJar(string? name) => name != null && (
        string.Equals(name, nameof(EnemiesPalace125.STRIKE_FOR_RED_JAR), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, nameof(EnemiesPalace346.STRIKE_FOR_RED_JAR_OR_IRON_KNUCKLE), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, nameof(EnemiesGreatPalace.STRIKE_FOR_RED_JAR_OR_FOKKA), StringComparison.OrdinalIgnoreCase));
}
