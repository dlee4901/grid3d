using NUnit.Framework;

public class ActionEconomyTests
{
    private static string Move => NewAbilityConfigs.MoveOrthogonal3.Id;

    private static bool Cast(TurnExecutor executor, string ability, int source, int target, bool autoEndTurn = true)
        => executor.Apply(new AbilityCommand(1, ability, source, new[] { target }, autoEndTurn: autoEndTurn));

    private static TurnExecutor StartTwoUnits()
        => TestGame.StartOn(3, 3, new[] { (0, TestContent.GroundedKit), (2, TestContent.GroundedKit) },
                            new[] { (7, TestContent.Tough) });

    [Test]
    public void EachUnitActsOncePerTurn()
    {
        var executor = StartTwoUnits();
        Assert.IsTrue(Cast(executor, Move, 0, 3));
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.IsTrue(executor.State.HasActed(executor.State.GetEntity(3)));
        Assert.IsFalse(Cast(executor, Move, 3, 6));
        Assert.IsTrue(Cast(executor, Move, 2, 5));
        Assert.AreEqual(2, executor.State.ActivePlayer);
    }

    [Test]
    public void ActedUnitsResetNextTurn()
    {
        var executor = StartTwoUnits();
        Assert.IsTrue(Cast(executor, Move, 0, 3));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.IsFalse(executor.State.HasActed(executor.State.GetEntity(3)));
        Assert.IsTrue(Cast(executor, Move, 3, 6));
    }

    [Test]
    public void WithoutAutoEndTurn_TurnWaitsForEndTurn()
    {
        var executor = StartTwoUnits();
        Assert.IsTrue(Cast(executor, Move, 0, 3, autoEndTurn: false));
        Assert.IsTrue(Cast(executor, Move, 2, 5, autoEndTurn: false));
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.AreEqual(0, executor.State.GetAvailableEntityPositions().Count);
        Assert.IsTrue(executor.Apply(new EndTurnCommand(1)));
        Assert.AreEqual(2, executor.State.ActivePlayer);
    }

    [Test]
    public void EndTurn_EndsEarly()
    {
        var executor = StartTwoUnits();
        Assert.IsTrue(Cast(executor, Move, 0, 3));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(1, 1000)));
        Assert.AreEqual(2, executor.State.ActivePlayer);
        Assert.AreEqual(GridState.DefaultStartingTimeMs - 1000, executor.State.GetTimeMs(1));
    }

    [Test]
    public void EndTurn_OffTurn_IsRejected()
    {
        var executor = StartTwoUnits();
        Assert.IsFalse(executor.Apply(new EndTurnCommand(2)));
    }
}
