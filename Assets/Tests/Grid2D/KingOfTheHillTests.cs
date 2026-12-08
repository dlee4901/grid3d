using System.Collections.Generic;
using NUnit.Framework;

public class KingOfTheHillTests
{
    private static GridDefinition Map(int x, int y, int player1, int player2)
    {
        var map = new GridDefinition
        {
            Id = $"Test.Map.Koth.{x}x{y}", X = x, Y = y, MaxTeamCost = 100,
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

    private static TurnExecutor Start(int x, int y, int player1, int player2)
        => Start(Map(x, y, player1, player2), player1, player2);

    private static void PassRounds(TurnExecutor executor, int rounds)
    {
        for (var i = 0; i < rounds; i++)
        {
            Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
            Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        }
    }

    [Test]
    public void EvenMap_ZoneIsCenterTwoByTwo()
    {
        var map = MapConfigs.KOTH_8x8;
        map.Init();
        CollectionAssert.AreEquivalent(new[] { 27, 28, 35, 36 }, map.CaptureZone);
    }

    [Test]
    public void OddMap_ZoneIsCenterPlus()
    {
        var map = MapConfigs.KOTH_9x9;
        map.Init();
        CollectionAssert.AreEquivalent(new[] { 31, 39, 40, 41, 49 }, map.CaptureZone);
    }

    [Test]
    public void MixedParityMap_HasNoZone()
    {
        Assert.IsEmpty(Map(4, 3, 0, 11).CaptureZone);
    }

    [Test]
    public void SoleHolder_WinsAtStartOfThirdOwnTurn()
    {
        var executor = Start(4, 4, 5, 0);
        Assert.AreEqual(0, executor.State.GetCaptureHold(1));
        PassRounds(executor, 2);
        Assert.AreEqual(2, executor.State.GetCaptureHold(1));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.IsFalse(executor.State.IsGameOver);
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.AreEqual(GameOutcome.Victory, executor.State.Outcome);
        Assert.AreEqual(1, executor.State.Winner);
    }

    [Test]
    public void ContestedZone_DoesNotCount()
    {
        var executor = Start(3, 3, 1, 7);
        PassRounds(executor, 3);
        Assert.AreEqual(0, executor.State.GetCaptureHold(1));
        Assert.AreEqual(0, executor.State.GetCaptureHold(2));
        Assert.IsFalse(executor.State.IsGameOver);
    }

    [Test]
    public void LeavingZone_ResetsHold()
    {
        var executor = Start(4, 4, 5, 15);
        PassRounds(executor, 2);
        Assert.AreEqual(2, executor.State.GetCaptureHold(1));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Step, 5, new[] { 4 })));
        Assert.AreEqual(2, executor.State.GetCaptureHold(1));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.AreEqual(0, executor.State.GetCaptureHold(1));
        Assert.IsFalse(executor.State.IsGameOver);
    }

    [Test]
    public void Acting_DoesNotChangeResolutionOrder()
    {
        var executor = Start(4, 4, 0, 15);
        var before = new List<Entity>(executor.State.ResolutionOrder.Entities);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Step, 0, new[] { 1 }, autoEndTurn: false)));
        CollectionAssert.AreEqual(before, executor.State.ResolutionOrder.Entities);
    }

    [Test]
    public void EndTurn_AppliesLeadOnlyToActivePlayersCaptureZoneUnits_InPriorityOrder()
    {
        var map = new GridDefinition
        {
            Id = "Test.Map.Koth.Priority",
            X = 4,
            Y = 4,
            MaxTeamCost = 100,
            PlayerStartPositions = new List<PositionConfig>
            {
                new()
                {
                    PositionValues = new List<int> { 0, 5, 6 }
                },
                new()
                {
                    PositionValues = new List<int> { 15, 10 }
                }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, new TeamData("P1", map.Id, new List<(int, string)>
        {
            (0, TestContent.Step),
            (5, TestContent.Step),
            (6, TestContent.Step)
        })));
        executor.Apply(new LoadTeamCommand(2, new TeamData("P2", map.Id, new List<(int, string)>
        {
            (15, TestContent.Step),
            (10, TestContent.Step)
        })));
        executor.Apply(new SpawnTeamsCommand());

        var p2Outside = executor.State.GetEntity(15);
        var p1Outside = executor.State.GetEntity(0);
        var p2Zone = executor.State.GetEntity(10);
        var p1ZoneA = executor.State.GetEntity(5);
        var p1ZoneB = executor.State.GetEntity(6);
        CollectionAssert.AreEqual(
            new[] { p2Outside, p1Outside, p2Zone, p1ZoneA, p1ZoneB },
            executor.State.ResolutionOrder.Entities);

        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        CollectionAssert.AreEqual(
            new[] { p1ZoneB, p1ZoneA, p2Outside, p1Outside, p2Zone },
            executor.State.ResolutionOrder.Entities);

        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        CollectionAssert.AreEqual(
            new[] { p2Zone, p1ZoneB, p1ZoneA, p2Outside, p1Outside },
            executor.State.ResolutionOrder.Entities);
    }
}
