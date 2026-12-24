using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Sniper = new()
    {
        Id = "Sniper",
        DisplayName = "Sniper",
        Cost = 3,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2",
            "SniperTurnStart"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig SniperTurnStart = new()
    {
        Id = "SniperTurnStart",
        DisplayName = "Snipe",
        Delay = 1,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, GridTraversal.Unlimited),
            MaxHits = 1
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            }
        }
    };
}
