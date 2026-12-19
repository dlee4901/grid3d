using System;
using System.Collections.Generic;

public enum ShapeCellKind
{
    Empty,
    Caster,
    Move,
    MoveExtend,
    Target,
    Origin,
    Area,
    Wave,
    WaveExtend,
    Projectile,
    ProjectileEnd,
    Spread
}

public readonly struct ShapeCellEntry
{
    public int X { get; }
    public int Y { get; }
    public ShapeCellKind Kind { get; }
    public float Angle { get; }

    public ShapeCellEntry(int x, int y, ShapeCellKind kind, float angle = 0f)
    {
        X = x;
        Y = y;
        Kind = kind;
        Angle = angle;
    }
}

public sealed class AbilityShapePanel
{
    public string Label { get; }
    public bool ShowCaster { get; }
    public bool ShowOrigin { get; }
    public List<ShapeCellEntry> Cells { get; }

    public AbilityShapePanel(string label, bool showCaster, bool showOrigin, List<ShapeCellEntry> cells)
    {
        Label = label;
        ShowCaster = showCaster;
        ShowOrigin = showOrigin;
        Cells = cells;
    }
}

public static class TargetingShape
{
    private const int BoardSize = 21;
    private const int Center = BoardSize / 2;

    private static readonly (int X, int Y, float Angle)[] DirectionVectors =
    {
        (0, 1, 0f),
        (1, 1, -45f),
        (1, 0, -90f),
        (1, -1, -135f),
        (0, -1, 180f),
        (-1, -1, 135f),
        (-1, 0, 90f),
        (-1, 1, 45f)
    };

    private static GridState _board;

    private static GridState Board
    {
        get
        {
            if (_board != null) return _board;
            var definition = new GridDefinition
            {
                Id = "TargetingShape",
                X = BoardSize,
                Y = BoardSize
            };
            definition.Init();
            _board = new GridState(definition);
            return _board;
        }
    }

