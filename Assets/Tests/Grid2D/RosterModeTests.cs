using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public class RosterModeTests
{
    private static bool _registered;

    [OneTimeSetUp]
    public void RegisterNewContent()
    {
        if (_registered) return;
        _registered = true;
        RegisterFields<EntityConfig>(typeof(NewUnitConfigs));
        RegisterFields<AbilityConfig>(typeof(NewAbilityConfigs));
        RegisterFields<GridDefinition>(typeof(NewMapConfigs));
        NewMapConfigs.Arena_8x8.Init();
    }

    private static void RegisterFields<T>(System.Type container) where T : INameId
    {
        foreach (var field in container.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!typeof(T).IsAssignableFrom(field.FieldType)) continue;
            if (field.GetValue(null) is not T config) continue;
            if (!IdRegistry<T>.TryGet(config.Id, out _)) IdRegistry<T>.Register(config);
        }
    }

    private static TurnExecutor StartRosterMatch(string[] p1Units, string[] p2Units)
    {
        var map = NewMapConfigs.Arena_8x8;
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, RosterTeam("P1", map.Id, p1Units)));
        executor.Apply(new LoadTeamCommand(2, RosterTeam("P2", map.Id, p2Units)));
        executor.Apply(new SpawnTeamsCommand());
        return executor;
    }

    private static TeamData RosterTeam(string id, string mapId, string[] unitIds)
    {
        var placements = new List<(int, string)>();
        foreach (var unitId in unitIds) placements.Add((SavedUnit.Unplaced, unitId));
        return new TeamData(id, mapId, placements);
    }

    [Test]
    public void SpawnTeams_PopulatesSingleUseRosters_AndGrantsOneActionPoint()
    {
        var executor = StartRosterMatch(new[] { "Knight", "Archer" }, new[] { "Rogue", "Paladin" });
        var state = executor.State;

        Assert.AreEqual(0, state.ResolutionOrder.Entities.Count);
        CollectionAssert.AreEqual(new[] { "Knight", "Archer" }, state.GetRoster(1));
        CollectionAssert.AreEqual(new[] { "Rogue", "Paladin" }, state.GetRoster(2));
        Assert.AreEqual(1, state.ActivePlayer);
        Assert.AreEqual(1, state.ActionPoints);
        Assert.IsFalse(state.IsGameOver);
    }

    [Test]
    public void EndTurnCommand_IsRejectedInRosterMode()
    {
        var executor = StartRosterMatch(new[] { "Knight" }, new[] { "Rogue" });
        Assert.IsFalse(executor.Apply(new EndTurnCommand(1)));
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.AreEqual(1, executor.State.ActionPoints);
    }

    [Test]
    public void SummonUnit_ConsumesRosterAndActionPoint_SetsFacing_AndPassesTurn()
    {
        var executor = StartRosterMatch(new[] { "Knight", "Archer" }, new[] { "Rogue" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 10)));
        var knight = executor.State.GetEntity(10);
        Assert.NotNull(knight);
        Assert.AreEqual(GridDirectionFacing.North, knight.Facing);
        CollectionAssert.AreEqual(new[] { "Archer" }, executor.State.GetRoster(1));
        Assert.AreEqual(2, executor.State.ActivePlayer);
        Assert.AreEqual(1, executor.State.ActionPoints);

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", 50)));
        var rogue = executor.State.GetEntity(50);
        Assert.NotNull(rogue);
        Assert.AreEqual(GridDirectionFacing.South, rogue.Facing);
        Assert.AreEqual(0, executor.State.GetRoster(2).Count);
        Assert.AreEqual(1, executor.State.ActivePlayer);
    }

    [Test]
    public void BonusActionSquare_GrantsExtraActionPointAtTurnStart()
    {
        var executor = StartRosterMatch(new[] { "Knight", "Archer" }, new[] { "Paladin", "Rogue" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 25)));
        Assert.AreEqual(2, executor.State.ActivePlayer);
        Assert.AreEqual(1, executor.State.ActionPoints);

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Paladin", 50)));
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.AreEqual(2, executor.State.ActionPoints);

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Archer", 10)));
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.AreEqual(1, executor.State.ActionPoints);

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal2", 10, new[] { 18 })));
        Assert.AreEqual(2, executor.State.ActivePlayer);
    }

    [Test]
    public void SummonUnit_TriggersOnSummonEffect()
    {
        var executor = StartRosterMatch(new[] { "Knight", "Archer" }, new[] { "Rogue", "Paladin" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Archer", 27)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", 35)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 34)));

        Assert.IsNull(executor.State.GetEntity(35));
        Assert.NotNull(executor.State.GetEntity(36));
    }

    [Test]
    public void OrthogonalMove_UpdatesFacingToFinalStep_AndTriggersOnMove()
    {
        var executor = StartRosterMatch(new[] { "Rogue", "Knight" }, new[] { "Paladin" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Rogue", 18)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Paladin", 28)));

        var path = new[] { 26, 27 };
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", 18, new[] { 27 }, path)));

        var rogue = executor.State.GetEntity(27);
        Assert.NotNull(rogue);
        Assert.AreEqual(GridDirectionFacing.East, rogue.Facing);
        Assert.AreEqual(2, executor.State.ActivePlayer);

        var paladin = executor.State.GetEntity(28);
        Assert.NotNull(paladin);
        paladin.TryGetComponent<HealthComponent>(out var health);
        Assert.AreEqual(3, health.Current);
    }

    [Test]
    public void DiagonalMove_PreservesFourWayFacing()
    {
        var executor = StartRosterMatch(new[] { "WindMage" }, new[] { "Paladin" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "WindMage", 18)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Paladin", 50)));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveDiagonal2", 18, new[] { 27 })));

        var mage = executor.State.GetEntity(27);
        Assert.NotNull(mage);
        Assert.AreEqual(GridDirectionFacing.North, mage.Facing);
    }

    [Test]
    public void WindupAbility_TelegraphsWhileCountingDown_ThenTriggers()
    {
        var executor = StartRosterMatch(new[] { "FireMage", "Knight" }, new[] { "Paladin", "Rogue" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "FireMage", 18)));
        var caster = executor.State.GetEntity(18);
        caster.TryGetComponent<AbilityComponent>(out var abilities);
        var meteor = abilities.Dictionary["FireMageTurnEnd"];
        Assert.IsTrue(meteor.IsWindingUp);
        Assert.AreEqual(1, meteor.WindupRemaining);

        var telegraphed = executor.State.GetTelegraphedPositions(includeTurnEnd: false);
        Assert.IsTrue(telegraphed.Contains(new GridPosition(executor.State, 26)));
        Assert.IsTrue(telegraphed.Contains(new GridPosition(executor.State, 34)));
        Assert.IsTrue(telegraphed.Contains(new GridPosition(executor.State, 42)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Paladin", 34)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 10)));

        var paladin = executor.State.GetEntity(34);
        paladin.TryGetComponent<HealthComponent>(out var health);
        Assert.AreEqual(3, health.Current);
        Assert.IsFalse(meteor.IsWindingUp);
    }

    [Test]
    public void PirateMove_PullsTargetCloser()
    {
        var executor = StartRosterMatch(new[] { "Pirate" }, new[] { "Rogue" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Pirate", 10)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", 42)));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveLinear2", 10, new[] { 18 })));

        Assert.IsNull(executor.State.GetEntity(42));
        Assert.NotNull(executor.State.GetEntity(26));
    }

    [Test]
    public void Elimination_RequiresBothBoardAndRosterEmpty()
    {
        var executor = StartRosterMatch(new[] { "Rogue" }, new[] { "Bomber", "Paladin" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Rogue", 25)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Bomber", 27)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", 25, new[] { 26 })));

        Assert.IsNull(executor.State.GetEntity(27));
        Assert.IsFalse(executor.State.IsGameOver);
        Assert.IsFalse(executor.State.IsEliminated(2));
        CollectionAssert.AreEqual(new[] { "Paladin" }, executor.State.GetRoster(2));
    }

    [Test]
    public void SummonUnitCommand_RoundTripsThroughCommandCodec()
    {
        var original = new SummonUnitCommand(1, "Knight", 27, 450);
        var encoded = CommandCodec.Encode(original);
        Assert.IsTrue(CommandCodec.TryDecode(encoded, 1, out var decoded));
        var summon = decoded as SummonUnitCommand;
        Assert.NotNull(summon);
        Assert.AreEqual(1, summon.IssuingPlayer);
        Assert.AreEqual("Knight", summon.UnitId);
        Assert.AreEqual(27, summon.TargetPosition);
        Assert.AreEqual(450, summon.ElapsedMs);
    }

    [Test]
    public void NewAbilityDescriptions_PassValidation()
    {
        foreach (var field in typeof(NewAbilityConfigs).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is not AbilityConfig config) continue;
            var issues = new List<string>(Descriptions.Validate(config));
            Assert.IsEmpty(issues, $"Ability '{config.Id}' has description issues: {string.Join(", ", issues)}");
        }
    }
}
