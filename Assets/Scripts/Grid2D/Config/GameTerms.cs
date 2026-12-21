using System;
using System.Collections.Generic;

public enum GameTerm
{
    Damage,
    Health,
    Speed,
    Range,
    Push,
    Pull,
    Summon,
    Draw,
    Mana,
    Delay,
    Kill,
    Bounce,
    Tile
}

public readonly struct GameTermInfo
{
    public GameTerm Term { get; }
    public string Key { get; }
    public string FullLabel { get; }
    public string ShortLabel { get; }
    public string ColorHex { get; }
    public string Description { get; }

    public GameTermInfo(GameTerm term, string key, string fullLabel, string shortLabel, string colorHex, string description)
    {
        Term = term;
        Key = key;
        FullLabel = fullLabel;
        ShortLabel = shortLabel;
        ColorHex = colorHex;
        Description = description;
    }
}

public static class GameTerms
{
    private static readonly Dictionary<GameTerm, GameTermInfo> ByTerm = new();
    private static readonly Dictionary<string, GameTermInfo> ByKey = new(StringComparer.OrdinalIgnoreCase);

    public static readonly GameTermInfo[] All =
    {
        new(GameTerm.Damage, "damage", "Damage", "Dmg", "FF7B72", "Reduces a unit's Health. At 0 Health, the unit dies."),
        new(GameTerm.Health, "health", "Health", "HP", "7CE38B", "How much Damage a unit can take before dying."),
        new(GameTerm.Speed, "speed", "Speed", "Spd", "79C0FF", "How many tiles a unit can move with its Move ability."),
        new(GameTerm.Range, "range", "Range", "Rng", "D2A8FF", "How far an ability can reach across the grid."),
        new(GameTerm.Push, "push", "Push", "Push", "FFA657", "Forces a unit away in the hit direction until blocked."),
        new(GameTerm.Pull, "pull", "Pull", "Pull", "FFA657", "Forces a unit closer along the hit direction until blocked."),
        new(GameTerm.Summon, "summon", "Summon", "Summon", "A5D6FF", "Places a unit directly onto an open tile via an ability."),
        new(GameTerm.Draw, "draw", "Draw", "Draw", "7EE787", "Adds the top card(s) of your deck to your hand."),
        new(GameTerm.Mana, "mana", "Mana", "Mana", "6ABEFF", "Resource spent each turn to play cards from hand."),
        new(GameTerm.Delay, "delay", "Delay", "Delay", "FFA2A8", "Telegraphs the ability area and fires after the listed number of your turns."),
        new(GameTerm.Kill, "kill", "Kill", "Kill", "FF7B72", "Immediately destroys the target unit regardless of remaining Health."),
        new(GameTerm.Bounce, "bounce", "Return to Hand", "Bounce", "F2CC60", "Removes a unit from the board and returns it to its owner's hand."),
        new(GameTerm.Tile, "tile", "Tile", "Tile", "C9D1D9", "A single square on the game board.")
    };

    static GameTerms()
    {
        for (var i = 0; i < All.Length; i++)
        {
            var info = All[i];
            ByTerm[info.Term] = info;
            ByKey[info.Key] = info;
            ByKey[info.ShortLabel] = info;
            ByKey[info.FullLabel] = info;
        }
        ByKey["return"] = ByTerm[GameTerm.Bounce];
        ByKey["square"] = ByTerm[GameTerm.Tile];
    }

    public static GameTermInfo Get(GameTerm term) => ByTerm[term];

    public static bool TryParse(string key, out GameTermInfo info)
    {
        if (string.IsNullOrEmpty(key))
        {
            info = default;
            return false;
        }
        return ByKey.TryGetValue(key.Trim(), out info);
    }
}
