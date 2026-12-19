using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public class DeckDrawTests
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

    private static void RegisterFields<T>(Type container) where T : INameId
    {
        foreach (var field in container.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!typeof(T).IsAssignableFrom(field.FieldType)) continue;
            if (field.GetValue(null) is not T config) continue;
            if (!IdRegistry<T>.TryGet(config.Id, out _)) IdRegistry<T>.Register(config);
        }
    }

    private static byte[] FixedSeed(byte value)
    {
        var seed = new byte[DeckRng.SeedSize];
        for (var i = 0; i < seed.Length; i++) seed[i] = (byte)(value + i);
        return seed;
    }

    private static TeamData RosterTeam(string id, string mapId, params string[] unitIds)
    {
        var placements = new List<(int, string)>();
        foreach (var unitId in unitIds) placements.Add((SavedUnit.Unplaced, unitId));
        return new TeamData(id, mapId, placements);
    }

    private static GridDefinition CreateRosterMap(string id = "TestDeckArena", List<int> bonusSquares = null)
    {
        var map = new GridDefinition
        {
            Id = id,
            DisplayName = id,
            X = 8,
            Y = 8,
            MaxTeamCost = 30,
            RosterMode = true,
            ActiveRosterSize = 3,
            CaptureTurns = 3,
            BonusActionPositions = bonusSquares != null
                ? new PositionConfig
                {
                    PositionValues = bonusSquares
                }
                : null
        };
        map.Init();
        return map;
    }

    private static TurnExecutor StartMatch(GridDefinition map, string[] p1Units, string[] p2Units, byte seedBase = 1)
    {
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, RosterTeam("P1", map.Id, p1Units)));
        executor.Apply(new LoadTeamCommand(2, RosterTeam("P2", map.Id, p2Units)));
        executor.Apply(new SpawnTeamsCommand());
        var seq = seedBase;
        while (executor.State.NextPendingDraw is { } pending)
        {
            Assert.IsTrue(executor.Apply(new DrawUnitsCommand(pending.Player, pending.Count, FixedSeed(seq++))));
        }
        executor.MarkSeedBoundary();
        return executor;
    }

    [Test]
    public void SpawnTeams_EnqueuesOpeningDraws_WhenTeamExceedsHandSize()
    {
        var map = CreateRosterMap();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, RosterTeam("P1", map.Id, "Rogue", "Knight", "Archer", "Paladin", "Pirate")));
        executor.Apply(new LoadTeamCommand(2, RosterTeam("P2", map.Id, "Bomber", "Knight", "Archer", "Paladin")));
        executor.Apply(new SpawnTeamsCommand());

        var state = executor.State;
        Assert.IsTrue(state.HasPendingDraw);
        Assert.IsFalse(state.CanPlayerAct(1));
        Assert.AreEqual(0, state.GetHand(1).Count);
        CollectionAssert.AreEqual(new[] { "Archer", "Knight", "Paladin", "Pirate", "Rogue" }, state.GetReserves(1));
        CollectionAssert.AreEqual(new[] { "Archer", "Bomber", "Knight", "Paladin" }, state.GetReserves(2));

        Assert.AreEqual(new PendingDraw(1, 3), state.NextPendingDraw);
        Assert.IsFalse(executor.Apply(new DrawUnitsCommand(2, 3, FixedSeed(1))));
        Assert.IsTrue(executor.Apply(new DrawUnitsCommand(1, 3, FixedSeed(1))));
        Assert.AreEqual(3, state.GetHand(1).Count);
        Assert.AreEqual(2, state.GetReserves(1).Count);

        Assert.AreEqual(new PendingDraw(2, 3), state.NextPendingDraw);
        Assert.IsTrue(executor.Apply(new DrawUnitsCommand(2, 3, FixedSeed(2))));
        Assert.IsFalse(state.HasPendingDraw);
        Assert.IsTrue(state.CanPlayerAct(1));
    }

    [Test]
    public void CanSummon_AllowsHandOnly_AndRejectsReserves()
    {
        var map = CreateRosterMap();
        var executor = StartMatch(
            map,
            new[] { "Rogue", "Knight", "Archer", "Paladin", "Pirate" },
            new[] { "Bomber", "Knight" });
        var state = executor.State;

        var reserveUnit = state.GetReserves(1)[0];
        var handUnit = state.GetHand(1)[0];

        Assert.IsFalse(state.HasHandUnit(1, reserveUnit));
        Assert.IsFalse(state.CanSummon(1, reserveUnit, new GridPosition(state, 10)));
        Assert.IsFalse(executor.Apply(new SummonUnitCommand(1, reserveUnit, 10, GridDirectionFacing.North)));

        Assert.IsTrue(state.HasHandUnit(1, handUnit));
        Assert.IsTrue(state.CanSummon(1, handUnit, new GridPosition(state, 10)));
    }

    [Test]
    public void EndOfTurn_RefillsHandFromReserves()
    {
        var map = CreateRosterMap();
        var executor = StartMatch(
            map,
            new[] { "Rogue", "Knight", "Archer", "Paladin", "Pirate" },
            new[] { "Bomber", "Knight" });
        var state = executor.State;

        var firstHandUnit = state.GetHand(1)[0];
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, firstHandUnit, 10, GridDirectionFacing.North)));

        Assert.AreEqual(2, state.ActivePlayer);
        Assert.AreEqual(2, state.GetHand(1).Count);
        Assert.AreEqual(new PendingDraw(1, 1), state.NextPendingDraw);
        Assert.IsFalse(state.CanPlayerAct(2));

        Assert.IsTrue(executor.Apply(new DrawUnitsCommand(1, 1, FixedSeed(10))));
        Assert.AreEqual(3, state.GetHand(1).Count);
        Assert.AreEqual(1, state.GetReserves(1).Count);
        Assert.IsTrue(state.CanPlayerAct(2));

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, state.GetHand(2)[0], 50, GridDirectionFacing.South)));
        Assert.IsFalse(state.HasPendingDraw);

        var secondHandUnit = state.GetHand(1)[0];
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, secondHandUnit, 11, GridDirectionFacing.North)));
        Assert.IsFalse(state.HasPendingDraw);
        Assert.AreEqual(3, state.GetHand(1).Count);
        Assert.AreEqual(0, state.GetReserves(1).Count);
    }

    [Test]
    public void FirstShuffle_IsFree_DrawsNoSameUnits_AndKeepsTurnActive()
    {
        var map = CreateRosterMap();
        var executor = StartMatch(
            map,
            new[] { "Rogue", "Knight", "Archer", "Paladin", "Pirate", "Bomber", "FireMage" },
            new[] { "Knight", "Archer" });
        var state = executor.State;

        var originalHand = state.GetHand(1).ToList();
        Assert.IsTrue(state.HasFreeShuffle(1));
        Assert.AreEqual(0, state.ShuffleCost(1));
        Assert.IsTrue(state.CanShuffle(1));

        Assert.IsTrue(executor.Apply(new ShuffleHandCommand(1, FixedSeed(42))));

        Assert.IsFalse(state.HasFreeShuffle(1));
        Assert.AreEqual(1, state.ShuffleCost(1));
        Assert.AreEqual(1, state.ActivePlayer);
        Assert.AreEqual(1, state.ActionPoints);
        Assert.AreEqual(3, state.GetHand(1).Count);
        Assert.AreEqual(4, state.GetReserves(1).Count);
        CollectionAssert.IsEmpty(originalHand.Intersect(state.GetHand(1)));
        CollectionAssert.AreEqual(state.GetReserves(1).OrderBy(u => u, StringComparer.Ordinal).ToList(), state.GetReserves(1));
    }

    [Test]
    public void PaidShuffle_CostsOneActionPoint_AllowsMultiplePerTurn_AndEndsTurnAtZero()
    {
        var map = CreateRosterMap("TestMultiShuffle", new List<int> { 25 });
        var executor = StartMatch(
            map,
            new[] { "Rogue", "Knight", "Archer", "Paladin", "Pirate", "Bomber" },
            new[] { "Knight", "Archer" });

        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, executor.State.GetHand(1)[0], 25, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new DrawUnitsCommand(1, 1, FixedSeed(20))));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(2, executor.State.GetHand(2)[0], 50, GridDirectionFacing.South)));

        var state = executor.State;
        Assert.AreEqual(1, state.ActivePlayer);
        Assert.AreEqual(2, state.ActionPoints);

        Assert.IsTrue(executor.Apply(new ShuffleHandCommand(1, FixedSeed(21))));
        Assert.AreEqual(2, state.ActionPoints);
        Assert.AreEqual(1, state.ActivePlayer);

        Assert.IsTrue(executor.Apply(new ShuffleHandCommand(1, FixedSeed(22))));
        Assert.AreEqual(1, state.ActionPoints);
        Assert.AreEqual(1, state.ActivePlayer);

        Assert.IsTrue(executor.Apply(new ShuffleHandCommand(1, FixedSeed(23))));
        Assert.AreEqual(2, state.ActivePlayer);
    }

    [Test]
    public void Shuffle_WhenReservesSmallerThanHand_TakesAllReservesThenDrawsRemaining()
    {
        var map = CreateRosterMap();
        var executor = StartMatch(
            map,
            new[] { "Rogue", "Knight", "Archer", "Paladin" },
            new[] { "Bomber", "Knight" });
        var state = executor.State;

        var originalHand = state.GetHand(1).ToList();
        var singleReserve = state.GetReserves(1)[0];

        Assert.IsTrue(executor.Apply(new ShuffleHandCommand(1, FixedSeed(55))));

        Assert.AreEqual(3, state.GetHand(1).Count);
        Assert.AreEqual(1, state.GetReserves(1).Count);
        Assert.IsTrue(state.GetHand(1).Contains(singleReserve));
        Assert.IsTrue(originalHand.Contains(state.GetReserves(1)[0]));
    }

    [Test]
    public void Shuffle_WhenReservesEqualHand_SwapsDeterministicallyWithoutSeed()
    {
        var map = CreateRosterMap();
        var executor = StartMatch(
            map,
            new[] { "Rogue", "Knight", "Archer", "Paladin", "Pirate", "Bomber" },
            new[] { "Knight", "Archer" });
        var state = executor.State;

        var originalHand = state.GetHand(1).ToList();
        var originalReserves = state.GetReserves(1).ToList();
        Assert.IsFalse(state.ShuffleNeedsSeed(1));

        Assert.IsTrue(executor.Apply(new ShuffleHandCommand(1, seed: null)));

        CollectionAssert.AreEquivalent(originalReserves, state.GetHand(1));
        CollectionAssert.AreEqual(originalHand.OrderBy(u => u, StringComparer.Ordinal).ToList(), state.GetReserves(1));
    }

    [Test]
    public void Shuffle_DisabledWhenReservesEmpty()
    {
        var map = CreateRosterMap();
        var executor = StartMatch(
            map,
            new[] { "Rogue", "Knight", "Archer" },
            new[] { "Bomber", "Knight" });
        var state = executor.State;

        Assert.AreEqual(0, state.GetReserves(1).Count);
        Assert.IsFalse(state.CanShuffle(1));
        Assert.IsFalse(executor.Apply(new ShuffleHandCommand(1, FixedSeed(7))));
    }

    [Test]
    public void DuplicateUnits_AreRejectedInRosterMode()
    {
        var map = CreateRosterMap();
        var team = RosterTeam("Dup", map.Id, "Knight", "Knight");
        var issue = MatchSetup.ValidateTeam(map, 1, team);
        Assert.NotNull(issue);

        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, team));
        executor.Apply(new SpawnTeamsCommand());
        Assert.AreEqual(0, executor.State.GetHand(1).Count);
        Assert.AreEqual(0, executor.State.GetReserves(1).Count);
    }

    [Test]
    public void UndoTurn_RevertsHandReservesAndFreeShuffle()
    {
        var map = CreateRosterMap();
        var executor = StartMatch(
            map,
            new[] { "Rogue", "Knight", "Archer", "Paladin", "Pirate" },
            new[] { "Bomber", "Knight" });

        var initialHash = executor.StateHash;
        var initialHand = executor.State.GetHand(1).ToList();
        var initialReserves = executor.State.GetReserves(1).ToList();

        Assert.IsTrue(executor.Apply(new ShuffleHandCommand(1, FixedSeed(30))));
        Assert.IsFalse(executor.State.HasFreeShuffle(1));
        Assert.IsTrue(executor.Apply(new SummonUnitCommand(1, executor.State.GetHand(1)[0], 10, GridDirectionFacing.North)));
        Assert.IsTrue(executor.Apply(new DrawUnitsCommand(1, 1, FixedSeed(31))));
        Assert.AreEqual(2, executor.State.ActivePlayer);

        Assert.IsTrue(executor.UndoTurn());

        Assert.AreEqual(initialHash, executor.StateHash);
        Assert.AreEqual(1, executor.State.ActivePlayer);
        Assert.IsTrue(executor.State.HasFreeShuffle(1));
        Assert.IsFalse(executor.State.HasPendingDraw);
        CollectionAssert.AreEqual(initialHand, executor.State.GetHand(1));
        CollectionAssert.AreEqual(initialReserves, executor.State.GetReserves(1));
    }

    [Test]
    public void DeckRng_CommitHashAndCombineNonces_AreDeterministic()
    {
        var nonce1 = FixedSeed(11);
        var nonce2 = FixedSeed(99);

        var commitA = DeckRng.ComputeCommitHash("match-1", 0, 1, nonce1);
        var commitB = DeckRng.ComputeCommitHash("match-1", 0, 1, nonce1);
        var commitOtherSeq = DeckRng.ComputeCommitHash("match-1", 1, 1, nonce1);
        var commitOtherSeat = DeckRng.ComputeCommitHash("match-1", 0, 2, nonce1);

        CollectionAssert.AreEqual(commitA, commitB);
        CollectionAssert.AreNotEqual(commitA, commitOtherSeq);
        CollectionAssert.AreNotEqual(commitA, commitOtherSeat);

        var seedA = DeckRng.CombineNonces(nonce1, nonce2, 0);
        var seedB = DeckRng.CombineNonces(nonce1, nonce2, 0);
        var seedSwapped = DeckRng.CombineNonces(nonce2, nonce1, 0);

        CollectionAssert.AreEqual(seedA, seedB);
        CollectionAssert.AreNotEqual(seedA, seedSwapped);
    }

    [Test]
    public void DrawAndShuffleCommands_RoundTripThroughCommandCodec()
    {
        var seed = FixedSeed(77);

        var draw = new DrawUnitsCommand(1, 3, seed);
        Assert.IsTrue(CommandCodec.TryDecode(CommandCodec.Encode(draw), 1, out var decodedDraw));
        var drawCmd = decodedDraw as DrawUnitsCommand;
        Assert.NotNull(drawCmd);
        Assert.AreEqual(1, drawCmd.IssuingPlayer);
        Assert.AreEqual(3, drawCmd.Count);
        CollectionAssert.AreEqual(seed, drawCmd.Seed);

        var shuffleSeeded = new ShuffleHandCommand(2, seed, 320);
        Assert.IsTrue(CommandCodec.TryDecode(CommandCodec.Encode(shuffleSeeded), 2, out var decodedShuffle));
        var shuffleCmd = decodedShuffle as ShuffleHandCommand;
        Assert.NotNull(shuffleCmd);
        Assert.AreEqual(2, shuffleCmd.IssuingPlayer);
        Assert.AreEqual(320, shuffleCmd.ElapsedMs);
        CollectionAssert.AreEqual(seed, shuffleCmd.Seed);

        var shuffleDeterministic = new ShuffleHandCommand(1, null, 120);
        Assert.IsTrue(CommandCodec.TryDecode(CommandCodec.Encode(shuffleDeterministic), 1, out var decodedDet));
        var detCmd = decodedDet as ShuffleHandCommand;
        Assert.NotNull(detCmd);
        Assert.IsNull(detCmd.Seed);
        Assert.AreEqual(120, detCmd.ElapsedMs);
    }
}
