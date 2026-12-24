using System;
using System.Collections.Generic;

public enum GameTerm
{
    Damage,
    Health,
    Lead,
    Attack,
    Defense,
    Speed,
    Range,
    Barrier,
    Shield,
    Silence,
    Stun,
    Root,
    Revive,
    Spread,
    Push,
    Pull,
    Summon,
    Draw,
    Mana,
    Delay,
    Kill,
    Bounce,
    Tile,
    Terraform,
    Plain,
    Water,
    Chasm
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
        new(GameTerm.Damage, "damage", "Damage", "Dmg", "F0C06C", "Reduces an entity's Health. At 0 Health, the entity dies."),
        new(GameTerm.Health, "health", "Health", "HP", "F0C06C", "How much Damage an entity can take before dying."),
        new(GameTerm.Lead, "lead", "Lead", "Lead", "F0C06C", "Move entity to front of priority list."),
        new(GameTerm.Attack, "attack", "Attack", "Atk", "F0C06C", "Damage dealt by abilities."),
        new(GameTerm.Defense, "defense", "Defense", "Def", "F0C06C", "Modifies damage taken from abilities."),
        new(GameTerm.Speed, "speed", "Speed", "Spd", "F0C06C", "Move distance."),
        new(GameTerm.Range, "range", "Range", "Rng", "F0C06C", "Ability distance."),
        new(GameTerm.Barrier, "barrier", "Barrier", "Barrier", "F0C06C", "Blocks instance of damage."),
        new(GameTerm.Shield, "shield", "Shield", "Shield", "F0C06C", "Blocks instance of non-area ability damage from the front."),
        new(GameTerm.Silence, "silence", "Silence", "Silence", "F0C06C", "Cannot use abilities this turn (delays do not tick down)."),
        new(GameTerm.Stun, "stun", "Stun", "Stun", "F0C06C", "Cannot move or use abilities this turn (delays do not tick down)."),
        new(GameTerm.Root, "root", "Root", "Root", "F0C06C", "Cannot move this turn."),
        new(GameTerm.Revive, "revive", "Revive", "Revive", "F0C06C", "On death, summon a new copy of this entity."),
        new(GameTerm.Spread, "spread", "Spread", "Spread", "F0C06C", "Propagate effect to orthogonally adjacent squares that match filters."),
        new(GameTerm.Push, "push", "Push", "Push", "F0C06C", "Forces an entity away in the hit direction."),
        new(GameTerm.Pull, "pull", "Pull", "Pull", "F0C06C", "Forces an entity closer along the hit direction."),
        new(GameTerm.Summon, "summon", "Summon", "Summon", "F0C06C", "Places an entity onto an open square via an ability."),
        new(GameTerm.Draw, "draw", "Draw", "Draw", "F0C06C", "Draw cards from deck."),
        new(GameTerm.Mana, "mana", "Mana", "Mana", "F0C06C", "Resource spent each turn to play cards from hand."),
        new(GameTerm.Delay, "delay", "Delay", "Delay", "F0C06C", "Counts down at start of your turn, triggering when reaching 0."),
        new(GameTerm.Kill, "kill", "Kill", "Kill", "F0C06C", "Set entity health to 0."),
        new(GameTerm.Bounce, "bounce", "Return to Hand", "Bounce", "F0C06C", "Removes an entity from the board and returns it to its owner's hand."),
        new(GameTerm.Tile, "tile", "Tile", "Tile", "F0C06C", "A single square on the game board."),
        new(GameTerm.Terraform, "terraform", "Terraform", "Terraform", "F0C06C", "Changes a square's terrain type."),
        new(GameTerm.Plain, "plain", "Plain", "Plain", "F0C06C", "No effect."),
        new(GameTerm.Water, "water", "Water", "Water", "F0C06C", "Cannot leave Water during the same Move they enter it."),
        new(GameTerm.Chasm, "chasm", "Chasm", "Chasm", "F0C06C", "Entities moved onto this square die.")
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
        ByKey["strength"] = ByTerm[GameTerm.Attack];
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
