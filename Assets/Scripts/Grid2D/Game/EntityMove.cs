public readonly struct EntityMove
{
    public int Uid { get; }
    public GridPosition From { get; }
    public GridPosition To { get; }
    public bool Teleport { get; }
    public bool Forced { get; }
    public bool Flying { get; }
    public bool Passing { get; }
    public GridPosition? Source { get; }

    public EntityMove(int uid, GridPosition from, GridPosition to, bool teleport = false, bool forced = false, GridPosition? source = null,
                      bool flying = false, bool passing = false)
    {
        Uid = uid;
        From = from;
        To = to;
        Teleport = teleport;
        Forced = forced;
        Flying = flying;
        Passing = passing;
        Source = source;
    }
}
