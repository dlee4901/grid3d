public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Grounded = new()
    {
        Id = "Grounded",
        DisplayName = "Grounded",
        Description = "Cannot be pushed or forcibly moved.",
        Unmovable = true
    };
}
