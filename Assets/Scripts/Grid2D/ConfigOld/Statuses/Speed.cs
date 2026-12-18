public static partial class StatusConfigs
{
    public static readonly StatusConfig Speed = new()
    {
        Id = "Speed",
        DisplayName = "Speed",
        Description = "Move distance is modified by the counter.",
        Counter = StatusCounter.Signed
    };
}
