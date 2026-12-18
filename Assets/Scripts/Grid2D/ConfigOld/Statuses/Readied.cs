public static partial class StatusConfigs
{
    public static readonly StatusConfig Readied = new()
    {
        Id = "Readied",
        DisplayName = "Readied",
        Description = "Prepared to fire Sniper Shot and build Ready Focus stacks.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Buff
    };
}
