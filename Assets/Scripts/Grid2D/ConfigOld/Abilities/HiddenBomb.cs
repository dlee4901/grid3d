using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig HiddenBomb = new()
    {
        Id = "HiddenBomb",
        DisplayName = "Hidden Bomb",
        Description = "On death, drop a Bomb on this square.",
        Trigger = new Trigger
        {
            On = GameEvent.Died
        },
        Area = new GridSelection
        {
            Traversals = new List<GridTraversal>
            {
                new GridTraversal
                {
                    Direction = GridDirection.Orthogonal,
                    MaxDistance = 0
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect
            {
                Unit = "Bomb"
            }
        }
    };
}
