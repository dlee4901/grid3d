using NUnit.Framework;

public class StatusMechanicsTests
{
    private static bool Cast(TurnExecutor executor, int player, string ability, int source, int target)
        => executor.Apply(new AbilityCommand(player, ability, source, new[] { target }));

    private static void Pass(TurnExecutor executor, int player) => Assert.IsTrue(executor.Apply(new EndTurnCommand(player)));

    private static Entity At(TurnExecutor executor, int position) => executor.State.GetEntity(position);

    private static int Health(TurnExecutor executor, int position)
    {
        At(executor, position).TryGetComponent<HealthComponent>(out var health);
        return health.Current;
    }

    private static Status StatusAt(TurnExecutor executor, int position, StatusConfig config)
    {
        At(executor, position).TryGetComponent<StatusComponent>(out var statuses);
        return statuses.Find(config);
    }

    private static int Stacks(TurnExecutor executor, int position, StatusConfig config) => StatusAt(executor, position, config)?.Count ?? 0;

    private static void Give(TurnExecutor executor, int position, StatusConfig config, int amount, int param = 0)
        => executor.State.ApplyStatus(At(executor, position), config, amount, param);

    [Test]
    public void Fly_CrossesWaterAndChasm()
    {
        var map = new GridDefinition
        {
            Id = "Test.Map.FlyTerrain",
            X = 5,
            Y = 1,
            MaxTeamCost = 10,
            Terrain = new System.Collections.Generic.List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = "Water",
                    PositionValues = new System.Collections.Generic.List<int> { 1 }
                },
                new TerrainPlacement
                {
                    TerrainType = "Chasm",
                    PositionValues = new System.Collections.Generic.List<int> { 2 }
                }
            },
            PlayerStartPositions = new System.Collections.Generic.List<PositionConfig>
            {
                new PositionConfig { PositionValues = new System.Collections.Generic.List<int> { 0 } },
                new PositionConfig { PositionValues = new System.Collections.Generic.List<int> { 4 } }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, TestGame.Team(map, 0, TestContent.FlyKit)));
        executor.Apply(new LoadTeamCommand(2, TestGame.Team(map, 4, TestContent.Tough)));
        executor.Apply(new SpawnTeamsCommand());
        Assert.IsTrue(Cast(executor, 1, NewAbilityConfigs.MoveFlyOrthogonal3.Id, 0, 3));
        Assert.NotNull(At(executor, 3));
    }

    [Test]
    public void Walk_CannotCrossChasm()
    {
        var map = new GridDefinition
        {
            Id = "Test.Map.WalkChasm",
            X = 5,
            Y = 1,
            MaxTeamCost = 10,
            Terrain = new System.Collections.Generic.List<TerrainPlacement>
            {
                new TerrainPlacement
                {
                    TerrainType = "Chasm",
                    PositionValues = new System.Collections.Generic.List<int> { 1 }
                }
            },
            PlayerStartPositions = new System.Collections.Generic.List<PositionConfig>
            {
                new PositionConfig { PositionValues = new System.Collections.Generic.List<int> { 0 } },
                new PositionConfig { PositionValues = new System.Collections.Generic.List<int> { 4 } }
            }
        };
        map.Init();
        var executor = TurnExecutor.ForDefinition(map);
        executor.Apply(new LoadTeamCommand(1, TestGame.Team(map, 0, TestContent.GroundedKit)));
        executor.Apply(new LoadTeamCommand(2, TestGame.Team(map, 4, TestContent.Tough)));
        executor.Apply(new SpawnTeamsCommand());
        Assert.IsFalse(Cast(executor, 1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, 1));
        Assert.IsFalse(Cast(executor, 1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, 2));
    }

    [Test]
    public void Shield_BlocksAbilityDamageFromItsDirection_Once()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Hit3) });
        Give(executor, 4, NewStatusConfigs.Shield, 1, (int)GridDirection.East);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(10, Health(executor, 4));
        Assert.IsNull(StatusAt(executor, 4, NewStatusConfigs.Shield));
    }

    [Test]
    public void Shield_DoesNotBlockOtherDirections()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (7, TestContent.Hit3) });
        Give(executor, 4, NewStatusConfigs.Shield, 1, (int)GridDirection.East);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 7, 4));
        Assert.AreEqual(7, Health(executor, 4));
    }

    [Test]
    public void Shield_DoesNotBlockAreaDamage()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.AreaHit3) });
        Give(executor, 4, NewStatusConfigs.Shield, 1, (int)GridDirection.East);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.AreaHit3, 5, 4));
        Assert.AreEqual(7, Health(executor, 4));
    }

    [Test]
    public void PlayerTwo_FacesSouth()
    {
        var executor = TestGame.StartOn(5, 1, new[] { (0, TestContent.Tough) }, new[] { (4, TestContent.Tough) });
        Assert.AreEqual(GridDirectionFacing.North, At(executor, 0).Facing);
        Assert.AreEqual(GridDirectionFacing.South, At(executor, 4).Facing);
    }

    [Test]
    public void Defense_ReducesAbilityDamageByStacks_AndClampsAtZero()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Hit3) });
        Give(executor, 4, NewStatusConfigs.Defense, 2);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(9, Health(executor, 4));
        Give(executor, 4, NewStatusConfigs.Defense, 2);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(9, Health(executor, 4));
    }

    [Test]
    public void Defense_DoesNotReduceBurnDamage()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Tough) });
        Give(executor, 4, NewStatusConfigs.Defense, 2);
        Give(executor, 4, NewStatusConfigs.Burn, 1);
        Pass(executor, 1);
        Assert.AreEqual(9, Health(executor, 4));
    }

    [Test]
    public void Defense_CombinesWithStrength()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Hit3) });
        Give(executor, 5, NewStatusConfigs.Strength, 2);
        Give(executor, 4, NewStatusConfigs.Defense, 1);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(6, Health(executor, 4));
    }

    [Test]
    public void NegativeDefense_IncreasesAbilityDamageTaken_AndIgnoresBurn()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Hit3) });
        Give(executor, 4, NewStatusConfigs.Defense, -2);
        Assert.AreEqual(StatusPolarity.Debuff, StatusAt(executor, 4, NewStatusConfigs.Defense).Polarity);
        Give(executor, 4, NewStatusConfigs.Burn, 1);
        Pass(executor, 1);
        Assert.AreEqual(9, Health(executor, 4));
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(4, Health(executor, 4));
    }

    [Test]
    public void NegativeStrength_ReducesAbilityDamageDealt_AndClampsAtZero()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Hit3) });
        Give(executor, 5, NewStatusConfigs.Strength, -2);
        Assert.AreEqual(StatusPolarity.Debuff, StatusAt(executor, 5, NewStatusConfigs.Strength).Polarity);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(9, Health(executor, 4));
        Give(executor, 5, NewStatusConfigs.Strength, -2);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(9, Health(executor, 4));
    }

    [Test]
    public void OneTimeSignedGrants_CancelOutAndRemoveStatus()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Tough) });
        Give(executor, 4, NewStatusConfigs.Strength, 1);
        Assert.AreEqual(1, Stacks(executor, 4, NewStatusConfigs.Strength));
        Give(executor, 4, NewStatusConfigs.Strength, -1);
        Assert.IsNull(StatusAt(executor, 4, NewStatusConfigs.Strength));
    }

    [Test]
    public void Barrier_BlocksOneDamageInstance_AndDoesNotStack()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Hit3) });
        Give(executor, 4, NewStatusConfigs.Barrier, 1);
        Give(executor, 4, NewStatusConfigs.Barrier, 1);
        Assert.AreEqual(1, Stacks(executor, 4, NewStatusConfigs.Barrier));
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(10, Health(executor, 4));
        Assert.IsNull(StatusAt(executor, 4, NewStatusConfigs.Barrier));
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(7, Health(executor, 4));
    }

    [Test]
    public void Block_CarriesOverUntouched_AndExpiresAtEndOfTurnItBlocksDamage()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Hit3) });
        Give(executor, 4, NewStatusConfigs.Block, 4);
        Pass(executor, 1);
        Pass(executor, 2);
        Assert.AreEqual(4, Stacks(executor, 4, NewStatusConfigs.Block));
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(10, Health(executor, 4));
        Assert.AreEqual(1, Stacks(executor, 4, NewStatusConfigs.Block));
        Pass(executor, 2);
        Assert.IsNull(StatusAt(executor, 4, NewStatusConfigs.Block));
    }

    [Test]
    public void Block_AbsorbsAcrossMultipleHitsInSameTurn()
    {
        var executor = TestGame.StartOn(3, 3, new[] { (4, TestContent.Tough) }, new[] { (5, TestContent.Hit3), (7, TestContent.Hit3) });
        Give(executor, 4, NewStatusConfigs.Block, 4);
        Pass(executor, 1);
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 5, 4));
        Assert.AreEqual(10, Health(executor, 4));
        Assert.AreEqual(1, Stacks(executor, 4, NewStatusConfigs.Block));
        Assert.IsTrue(Cast(executor, 2, TestContent.Hit3, 7, 4));
        Assert.AreEqual(8, Health(executor, 4));
        Assert.IsNull(StatusAt(executor, 4, NewStatusConfigs.Block));
    }

    [Test]
    public void Stun_PreventsAllAbilities_DoesNotStack_AndClearsAtTurnEnd()
    {
        var executor = TestGame.StartOn(5, 1, new[] { (0, TestContent.GroundedKit), (4, TestContent.Tough) }, new[] { (1, TestContent.Tough) });
        Give(executor, 0, NewStatusConfigs.Stun, 1);
        Give(executor, 0, NewStatusConfigs.Stun, 1);
        Assert.IsFalse(Cast(executor, 1, TestContent.Hit3, 0, 1));
        Assert.IsFalse(Cast(executor, 1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, 2));
        Pass(executor, 1);
        Assert.IsNull(StatusAt(executor, 0, NewStatusConfigs.Stun));
        Pass(executor, 2);
        Assert.IsTrue(Cast(executor, 1, TestContent.Hit3, 0, 1));
    }

    [Test]
    public void Root_PreventsMoveOnly_DoesNotStack_AndClearsAtTurnEnd()
    {
        var executor = TestGame.StartOn(5, 1, new[] { (0, TestContent.GroundedKit) }, new[] { (1, TestContent.Tough) });
        Give(executor, 0, NewStatusConfigs.Root, 1);
        Give(executor, 0, NewStatusConfigs.Root, 1);
        Assert.IsFalse(Cast(executor, 1, NewAbilityConfigs.MoveOrthogonal3.Id, 0, 2));
        Assert.IsTrue(Cast(executor, 1, TestContent.Hit3, 0, 1));
        Assert.IsNull(StatusAt(executor, 0, NewStatusConfigs.Root));
    }

    [Test]
    public void Revive_WithCounter_RevivesWithSpecifiedHealth()
    {
        var executor = TestGame.StartOn(5, 1, new[] { (0, TestContent.Tough) }, new[] { (4, TestContent.Tough) });
        Give(executor, 0, NewStatusConfigs.Revive, 3);
        executor.State.Kill(At(executor, 0), null, 0);
        executor.State.Triggers.Resolve();
        Assert.IsNotNull(At(executor, 0));
        Assert.AreEqual(3, Health(executor, 0));
    }

    [Test]
    public void Revive_CounterAboveFullHealth_CapsAtFullHealth()
    {
        var executor = TestGame.StartOn(5, 1, new[] { (0, TestContent.Tough) }, new[] { (4, TestContent.Tough) });
        Give(executor, 0, NewStatusConfigs.Revive, 15);
        executor.State.Kill(At(executor, 0), null, 0);
        executor.State.Triggers.Resolve();
        Assert.IsNotNull(At(executor, 0));
        Assert.AreEqual(10, Health(executor, 0));
    }
}
