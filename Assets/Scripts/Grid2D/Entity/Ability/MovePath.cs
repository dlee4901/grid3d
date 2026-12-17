using System.Collections.Generic;

public static class MovePath
{
    public static bool CanTrace(Ability ability)
    {
        if (ability.Targeting is not PositionTargetingOld { Targets: 1 }) return false;
        foreach (var effect in ability.Effects)
        {
            if (effect is MoveEffect { Teleport: false }) return true;
        }
        return false;
    }

    public static int Budget(GridSteps selectable)
    {
        return DirectionTargeting.Budget(selectable);
    }

    public static bool CanStep(GridSource origin, Ability ability, GridSteps selectable, IReadOnlyList<GridPosition> path, GridPosition next)
    {
        return DirectionTargeting.CanStep(origin, ability.Targeting.GetSelectableSteps, selectable, path, next);
    }

    public static GridSteps NextSteps(GridSource origin, Ability ability, GridSteps selectable, IReadOnlyList<GridPosition> path)
    {
        return DirectionTargeting.MoveTrace(ability.Targeting.GetSelectableSteps, selectable, path).GetSelectableSteps(origin);
    }

    public static bool IsValid(GridSource origin, Ability ability, GridPosition target, IReadOnlyList<GridPosition> path)
    {
        if (!CanTrace(ability)) return false;
        return DirectionTargeting.IsValidPath(origin, ability.Targeting.GetSelectableSteps, target, path);
    }
}