    public static bool ReachesAnywhere(Ability ability)
    {
        if (ability.Effects != null)
        {
            foreach (var effect in ability.Effects)
            {
                if (effect is MoveEffect { Teleport: true }) return false;
            }
        }
        var area = ability.Targeting?.SelectableArea;
        if (area?.Traversals == null) return false;
        foreach (var traversal in area.Traversals)
        {
            if (!traversal.Linear && traversal.MaxDistance == GridTraversal.Unlimited) return true;
        }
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
            {
                if (directions[i]) mask |= 1 << i;
            }
        }
        return mask;
    }

    public static bool TryGetArea(PositionTargeting targeting, out List<(int X, int Y)> cells, out bool fromCaster)
    {
        cells = new List<(int X, int Y)>();
        fromCaster = false;
        if (targeting?.EffectArea == null) return false;
        var sampled = SampleSelection(targeting.EffectArea, 0);
        foreach (var item in sampled) cells.Add((item.X, item.Y));
        return cells.Count > 0;
    }

    public static List<AbilityShapePanel> BuildPanels(Ability ability)
    {
        var panels = new List<AbilityShapePanel>();
        if (ability == null) return panels;

        if (ability.Targeting != null)
        {
            var movePanel = BuildMovePanel(ability.Targeting);
            if (movePanel != null) panels.Add(movePanel);
            return panels;
        }

        if (ability.Steps is { Count: >= 2 })
        {
            BuildStepPanels(ability.Steps, panels);
            if (panels.Count > 0) return panels;
        }

        if (ability.EffectTarget != null)
        {
            var effectPanel = BuildEffectTargetPanel(ability.EffectTarget);
            if (effectPanel != null) panels.Add(effectPanel);
            return panels;
        }

        if (ability.Effects != null)
        {
            foreach (var effect in ability.Effects)
            {
                if (effect is BoulderEffect boulder)
                {
                    panels.Add(BuildBoulderPanel(boulder));
                    return panels;
                }
                if (effect is TreeFallEffect treeFall)
                {
                    panels.Add(BuildTreeFallPanel(treeFall));
                    return panels;
                }
                if (effect is SpreadDamageEffect spread && spread.StartShape != null)
                {
                    panels.Add(BuildSpreadPanel(spread.StartShape));
                    return panels;
                }
            }
        }

        if (ability.Config.Auras != null)
        {
            foreach (var aura in ability.Config.Auras)
            {
                if (aura.EffectTarget is ShapeTargeting auraShape && auraShape.Shape != null)
                {
                    var cells = SampleAsKind(auraShape.Shape, 0, ShapeCellKind.Area);
                    if (cells.Count > 0)
                    {
                        panels.Add(new AbilityShapePanel("Area", true, false, cells));
                        return panels;
                    }
                }
            }
        }

        return panels;
    }

    private static AbilityShapePanel BuildMovePanel(PositionTargeting targeting)
    {
        var area = targeting.SelectableArea;
        if (area?.Traversals == null) return null;

        var unlimitedLinear = false;
        foreach (var traversal in area.Traversals)
        {
            if (traversal.Linear && traversal.MaxDistance == GridTraversal.Unlimited) unlimitedLinear = true;
        }

        if (unlimitedLinear)
        {
            var mask = DirectionMask(targeting);
            var cells = new List<ShapeCellEntry>();
            for (var i = 0; i < DirectionVectors.Length; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                var vec = DirectionVectors[i];
                cells.Add(new ShapeCellEntry(vec.X, vec.Y, ShapeCellKind.Move, vec.Angle));
                cells.Add(new ShapeCellEntry(vec.X * 2, vec.Y * 2, ShapeCellKind.MoveExtend, vec.Angle));
            }
            if (cells.Count == 0) return null;
            return new AbilityShapePanel("Move Range", true, false, cells);
        }

        var moveCells = SampleAsKind(area, 0, ShapeCellKind.Move);
        if (moveCells.Count == 0) return null;
        return new AbilityShapePanel("Move Range", true, false, moveCells);
    }

    private static void BuildStepPanels(IReadOnlyList<EffectStep> steps, List<AbilityShapePanel> panels)
    {
        var first = steps[0];
        var second = steps[1];

        if (first.Target is SeekTargeting seek && second.FromPrevious && second.Target is ShapeTargeting splash)
        {
            var rangeCells = SampleAsKind(seek.Range, 0, ShapeCellKind.Target);
            if (rangeCells.Count > 0)
            {
                panels.Add(new AbilityShapePanel("Target Range", true, false, rangeCells));
            }
            var splashCells = SampleAsKind(splash.Shape, 0, ShapeCellKind.Area);
            if (splashCells.Count > 0)
            {
                panels.Add(new AbilityShapePanel("Effect Area", false, true, splashCells));
            }
            return;
        }

        if (first.Target is ShapeTargeting anchor && second.FromPrevious && second.Target is ShapeTargeting secondary)
        {
            var combined = SampleChainedSteps(anchor.Shape, secondary.Shape);
            if (combined.Count > 0)
            {
                panels.Add(new AbilityShapePanel("Area", true, false, combined));
            }
        }
    }

    private static AbilityShapePanel BuildEffectTargetPanel(EffectTargeting target)
    {
        if (target is SeekTargeting seek)
        {
            var rangeCells = SampleAsKind(seek.Range, 0, ShapeCellKind.Target);
            if (rangeCells.Count == 0) return null;
            return new AbilityShapePanel("Target Range", true, false, rangeCells);
        }

        if (target is not ShapeTargeting shape || shape.Shape == null) return null;

        if (shape.MaxHits == 1)
        {
            return BuildProjectilePanel(shape.Shape);
        }

        if (shape.DistanceBonus != null)
        {
            return BuildScalingWavePanel(shape.Shape);
        }

        if (IsWaveShape(shape))
        {
            var waveCells = SampleWaveCells(shape.Shape, 0, ShapeCellKind.Wave);
            if (waveCells.Count == 0) return null;
            return new AbilityShapePanel("Wave", true, false, waveCells);
        }

        var areaCells = SampleAsKind(shape.Shape, 0, ShapeCellKind.Area);
        if (areaCells.Count == 0) return null;
        return new AbilityShapePanel("Area", true, false, areaCells);
    }

    private static AbilityShapePanel BuildProjectilePanel(GridSelection selection)
    {
        var center = new GridPosition(Board, (Center, Center));
        var source = new GridSource(Board, center);
        var steps = selection.GetGridSteps(source);

        var byDir = new Dictionary<GridDirection, List<(int X, int Y, int Dist)>>();
        for (var group = 0; group < steps.GroupCount; group++)
        {
            foreach (var step in steps.GetSteps(group))
            {
                var dx = step.Position.Dim2.x - Center;
                var dy = step.Position.Dim2.y - Center;
                if (dx == 0 && dy == 0) continue;
                if (!byDir.TryGetValue(step.Direction, out var list))
                {
                    list = new List<(int, int, int)>();
                    byDir[step.Direction] = list;
                }
                list.Add((dx, dy, step.Distance));
            }
        }

        var cells = new List<ShapeCellEntry>();
        var seen = new HashSet<(int, int)>();
        foreach (var pair in byDir)
        {
            var maxDist = 0;
            foreach (var item in pair.Value)
            {
                if (item.Dist > maxDist) maxDist = item.Dist;
            }
            var angle = AngleOfDirection(pair.Key);
            foreach (var item in pair.Value)
            {
                if (!seen.Add((item.X, item.Y))) continue;
                var kind = item.Dist == maxDist ? ShapeCellKind.ProjectileEnd : ShapeCellKind.Projectile;
                cells.Add(new ShapeCellEntry(item.X, item.Y, kind, angle));
            }
        }

        if (cells.Count == 0) return null;
        var label = byDir.Count > 1 ? "Projectiles" : "Projectile";
        return new AbilityShapePanel(label, true, false, cells);
    }

    private static AbilityShapePanel BuildScalingWavePanel(GridSelection selection)
    {
        var baseCells = SampleWaveCells(selection, 1, ShapeCellKind.Wave);
        var extCells = SampleWaveCells(selection, 2, ShapeCellKind.WaveExtend);
        var seen = new HashSet<(int, int)>();
        var result = new List<ShapeCellEntry>();

        foreach (var cell in baseCells)
        {
            if (seen.Add((cell.X, cell.Y))) result.Add(cell);
        }
        foreach (var cell in extCells)
        {
            if (seen.Add((cell.X, cell.Y))) result.Add(cell);
        }

        if (result.Count == 0) return null;
        return new AbilityShapePanel("Wave (X)", true, false, result);
    }

    private static AbilityShapePanel BuildBoulderPanel(BoulderEffect boulder)
    {
        var cells = new List<ShapeCellEntry>();
        var range = Math.Max(1, boulder.Range);
        for (var i = 1; i <= range; i++)
        {
            var kind = i == range ? ShapeCellKind.ProjectileEnd : ShapeCellKind.Projectile;
            cells.Add(new ShapeCellEntry(0, i, kind, 0f));
        }
        return new AbilityShapePanel("Projectile", true, false, cells);
    }

    private static AbilityShapePanel BuildTreeFallPanel(TreeFallEffect treeFall)
    {
        var cells = new List<ShapeCellEntry>();
        for (var i = 0; i < DirectionVectors.Length; i++)
        {
            var vec = DirectionVectors[i];
            var isStraight = vec.X == 0 || vec.Y == 0;
            var range = isStraight ? treeFall.StraightRange : treeFall.DiagonalRange;
            for (var dist = 1; dist <= range; dist++)
            {
                cells.Add(new ShapeCellEntry(vec.X * dist, vec.Y * dist, ShapeCellKind.Wave, vec.Angle));
            }
        }
        return new AbilityShapePanel("Wave", true, false, cells);
    }

    private static AbilityShapePanel BuildSpreadPanel(GridSelection startShape)
    {
        var startCells = SampleSelection(startShape, 0);
        var areaSet = new HashSet<(int, int)>();
        var result = new List<ShapeCellEntry>();

        foreach (var cell in startCells)
        {
            if (areaSet.Add((cell.X, cell.Y)))
            {
                result.Add(new ShapeCellEntry(cell.X, cell.Y, ShapeCellKind.Area));
            }
        }

        var spreadSet = new HashSet<(int, int)>();
        foreach (var (x, y) in areaSet)
        {
            foreach (var (dx, dy) in GridUtil.OrthogonalOffsets)
            {
                var nx = x + dx;
                var ny = y + dy;
                if (nx == 0 && ny == 0) continue;
                if (areaSet.Contains((nx, ny))) continue;
                if (spreadSet.Add((nx, ny)))
                {
                    result.Add(new ShapeCellEntry(nx, ny, ShapeCellKind.Spread));
                }
            }
        }

        return new AbilityShapePanel("Spread", true, false, result);
    }

    private static bool IsWaveShape(ShapeTargeting targeting)
    {
        var shape = targeting.Shape;
        if (shape?.Traversals == null || shape.Traversals.Count == 0) return false;
        foreach (var traversal in shape.Traversals)
        {
            if (traversal.Chain != null) return true;
            if (traversal.Linear && traversal.MaxDistance > 1) return true;
            if (traversal.Direction == GridDirection.NorthCone || traversal.Direction == GridDirection.North)
            {
                if (traversal.StartWidth <= 1) return true;
            }
        }
        return false;
    }

    private static List<ShapeCellEntry> SampleAsKind(GridSelection selection, int bonus, ShapeCellKind kind)
    {
        var sampled = SampleSelection(selection, bonus);
        var result = new List<ShapeCellEntry>(sampled.Count);
        foreach (var item in sampled)
        {
            result.Add(new ShapeCellEntry(item.X, item.Y, kind, item.Angle));
        }
        return result;
    }

    private static List<ShapeCellEntry> SampleWaveCells(GridSelection selection, int bonus, ShapeCellKind kind)
    {
        var sampled = SampleSelection(selection, bonus);
        var result = new List<ShapeCellEntry>(sampled.Count);
        foreach (var item in sampled)
        {
            var angle = AngleFromOffset(item.X, item.Y);
            result.Add(new ShapeCellEntry(item.X, item.Y, kind, angle));
        }
        return result;
    }

    private static List<ShapeCellEntry> SampleChainedSteps(GridSelection first, GridSelection second)
    {
        var center = new GridPosition(Board, (Center, Center));
        var source = new GridSource(Board, center);
        var firstSteps = first.GetGridSteps(source);
        var seen = new HashSet<(int, int)>();
        var result = new List<ShapeCellEntry>();

        foreach (var anchorPos in firstSteps.GetPositions())
        {
            var nextSource = new GridSource(Board, anchorPos);
            var nextSteps = second.GetGridSteps(nextSource);
            foreach (var pos in nextSteps.GetPositions())
            {
                var dx = pos.Dim2.x - Center;
                var dy = pos.Dim2.y - Center;
                if (seen.Add((dx, dy)))
                {
                    result.Add(new ShapeCellEntry(dx, dy, ShapeCellKind.Area));
                }
            }
        }
        return result;
    }

    private static List<(int X, int Y, float Angle)> SampleSelection(GridSelection selection, int bonus)
    {
        var result = new List<(int, int, float)>();
        if (selection == null) return result;

        var center = new GridPosition(Board, (Center, Center));
        var source = new GridSource(Board, center);
        var steps = selection.GetGridSteps(source, bonus);
        var seen = new HashSet<(int, int)>();

        for (var group = 0; group < steps.GroupCount; group++)
        {
            foreach (var step in steps.GetSteps(group))
            {
                var dx = step.Position.Dim2.x - Center;
                var dy = step.Position.Dim2.y - Center;
                if (seen.Add((dx, dy)))
                {
                    result.Add((dx, dy, AngleOfDirection(step.Direction)));
                }
            }
        }
        return result;
    }

    private static float AngleOfDirection(GridDirection direction)
    {
        switch (direction)
        {
            case GridDirection.North: return 0f;
            case GridDirection.NorthEast: return -45f;
            case GridDirection.East: return -90f;
            case GridDirection.SouthEast: return -135f;
            case GridDirection.South: return 180f;
            case GridDirection.SouthWest: return 135f;
            case GridDirection.West: return 90f;
            case GridDirection.NorthWest: return 45f;
            default: return 0f;
        }
    }

    private static float AngleFromOffset(int x, int y)
    {
        if (x == 0 && y == 0) return 0f;
        var radians = Math.Atan2(-x, y);
        return (float)(radians * (180.0 / Math.PI));
    }
}
