using System.Collections.Generic;
using NUnit.Framework;

public class MultiplayerRulesTests
{
    private static GridDefinition Map(MatchFormat format, params int[] spawns)
    {
        var starts = new List<PositionConfig>();
        foreach (var spawn in spawns)
        {
            starts.Add(new PositionConfig
            {
                PositionValues = new List<int> { spawn }
            });
        }
        var map = new GridDefinition
        {
            Id = $"Test.Map.{format}",
            X = 5,
            Y = 5,
            Format = format,
            MaxTeamCost = 100,
            PlayerStartPositions = starts
        };
        map.Init();
        return map;
    }

    private static TurnExecutor Start(GridDefinition map, params int[] spawns)
    {
        var executor = TurnExecutor.ForDefinition(map);
        for (var seat = 1; seat <= spawns.Length; seat++)
            Assert.IsTrue(executor.Apply(new LoadTeamCommand(seat, TestGame.Team(map, spawns[seat - 1], TestContent.Tough))));
        Assert.IsTrue(executor.Apply(new SpawnTeamsCommand()));
        return executor;
    }

    private static TurnExecutor TwoVsTwo() => Start(Map(MatchFormat.TwoVsTwo, 0, 4, 1, 24), 0, 4, 1, 24);

    private static void KillAt(TurnExecutor executor, int position)
    {
        var entity = executor.State.GetEntity(position);
        executor.State.Kill(entity, null, 0);
        executor.State.Triggers.Resolve();
    }

    private static void Pass(TurnExecutor executor, int player) => Assert.IsTrue(executor.Apply(new EndTurnCommand(player)));

    [Test]
    public void TwoVsTwo_AlternatesSides()
    {
        Assert.AreEqual(1, MatchFormat.TwoVsTwo.SideOf(1));
        Assert.AreEqual(2, MatchFormat.TwoVsTwo.SideOf(2));
        Assert.AreEqual(1, MatchFormat.TwoVsTwo.SideOf(3));
        Assert.AreEqual(2, MatchFormat.TwoVsTwo.SideOf(4));
    }

    [Test]
    public void TwoVsTwo_TurnsCycleThroughAllPlayers()
    {
        var executor = TwoVsTwo();
        for (var player = 1; player <= 4; player++)
        {
            Assert.AreEqual(player, executor.State.ActivePlayer);
            Pass(executor, player);
        }
        Assert.AreEqual(1, executor.State.ActivePlayer);
    }

    [Test]
    public void PlayerWithNoUnits_IsEliminatedAndSkipped()
    {
        var executor = TwoVsTwo();
        KillAt(executor, 4);
        Pass(executor, 1);
        Assert.IsTrue(executor.State.IsEliminated(2));
        Assert.AreEqual(3, executor.State.ActivePlayer);
        Assert.IsFalse(executor.State.IsGameOver);
        Pass(executor, 3);
        Assert.AreEqual(4, executor.State.ActivePlayer);
    }

    [Test]
    public void Forfeit_InTwoVsTwo_RemovesThatPlayerOnly()
    {
        var executor = TwoVsTwo();
        Assert.IsTrue(executor.Apply(new ForfeitCommand(3)));
        Assert.IsTrue(executor.State.IsEliminated(3));
        Assert.IsNull(executor.State.GetEntity(1));
        Assert.IsFalse(executor.State.IsGameOver);
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.IsFalse(executor.Apply(new ForfeitCommand(3)));
    }

    [Test]
    public void Forfeit_ByActivePlayer_PassesTheTurnOn()
    {
        var executor = TwoVsTwo();
        Pass(executor, 1);
        Assert.IsTrue(executor.Apply(new ForfeitCommand(2)));
        Assert.AreEqual(3, executor.State.ActivePlayer);
        Pass(executor, 3);
        Assert.AreEqual(4, executor.State.ActivePlayer);
        Pass(executor, 4);
        Assert.AreEqual(1, executor.State.ActivePlayer);
    }

    [Test]
    public void TwoVsTwo_TeammatesAreAllies()
    {
        var state = TwoVsTwo().State;
        Assert.AreEqual(Occupant.Ally, Occupants.Between(state.GetEntity(0), state.GetEntity(1)));
        Assert.AreEqual(Occupant.Enemy, Occupants.Between(state.GetEntity(0), state.GetEntity(4)));
        Assert.AreEqual(Occupant.Enemy, Occupants.Between(state.GetEntity(0), state.GetEntity(24)));
    }

    [Test]
    public void TwoVsTwo_EliminatingBothEnemies_WinsForTheSide()
    {
        var executor = TwoVsTwo();
        KillAt(executor, 4);
        KillAt(executor, 24);
        Pass(executor, 1);
        Assert.AreEqual(GameOutcome.Victory, executor.State.Outcome);
        Assert.AreEqual(1, executor.State.Winner);
        Assert.IsTrue(executor.State.IsWinner(1));
        Assert.IsTrue(executor.State.IsWinner(3));
        Assert.IsFalse(executor.State.IsWinner(2));
    }

    [Test]
    public void TwoVsTwo_OneTeammateLeft_KeepsPlaying()
    {
        var executor = TwoVsTwo();
        KillAt(executor, 0);
        KillAt(executor, 4);
        Pass(executor, 1);
        Assert.IsFalse(executor.State.IsGameOver);
        Assert.AreEqual(3, executor.State.ActivePlayer);
    }

    [Test]
    public void OneVsOne_KillingTheLastEnemyUnit_Wins()
    {
        var executor = TestGame.Start(TestContent.Cheap, TestContent.Cheap);
        KillAt(executor, TestGame.Player2Position);
        Pass(executor, 1);
        Assert.AreEqual(GameOutcome.Victory, executor.State.Outcome);
        Assert.AreEqual(1, executor.State.Winner);
    }

    [Test]
    public void StartingTime_IsSetPerMatch_AndSurvivesPreview()
    {
        var executor = TurnExecutor.ForDefinition(TestGame.Map(), 300_000);
        Assert.AreEqual(300_000, executor.State.GetTimeMs(1));
        Assert.AreEqual(300_000, executor.State.GetTimeMs(2));
        var preview = executor.Preview(new EndTurnCommand(1, 1000));
        Assert.AreEqual(299_000, preview.GetTimeMs(1));
    }

    [Test]
    public void MatchSetup_RoundTripsStartingTime()
    {
        var map = TestGame.Map();
        var teams = new[]
        {
            TestGame.Team(map, TestGame.Player1Position, TestContent.Cheap),
            TestGame.Team(map, TestGame.Player2Position, TestContent.Cheap)
        };
        var setup = new MatchSetup(map.Id, new[] { "a", "b" }, teams, 1_800_000);
        Assert.IsTrue(MatchSetup.TryDecode(setup.Encode(), out var decoded));
        Assert.AreEqual(1_800_000, decoded.StartingTimeMs);
    }
}
