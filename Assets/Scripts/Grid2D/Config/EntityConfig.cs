using System.Collections.Generic;

public class EntityConfig : IDisplayNamed
{
    public const int MaxAbilities = 5;

    public string Id { get; init; }
    public string DisplayName { get; init; }
    public int Cost { get; init; } = 0;
    public int Health { get; init; } = 0;
    public bool HasFacing { get; init; } = true;
    public bool OpeningHand { get; init; } = false;
    public bool IsSpell { get; init; } = false;
    public bool IsSummon { get; init; } = false;
    public bool TargetsDeck { get; init; } = false;
    public List<string> Abilities { get; init; }
    public List<(string Id, int Count)> Statuses { get; init; } = new();
}
