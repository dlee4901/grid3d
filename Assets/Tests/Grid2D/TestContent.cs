using System.Collections.Generic;
using NUnit.Framework;

[SetUpFixture]
public class TestContent
{
    public const string Cheap = "Test.Cheap";
    public const string Locked = "Test.Locked";
    public const string WarmingUp = "Test.WarmingUp";
    public const string Step = "Test.Step";
    public const string Poke = "Test.Poke";
    public const string Count = "Test.Count";
    public const string KillThenCount = "Test.KillThenCount";
    public const string CountAllies = "Test.CountAllies";
    public const string BlastAll = "Test.BlastAll";
    public const string BlastNotSelf = "Test.BlastNotSelf";
    public const string Pair = "Test.Pair";
    public const string StabEnemy = "Test.StabEnemy";
    public const string Axe = "Test.Axe";
    public const string Tough = "Test.Tough";
    public const string BurnTouch = "Test.BurnTouch";
    public const string Hit3 = "Test.Hit3";
    public const string StrengthHit = "Test.StrengthHit";
    public const string Shove = "Test.Shove";
    public const string Blazing = "Test.Blazing";
    public const string Avenger = "Test.Avenger";
    public const string Vengeance = "Test.Vengeance";
    public const string Volatile = "Test.Volatile";
    public const string Explode = "Test.Explode";
    public const string Scavenger = "Test.Scavenger";
    public const string Feast = "Test.Feast";
    public const string Lead = "Test.Lead";
    public const string LeadKit = "Test.LeadKit";
    public const string LeadOnlyKit = "Test.LeadOnlyKit";
    public const string Lunge = "Test.Lunge";
    public const string DoubleOpenerKit = "Test.DoubleOpenerKit";
    public const string GroundedKit = "Test.GroundedKit";
    public const string FlyKit = "Test.FlyKit";
    public const string SpawnCheap = "Test.SpawnCheap";
    public const string MovePulse = "Test.MovePulse";
    public const string MovePulseKit = "Test.MovePulseKit";
    public const string DiagHit3 = "Test.DiagHit3";
    public const string BlazeHitKit = "Test.BlazeHitKit";
    public const string AreaHit3 = "Test.AreaHit3";
    public const string AutoShoot = "Test.AutoShoot";
    public const string Sentry = "Test.Sentry";

    public static readonly CountingEffect Counter = new();
    public static readonly CountingEffect AllyCounter = new() { Relation = Occupant.Ally };
    public static readonly CountingEffect NotSelfCounter = new() { Relation = Occupant.Occupied & ~Occupant.Self };

    public static void ResetCounters()
    {
        Counter.Reset();
        AllyCounter.Reset();
        NotSelfCounter.Reset();
    }

    public const string CostlyUnit = "Test.Unit.Costly";

    public static string UnitWith(string abilityId) => "Test.Unit." + abilityId;

