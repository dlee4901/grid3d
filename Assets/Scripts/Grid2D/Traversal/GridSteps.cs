#nullable enable
using System;
using System.Collections.Generic;

public struct GridStep : IEquatable<GridStep>
{
    public GridPosition Position;
    public GridDirection Direction;
    public int Distance;
    public GridDirection? StepDirection;

    public GridStep(GridPosition position, GridDirection direction, int distance, GridDirection? stepDirection = null)
    {
        Position = position;
        Direction = direction;
        Distance = distance;
        StepDirection = stepDirection ?? ((int)direction < GridTraversal.UnidirectionalCount ? direction : null);
    }

    public bool Equals(GridStep other)
    {
        return Position.Equals(other.Position) && Direction == other.Direction; //&& Distance == other.Distance;
    }

    public override bool Equals(object? obj)
    {
        return obj is GridStep other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Position, (int)Direction);
    }
}

public class GridSteps
{
    public int GroupCount => _steps.Count;
    
    private readonly List<HashSet<GridStep>> _steps = new() { new HashSet<GridStep>() };
    private readonly List<Dictionary<GridPosition, HashSet<GridStep>>> _positions = new() { new Dictionary<GridPosition, HashSet<GridStep>>() };

    public GridSteps(int groupCount = 1) => ExpandListCount(groupCount - 1);

    public void Add(GridStep gridStep, int index=0)
    {
        ExpandListCount(index);
        if (!_steps[index].Add(gridStep)) return;
        if (!_positions[index].TryGetValue(gridStep.Position, out var steps))
        {
            steps = new HashSet<GridStep>();
            _positions[index].Add(gridStep.Position, steps);
        }
        steps.Add(gridStep);
    }
    
    public void Add(HashSet<GridStep> gridSteps, int index=0)
    {
        foreach (var step in gridSteps) Add(step, index);
    }
    
    public void Add(GridSteps gridSteps, int index=0)
    {
        foreach (var steps in gridSteps._steps)
        foreach (var step in steps) Add(step, index);
    }
    
    public bool Contains(GridStep gridStep, int index=0)
    {
        return index < _steps.Count && _steps[index].Contains(gridStep);
    }
    
    public bool Contains(GridPosition position, int index=0)
    {
        return index < _positions.Count && _positions[index].ContainsKey(position);
    }
    
    public HashSet<GridStep> GetStepsAtPosition(GridPosition position, int index=0)
    {
        return _positions[index][position];
    }

    public int GetShortestDistance(GridPosition position, int index=0)
    {
        if (index >= _positions.Count || !_positions[index].TryGetValue(position, out var steps)) return -1;
        var shortest = int.MaxValue;
        foreach (var step in steps)
            if (step.Distance < shortest) shortest = step.Distance;
        return shortest;
    }

    public GridDirection? GetStepDirection(GridPosition position, int index=0)
    {
        if (index >= _positions.Count || !_positions[index].TryGetValue(position, out var steps)) return null;
        var shortest = int.MaxValue;
        GridDirection? best = null;
        foreach (var step in steps)
        {
            if (step.Distance <= 0 || !step.StepDirection.HasValue) continue;
            if (step.Distance < shortest)
            {
                shortest = step.Distance;
                best = step.StepDirection;
            }
        }
        return best;
    }
    
