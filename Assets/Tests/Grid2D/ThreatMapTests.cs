using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public class ThreatMapTests
{
    private static GridState Start(string enemyKit)
        => TestGame.StartOn(5, 1, new[] { (0, TestContent.Tough) }, new[] { (4, enemyKit) }).State;

    private static bool Threatened(GridState state, int position)
        => ThreatMap.For(state, 1).Contains(new GridPosition(state, position));

    [Test]
    public void EnemyAttack_ThreatensItsReach()
    {
        var state = Start(TestContent.Hit3);
        Assert.IsTrue(Threatened(state, 3));
        Assert.IsFalse(Threatened(state, 2));
    }

    [Test]
    public void OwnUnits_DoNotThreatenTheirPlayer()
    {
        var state = Start(TestContent.Hit3);
        Assert.IsFalse(ThreatMap.For(state, 2).Contains(new GridPosition(state, 3)));
    }

    [Test]
    public void MoveThenAttack_BlockedWithoutKeyword_DoesNotExtendReach()
    {
        var state = Start(TestContent.GroundedKit);
        Assert.IsTrue(Threatened(state, 3));
        Assert.IsFalse(Threatened(state, 2));
    }

    [Test]
    public void OpenerMove_ThenAttack_ExtendsReach()
    {
        var state = Start(TestContent.LeadKit);
        Assert.IsTrue(Threatened(state, 2));
    }

    [Test]
    public void RogueBackstab_DoesNotAllowBacktrackingOrWaterExitForArrivalFacing()
    {
        RegisterNewContent();
        var map = new GridDefinition
        {
            Id = "TestThreatArena7x7",
            DisplayName = "Test Threat Arena 7x7",
            X = 7,
            Y = 7,
            MaxTeamCost = 16,
            RosterMode = true,
            Terrain = new List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = "Water",
                    PositionValues = new List<int>
                    {
                        21
                    }
                },
                new TerrainPlacement
                {
                    TerrainType = "Chasm",
                    PositionValues = new List<int>
                    {
                        16,
                        18,
                        30,
                        32
                    }
                }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, new TeamData("P1", map.Id, new List<(int, string)>
        {
            (SavedUnit.Unplaced, "Knight")
        })));
        executor.Apply(new LoadTeamCommand(2, new TeamData("P2", map.Id, new List<(int, string)>
        {
            (SavedUnit.Unplaced, "Rogue")
        })));
        executor.Apply(new SpawnTeamsCommand());
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 6, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", 28, GridDirectionFacing.South)));

        var state = executor.State;
        var rogue = state.GetEntity(28);
        Assert.NotNull(rogue);
        var threat = ThreatMap.ForUnit(state, rogue);

        Assert.IsFalse(threat.Contains(new GridPosition(state, 36)));
        Assert.IsFalse(threat.Contains(new GridPosition(state, 28)));
        Assert.IsTrue(threat.Contains(new GridPosition(state, 22)));
    }

    [Test]
    public void ArcherQuickShot_BlockedByTree_DoesNotThreatenBehindTree()
    {
        RegisterNewContent();
        var map = new GridDefinition
        {
            Id = "TestThreatArcherTree7x7",
            DisplayName = "Test Threat Archer Tree 7x7",
            X = 7,
            Y = 7,
            MaxTeamCost = 16,
            RosterMode = true,
            Terrain = new List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = "Chasm",
                    PositionValues = new List<int>
                    {
                        16,
                        18,
                        30,
                        32
                    }
                }
            },
            EntityStartPositions = new List<EntityStartConfig>
            {
                new EntityStartConfig
                {
                    EntityId = "Tree",
                    PositionValues = new List<int>
                    {
                        10,
                        38
                    }
                }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, new TeamData("P1", map.Id, new List<(int, string)>
        {
            (SavedUnit.Unplaced, "Knight")
        })));
        executor.Apply(new LoadTeamCommand(2, new TeamData("P2", map.Id, new List<(int, string)>
        {
            (SavedUnit.Unplaced, "Archer")
        })));
        executor.Apply(new SpawnTeamsCommand());
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 7, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Archer", 1, GridDirectionFacing.North)));

        var state = executor.State;
        var archer = state.GetEntity(1);
        Assert.NotNull(archer);
        var threat = ThreatMap.ForUnit(state, archer);

        Assert.IsTrue(threat.Contains(new GridPosition(state, 10)));
        Assert.IsFalse(threat.Contains(new GridPosition(state, 11)));
        Assert.IsFalse(threat.Contains(new GridPosition(state, 12)));
    }

    [Test]
    public void GridState_Clone_MatchesHashAndIsolatesMutations()
    {
        RegisterNewContent();
        var map = new GridDefinition
        {
            Id = "TestCloneArena7x7",
            DisplayName = "Test Clone Arena 7x7",
            X = 7,
            Y = 7,
            MaxTeamCost = 16,
            RosterMode = true,
            Terrain = new List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = "Water",
                    PositionValues = new List<int>
                    {
                        21
                    }
                }
            },
            EntityStartPositions = new List<EntityStartConfig>
            {
                new EntityStartConfig
                {
                    EntityId = "Tree",
                    PositionValues = new List<int>
                    {
                        10
                    }
                }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, new TeamData("P1", map.Id, new List<(int, string)>
        {
            (SavedUnit.Unplaced, "Knight")
        })));
        executor.Apply(new LoadTeamCommand(2, new TeamData("P2", map.Id, new List<(int, string)>
        {
            (SavedUnit.Unplaced, "Archer")
        })));
        executor.Apply(new SpawnTeamsCommand());
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 7, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Archer", 1, GridDirectionFacing.North)));

        var original = executor.State;
        var originalHash = original.ComputeHash();
        var clone = original.Clone();

        Assert.AreEqual(originalHash, clone.ComputeHash());

        var cloneArcher = clone.GetEntityByUid(original.GetEntity(1).Uid);
        Assert.NotNull(cloneArcher);
        Assert.IsTrue(clone.ChangeEntityPosition(cloneArcher.Position, new GridPosition(clone, 2)));

        Assert.AreEqual(originalHash, original.ComputeHash());
        Assert.NotNull(original.GetEntity(1));
        Assert.IsNull(clone.GetEntity(1));
        Assert.NotNull(clone.GetEntity(2));
    }

    [Test]
    public void SniperTelegraph_ClippedByBlocker_MatchesPositionsAndLines()
    {
        RegisterNewContent();
        var map = new GridDefinition
        {
            Id = "TestSniperTelegraph7x7",
            DisplayName = "Test Sniper Telegraph 7x7",
            X = 7,
            Y = 7,
            MaxTeamCost = 16,
            RosterMode = true
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, new TeamData("P1", map.Id, new List<(int, string)>
        {
            (SavedUnit.Unplaced, "Sniper")
        })));
        executor.Apply(new LoadTeamCommand(2, new TeamData("P2", map.Id, new List<(int, string)>
        {
            (SavedUnit.Unplaced, "Knight")
        })));
        executor.Apply(new SpawnTeamsCommand());
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Sniper", 43, GridDirectionFacing.South)));
        var sniper = executor.State.GetEntity(43);
        Assert.NotNull(sniper);
        sniper.TryGetComponent<AbilityComponent>(out var abilities);
        var snipe = abilities.Dictionary["SniperTurnStart"];
        Assert.IsTrue(snipe.IsDelayed);
        Assert.AreEqual(1, snipe.DelayRemaining);

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Knight", 15, GridDirectionFacing.North)));
        var state = executor.State;
        Assert.IsFalse(snipe.IsDelayed);
        Assert.AreEqual(0, snipe.DelayRemaining);

        var knight = state.GetEntity(15);
        Assert.NotNull(knight);
        knight.TryGetComponent<HealthComponent>(out var knightHealth);
        var healthAfterFirstShot = knightHealth.Current;

        Assert.IsFalse(state.GetImminentTelegraphedPositions().Contains(new GridPosition(state, 15)));
        Assert.IsTrue(state.GetDelayTelegraphedPositionsFor(sniper, out var idleDelay).Contains(new GridPosition(state, 15)));
        Assert.AreEqual(0, idleDelay);

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal2", 43, new[] { 36 })));
        Assert.IsFalse(snipe.IsDelayed);
        Assert.IsTrue(executor.Apply(new AbilityCommand(2, "MoveOrthogonal3", 15, new[] { 8 })));
        Assert.IsFalse(snipe.IsDelayed);
        Assert.AreEqual(healthAfterFirstShot, knightHealth.Current);

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal2", 36, new[] { 29 })));
        Assert.IsTrue(snipe.IsDelayed);
        Assert.AreEqual(1, snipe.DelayRemaining);

        var telegraphed = state.GetDelayTelegraphedPositionsFor(sniper, out var sniperDelay);
        Assert.AreEqual(1, sniperDelay);
        Assert.IsTrue(telegraphed.Contains(new GridPosition(state, 22)));
        Assert.IsTrue(telegraphed.Contains(new GridPosition(state, 15)));
        Assert.IsTrue(telegraphed.Contains(new GridPosition(state, 8)));
        Assert.IsFalse(telegraphed.Contains(new GridPosition(state, 1)));

        var globalTelegraphed = state.GetImminentTelegraphedPositions();
        Assert.IsTrue(globalTelegraphed.Contains(new GridPosition(state, 8)));
        Assert.IsFalse(globalTelegraphed.Contains(new GridPosition(state, 1)));

        var lines = state.GetDelayTelegraphedLinesFor(sniper);
        Assert.AreEqual(2, lines.Count);
        Assert.AreEqual(29, lines[0].From.Dim1);
        Assert.AreEqual(8, lines[0].To.Dim1);
        Assert.IsFalse(lines[0].Blocked);
        Assert.AreEqual(8, lines[1].From.Dim1);
        Assert.AreEqual(1, lines[1].To.Dim1);
        Assert.IsTrue(lines[1].Blocked);
    }

    [Test]
    public void MultiTurnDelay_GlobalDangerOnlyAtOne_SelectedShowsAll()
    {
        var delayedAbility = new AbilityConfig
        {
            Id = "TestDelay2Shot",
            DisplayName = "Test Delay 2 Shot",
            Delay = 2,
            Trigger = new Trigger
            {
                On = GameEvent.TurnEnd
            },
            EffectTarget = new ShapeTargeting
            {
                Shape = GridSelection.Ray(GridDirection.South, 3),
                MaxHits = 1
            },
            Effects = new List<AbilityEffect>
            {
                new DamageEffect
                {
                    Relation = Occupant.Occupied & ~Occupant.Self,
                    Amount = 1
                }
            }
        };
        var unitConfig = new EntityConfig
        {
            Id = "TestDelay2Unit",
            DisplayName = "Test Delay 2 Unit",
            Cost = 1,
            Health = 2,
            Abilities = new List<string>
            {
                "TestDelay2Shot"
            }
        };
        if (!IdRegistry<AbilityConfig>.TryGet(delayedAbility.Id, out _)) IdRegistry<AbilityConfig>.Register(delayedAbility);
        if (!IdRegistry<EntityConfig>.TryGet(unitConfig.Id, out _)) IdRegistry<EntityConfig>.Register(unitConfig);

        var map = new GridDefinition
        {
            Id = "TestDelay2Map",
            X = 5,
            Y = 5,
            MaxTeamCost = 10,
            PlayerStartPositions = new List<PositionConfig>
            {
                new()
                {
                    PositionValues = new List<int>
                    {
                        22
                    }
                },
                new()
                {
                    PositionValues = new List<int>
                    {
                        2
                    }
                }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, new TeamData("P1", map.Id, new List<(int, string)>
        {
            (22, "TestDelay2Unit")
        })));
        executor.Apply(new LoadTeamCommand(2, new TeamData("P2", map.Id, new List<(int, string)>
        {
            (2, TestContent.UnitWith(TestContent.Tough))
        })));
        executor.Apply(new SpawnTeamsCommand());

        var state = executor.State;
        var unit = state.GetEntity(22);
        Assert.NotNull(unit);
        unit.TryGetComponent<AbilityComponent>(out var abilities);
        var shot = abilities.Dictionary["TestDelay2Shot"];
        shot.StartDelay();
        Assert.AreEqual(2, shot.DelayRemaining);

        var targetTile = new GridPosition(state, 17);
        Assert.IsFalse(state.GetImminentTelegraphedPositions().Contains(targetTile));
        Assert.IsTrue(state.GetDelayTelegraphedPositionsFor(unit, out var delayAt2).Contains(targetTile));
        Assert.AreEqual(2, delayAt2);

        Assert.IsFalse(shot.TickDelay());
        Assert.AreEqual(1, shot.DelayRemaining);
        Assert.IsTrue(state.GetImminentTelegraphedPositions().Contains(targetTile));
        Assert.IsTrue(state.GetDelayTelegraphedPositionsFor(unit, out var delayAt1).Contains(targetTile));
        Assert.AreEqual(1, delayAt1);
    }

    private static void RegisterNewContent()
    {
        RegisterFields<EntityConfig>(typeof(NewUnitConfigs));
        RegisterFields<AbilityConfig>(typeof(NewAbilityConfigs));
        RegisterFields<StatusConfig>(typeof(NewStatusConfigs));
        RegisterFields<TerrainConfig>(typeof(NewTerrainConfigs));
        RegisterFields<GridDefinition>(typeof(NewMapConfigs));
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
}
