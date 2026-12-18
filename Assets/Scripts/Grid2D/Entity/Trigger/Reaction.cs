using System.Collections.Generic;

public sealed class Reaction
{
    public Trigger Trigger { get; init; }
    public GridSelection Area { get; init; }
    public EffectTargeting EffectTarget { get; init; }
    public List<AbilityEffect> Effects { get; init; } = new();
    public List<EffectStep> Steps { get; init; }
}

public sealed class ReactionInstance : ITriggered
{
    public ITriggered Owner { get; }
    private readonly Reaction _reaction;

    public string Id => Owner.Id;
    public int Count => Owner.Count;
    public Trigger Trigger => _reaction.Trigger;
    public GridSelection Area => _reaction.Area;
    public EffectTargeting EffectTarget => _reaction.EffectTarget;
    public List<AbilityEffect> Effects => _reaction.Effects;
    public List<EffectStep> Steps => _reaction.Steps;

    public static ITriggered OwnerOf(ITriggered triggered)
    {
        if (triggered is ReactionInstance reaction) return reaction.Owner;
        return triggered;
    }

    internal ReactionInstance(ITriggered owner, Reaction reaction)
    {
        Owner = owner;
        _reaction = reaction;
    }
}
