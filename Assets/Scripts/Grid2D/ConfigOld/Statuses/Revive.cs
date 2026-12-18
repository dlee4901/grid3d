using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Revive = new()
    {
        Id = "Revive",
        DisplayName = "Revive",
        Description = "When this unit dies, a new copy of it is summoned where it died with health equal to the counter (or full health at 0).",
        Counter = StatusCounter.Value,
        Polarity = StatusPolarity.Buff,
        Trigger = new Trigger { On = GameEvent.Died },
        Area = new GridSelection
        {
            Traversals = new List<GridTraversal>
            {
                new GridTraversal { Direction = GridDirection.Orthogonal, MaxDistance = 0 }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect
            {
                Health = Var.Count
            }
        }
    };
}
