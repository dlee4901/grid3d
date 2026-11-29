public enum MatchFormat { OneVsOne, TwoVsTwo }

public static class MatchFormats
{
    public static readonly MatchFormat[] All =
    {
        MatchFormat.OneVsOne,
        MatchFormat.TwoVsTwo
    };

    public static int PlayerCount(this MatchFormat format) => format == MatchFormat.TwoVsTwo ? 4 : 2;

    public static int SideOf(this MatchFormat format, int player)
    {
        if (player < 1) return 0;
        if (format == MatchFormat.TwoVsTwo) return (player - 1) % 2 + 1;
        return player;
    }

    public static bool HasTeammates(this MatchFormat format) => format == MatchFormat.TwoVsTwo;

    public static string Label(this MatchFormat format) => format == MatchFormat.TwoVsTwo ? "2v2" : "1v1";
}
