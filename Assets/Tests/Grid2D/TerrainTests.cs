using System.Collections.Generic;
using NUnit.Framework;

public class TerrainTests
{
    private static TurnExecutor StartWithTerrain(
        string terrainType,
        int terrainPos,
        string p1Unit,
        string p2Unit,
        int p1Pos = 0,
        int p2Pos = 4
    )
    {
        var map = new GridDefinition
        {
            Id = "Test.Map." + terrainType,
            X = 5,
            Y = 1,
            MaxTeamCost = 10,
            Terrain = new List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = terrainType,
                    PositionValues = new List<int> { terrainPos }
                }
            },
            PlayerStartPositions = new List<PositionConfig>
            {
                new PositionConfig
                {
                    PositionValues = new List<int> { p1Pos }
                },
                new PositionConfig
                {
                    PositionValues = new List<int> { p2Pos }
                }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, TestGame.Team(map, p1Pos, p1Unit)));
        executor.Apply(new LoadTeamCommand(2, TestGame.Team(map, p2Pos, p2Unit)));
        executor.Apply(new SpawnTeamsCommand());
        return executor;
    }

    private static int StatusCount(TurnExecutor executor, int position, string id)
    {
        executor.State.GetEntity(position).TryGetComponent<StatusComponent>(out var statuses);
        foreach (var status in statuses.Statuses)
        {
            if (status.Id == id) return status.Count;
        }
        return 0;
    }

    private static int Frost(TurnExecutor executor, int position) => StatusCount(executor, position, "Frost");

    private static TerrainType TerrainAt(TurnExecutor executor, int position)
    {
        executor.State.TryGetTerrain(new GridPosition(executor.State, position), out var terrain);
        return terrain;
    }

    private static void EndTurn(TurnExecutor executor, int player)
        => Assert.IsTrue(executor.Apply(new EndTurnCommand(player)));

    [Test]
    public void Water_StopsGroundMovementOnEntry()
    {
        var executor = StartWithTerrain("Water", 1, TestContent.GroundedKit, TestContent.Tough);
        Assert.AreEqual(TerrainType.Water, TerrainAt(executor, 1));
        Assert.IsFalse(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, new[] { 2 })));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, new[] { 1 })));
        Assert.NotNull(executor.State.GetEntity(1));
    }

    [Test]
    public void Water_DisablesOnMoveTriggers_WhenEnteringAndLeaving()
    {
        TestContent.ResetCounters();
        var executor = StartWithTerrain("Water", 1, TestContent.MovePulseKit, TestContent.Tough);

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, new[] { 1 })));
        Assert.AreEqual(0, TestContent.Counter.Hits);

        EndTurn(executor, 2);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveOrthogonal3.Id, 1, new[] { 2 })));
        Assert.AreEqual(0, TestContent.Counter.Hits);

        EndTurn(executor, 2);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveOrthogonal3.Id, 2, new[] { 3 })));
        Assert.AreEqual(1, TestContent.Counter.Hits);
    }

    [Test]
    public void Fly_IgnoresWaterStop()
    {
        var executor = StartWithTerrain("Water", 1, TestContent.FlyKit, TestContent.Tough);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveFlyOrthogonal3.Id, 0, new[] { 3 })));
        Assert.NotNull(executor.State.GetEntity(3));
    }

    [Test]
    public void Chasm_BlocksGroundMovement_AndSummoning()
    {
        var executor = StartWithTerrain("Chasm", 2, TestContent.GroundedKit, TestContent.Tough);
        Assert.AreEqual(TerrainType.Chasm, TerrainAt(executor, 2));
        Assert.IsFalse(executor.State.Definition.IsSummonable(new GridPosition(executor.State, 2)));
        Assert.IsFalse(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, new[] { 2 })));
        Assert.IsFalse(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, new[] { 3 })));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, new[] { 1 })));
    }

    [Test]
    public void PushIntoChasm_KillsGroundUnit()
    {
        var executor = StartWithTerrain("Chasm", 2, TestContent.Shove, TestContent.Tough, p1Pos: 0, p2Pos: 1);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Shove, 0, new[] { 1 })));
        Assert.IsNull(executor.State.GetEntity(1));
        Assert.IsNull(executor.State.GetEntity(2));
        Assert.IsNull(executor.State.GetEntity(3));
    }

    [Test]
    public void PushIntoChasm_FlyingUnitSurvives()
    {
        var executor = StartWithTerrain("Chasm", 2, TestContent.Shove, TestContent.FlyKit, p1Pos: 0, p2Pos: 1);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Shove, 0, new[] { 1 })));
        Assert.IsNull(executor.State.GetEntity(1));
        Assert.NotNull(executor.State.GetEntity(4));
    }

    [Test]
    public void SelectionTerrainFilter_KeepsOnlyMatchingSquares()
    {
        var executor = StartWithTerrain("Water", 2, TestContent.Tough, TestContent.Tough);
        var selection = new GridSelection
        {
            Traversals = new List<GridTraversal>
            {
                new GridTraversal
                {
                    Direction = GridDirection.Orthogonal,
                    Linear = false,
                    MaxDistance = 4,
                    Passthrough = Occupant.Any
                }
            },
            Terrain = new[] { TerrainType.Water }
        };
        var source = new GridSource(executor.State, new GridPosition(executor.State, 0), executor.State.GetEntity(0));
        var positions = selection.GetGridSteps(source).GetPositions();
        CollectionAssert.AreEquivalent(new[] { new GridPosition(executor.State, 2) }, positions);
    }

    [Test]
    public void OnTerrainCondition_MatchesEffectSquare()
    {
        var executor = StartWithTerrain("Water", 2, TestContent.Tough, TestContent.Tough);
        var state = executor.State;
        var origin = new GridSource(state, new GridPosition(state, 0), state.GetEntity(0));
        var ctx = new EffectContext(origin, null);
        Assert.IsTrue(Is.OnTerrain(TerrainType.Water).Eval(ctx.At(new GridPosition(state, 2), null, 2)));
        Assert.IsFalse(Is.OnTerrain(TerrainType.Water).Eval(ctx.At(new GridPosition(state, 1), null, 1)));
    }

    [Test]
    public void Frost_ReducesMoveDistancePerStack_AndDecaysByOneAtTurnEnd()
    {
        var executor = TestGame.Start(TestContent.GroundedKit, TestContent.Tough, player2Position: 4);
        var entity = executor.State.GetEntity(0);
        executor.State.ApplyStatus(entity, NewStatusConfigs.Frost, 2);

        var move = entity.TryGetComponent<AbilityComponent>(out var abilities) ? abilities.List[0] : null;
        var source = new GridSource(executor.State, new GridPosition(executor.State, 0), entity);
        var stepsWithTwoFrost = move.Targeting.GetSelectableSteps(source).GetPositions();
        CollectionAssert.AreEquivalent(new[] { new GridPosition(executor.State, 1) }, stepsWithTwoFrost);

        EndTurn(executor, 1);
        Assert.AreEqual(1, Frost(executor, 0));
        EndTurn(executor, 2);

        var stepsWithOneFrost = move.Targeting.GetSelectableSteps(source).GetPositions();
        CollectionAssert.AreEquivalent(
            new[] { new GridPosition(executor.State, 1), new GridPosition(executor.State, 2) },
            stepsWithOneFrost
        );
    }

    [Test]
    public void Water_BlocksSummoning()
    {
        var executor = StartWithTerrain("Water", 1, TestContent.GroundedKit, TestContent.Tough);
        Assert.IsFalse(executor.State.Definition.IsSummonable(new GridPosition(executor.State, 1)));
        Assert.IsTrue(executor.State.Definition.IsSummonable(new GridPosition(executor.State, 0)));
    }

    private static int Health(TurnExecutor executor, int position)
    {
        executor.State.GetEntity(position).TryGetComponent<HealthComponent>(out var health);
        return health.Current;
    }

    private static TurnExecutor StartTreeGrid(int x, int y, int[] treePositions, (int pos, string unit)[] p1, (int pos, string unit)[] p2)
    {
        var p1Starts = new List<int>();
        foreach (var (pos, _) in p1) p1Starts.Add(pos);
        var p2Starts = new List<int>();
        foreach (var (pos, _) in p2) p2Starts.Add(pos);
        var map = new GridDefinition
        {
            Id = "Test.Map.Trees",
            X = x,
            Y = y,
            MaxTeamCost = 20,
            EntityStartPositions = new List<EntityStartConfig>
            {
                new EntityStartConfig
                {
                    EntityId = "Tree",
                    PositionValues = new List<int>(treePositions)
                }
            },
            PlayerStartPositions = new List<PositionConfig>
            {
                new PositionConfig { PositionValues = p1Starts },
                new PositionConfig { PositionValues = p2Starts }
            }
        };
        map.Init();
        var p1Placements = new List<(int, string)>();
        foreach (var (pos, unit) in p1) p1Placements.Add((pos, TestContent.UnitWith(unit)));
        var p2Placements = new List<(int, string)>();
        foreach (var (pos, unit) in p2) p2Placements.Add((pos, TestContent.UnitWith(unit)));
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, new TeamData("p1", map.Id, p1Placements)));
        executor.Apply(new LoadTeamCommand(2, new TeamData("p2", map.Id, p2Placements)));
        executor.Apply(new SpawnTeamsCommand());
        return executor;
    }

    [Test]
    public void Tree_FallsStraightThreeSquares_InAttackDirection()
    {
        var executor = StartTreeGrid(
            6, 1,
            new[] { 1 },
            new[] { (0, TestContent.Hit3) },
            new[] { (2, TestContent.Tough), (4, TestContent.Tough), (5, TestContent.Tough) }
        );
        var tree = executor.State.GetEntity(1);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Hit3, 0, new[] { 1 })));
        Assert.IsNull(executor.State.GetEntity(1));
        Assert.AreEqual(GridDirection.East, executor.State.FallDirectionOf(tree.Uid));
        Assert.AreEqual(8, Health(executor, 2));
        Assert.AreEqual(8, Health(executor, 4));
        Assert.AreEqual(10, Health(executor, 5));
    }

    [Test]
    public void Tree_FallsDiagonalTwoSquares_InAttackDirection()
    {
        var executor = StartTreeGrid(
            5, 5,
            new[] { 6 },
            new[] { (0, TestContent.DiagHit3) },
            new[] { (12, TestContent.Tough), (18, TestContent.Tough), (24, TestContent.Tough) }
        );
        var tree = executor.State.GetEntity(6);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.DiagHit3, 0, new[] { 6 })));
        Assert.IsNull(executor.State.GetEntity(6));
        Assert.AreEqual(GridDirection.NorthEast, executor.State.FallDirectionOf(tree.Uid));
        Assert.AreEqual(8, Health(executor, 12));
        Assert.AreEqual(8, Health(executor, 18));
        Assert.AreEqual(10, Health(executor, 24));
    }

    [Test]
    public void Tree_KilledByBurn_DoesNotFallInLine()
    {
        var executor = StartTreeGrid(
            5, 1,
            new[] { 1 },
            new[] { (0, TestContent.Tough) },
            new[] { (2, TestContent.Tough) }
        );
        var tree = executor.State.GetEntity(1);
        executor.State.ApplyStatus(tree, NewStatusConfigs.Burn, 3);
        executor.State.Triggers.Emit(new TriggerEvent(GameEvent.TurnEnd, tree));
        executor.State.Triggers.Resolve();
        Assert.AreEqual(10, Health(executor, 2));
        Assert.IsNull(executor.State.FallDirectionOf(tree.Uid));
    }
}
