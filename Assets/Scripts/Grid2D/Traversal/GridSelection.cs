using System;
using System.Collections.Generic;
using System.Linq;

public class GridSelection
{
    public List<GridTraversal> Traversals { get; init; }
    public int MinDistance { get; init; } = 0;
    public int? MaxDistance { get; init; }
    public List<IntRange> ExcludedDistanceRanges { get; init; } = new();
    public IntRangePattern ExcludedDistRangePattern { get; init; }

    public Occupant Selectable { get; init; } = Occupant.Any;
    public TerrainType[] Terrain { get; init; }

    public static GridSelection Steps(
        GridDirection direction,
        int maxDistance,
        int minDistance = 1,
        Occupant passthrough = Occupant.Any,
        Occupant selectable = Occupant.Any,
        bool groundMove = false)
    {
        return new GridSelection
        {
            MinDistance = minDistance,
            Selectable = selectable,
            Traversals = new List<GridTraversal>
            {
                new GridTraversal
                {
                    Direction = direction,
                    Linear = false,
                    MaxDistance = maxDistance,
                    Passthrough = passthrough,
                    GroundMove = groundMove
                }
            }
        };
    }

    public static GridSelection Ray(
        GridDirection direction,
        int maxDistance,
        int minDistance = 1,
        Occupant passthrough = Occupant.Any,
        Occupant selectable = Occupant.Any,
        int startWidth = 0,
        bool groundMove = false)
    {
        return new GridSelection
        {
            MinDistance = minDistance,
            Selectable = selectable,
            Traversals = new List<GridTraversal>
            {
                new GridTraversal
                {
                    Direction = direction,
                    Linear = true,
                    MaxDistance = maxDistance,
                    StartWidth = startWidth,
                    Passthrough = passthrough,
                    GroundMove = groundMove
                }
            }
        };
    }

    public GridSteps GetGridSteps(GridSource source, int distanceBonus = 0)
    {
        var gridSteps = new GridSteps(Traversals.Count);
        for (var i = 0; i < Traversals.Count; i++)
        {
            var traversal = Traversals[i];
            var steps = traversal.GetSteps(source, distanceBonus);
            var excludedDistances = GetExcludedDistances(steps);

            foreach (var step in steps)
            {
                if (step.Distance < MinDistance || step.Distance > MaxDistance || excludedDistances.Contains(step.Distance) || gridSteps.Contains(step)) continue;
                if ((Selectable & Occupants.At(source.Grid, step.Position, source.Entity)) == 0) continue;
                if (!MatchesTerrain(source.Grid, step.Position)) continue;
                gridSteps.Add(step, i);
            }
        }
        return gridSteps;
    }

    private bool MatchesTerrain(GridState grid, GridPosition position)
        => Terrain == null || grid.TryGetTerrain(position, out var terrain) && Array.IndexOf(Terrain, terrain) >= 0;

    private HashSet<int> GetExcludedDistances(List<GridStep> steps)
    {
        var reach = steps.Count == 0 ? 0 : steps.Max(step => step.Distance);
        var excludedDistances = new HashSet<int>();
        var intRanges = new List<IntRange>();
        intRanges.AddRange(ExcludedDistanceRanges);
        if (ExcludedDistRangePattern != null)
            intRanges.AddRange(ExcludedDistRangePattern.GetIntRanges(reach));
        foreach (var range in intRanges)
            excludedDistances.UnionWith(range.GetValues());
        return excludedDistances;
    }
}
