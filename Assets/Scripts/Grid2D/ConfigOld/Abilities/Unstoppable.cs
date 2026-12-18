public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Unstoppable = new()
    {
        Id = "Unstoppable",
        DisplayName = "Unstoppable",
        Description = "Cannot have negative Speed or be Rooted.",
        PreventRoot = true,
        PreventNegativeSpeed = true
    };
}
