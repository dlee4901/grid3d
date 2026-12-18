using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig XMarksTheSpot = new()
    {
        Id = "XMarksTheSpot",
        DisplayName = "X Marks the Spot",
        Description = "On game start, mark the furthest empty square ahead. Any unit reaching it gains Ocean's Blessing (+5 Strength, +5 Defense).",
        Trigger = new Trigger
        {
            On = GameEvent.GameStart
        },
        Effects = new List<AbilityEffect>
        {
            new MarkSquareEffect
            {
                Relation = Occupant.Self
            }
        }
    };
}
