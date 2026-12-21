using System.Collections.Generic;
using NUnit.Framework;

public class CoreModeTests
{
    private static GridDefinition CreateCoreMap()
    {
        var map = new GridDefinition
        {
            Id = "TestCore9x9",
            DisplayName = "Test Core 9x9",
            X = 9,
            Y = 9,
            MaxTeamCost = 16,
            RosterMode = true,
            RequireSummonSource = true,
            Terrain = new List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = "Water",
                    PositionValues = new List<int> { 36, 37, 38, 39, 41, 42, 43, 44 }
                },
                new TerrainPlacement
                {
                    TerrainType = "Chasm",
                    PositionValues = new List<int> { 24, 56 }
                }
            },
            EntityStartPositions = new List<EntityStartConfig>
            {
                new EntityStartConfig
                {
                    EntityId = "Core",
                    Player = 1,
                    PositionValues = new List<int> { 0 }
                },
                new EntityStartConfig
                {
                    EntityId = "Core",
                    Player = 2,
                    PositionValues = new List<int> { 80 }
                },
                new EntityStartConfig
                {
                    EntityId = "Tree",
                    PositionValues = new List<int> { 30, 50 }
                }
            }
        };
        map.Init();
        return map;
    }

    [SetUp]
    public void Setup()
    {
        ContentRegistry.RegisterAll();
    }

    [Test]
    public void CoreMap_StartsWithPlayerCoresInLeftCornersAndNoCaptureZone()
    {
        var state = new GridState(CreateCoreMap());

        Assert.IsFalse(state.Definition.HasCaptureTiles);
        Assert.AreEqual(9, state.X);
        Assert.AreEqual(9, state.Y);
        Assert.IsTrue(state.Definition.IsSymmetric);

        var p1Core = state.GetEntity(0);
        var p2Core = state.GetEntity(80);
        var tree1 = state.GetEntity(30);
        var tree2 = state.GetEntity(50);

        Assert.IsNotNull(p1Core);
        Assert.AreEqual("Core", p1Core.Id);
        Assert.IsTrue(state.IsOwnedBy(p1Core, 1));
        Assert.IsTrue(p1Core.TryGetComponent<HealthComponent>(out var p1Hp));
        Assert.AreEqual(15, p1Hp.Current);

        Assert.IsNotNull(p2Core);
        Assert.AreEqual("Core", p2Core.Id);
        Assert.IsTrue(state.IsOwnedBy(p2Core, 2));
        Assert.IsTrue(p2Core.TryGetComponent<HealthComponent>(out var p2Hp));
        Assert.AreEqual(15, p2Hp.Current);

        Assert.IsNotNull(tree1);
        Assert.AreEqual("Tree", tree1.Id);
        Assert.IsNotNull(tree2);
        Assert.AreEqual("Tree", tree2.Id);
        Assert.AreEqual(Occupant.Neutral, Occupants.Between(p1Core, tree1));

        Assert.IsTrue(state.IsChasm(new GridPosition(state, (2, 6))));
        Assert.IsTrue(state.IsChasm(new GridPosition(state, (6, 2))));
        for (var x = 0; x < 9; x++)
        {
            var isCenter = x == 4;
            Assert.AreEqual(!isCenter, state.IsWater(new GridPosition(state, (x, 4))));
        }
    }

    [Test]
    public void CoreDeath_LosesGameImmediately()
    {
        var state = new GridState(CreateCoreMap());
        var p1Core = state.GetEntity(0);
        var p2Core = state.GetEntity(80);

        state.Kill(p1Core, p2Core, 1);
        state.Triggers.Resolve();

        Assert.IsTrue(state.IsGameOver);
        Assert.AreEqual(GameOutcome.Victory, state.Outcome);
        Assert.AreEqual(2, state.Winner);
        Assert.IsTrue(state.IsEliminated(1));
    }

    [Test]
    public void CorePassive_CannotBeTargetedByAlliesOrMoved()
    {
        var state = new GridState(CreateCoreMap());
        var p1Core = state.GetEntity(0);

        IdRegistry<EntityConfig>.TryGet("WaterMage", out var waterMageConfig);
        IdRegistry<EntityConfig>.TryGet("Knight", out var knightConfig);

        var waterMage = state.Definition.CreateEntity(waterMageConfig, 1);
        var allyKnight = state.Definition.CreateEntity(knightConfig, 1);
        var enemyKnight = state.Definition.CreateEntity(knightConfig, 2);

        state.SetEntityPosition(new GridPosition(state, (1, 0)), waterMage);
        state.SetEntityPosition(new GridPosition(state, (2, 0)), allyKnight);
        state.SetEntityPosition(new GridPosition(state, (0, 1)), enemyKnight);

        Assert.IsTrue(state.IsUnmovable(p1Core));
        Assert.IsTrue(state.IsUntargetableBy(p1Core, waterMage));
        Assert.IsFalse(state.IsUntargetableBy(p1Core, enemyKnight));

        var allySeek = new SeekTargeting
        {
            Range = GridSelection.Steps(GridDirection.Orthogonal, 2),
            Filter = Occupant.Ally,
            Rule = SeekTargeting.SeekRule.Closest
        };
        var picked = allySeek.Pick(new GridSource(state, waterMage.Position, waterMage));
        Assert.AreSame(allyKnight, picked);

        var push = new PushEffect
        {
            Relation = Occupant.Occupied,
            Distance = 1
        };
        var ctx = new EffectContext(new GridSource(state, enemyKnight.Position, enemyKnight), null)
            .At(p1Core.Position, p1Core, 1, GridDirection.South);
        push.Apply(ctx);
        Assert.AreEqual(0, p1Core.Position.Dim1);

        var allyDamage = new DamageEffect
        {
            Relation = Occupant.Occupied,
            Amount = 2
        };
        var allyDamageCtx = new EffectContext(new GridSource(state, waterMage.Position, waterMage), null)
            .At(p1Core.Position, p1Core, 1, GridDirection.West);
        Assert.IsTrue(allyDamage.Affects(allyDamageCtx));
        allyDamage.Apply(allyDamageCtx);
        p1Core.TryGetComponent<HealthComponent>(out var hp);
        Assert.AreEqual(13, hp.Current);
    }

    [Test]
    public void CoreSummonPassives_ExpandAllySummonsAndBlockEnemySummonsAtStaticRange()
    {
        var state = new GridState(CreateCoreMap());

        Assert.IsTrue(state.IsSummonAllowed(1, new GridPosition(state, (1, 0))));
        Assert.IsTrue(state.IsSummonAllowed(1, new GridPosition(state, (2, 2))));
        Assert.IsFalse(state.IsSummonAllowed(1, new GridPosition(state, (3, 0))));

        Assert.IsTrue(state.IsSummonBlocked(2, new GridPosition(state, (2, 2))));
        Assert.IsFalse(state.IsSummonBlocked(2, new GridPosition(state, (3, 0))));
        Assert.IsTrue(state.IsSummonBlocked(1, new GridPosition(state, (6, 6))));
        Assert.IsFalse(state.IsSummonBlocked(1, new GridPosition(state, (5, 8))));

        Assert.IsTrue(state.IsSummonAllowed(2, new GridPosition(state, (6, 6))));
        Assert.IsFalse(state.IsSummonAllowed(2, new GridPosition(state, (5, 8))));

        state.AdvanceTurn();
        Assert.IsFalse(state.IsSummonAllowed(2, new GridPosition(state, (5, 8))));

        state.AdvanceTurn();
        Assert.IsTrue(state.IsSummonAllowed(1, new GridPosition(state, (3, 0))));
        Assert.IsTrue(state.IsSummonAllowed(1, new GridPosition(state, (3, 3))));
        Assert.IsFalse(state.IsSummonAllowed(1, new GridPosition(state, (4, 0))));
        Assert.IsFalse(state.IsSummonBlocked(2, new GridPosition(state, (3, 0))));
    }

    [Test]
    public void SeekTargeting_EnemyFilterPrioritizesEnemiesThenNeutral_AllyFilterIgnoresNeutral()
    {
        var state = new GridState(NewMapConfigs.Arena_7x7);

        IdRegistry<EntityConfig>.TryGet("Archer", out var archerConfig);
        IdRegistry<EntityConfig>.TryGet("Knight", out var knightConfig);
        IdRegistry<EntityConfig>.TryGet("Tree", out var treeConfig);

        var archer = state.Definition.CreateEntity(archerConfig, 1);
        var tree = state.Definition.CreateEntity(treeConfig, 0);
        var enemy = state.Definition.CreateEntity(knightConfig, 2);

        state.SetEntityPosition(new GridPosition(state, (4, 3)), archer);
        state.SetEntityPosition(new GridPosition(state, (4, 4)), tree);

        var enemySeek = new SeekTargeting
        {
            Range = GridSelection.Steps(GridDirection.Orthogonal, 2),
            Filter = Occupant.Enemy,
            Rule = SeekTargeting.SeekRule.LowestHealth
        };
        var allySeek = new SeekTargeting
        {
            Range = GridSelection.Steps(GridDirection.Orthogonal, 2),
            Filter = Occupant.Ally,
            Rule = SeekTargeting.SeekRule.Closest
        };

        Assert.IsNull(allySeek.Pick(new GridSource(state, archer.Position, archer)));
        Assert.AreSame(tree, enemySeek.Pick(new GridSource(state, archer.Position, archer)));

        state.SetEntityPosition(new GridPosition(state, (5, 3)), enemy);
        Assert.AreSame(enemy, enemySeek.Pick(new GridSource(state, archer.Position, archer)));
    }

    [Test]
    public void SummonedStructure_BelongsToCasterTeam()
    {
        var state = new GridState(NewMapConfigs.Arena_7x7);
        IdRegistry<EntityConfig>.TryGet("Stone", out var stoneConfig);
        IdRegistry<EntityConfig>.TryGet("Knight", out var knightConfig);

        var p1Stone = state.Definition.CreateEntity(stoneConfig, 1);
        var p1Knight = state.Definition.CreateEntity(knightConfig, 1);
        var p2Knight = state.Definition.CreateEntity(knightConfig, 2);

        state.SetEntityPosition(new GridPosition(state, (1, 1)), p1Stone);
        state.SetEntityPosition(new GridPosition(state, (1, 2)), p1Knight);
        state.SetEntityPosition(new GridPosition(state, (2, 1)), p2Knight);

        Assert.IsTrue(state.IsOwnedBy(p1Stone, 1));
        Assert.AreEqual(Occupant.Ally, Occupants.Between(p1Knight, p1Stone));
        Assert.AreEqual(Occupant.Enemy, Occupants.Between(p2Knight, p1Stone));
    }
}
