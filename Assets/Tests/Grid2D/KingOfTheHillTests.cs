using System.Collections.Generic;
using NUnit.Framework;

public class KingOfTheHillTests
{
    private static GridDefinition Map(int x, int y, int player1, int player2, int winPoints, params int[] captureSquares)
    {
        var map = new GridDefinition
        {
            Id = $"Test.Map.Koth.{x}x{y}.{winPoints}",
            X = x,
            Y = y,
            MaxTeamCost = 100,
            CaptureWinPoints = winPoints,
            Terrain = new List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = "Capture",
                    PositionValues = new List<int>(captureSquares)
                }
            },
            PlayerStartPositions = new List<PositionConfig>
            {
                new() { PositionValues = new List<int> { player1 } },
                new() { PositionValues = new List<int> { player2 } }
            }
        };
        map.Init();
        return map;
    }

    private static TurnExecutor Start(GridDefinition map, int player1, int player2)
    {
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, TestGame.Team(map, player1, TestContent.Step)));
        executor.Apply(new LoadTeamCommand(2, TestGame.Team(map, player2, TestContent.Step)));
        executor.Apply(new SpawnTeamsCommand());
        return executor;
    }

    [Test]
    public void Arena7x7_HasExpectedTerrainTreesAndWinScore()
    {
        ContentRegistry.RegisterAll();
        var map = NewMapConfigs.Arena_7x7;
        var state = new GridState(map);

        Assert.AreEqual(7, map.X);
        Assert.AreEqual(7, map.Y);
        Assert.AreEqual(20, map.CaptureWinPoints);
        Assert.IsTrue(map.HasCaptureTiles);
        Assert.IsTrue(map.IsSymmetric);

        var captureSquares = new[] { 8, 12, 24, 36, 40 };
        foreach (var index in captureSquares)
        {
            var pos = new GridPosition(map.Shape, index);
            Assert.AreEqual(TerrainType.Capture, map.GetTerrain(pos));
            Assert.IsFalse(map.IsSummonable(pos));
        }

        Assert.AreEqual(TerrainType.Water, map.GetTerrain(new GridPosition(map.Shape, 21)));
        Assert.AreEqual(TerrainType.Water, map.GetTerrain(new GridPosition(map.Shape, 27)));

        var chasms = new[] { 16, 18, 30, 32 };
        foreach (var index in chasms)
        {
            Assert.AreEqual(TerrainType.Chasm, map.GetTerrain(new GridPosition(map.Shape, index)));
        }

        var bottomTree = state.GetEntity(10);
        var topTree = state.GetEntity(38);
        Assert.NotNull(bottomTree);
        Assert.AreEqual("Tree", bottomTree.Id);
        Assert.NotNull(topTree);
        Assert.AreEqual("Tree", topTree.Id);
    }

    [Test]
    public void EndingTurnOnCaptureSquare_ClaimsIt_AndScoresAtTurnStart()
    {
        var executor = Start(Map(4, 4, 5, 0, 3, 5, 6), 5, 0);
        var capturePos = new GridPosition(executor.State, 5);
        Assert.AreEqual(0, executor.State.GetCaptureOwnerSide(capturePos));
        Assert.AreEqual(0, executor.State.GetCapturePoints(1));

        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.AreEqual(1, executor.State.GetCaptureOwnerSide(capturePos));
        Assert.AreEqual(0, executor.State.GetCapturePoints(1));

        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.AreEqual(1, executor.State.GetCapturePoints(1));
        Assert.IsFalse(executor.State.IsGameOver);

        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.AreEqual(2, executor.State.GetCapturePoints(1));
        Assert.IsFalse(executor.State.IsGameOver);

        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.AreEqual(3, executor.State.GetCapturePoints(1));
        Assert.AreEqual(GameOutcome.Victory, executor.State.Outcome);
        Assert.AreEqual(1, executor.State.Winner);
    }

    [Test]
    public void CapturedSquare_PersistsAfterLeaving_AndFlipsWhenOpponentEndsTurnOnIt()
    {
        var executor = Start(Map(4, 4, 5, 6, 10, 5), 5, 6);
        var capturePos = new GridPosition(executor.State, 5);

        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.AreEqual(1, executor.State.GetCaptureOwnerSide(capturePos));

        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.AreEqual(1, executor.State.GetCapturePoints(1));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Step, 5, new[] { 9 })));
        Assert.AreEqual(1, executor.State.GetCaptureOwnerSide(capturePos));

        Assert.IsTrue(executor.Apply(new AbilityCommand(2, TestContent.Step, 6, new[] { 5 })));
        Assert.AreEqual(2, executor.State.GetCaptureOwnerSide(capturePos));
        Assert.AreEqual(1, executor.State.GetCapturePoints(1));

        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.AreEqual(1, executor.State.GetCapturePoints(2));
    }

    [Test]
    public void MultipleCapturedSquares_AwardOnePointEachAtTurnStart()
    {
        var map = new GridDefinition
        {
            Id = "Test.Map.MultiCapture",
            X = 4,
            Y = 4,
            MaxTeamCost = 100,
            CaptureWinPoints = 5,
            Terrain = new List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = "Capture",
                    PositionValues = new List<int>
                    {
                        5,
                        6
                    }
                }
            },
            PlayerStartPositions = new List<PositionConfig>
            {
                new() { PositionValues = new List<int> { 5, 6 } },
                new() { PositionValues = new List<int> { 0 } }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, new TeamData("P1", map.Id, new List<(int, string)>
        {
            (5, TestContent.Step),
            (6, TestContent.Step)
        })));
        executor.Apply(new LoadTeamCommand(2, TestGame.Team(map, 0, TestContent.Step)));
        executor.Apply(new SpawnTeamsCommand());

        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.AreEqual(2, executor.State.GetActiveCaptureCount(1));

        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.AreEqual(2, executor.State.GetCapturePoints(1));
    }

    [Test]
    public void Acting_DoesNotChangeResolutionOrder()
    {
        var executor = Start(Map(4, 4, 0, 15, 20, 5, 6, 9, 10), 0, 15);
        var before = new List<Entity>(executor.State.ResolutionOrder.Entities);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Step, 0, new[] { 1 }, autoEndTurn: false)));
        CollectionAssert.AreEqual(before, executor.State.ResolutionOrder.Entities);
    }
}
