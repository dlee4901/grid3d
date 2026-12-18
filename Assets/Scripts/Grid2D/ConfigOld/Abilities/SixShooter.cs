using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig SixShooter = new()
    {
        Id = "Six Shooter",
        DisplayName = "Six Shooter",
        Description = "Starts with 6 shots. Loses 1 shot whenever this unit deals damage; the last shot deals +6 damage. Cannot use attack abilities at 0; moving at 0 reloads to 6.",
        Counter = 6,
        Reactions = new List<Reaction>
        {
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.DamageDealt,
                    When = Var.Count > 0 & Var.Count <= 1
                },
                Effects = new List<AbilityEffect>
                {
                    new ModifyDamageEffect
                    {
                        Amount = 6
                    }
                }
            },
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.DamageDealt,
                    When = Var.Count > 0
                },
                Effects = new List<AbilityEffect>
                {
                    new AbilityCounterEffect
                    {
                        Relation = Occupant.Self,
                        Ability = "Six Shooter",
                        Amount = -1
                    }
                }
            },
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.Moved,
                    When = Var.Count <= 0
                },
                Effects = new List<AbilityEffect>
                {
                    new AbilityCounterEffect
                    {
                        Relation = Occupant.Self,
                        Ability = "Six Shooter",
                        Amount = 6,
                        Max = 6
                    }
                }
            }
        }
    };
}