    [OneTimeSetUp]
    public void Register()
    {
        Register(NewStatusConfigs.Burn);
        Register(NewStatusConfigs.Frost);
        Register(NewStatusConfigs.Speed);
        Register(NewTerrainConfigs.Plain);
        Register(NewTerrainConfigs.Water);
        Register(NewTerrainConfigs.Chasm);
        Register(NewAbilityConfigs.Unmovable);
        Register(NewAbilityConfigs.TreeFall);
        Register(NewUnitConfigs.Tree);
        Register(NewStatusConfigs.Strength);
        Register(NewStatusConfigs.Defense);
        Register(NewStatusConfigs.Barrier);
        Register(NewStatusConfigs.Block);
        Register(NewStatusConfigs.Stun);
        Register(NewStatusConfigs.Root);
        Register(NewStatusConfigs.Revive);
        Register(NewStatusConfigs.Shield);
        Register(NewAbilityConfigs.FireMagePassive);
        Register(new AbilityConfig
        {
            Id = Vengeance,
            Trigger = new Trigger { On = GameEvent.Died },
            Effects = new List<AbilityEffect> { new DamageEffect { Relation = Occupant.Enemy, Amount = 3 } }
        });
        Register(new AbilityConfig
        {
            Id = Explode,
            Trigger = new Trigger { On = GameEvent.Died },
            Area = GridSelection.Steps(GridDirection.Orthogonal, 1),
            Effects = new List<AbilityEffect> { new DamageEffect { Relation = Occupant.Occupied, Amount = 2 } }
        });
        Register(new AbilityConfig
        {
            Id = Feast,
            Trigger = new Trigger
            {
                On = GameEvent.Died,
                Subject = Occupant.Occupied & ~Occupant.Self,
                Range = GridSelection.Steps(GridDirection.Orthogonal, 3)
            },
            Effects = new List<AbilityEffect> { new StatusEffect { Relation = Occupant.Self, Status = "Strength", Amount = 1 } }
        });
        RegisterUnit(new AbilityConfig { Id = Cheap, Targeting = SelfOnly(), Effects = Idle() });
        RegisterUnit(new AbilityConfig { Id = Locked, Targeting = SelfOnly(), Effects = Idle(), Locked = true });
        RegisterUnit(new AbilityConfig { Id = WarmingUp, Targeting = SelfOnly(), Effects = Idle(), Warmup = 1 });
        RegisterUnit(new AbilityConfig
        {
            Id = Step,
            Targeting = AdjacentTile(),
            Effects = new List<AbilityEffect> { new MoveEffect() }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = Poke,
            Targeting = AdjacentTile(),
            Effects = new List<AbilityEffect> { new NoOpEffect { Relation = Occupant.Any } }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = Count,
            Targeting = AdjacentTile(Occupant.Any),
            Effects = new List<AbilityEffect> { Counter }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = KillThenCount,
            Targeting = AdjacentTile(Occupant.Any),
            Effects = new List<AbilityEffect> { new DamageEffect { Amount = 1 }, Counter }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = CountAllies,
            Targeting = AdjacentTile(Occupant.Any),
            Effects = new List<AbilityEffect> { AllyCounter }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = BlastAll,
            Targeting = AdjacentBlast(),
            Effects = new List<AbilityEffect> { Counter }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = BlastNotSelf,
            Targeting = AdjacentBlast(),
            Effects = new List<AbilityEffect> { NotSelfCounter }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = Pair,
            Targeting = DistinctPair(),
            Effects = new List<AbilityEffect> { Counter }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = StabEnemy,
            Targeting = AdjacentEnemy(),
            Effects = new List<AbilityEffect> { Counter }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = Axe,
            Targeting = new PositionTargeting
            {
                SelectableArea = GridSelection.Ray(GridDirection.Orthogonal, 3)
            },
            Effects = new List<AbilityEffect>
            {
                new CooldownEffect { Relation = Occupant.Occupied & ~Occupant.Self, Turns = 2, When = Var.Distance >= 2 },
                new DamageEffect { Relation = Occupant.Occupied & ~Occupant.Self, Amount = Value.If(Var.Distance <= 1, 5, 3) }
            }
        });
        RegisterUnit(new AbilityConfig { Id = Tough, Targeting = SelfOnly(), Effects = Idle() }, health: 10);
        RegisterUnit(new AbilityConfig
        {
            Id = BurnTouch,
            Targeting = AdjacentTile(Occupant.Any),
            Effects = new List<AbilityEffect> { new StatusEffect { Status = "Burn" } }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = Hit3,
            Targeting = AdjacentTile(Occupant.Any),
            Effects = new List<AbilityEffect> { new DamageEffect { Amount = 3 } }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = StrengthHit,
            Targeting = AdjacentBlast(),
            Effects = new List<AbilityEffect>
            {
                new StatusEffect { Relation = Occupant.Self, Status = "Strength", Amount = 2 },
                new DamageEffect { Relation = Occupant.Enemy, Amount = 1 }
            }
        });
        RegisterUnit(new AbilityConfig
        {
            Id = Shove,
            Targeting = AdjacentTile(Occupant.Any),
            Effects = new List<AbilityEffect> { new PushEffect { Distance = 5 } }
        });
        RegisterUnit(new AbilityConfig { Id = Blazing, Targeting = SelfOnly(), Effects = Idle() }, health: 10, passives: new List<string> { NewAbilityConfigs.FireMagePassive.Id });
        RegisterUnit(new AbilityConfig
        {
            Id = Avenger,
            Targeting = AdjacentTile(Occupant.Any),
            Effects = new List<AbilityEffect> { new DamageEffect { Amount = 3 } }
        }, passives: new List<string> { Vengeance });
        RegisterUnit(new AbilityConfig { Id = Volatile, Targeting = SelfOnly(), Effects = Idle() }, passives: new List<string> { Explode });
        RegisterUnit(new AbilityConfig { Id = Scavenger, Targeting = SelfOnly(), Effects = Idle() }, health: 10, passives: new List<string> { Feast });
        RegisterCostlyUnit();
        RegisterKits();
    }

