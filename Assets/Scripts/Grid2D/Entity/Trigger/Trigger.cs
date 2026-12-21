public enum GameEvent { TurnStart, TurnEnd, DamageDealt, DamageTaken, HealthReduced, Died, GameStart, Moved, TileLeft, AbilityUsed, DamageBlocked, Played, Summoned }

public sealed class Trigger
{
    public GameEvent On { get; init; }
    public Occupant Subject { get; init; } = Occupant.Self;
    public GridSelection Range { get; init; }
    public Condition When { get; init; } = Condition.Always;
}
