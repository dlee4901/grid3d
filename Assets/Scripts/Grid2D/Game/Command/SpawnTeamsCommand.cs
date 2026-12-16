public sealed class SpawnTeamsCommand : Command
{
    private readonly bool _spawnPlaced;

    public SpawnTeamsCommand(bool spawnPlaced = false) => _spawnPlaced = spawnPlaced;

    public override int IssuingPlayer => 0;
    public override bool RequiresActiveTurn => false;

    internal override bool ApplyTo(GridState state)
    {
        state.SpawnTeams(_spawnPlaced);
        state.ResolveForcedPasses();
        return true;
    }
}