    private static void RegisterKits()
    {
        Register(NewAbilityConfigs.MoveOrthogonal3);
        Register(NewAbilityConfigs.MoveFlyOrthogonal3);
        Register(new AbilityConfig
        {
            Id = Lead,
            Keywords = Keyword.Opener,
            Targeting = AdjacentTile(),
            Effects = new List<AbilityEffect> { new MoveEffect() }
        });
        RegisterKit(LeadKit, Lead, Hit3);
        RegisterKit(LeadOnlyKit, Lead);
        Register(new AbilityConfig
        {
            Id = Lunge,
            Keywords = Keyword.Opener,
            Targeting = AdjacentTile(),
            Effects = new List<AbilityEffect> { new MoveEffect() }
        });
        RegisterKit(DoubleOpenerKit, Lead, Lunge, Hit3);
        RegisterKit(GroundedKit, NewAbilityConfigs.MoveOrthogonal3.Id, Hit3);
        RegisterKit(FlyKit, NewAbilityConfigs.MoveFlyOrthogonal3.Id);
        RegisterUnit(new AbilityConfig
        {
            Id = SpawnCheap,
            Targeting = AdjacentTile(),
            Effects = new List<AbilityEffect> { new SpawnEffect { Unit = UnitWith(Cheap) } }
        });
        Register(new AbilityConfig
        {
            Id = MovePulse,
            Trigger = new Trigger
            {
                On = GameEvent.Moved
            },
            Effects = new List<AbilityEffect>
            {
                Counter
            }
        });
        RegisterKit(MovePulseKit, NewAbilityConfigs.MoveOrthogonal3.Id, MovePulse);
        RegisterUnit(new AbilityConfig
        {
            Id = DiagHit3,
            Targeting = new PositionTargeting
            {
                SelectableArea = GridSelection.Steps(GridDirection.Diagonal, 1, passthrough: Occupant.Any)
            },
            Effects = new List<AbilityEffect>
            {
                new DamageEffect { Amount = 3 }
            }
        });
        RegisterKit(BlazeHitKit, Hit3, NewAbilityConfigs.FireMagePassive.Id);
        Register(new AbilityConfig
        {
            Id = AutoShoot,
            Cooldown = 2,
            Trigger = new Trigger
            {
                On = GameEvent.TurnEnd
            },
            Area = GridSelection.Ray(GridDirection.North, 3),
            Effects = new List<AbilityEffect>
            {
                new DamageEffect
                {
                    Relation = Occupant.Occupied & ~Occupant.Self,
                    Amount = 3,
                    When = Is.FirstInLine
                }
            }
        });
        RegisterKit(Sentry, AutoShoot);
        RegisterUnit(new AbilityConfig
        {
            Id = AreaHit3,
            Targeting = AdjacentTile(Occupant.Any),
            Effects = new List<AbilityEffect> { new DamageEffect { Amount = 3, Area = true } }
        }, health: 10);
    }

    private static void RegisterKit(string kit, params string[] abilityIds)
    {
        var unitId = UnitWith(kit);
        if (IdRegistry<EntityConfig>.TryGet(unitId, out _)) return;
        IdRegistry<EntityConfig>.Register(new EntityConfig
        {
            Id = unitId, Cost = 1, Health = 10, Abilities = new List<string>(abilityIds)
        });
    }

    private static List<AbilityEffect> Idle() => new() { new NoOpEffect() };

    private static PositionTargeting SelfOnly() => new()
    {
        SelectableArea = GridSelection.Steps(GridDirection.Orthogonal, 0, minDistance: 0)
    };

    private static PositionTargeting AdjacentEnemy() => new()
    {
        SelectableArea = GridSelection.Steps(GridDirection.Orthogonal, 1, selectable: Occupant.Enemy)
    };

    private static PositionTargeting DistinctPair() => new()
    {
        Targets = 2,
        SelectableArea = GridSelection.Steps(GridDirection.All, 4, minDistance: 0, selectable: Occupant.Occupied)
    };

    private static void RegisterCostlyUnit()
    {
        if (IdRegistry<EntityConfig>.TryGet(CostlyUnit, out _)) return;
        IdRegistry<EntityConfig>.Register(new EntityConfig
        {
            Id = CostlyUnit, Cost = 11, Health = 1, Abilities = new List<string> { Cheap }
        });
    }

    private static PositionTargeting AdjacentBlast() => new()
    {
        SelectableArea = AdjacentTile(Occupant.Any).SelectableArea,
        EffectArea = GridSelection.Steps(GridDirection.Orthogonal, 1, minDistance: 0)
    };

    private static PositionTargeting AdjacentTile(Occupant passthrough = Occupant.Empty) => new()
    {
        SelectableArea = GridSelection.Steps(GridDirection.Orthogonal, 1, passthrough: passthrough)
    };

    private static void Register<T>(T item) where T : INameId
    {
        if (!IdRegistry<T>.TryGet(item.Id, out _)) IdRegistry<T>.Register(item);
    }

    private static void RegisterUnit(AbilityConfig ability, int health = 1, List<string> passives = null)
    {
        if (!IdRegistry<AbilityConfig>.TryGet(ability.Id, out _)) IdRegistry<AbilityConfig>.Register(ability);
        var unitId = UnitWith(ability.Id);
        if (IdRegistry<EntityConfig>.TryGet(unitId, out _)) return;
        var abilities = new List<string> { ability.Id };
        if (passives != null) abilities.AddRange(passives);
        IdRegistry<EntityConfig>.Register(new EntityConfig { Id = unitId, Cost = 1, Health = health, Abilities = abilities });
    }
}
