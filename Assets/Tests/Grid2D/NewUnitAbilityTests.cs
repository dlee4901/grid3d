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

    private static int Pos(int x, int y) => y * 8 + x;

    private static TurnExecutor StartMatch(string[] p1Units, string[] p2Units)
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
        var executor = StartMatch(new[] { "Knight", "Knight" }, new[] { "Knight", "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(4, 4), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(3, 3), GridDirectionFacing.North)));

        Assert.AreEqual(2, HealthOf(executor.State, Pos(4, 4)));
        Assert.AreEqual(3, HealthOf(executor.State, Pos(3, 3)));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 3), "Shield"));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(4, 5), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(3, 3), new[] { Pos(3, 4) })));

        Assert.AreEqual(2, HealthOf(executor.State, Pos(4, 5)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(4, 4)));
    }

    [Test]
    public void FireMage_SummonFirebreath_MoveFireball_AndPassiveBlaze()
    {
        var executor = StartMatch(new[] { "Fire Mage", "Knight" }, new[] { "Knight", "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(3, 4), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Fire Mage", Pos(3, 2), GridDirectionFacing.North)));

        Assert.AreEqual(1, HealthOf(executor.State, Pos(3, 4)));
        Assert.AreEqual(TerrainType.Burning, TerrainAt(executor.State, Pos(3, 3)));
        Assert.AreEqual(TerrainType.Burning, TerrainAt(executor.State, Pos(2, 4)));
        Assert.AreEqual(TerrainType.Burning, TerrainAt(executor.State, Pos(3, 4)));
        Assert.AreEqual(TerrainType.Burning, TerrainAt(executor.State, Pos(4, 4)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(5, 3), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(3, 2), new[] { Pos(3, 3) })));

        Assert.IsNull(executor.State.GetEntity(Pos(3, 4)));
        Assert.AreEqual(TerrainType.Burning, TerrainAt(executor.State, Pos(3, 4)));
        Assert.AreEqual(3, HealthOf(executor.State, Pos(3, 3)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 3), "Burn"));
        var fireMage = executor.State.GetEntity(Pos(3, 3));
        fireMage.TryGetComponent<AbilityComponent>(out var abilities);
        Assert.AreEqual(1, abilities.Dictionary["FireMageMove"].Cooldown);
    }

    [Test]
    public void WindMage_Fly_SummonGust_MoveGale_AndTailwindSpeedAura()
    {
        var executor = StartMatch(new[] { "WindMage", "Knight" }, new[] { "Knight", "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(3, 2), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(4, 2), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "WindMage", Pos(3, 3), GridDirectionFacing.North)));

        Assert.IsNull(executor.State.GetEntity(Pos(4, 2)));
        Assert.NotNull(executor.State.GetEntity(Pos(6, 0)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(6, 0)));
        Assert.IsNull(executor.State.GetEntity(Pos(3, 2)));
        Assert.NotNull(executor.State.GetEntity(Pos(3, 0)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(0, 4), GridDirectionFacing.South)));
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
        var executor = StartMatch(new[] { "Knight", "WaterMage" }, new[] { "Knight", "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(3, 2), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(3, 5), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "WaterMage", Pos(3, 1), GridDirectionFacing.North)));

        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 1), "BubbleBarrierStatus"));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 2), "BubbleBarrierStatus"));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(4, 2), GridDirectionFacing.South)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 2), "BubbleBarrierStatus"));
        Assert.AreEqual(3, HealthOf(executor.State, Pos(3, 2)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(4, 2)));
        Assert.AreEqual(TerrainType.Wet, TerrainAt(executor.State, Pos(3, 2)));
        Assert.AreEqual(TerrainType.Wet, TerrainAt(executor.State, Pos(3, 1)));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonalUnlimited", Pos(3, 1), new[] { Pos(5, 1) })));
        Assert.AreEqual(TerrainType.Wet, TerrainAt(executor.State, Pos(6, 1)));
        Assert.AreEqual(TerrainType.Wet, TerrainAt(executor.State, Pos(7, 1)));
    }

    [Test]
    public void EarthMage_StoneWall_PushesUnitsStraightAhead_IncludingBoardEdge_AndSpawnsStones()
    {
        var executor = StartMatch(new[] { "Knight", "EarthMage" }, new[] { "Knight", "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(7, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(2, 3), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(7, 0), new[] { Pos(7, 1) })));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(0, 3), GridDirectionFacing.South)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "EarthMage", Pos(2, 2), GridDirectionFacing.North)));

        Assert.NotNull(executor.State.GetEntity(Pos(2, 4)));
        Assert.AreEqual("Knight", executor.State.GetEntity(Pos(2, 4)).Id);
        Assert.AreEqual(2, HealthOf(executor.State, Pos(2, 4)));

        Assert.NotNull(executor.State.GetEntity(Pos(0, 4)));
        Assert.AreEqual("Knight", executor.State.GetEntity(Pos(0, 4)).Id);
        Assert.AreEqual(2, HealthOf(executor.State, Pos(0, 4)));

        for (var x = 0; x <= 4; x++)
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
    public void IceMage_FlashFreezeStuns_FrostNovaDamagesLines_AndPermafrostFreezes()
    {
        var executor = StartMatch(new[] { "Knight", "IceMage" }, new[] { "Knight", "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", Pos(0, 0), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(3, 4), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "IceMage", Pos(3, 3), GridDirectionFacing.North)));

        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 4), "Stun"));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 3), "Stun"));
        Assert.AreEqual(TerrainType.Freezing, TerrainAt(executor.State, Pos(3, 4)));

        Assert.IsFalse(executor.Apply(new AbilityCommand(2, "MoveOrthogonal3", Pos(3, 4), new[] { Pos(3, 5) })));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(5, 5), GridDirectionFacing.South)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(3, 4), "Stun"));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(3, 4), "Frost"));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", Pos(3, 3), new[] { Pos(3, 2) })));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(3, 4)));
    }

    [Test]
    public void LightningMage_ArcFlash_SpreadsThroughUnitsAndWater_AndSurgeConsumesCharge()
    {
        var executor = StartMatch(new[] { "WaterMage", "LightningMage" }, new[] { "Knight", "Knight" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "WaterMage", Pos(2, 2), GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(3, 3), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonalUnlimited", Pos(2, 2), new[] { Pos(2, 3) })));
        Assert.AreEqual(TerrainType.Wet, TerrainAt(executor.State, Pos(2, 4)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", Pos(3, 4), GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "LightningMage", Pos(2, 5), GridDirectionFacing.South)));

        Assert.AreEqual(2, HealthOf(executor.State, Pos(3, 4)));
        Assert.AreEqual(2, HealthOf(executor.State, Pos(3, 3)));
        Assert.AreEqual(1, StatusCount(executor.State, Pos(2, 5), "Charge"));

        Assert.IsTrue(executor.Apply(new AbilityCommand(2, "MoveOrthogonal3", Pos(3, 3), new[] { Pos(3, 2) })));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveTeleportOrthogonal3", Pos(2, 5), new[] { Pos(4, 4) })));

        Assert.IsNull(executor.State.GetEntity(Pos(3, 4)));
        Assert.AreEqual(0, StatusCount(executor.State, Pos(4, 4), "Charge"));
    }

    [Test]
    public void ReorderRosterCommand_ReordersUnits_AndRoundTripsThroughCodec()
    {
        var executor = StartMatch(new[] { "Knight", "Fire Mage", "WindMage", "IceMage" }, new[] { "Knight" });

        Assert.IsTrue(executor.Apply(new ReorderRosterCommand(1, 3, 0)));
        CollectionAssert.AreEqual(new[] { "IceMage", "Knight", "Fire Mage", "WindMage" }, executor.State.GetRoster(1));

        var encoded = CommandCodec.Encode(new ReorderRosterCommand(1, 3, 0));
        Assert.IsTrue(CommandCodec.TryDecode(encoded, 1, out var decoded));
        var reorder = decoded as ReorderRosterCommand;
        Assert.NotNull(reorder);
        Assert.AreEqual(3, reorder.FromIndex);
        Assert.AreEqual(0, reorder.ToIndex);
    }
}
