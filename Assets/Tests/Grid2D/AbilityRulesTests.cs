using NUnit.Framework;

public class AbilityRulesTests
{
    [SetUp]
    public void ResetCounters() => TestContent.ResetCounters();

    private static AbilityCommand SwingAt(int target) => new(1, TestContent.Axe, TestGame.Player1Position, new[] { target });

    private static int HealthAt(TurnExecutor executor, int position)
    {
        executor.State.GetEntity(position).TryGetComponent<HealthComponent>(out var health);
        return health.Current;
    }

    private static Ability AxeOf(TurnExecutor executor) => TestGame.FirstAbilityAt(executor.State, TestGame.Player1Position);

    [Test]
    public void Axe_Adjacent_Deals5()
    {
        var executor = TestGame.Start(TestContent.Axe, TestContent.Tough, player2Position: 1);
        Assert.IsTrue(executor.Apply(SwingAt(1)));
        Assert.AreEqual(5, HealthAt(executor, 1));
        Assert.AreEqual(2, executor.State.ActivePlayer);
    }

    [Test]
    public void Axe_Far_Deals3()
    {
        var executor = TestGame.Start(TestContent.Axe, TestContent.Tough, player2Position: 3);
        Assert.IsTrue(executor.Apply(SwingAt(3)));
        Assert.AreEqual(7, HealthAt(executor, 3));
    }

    [Test]
    public void OneAbilityPerTurn_SecondCastRejected()
    {
        var executor = TestGame.Start(TestContent.Poke, TestContent.Cheap);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Poke, TestGame.Player1Position, new[] { 1 })));
        Assert.AreEqual(2, executor.State.ActivePlayer);
        Assert.IsFalse(executor.Apply(new AbilityCommand(1, TestContent.Poke, TestGame.Player1Position, new[] { 1 })));
    }

    [Test]
    public void OneAbilityPerTurn_ResetsNextTurn()
    {
        var executor = TestGame.Start(TestContent.Poke, TestContent.Cheap);
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Poke, TestGame.Player1Position, new[] { 1 })));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, TestContent.Poke, TestGame.Player1Position, new[] { 1 })));
    }
}