    private static readonly (int x, int y)[] PathNeighbors =
        { (0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (1, -1), (-1, -1), (-1, 1) };

    public List<GridPosition>? PathTo(GridPosition source, GridPosition target, int index=0)
    {
        var distance = GetShortestDistance(target, index);
        if (distance < 0) return null;
        var path = new List<GridPosition> { target };
        var current = target;
        while (true)
        {
            var found = false;
            foreach (var offset in PathNeighbors)
            {
                var neighbor = current.Add(offset);
                if (!neighbor.IsValid()) continue;
                if (neighbor.Equals(source) && distance <= 1)
                {
                    path.Reverse();
                    return path;
                }
                if (GetShortestDistance(neighbor, index) != distance - 1) continue;
                current = neighbor;
                distance--;
                path.Add(current);
                found = true;
                break;
            }
            if (!found) return null;
        }
    }

    public HashSet<GridStep> GetSteps(int index=0)
    {
        return _steps[index];
    }
    
    public HashSet<GridPosition> GetPositions(int index=0)
    {
        return new HashSet<GridPosition>(_positions[index].Keys);
    }
    
    public Dictionary<GridDirection, HashSet<GridStep>> GetDirectionMap(int index=0)
    {
        var map = new Dictionary<GridDirection, HashSet<GridStep>>();
        if (index >= _steps.Count) return map;
        foreach (var step in _steps[index])
        {
            if (!map.TryGetValue(step.Direction, out var hashset))
            {
                hashset = new HashSet<GridStep>();
                map.Add(step.Direction, hashset);
            }
            hashset.Add(step);
        }
        return map;
    }
    
    public Dictionary<int, HashSet<GridStep>> GetDistanceMap(int index=0)
    {
        var map = new Dictionary<int, HashSet<GridStep>>();
        if (index >= _steps.Count) return map;
        foreach (var step in _steps[index])
        {
            if (!map.TryGetValue(step.Distance, out var hashset))
            {
                hashset = new HashSet<GridStep>();
                map.Add(step.Distance, hashset);
            }
            hashset.Add(step);
        }
        return map;
    }
    
    public Dictionary<GridPosition, HashSet<GridStep>> GetPositionMap(int index=0)
    {
        var map = new Dictionary<GridPosition, HashSet<GridStep>>();
        if (index >= _steps.Count) return map;
        foreach (var step in _steps[index])
        {
            if (!map.TryGetValue(step.Position, out var hashset))
            {
                hashset = new HashSet<GridStep>();
                map.Add(step.Position, hashset);
            }
            hashset.Add(step);
        }
        return map;
    }
    
    public Dictionary<GridDirection, HashSet<GridStep>> GetGroupMapSingle(int[] groups, int index=0)
    {
        var map = new Dictionary<GridDirection, HashSet<GridStep>>();
        if (index >= _steps.Count || groups.Length != GridTraversal.UnidirectionalCount) return map;
        var directionMap = GetDirectionMap(index);
        var groupNumToSteps = new Dictionary<int, HashSet<GridStep>>();
        for (var i = 0; i < GridTraversal.UnidirectionalCount; i++)
        {
            if (!groupNumToSteps.TryGetValue(groups[i], out var steps))
            {
                steps = new HashSet<GridStep>();
                groupNumToSteps.Add(groups[i], steps);
            }
            if (directionMap.TryGetValue((GridDirection)i, out var directionSteps)) 
                steps.UnionWith(directionSteps);
        }
        for (var i = 0; i < GridTraversal.UnidirectionalCount; i++) map[(GridDirection)i] = groupNumToSteps[groups[i]];
        return map;
    }
    
    // 1 0 2 0 3 0 4 0
    // 1: 0
    // 2: 2
    // 3: 4
    // 4: 6
    
    // 1 0 2 0 1 0 2 0
    // GROUPINGS
    // 1: 0, 4
    // 2: 2, 6 
    // GROUP INDEXES
    // 0: 0
    // 2: 1
    // 4: 2
    // 6: 3
    
    public Dictionary<GridDirection, HashSet<GridStep>> GetGroupMap(int[] groups)
    {
        var map = new Dictionary<GridDirection, HashSet<GridStep>>();
        if (groups.Length != GridTraversal.UnidirectionalCount) return map;
        var groupings = new Dictionary<int, List<int>>();
        var groupIndexes = new Dictionary<int, int>();
        var index = 0;
        for (var i = 0; i < GridTraversal.UnidirectionalCount; i++)
        {
            if (!groupings.TryGetValue(groups[i], out var group))
            {
                group = new List<int>();
                groupings.Add(groups[i], group);
            }
            group.Add(i);
            if (groups[i] > 0)
            {
                groupIndexes[i] = index;
                index++;
            }
        }
        for (var i = 0; i < GridTraversal.UnidirectionalCount; i++)
        {
            var group = groups[i];
            if (group == 0) continue;
            var grouping = groupings[group];
            foreach (var direction in grouping)
            {
                if (!map.TryGetValue((GridDirection)i, out var steps))
                {
                    steps = new HashSet<GridStep>();
                    map.Add((GridDirection)i, steps);
                }
                steps.UnionWith(GetSteps(groupIndexes[direction]));
            }
        }
        return map;
    }
    
    private void ExpandListCount(int index)
    {
        if (index >= _steps.Count) for (var i = _steps.Count; i <= index; i++) _steps.Add(new HashSet<GridStep>());
        if (index >= _positions.Count) for (var i = _positions.Count; i <= index; i++) _positions.Add(new Dictionary<GridPosition, HashSet<GridStep>>());
    }
}