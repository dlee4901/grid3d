using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public class NewUnitAbilityTests
{
    private static bool _registered;

    [OneTimeSetUp]
    public void RegisterNewContent()
    {
        if (_registered) return;
        _registered = true;
        RegisterFields<EntityConfig>(typeof(NewUnitConfigs));
        RegisterFields<AbilityConfig>(typeof(NewAbilityConfigs));
        RegisterFields<StatusConfig>(typeof(NewStatusConfigs));
        RegisterFields<TerrainConfig>(typeof(NewTerrainConfigs));
        RegisterFields<GridDefinition>(typeof(NewMapConfigs));
        NewMapConfigs.Arena_7x7.Init();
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

    private static int Pos(int x, int y) => y * 8 + x;

    private static TurnExecutor StartMatch(string[] p1Units, string[] p2Units)
    {
        var map = new GridDefinition
        {
            Id = "TestArena8x8",
            DisplayName = "Test Arena 8x8",
            X = 8,
            Y = 8,
            MaxTeamCost = 16,
            RosterMode = true
        };
        map.Init();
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

    private static int HealthOf(GridState state, int pos)
    {
        var entity = state.GetEntity(pos);
        Assert.NotNull(entity, $"Expected entity at {pos}");
        Assert.IsTrue(entity.TryGetComponent<HealthComponent>(out var health));
        return health.Current;
    }

    private static int StatusCount(GridState state, int pos, string statusId)
    {
        var entity = state.GetEntity(pos);
        if (entity == null || !entity.TryGetComponent<StatusComponent>(out var statuses)) return 0;
        foreach (var status in statuses.Statuses)
            if (status.Id == statusId) return status.Count;
        return 0;
    }

    private static TerrainType TerrainAt(GridState state, int pos)
    {
        var gridPos = new GridPosition(state, pos);
        return state.TryGetTerrain(gridPos, out var terrain) ? terrain : TerrainType.Plain;
    }

    [Test]
    public void Knight_SummonShockwave_MoveCleave_AndTurnEndShield()
    {
        var executor = StartMatch(new[] { "Pirate", "Knight" }, new[] { "Knight", "Pirate" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Pirate", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(4, 4), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(3, 3), GridDirectionFacing.North)));

        Assert.AreEqual(2, HealthOf(executor.State, Pos(4, 4)));
        Assert.AreEqual(3, HealthOf(executor.State, Pos(3, 3)));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 3), "Shield"));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Pirate", Pos(4, 5), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(3, 3), new[] { Pos(3, 4) })));

        Assert.AreEqual(2, HealthOf(executor.State, Pos(4, 5)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(4, 4)));
    }

    [Test]
    public void FireMage_SummonFirebreath_MoveFireball_AndDamagedRangePassive()
    {
        var executor = StartMatch(new[] { "FireMage", "Knight" }, new[] { "Rogue", "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", Pos(6, 5), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "FireMage", Pos(3, 2), GridDirectionFacing.North)));

        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 2), "Range"));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(3, 1), GridDirectionFacing.South)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(3, 2)));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 2), "Range"));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(3, 2), new[] { Pos(3, 5) })));

        Assert.AreEqual(1, HealthOf(executor.State, Pos(6, 5)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(6, 5), "Burn"));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 5), "Range"));
    }

    [Test]
    public void WindMage_Fly_SummonGust_MoveGale_AndTailwindSpeedAura()
    {
        var executor = StartMatch(new[] { "WindMage", "Knight" }, new[] { "Knight", "Pirate" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(3, 2), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(4, 2), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "WindMage", Pos(3, 3), GridDirectionFacing.North)));

        Assert.IsNull(executor.State.GetEntity(Pos(4, 2)));
        Assert.NotNull(executor.State.GetEntity(Pos(6, 0)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(6, 0)));
        Assert.IsNull(executor.State.GetEntity(Pos(3, 2)));
        Assert.NotNull(executor.State.GetEntity(Pos(3, 0)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Pirate", Pos(0, 4), GridDirectionFacing.South)));
        var path = new[] { Pos(2, 3), Pos(1, 3) };
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveFlyOrthogonal3", Pos(3, 3), new[] { Pos(1, 3) }, path)));

        var windMage = executor.State.GetEntity(Pos(1, 3));
        Assert.AreEqual(GridDirectionFacing.West, windMage.Facing);
        Assert.NotNull(executor.State.GetEntity(Pos(0, 4)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(0, 4)));

        Assert.IsTrue(executor.Apply(new AbilityCommand(2, "MoveOrthogonal3", Pos(0, 4), new[] { Pos(0, 5) })));
        var eastPath = new[] { Pos(1, 4), Pos(1, 5) };
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveFlyOrthogonal3", Pos(1, 3), new[] { Pos(1, 5) }, eastPath)));
        Assert.AreEqual(GridDirectionFacing.North, executor.State.GetEntity(Pos(1, 5)).Facing);

        Assert.IsTrue(executor.Apply(new AbilityCommand(2, "MoveOrthogonal3", Pos(0, 5), new[] { Pos(0, 6) })));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveFlyOrthogonal3", Pos(1, 5), new[] { Pos(1, 4) })));
        Assert.AreEqual(GridDirectionFacing.South, executor.State.GetEntity(Pos(1, 4)).Facing);
    }

    [Test]
    public void WindMage_MoveGale_PushesFlankUnitStraightInFacingDirection()
    {
        var executor = StartMatch(new[] { "WindMage" }, new[] { "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "WindMage", Pos(1, 2), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(0, 4), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveFlyOrthogonal3", Pos(1, 2), new[] { Pos(1, 3) })));

        Assert.IsNull(executor.State.GetEntity(Pos(0, 4)));
        Assert.NotNull(executor.State.GetEntity(Pos(0, 6)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(0, 6)));
    }

    [Test]
    public void WaterMage_BubbleBarrier_TidalWave_AndHighTidePassive()
    {
        var executor = StartMatch(new[] { "Knight", "WaterMage" }, new[] { "Archer", "Knight", "Rogue" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(3, 1), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Archer", Pos(0, 7), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "WaterMage", Pos(1, 1), GridDirectionFacing.North)));

        Assert.AreEqual(1, StatusCount(executor.State, Pos(1, 1), "BubbleBarrierStatus"));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 1), "BubbleBarrierStatus"));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(4, 1), GridDirectionFacing.South)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 1), "BubbleBarrierStatus"));
        Assert.AreEqual(3, HealthOf(executor.State, Pos(3, 1)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(4, 1)));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonalUnlimited", Pos(1, 1), new[] { Pos(1, 3) })));
        Assert.AreEqual(TerrainType.Water, TerrainAt(executor.State, Pos(1, 3)));
        Assert.AreEqual(2, StatusCount(executor.State, Pos(1, 3), "Strength"));
        Assert.AreEqual(2, StatusCount(executor.State, Pos(1, 3), "Defense"));
        Assert.AreEqual(2, StatusCount(executor.State, Pos(1, 3), "Speed"));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", Pos(1, 5), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonalUnlimited", Pos(1, 3), new[] { Pos(1, 4) })));
        Assert.IsNull(executor.State.GetEntity(Pos(1, 5)));
    }

    [Test]
    public void EarthMage_StoneWall_PushesUnitsStraightAhead_IncludingBoardEdge_AndSpawnsStones()
    {
        var executor = StartMatch(new[] { "Knight", "EarthMage" }, new[] { "Knight", "Pirate" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(7, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(3, 3), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(7, 0), new[] { Pos(7, 1) })));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Pirate", Pos(1, 3), GridDirectionFacing.South)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "EarthMage", Pos(3, 2), GridDirectionFacing.North)));

        Assert.NotNull(executor.State.GetEntity(Pos(3, 4)));
        Assert.AreEqual("Knight", executor.State.GetEntity(Pos(3, 4)).Id);
        Assert.AreEqual(2, HealthOf(executor.State, Pos(3, 4)));

        Assert.NotNull(executor.State.GetEntity(Pos(1, 4)));
        Assert.AreEqual("Pirate", executor.State.GetEntity(Pos(1, 4)).Id);
        Assert.AreEqual(2, HealthOf(executor.State, Pos(1, 4)));

        for (var x = 1; x <= 5; x++)
        {
            var stone = executor.State.GetEntity(Pos(x, 3));
            Assert.NotNull(stone, $"Expected Stone at ({x}, 3)");
            Assert.AreEqual("Stone", stone.Id);
            Assert.AreEqual(5, HealthOf(executor.State, Pos(x, 3)));
            Assert.IsTrue(executor.State.IsUnmovable(stone));
        }
    }

    [Test]
    public void EarthMage_Boulder_DamagesPushesAndSpawnsStone()
    {
        var executor = StartMatch(new[] { "EarthMage" }, new[] { "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "EarthMage", Pos(3, 1), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(3, 4), GridDirectionFacing.South)));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(3, 1), new[] { Pos(3, 2) })));

        var enemy = executor.State.GetEntity(Pos(3, 5));
        Assert.NotNull(enemy);
        Assert.AreEqual("Knight", enemy.Id);
        Assert.AreEqual(1, HealthOf(executor.State, Pos(3, 5)));

        var stone = executor.State.GetEntity(Pos(3, 4));
        Assert.NotNull(stone);
        Assert.AreEqual("Stone", stone.Id);
    }

    [Test]
    public void IceMage_FlashFreezeStuns_FrostNovaDamagesLines_AndPermafrostSlowsAdjacent()
    {
        var executor = StartMatch(new[] { "Knight", "IceMage" }, new[] { "Rogue", "Pirate" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", Pos(3, 2), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "IceMage", Pos(3, 1), GridDirectionFacing.North)));

        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 2), "Stun"));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 1), "Stun"));
        Assert.AreEqual(-1, StatusCount(executor.State, Pos(3, 2), "Speed"));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 1), "Speed"));

        Assert.IsFalse(executor.Apply(new AbilityCommand(2, "MoveAll3", Pos(3, 2), new[] { Pos(3, 3) })));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Pirate", Pos(5, 6), GridDirectionFacing.South)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 2), "Stun"));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(3, 1), new[] { Pos(3, 0) })));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(3, 2)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 2), "Speed"));
    }

    [Test]
    public void Archer_SummonProjectile_MoveSeek_AndOnKillRange()
    {
        var executor = StartMatch(new[] { "Archer", "Knight" }, new[] { "Pirate", "Rogue" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Pirate", Pos(2, 4), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Archer", Pos(2, 1), GridDirectionFacing.North)));

        Assert.AreEqual(1, HealthOf(executor.State, Pos(2, 4)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(2, 1), "Range"));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", Pos(4, 5), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(2, 1), new[] { Pos(2, 3) })));

        Assert.IsNull(executor.State.GetEntity(Pos(2, 4)));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(2, 3), "Range"));

        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(2, 3), new[] { Pos(3, 3) })));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(3, 3), new[] { Pos(3, 5) })));
        Assert.IsNull(executor.State.GetEntity(Pos(4, 5)));
        Assert.AreEqual(2, StatusCount(executor.State, Pos(3, 5), "Range"));
    }

    [Test]
    public void PirateAndRogue_UseUpdatedMovePatterns()
    {
        var executor = StartMatch(new[] { "Pirate", "Rogue" }, new[] { "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Pirate", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(7, 7), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Rogue", Pos(4, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));

        Assert.IsFalse(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(0, 0), new[] { Pos(3, 1) })));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveAll3", Pos(4, 0), new[] { Pos(7, 3) })));
        Assert.IsTrue(executor.Apply(new EndTurnCommand(2)));
        Assert.IsFalse(executor.Apply(new AbilityCommand(1, "MoveAll3", Pos(7, 3), new[] { Pos(7, 7) })));
    }

    [Test]
    public void LightningMage_ArcFlash_SpreadsThroughUnitsAndWater_AndSurgeConsumesCharge()
    {
        var executor = StartMatch(new[] { "Knight", "LightningMage" }, new[] { "Knight", "Pirate" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(2, 3), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(0, 0), new[] { Pos(0, 1) })));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Pirate", Pos(2, 4), GridDirectionFacing.South)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "LightningMage", Pos(1, 5), GridDirectionFacing.South)));

        Assert.AreEqual(2, HealthOf(executor.State, Pos(2, 4)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(2, 3)));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(1, 5), "Charge"));

        Assert.IsTrue(executor.Apply(new AbilityCommand(2, "MoveOrthogonal3", Pos(2, 3), new[] { Pos(3, 3) })));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveTeleportOrthogonal3", Pos(1, 5), new[] { Pos(3, 4) })));

        Assert.IsNull(executor.State.GetEntity(Pos(2, 4)));
        Assert.IsNull(executor.State.GetEntity(Pos(3, 3)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 4), "Charge"));
    }

    [Test]
    public void ReorderRosterCommand_ReordersUnits_AndRoundTripsThroughCodec()
    {
        var executor = StartMatch(new[] { "Knight", "FireMage", "WindMage" }, new[] { "Knight" });

        Assert.IsTrue(executor.Apply(new ReorderRosterCommand(1, 2, 0)));
        CollectionAssert.AreEqual(new[] { "WindMage", "FireMage", "Knight" }, executor.State.GetHand(1));

        var encoded = CommandCodec.Encode(new ReorderRosterCommand(1, 2, 0));
        Assert.IsTrue(CommandCodec.TryDecode(encoded, 1, out var decoded));
        var reorder = decoded as ReorderRosterCommand;
        Assert.NotNull(reorder);
        Assert.AreEqual(2, reorder.FromIndex);
        Assert.AreEqual(0, reorder.ToIndex);
    }
}
