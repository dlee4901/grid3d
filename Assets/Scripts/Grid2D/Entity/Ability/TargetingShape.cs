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
    ProjectileExtend,
    Spread
}

public readonly struct ShapeCellEntry
{
    public int X { get; }
    public int Y { get; }
    public ShapeCellKind Kind { get; }
    public int DirectionMask { get; }
    public int WaveLayer { get; }

    public ShapeCellEntry(int x, int y, ShapeCellKind kind, int directionMask = 0, int waveLayer = 0)
    {
        X = x;
        Y = y;
        Kind = kind;
        DirectionMask = directionMask;
        WaveLayer = waveLayer;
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

    private static readonly (int X, int Y)[] DirectionOffsets =
    {
        (0, 1),
        (1, 1),
        (1, 0),
        (1, -1),
        (0, -1),
        (-1, -1),
        (-1, 0),
        (-1, 1)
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
            mask |= traversal.DirectionBitMask();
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

    public static List<AbilityShapePanel> BuildPanels(Ability ability, bool isSpell = false)
    {
        var panels = new List<AbilityShapePanel>();
        if (ability == null) return panels;

        BuildPanelsCore(ability, panels);

        if (isSpell)
        {
            for (var i = 0; i < panels.Count; i++)
            {
                var panel = panels[i];
                if (!panel.ShowCaster) continue;
                panels[i] = new AbilityShapePanel(panel.Label, false, true, panel.Cells);
            }
        }

        return panels;
    }

    private static void BuildPanelsCore(Ability ability, List<AbilityShapePanel> panels)
    {
        if (ability.Targeting != null)
        {
            var movePanel = BuildMovePanel(ability.Targeting);
            if (movePanel != null) panels.Add(movePanel);
            return;
        }

        if (ability.Steps is { Count: >= 2 })
        {
            BuildStepPanels(ability.Steps, panels);
            if (panels.Count > 0) return;
        }

        if (ability.EffectTarget != null)
        {
            var effectPanel = BuildEffectTargetPanel(ability.EffectTarget);
            if (effectPanel != null) panels.Add(effectPanel);
            return;
        }

        if (ability.Effects != null)
        {
            foreach (var effect in ability.Effects)
            {
                if (effect is BoulderEffect boulder)
                {
                    panels.Add(BuildBoulderPanel(boulder));
                    return;
                }
                if (effect is TreeFallEffect treeFall)
                {
                    panels.Add(BuildTreeFallPanel(treeFall));
                    return;
                }
                if (effect is SpreadDamageEffect spread && spread.StartShape != null)
                {
                    panels.Add(BuildSpreadPanel(spread.StartShape));
                    return;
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
                        return;
                    }
                }
            }
        }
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
            for (var i = 0; i < DirectionOffsets.Length; i++)
            {
                var bit = 1 << i;
                if ((mask & bit) == 0) continue;
                var vec = DirectionOffsets[i];
                cells.Add(new ShapeCellEntry(vec.X, vec.Y, ShapeCellKind.Move, bit));
                cells.Add(new ShapeCellEntry(vec.X * 2, vec.Y * 2, ShapeCellKind.MoveExtend, bit));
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
            return;
        }

        AbilityShapePanel fallback = null;
        for (var i = 0; i < steps.Count; i++)
        {
            var panel = BuildEffectTargetPanel(steps[i].Target);
            if (panel == null) continue;
            var hasNonOrigin = false;
            for (var c = 0; c < panel.Cells.Count; c++)
            {
                if (panel.Cells[c].X != 0 || panel.Cells[c].Y != 0)
                {
                    hasNonOrigin = true;
                    break;
                }
            }
            if (hasNonOrigin)
            {
                panels.Add(panel);
                return;
            }
            fallback ??= panel;
        }
        if (fallback != null) panels.Add(fallback);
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

        if (shape.MaxHits > 0)
        {
            return BuildProjectilePanel(shape.Shape);
        }

        if (shape.DistanceBonus != null && IsWaveShape(shape))
        {
            return BuildScalingWavePanel(shape.Shape);
        }

        if (HasUnlimitedLinear(shape.Shape))
        {
            return BuildUnlimitedRayPanel(shape.Shape, IsWaveShape(shape) ? "Wave" : "Area", ShapeCellKind.Wave, ShapeCellKind.WaveExtend);
        }

        if (IsWaveShape(shape))
        {
            var waveCells = SampleWaveCells(shape.Shape, 0, ShapeCellKind.Wave);
            if (waveCells.Count == 0) return null;
            if (MaxWaveLayer(waveCells) > 1)
            {
                return new AbilityShapePanel("Wave", true, false, waveCells);
            }
        }

        var areaCells = SampleAsKind(shape.Shape, 0, ShapeCellKind.Area);
        if (areaCells.Count == 0) return null;
        return new AbilityShapePanel("Area", true, false, areaCells);
    }

    private static AbilityShapePanel BuildProjectilePanel(GridSelection selection)
    {
        if (HasUnlimitedLinear(selection))
        {
            return BuildUnlimitedRayPanel(selection, "Projectile", ShapeCellKind.Projectile, ShapeCellKind.ProjectileExtend);
        }
        var center = new GridPosition(Board, (Center, Center));
        var source = new GridSource(Board, center);
        var steps = selection.GetGridSteps(source);
        var customMask = FirstCustomDirection(selection);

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
            var dirMask = GridTraversal.DirectionBitMask(pair.Key, customMask);
            foreach (var item in pair.Value)
            {
                if (!seen.Add((item.X, item.Y))) continue;
                var kind = item.Dist == maxDist ? ShapeCellKind.ProjectileEnd : ShapeCellKind.Projectile;
                cells.Add(new ShapeCellEntry(item.X, item.Y, kind, dirMask, item.Dist));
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
        var northMask = GridTraversal.DirectionBitMask(GridDirection.North);
        for (var i = 1; i <= range; i++)
        {
            var kind = i == range ? ShapeCellKind.ProjectileEnd : ShapeCellKind.Projectile;
            cells.Add(new ShapeCellEntry(0, i, kind, northMask, i));
        }
        return new AbilityShapePanel("Projectile", true, false, cells);
    }

    private static AbilityShapePanel BuildTreeFallPanel(TreeFallEffect treeFall)
    {
        var cells = new List<ShapeCellEntry>();
        for (var i = 0; i < DirectionOffsets.Length; i++)
        {
            var vec = DirectionOffsets[i];
            var isStraight = vec.X == 0 || vec.Y == 0;
            var range = isStraight ? treeFall.StraightRange : treeFall.DiagonalRange;
            var dirMask = 1 << i;
            for (var dist = 1; dist <= range; dist++)
            {
                cells.Add(new ShapeCellEntry(vec.X * dist, vec.Y * dist, ShapeCellKind.Wave, dirMask, dist));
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

    private static bool HasUnlimitedLinear(GridSelection selection)
    {
        if (selection?.Traversals == null) return false;
        for (var i = 0; i < selection.Traversals.Count; i++)
        {
            var traversal = selection.Traversals[i];
            if (traversal.Linear && traversal.MaxDistance == GridTraversal.Unlimited) return true;
        }
        return false;
    }

    private static AbilityShapePanel BuildUnlimitedRayPanel(GridSelection selection, string label, ShapeCellKind baseKind, ShapeCellKind extendKind)
    {
        var mask = 0;
        for (var i = 0; i < selection.Traversals.Count; i++)
        {
            mask |= selection.Traversals[i].DirectionBitMask();
        }
        var cells = new List<ShapeCellEntry>();
        var dirCount = 0;
        for (var i = 0; i < DirectionOffsets.Length; i++)
        {
            var bit = 1 << i;
            if ((mask & bit) == 0) continue;
            dirCount++;
            var vec = DirectionOffsets[i];
            cells.Add(new ShapeCellEntry(vec.X, vec.Y, baseKind, bit, 1));
            cells.Add(new ShapeCellEntry(vec.X * 2, vec.Y * 2, extendKind, bit, 2));
        }
        if (cells.Count == 0) return null;
        var panelLabel = label == "Projectile" && dirCount > 1 ? "Projectiles" : label;
        return new AbilityShapePanel(panelLabel, true, false, cells);
    }

    private static bool IsWaveShape(ShapeTargeting targeting)
    {
        return targeting != null && targeting.IsWave;
    }

    private static int MaxWaveLayer(List<ShapeCellEntry> cells)
    {
        var maxLayer = 0;
        for (var i = 0; i < cells.Count; i++)
        {
            if (cells[i].WaveLayer > maxLayer) maxLayer = cells[i].WaveLayer;
        }
        return maxLayer;
    }

    private static List<ShapeCellEntry> SampleAsKind(GridSelection selection, int bonus, ShapeCellKind kind)
    {
        var sampled = SampleSelection(selection, bonus);
        var result = new List<ShapeCellEntry>(sampled.Count);
        foreach (var item in sampled)
        {
            result.Add(new ShapeCellEntry(item.X, item.Y, kind, item.DirectionMask));
        }
        return result;
    }

    private static List<ShapeCellEntry> SampleWaveCells(GridSelection selection, int bonus, ShapeCellKind kind)
    {
        var sampled = SampleSelection(selection, bonus);
        var result = new List<ShapeCellEntry>(sampled.Count);
        foreach (var item in sampled)
        {
            result.Add(new ShapeCellEntry(item.X, item.Y, kind, item.DirectionMask, item.WaveLayer));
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

    private static List<(int X, int Y, int DirectionMask, int WaveLayer)> SampleSelection(GridSelection selection, int bonus)
    {
        var result = new List<(int X, int Y, int DirectionMask, int WaveLayer)>();
        if (selection == null) return result;

        var center = new GridPosition(Board, (Center, Center));
        var source = new GridSource(Board, center);
        var steps = selection.GetGridSteps(source, bonus);
        var customMask = FirstCustomDirection(selection);
        var indexByCoord = new Dictionary<(int, int), int>();

        for (var group = 0; group < steps.GroupCount; group++)
        {
            foreach (var step in steps.GetSteps(group))
            {
                var dx = step.Position.Dim2.x - Center;
                var dy = step.Position.Dim2.y - Center;
                var dirMask = GridTraversal.DirectionBitMask(step.Direction, customMask);
                var layer = step.Distance;
                if (indexByCoord.TryGetValue((dx, dy), out var existingIndex))
                {
                    var existing = result[existingIndex];
                    var minLayer = existing.WaveLayer > 0 && layer > 0 ? Math.Min(existing.WaveLayer, layer) : Math.Max(existing.WaveLayer, layer);
                    result[existingIndex] = (existing.X, existing.Y, existing.DirectionMask | dirMask, minLayer);
                }
                else
                {
                    indexByCoord[(dx, dy)] = result.Count;
                    result.Add((dx, dy, dirMask, layer));
                }
            }
        }
        return result;
    }

    private static bool[] FirstCustomDirection(GridSelection selection)
    {
        if (selection?.Traversals == null) return null;
        foreach (var traversal in selection.Traversals)
        {
            if (traversal.Direction == GridDirection.Custom && traversal.CustomDirection != null)
                return traversal.CustomDirection;
        }
        return null;
    }
}
