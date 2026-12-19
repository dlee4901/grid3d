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
        CollectionAssert.AreEqual(new[] { "Archer", "Knight" }, state.GetHand(1));
        CollectionAssert.AreEqual(new[] { "Paladin", "Rogue" }, state.GetHand(2));
        Assert.AreEqual(0, state.GetReserves(1).Count);
        Assert.AreEqual(0, state.GetReserves(2).Count);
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

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 10, GridDirectionFacing.North)));
        var knight = executor.State.GetEntity(10);
        Assert.NotNull(knight);
        Assert.AreEqual(GridDirectionFacing.North, knight.Facing);
        CollectionAssert.AreEqual(new[] { "Archer" }, executor.State.GetHand(1));
        Assert.AreEqual(2, executor.State.ActivePlayer);
        Assert.AreEqual(1, executor.State.ActionPoints);

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", 50, GridDirectionFacing.South)));
        var rogue = executor.State.GetEntity(50);
        Assert.NotNull(rogue);
        Assert.AreEqual(GridDirectionFacing.South, rogue.Facing);
        Assert.AreEqual(0, executor.State.GetHand(2).Count);
        Assert.AreEqual(1, executor.State.ActivePlayer);
    }

    [Test]
    public void BonusActionSquare_GrantsExtraActionPointAtTurnStart()
    {
        var map = new GridDefinition
        {
            Id = "TestBonusArena",
            DisplayName = "Test Bonus Arena",
            X = 8,
            Y = 8,
            MaxTeamCost = 16,
            RosterMode = true,
            CaptureTurns = 3,
            BonusActionPositions = new PositionConfig
            {
                PositionValues = new List<int>
                {
                    25,
                    38
                }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, RosterTeam("P1", map.Id, new[] { "Knight", "Archer" })));
        executor.Apply(new LoadTeamCommand(2, RosterTeam("P2", map.Id, new[] { "Paladin", "Rogue" })));
        executor.Apply(new SpawnTeamsCommand());

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 25, GridDirectionFacing.North)));
        Assert.AreEqual(2, executor.State.ActivePlayer);
        Assert.AreEqual(1, executor.State.ActionPoints);

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Paladin", 50, GridDirectionFacing.South)));
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.AreEqual(2, executor.State.ActionPoints);

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Archer", 10, GridDirectionFacing.North)));
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.AreEqual(1, executor.State.ActionPoints);

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal2", 10, new[] { 18 })));
        Assert.AreEqual(2, executor.State.ActivePlayer);
    }

    [Test]
    public void SummonUnit_TriggersOnSummonEffect()
    {
        var executor = StartRosterMatch(new[] { "Knight", "Archer" }, new[] { "Rogue", "Paladin" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Archer", 27, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", 35, GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 34, GridDirectionFacing.North)));

        var rogue = executor.State.GetEntity(35);
        Assert.NotNull(rogue);
        rogue.TryGetComponent<HealthComponent>(out var health);
        Assert.AreEqual(2, health.Current);
    }

    [Test]
    public void OrthogonalMove_UpdatesFacingToFinalStep_AndTriggersOnMove()
    {
        var executor = StartRosterMatch(new[] { "Rogue", "Knight" }, new[] { "Paladin" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Rogue", 18, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Paladin", 28, GridDirectionFacing.South)));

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
        if (!IdRegistry<EntityConfig>.TryGet("TestDiagonalMover", out _))
        {
            IdRegistry<EntityConfig>.Register(new EntityConfig
            {
                Id = "TestDiagonalMover",
                DisplayName = "Test Diagonal Mover",
                Cost = 3,
                Health = 3,
                Abilities = new List<string>
                {
                    "MoveDiagonal2"
                }
            });
        }
        var executor = StartRosterMatch(new[] { "TestDiagonalMover" }, new[] { "Paladin" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "TestDiagonalMover", 18, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Paladin", 50, GridDirectionFacing.South)));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveDiagonal2", 18, new[] { 27 })));

        var unit = executor.State.GetEntity(27);
        Assert.NotNull(unit);
        Assert.AreEqual(GridDirectionFacing.North, unit.Facing);
    }

    [Test]
    public void WindupAbility_TelegraphsWhileCountingDown_ThenTriggers()
    {
        if (!IdRegistry<AbilityConfig>.TryGet("TestWindupBeam", out _))
        {
            IdRegistry<AbilityConfig>.Register(new AbilityConfig
            {
                Id = "TestWindupBeam",
                DisplayName = "Test Windup Beam",
                Description = "Deals {Damage} damage in a line ahead.",
                Windup = 1,
                Trigger = new Trigger
                {
                    On = GameEvent.TurnEnd
                },
                EffectTarget = new ShapeTargeting
                {
                    Shape = new GridSelection
                    {
                        MinDistance = 1,
                        Traversals = new List<GridTraversal>
                        {
                            new GridTraversal
                            {
                                Direction = GridDirection.North,
                                Linear = true,
                                MaxDistance = 3,
                                Passthrough = Occupant.Any
                            }
                        }
                    }
                },
                Effects = new List<AbilityEffect>
                {
                    new DamageEffect
                    {
                        Relation = Occupant.Enemy,
                        Amount = 2,
                        Area = true
                    }
                }
            });
        }
        if (!IdRegistry<EntityConfig>.TryGet("TestWindupCaster", out _))
        {
            IdRegistry<EntityConfig>.Register(new EntityConfig
            {
                Id = "TestWindupCaster",
                DisplayName = "Test Windup Caster",
                Cost = 3,
                Health = 3,
                Abilities = new List<string>
                {
                    "MoveOrthogonal3",
                    "TestWindupBeam"
                }
            });
        }
        var executor = StartRosterMatch(new[] { "TestWindupCaster", "Knight" }, new[] { "Paladin", "Rogue" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "TestWindupCaster", 18, GridDirectionFacing.North)));
        var caster = executor.State.GetEntity(18);
        caster.TryGetComponent<AbilityComponent>(out var abilities);
        var beam = abilities.Dictionary["TestWindupBeam"];
        Assert.IsTrue(beam.IsWindingUp);
        Assert.AreEqual(1, beam.WindupRemaining);

        var telegraphed = executor.State.GetTelegraphedPositions(includeTurnEnd: false);
        Assert.IsTrue(telegraphed.Contains(new GridPosition(executor.State, 26)));
        Assert.IsTrue(telegraphed.Contains(new GridPosition(executor.State, 34)));
        Assert.IsTrue(telegraphed.Contains(new GridPosition(executor.State, 42)));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Paladin", 34, GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Knight", 10, GridDirectionFacing.North)));

        var paladin = executor.State.GetEntity(34);
        paladin.TryGetComponent<HealthComponent>(out var health);
        Assert.AreEqual(3, health.Current);
        Assert.IsFalse(beam.IsWindingUp);
    }

    [Test]
    public void PirateMove_PullsTargetCloser()
    {
        var executor = StartRosterMatch(new[] { "Pirate" }, new[] { "Rogue" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Pirate", 10, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Rogue", 42, GridDirectionFacing.South)));

        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveLinear2", 10, new[] { 18 })));

        Assert.IsNull(executor.State.GetEntity(42));
        Assert.NotNull(executor.State.GetEntity(26));
    }

    [Test]
    public void Elimination_RequiresBothBoardAndRosterEmpty()
    {
        var executor = StartRosterMatch(new[] { "Rogue" }, new[] { "Bomber", "Paladin" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, "Rogue", 25, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, "Bomber", 27, GridDirectionFacing.South)));
        Assert.IsTrue(executor.Apply(new AbilityCommand(1, "MoveOrthogonal3", 25, new[] { 26 })));

        Assert.IsNull(executor.State.GetEntity(27));
        Assert.IsFalse(executor.State.IsGameOver);
        Assert.IsFalse(executor.State.IsEliminated(2));
        CollectionAssert.AreEqual(new[] { "Paladin" }, executor.State.GetHand(2));
    }

    [Test]
    public void SummonUnitCommand_RoundTripsThroughCommandCodec()
    {
        var original = new SummonUnitCommand(1, "Knight", 27, GridDirectionFacing.East, 450);
        var encoded = CommandCodec.Encode(original);
        Assert.IsTrue(CommandCodec.TryDecode(encoded, 1, out var decoded));
        var summon = decoded as SummonUnitCommand;
        Assert.NotNull(summon);
        Assert.AreEqual(1, summon.IssuingPlayer);
        Assert.AreEqual("Knight", summon.UnitId);
        Assert.AreEqual(27, summon.TargetPosition);
        Assert.AreEqual(GridDirectionFacing.East, summon.Facing);
        Assert.AreEqual(450, summon.ElapsedMs);
    }

    [Test]
    public void PirateTurnStart_DamagesUnitSummonedIntoTelegraphedSquare()
    {
        var executor = StartRosterMatch(new[] { "Pirate", "Knight" }, new[] { "Devil", "Rogue" });
        var piratePos = new GridPosition(executor.State, (2, 2));
        var aheadPos = new GridPosition(executor.State, (2, 3));

        Assert.IsTrue(executor.Apply(SummonUnitCommand.From(1, "Pirate", piratePos, GridDirectionFacing.North)));
        var pirate = executor.State.GetEntity(piratePos);
        Assert.NotNull(pirate);

        var telegraphs = executor.State.GetTelegraphedPositionsFor(pirate, includeTurnEnd: false);
        Assert.IsTrue(telegraphs.Contains(aheadPos));

        var preview = executor.Preview(SummonUnitCommand.From(2, "Devil", aheadPos, GridDirectionFacing.South));
        Assert.NotNull(preview);
        var previewDevil = preview.GetEntity(aheadPos);
        Assert.NotNull(previewDevil);
        Assert.IsTrue(previewDevil.TryGetComponent<HealthComponent>(out var previewHealth));
        Assert.AreEqual(1, previewHealth.Current);

        Assert.IsTrue(executor.Apply(SummonUnitCommand.From(2, "Devil", aheadPos, GridDirectionFacing.South)));
        var devil = executor.State.GetEntity(aheadPos);
        Assert.NotNull(devil);
        Assert.IsTrue(devil.TryGetComponent<HealthComponent>(out var health));
        Assert.AreEqual(1, health.Current);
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
