using System.Collections.Generic;

public static class TargetingShape
{
    private const int BoardSize = 21;
    private const int Center = BoardSize / 2;

    private static GridState _board;

    private static GridState Board
    {
        get
        {
            if (_board != null) return _board;
            var definition = new GridDefinition { Id = "TargetingShape", X = BoardSize, Y = BoardSize };
            definition.Init();
            _board = new GridState(definition);
            return _board;
        }
    }

    public static bool ReachesAnywhere(Ability ability)
    {
        foreach (var effect in ability.Effects)
            if (effect is MoveEffect { Teleport: true }) return true;
        var area = ability.Targeting?.SelectableArea;
        if (area?.Traversals == null) return false;
        foreach (var traversal in area.Traversals)
            if (!traversal.Linear && traversal.MaxDistance == GridTraversal.Unlimited) return true;
        return false;
    }

    public static int DirectionMask(PositionTargeting targeting)
    {
        var area = targeting?.SelectableArea;
        if (area?.Traversals == null) return 0;
        var mask = 0;
        foreach (var traversal in area.Traversals)
        {
            if (traversal.MaxDistance == 0 || area.MaxDistance == 0) continue;
            var directions = traversal.DirectionMask();
            for (var i = 0; i < directions.Length; i++)
                if (directions[i]) mask |= 1 << i;
        }
        return mask;
    }

    public static bool TryGetArea(PositionTargeting targeting, out List<(int X, int Y)> cells, out bool fromCaster)
    {
        cells = new List<(int X, int Y)>();
        fromCaster = false;
        if (targeting?.EffectArea == null) return false;

        var center = new GridPosition(Board, (Center, Center));
        var source = new GridSource(Board, center);
        var steps = targeting.EffectArea.GetGridSteps(source);

        var seen = new HashSet<(int, int)>();
        for (var group = 0; group < steps.GroupCount; group++)
        foreach (var position in steps.GetPositions(group))
        {
            var offset = (position.Dim2.x - Center, position.Dim2.y - Center);
            if (seen.Add(offset)) cells.Add(offset);
        }
        return cells.Count > 0;
    }
}
