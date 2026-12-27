internal enum LinkState { Down, Syncing, Up }

internal enum LinkEvent { Start, Stop, Good, Bad, Silence }

/// <summary>The machine of link_state.c. The default value is down.</summary>
internal readonly record struct Link(LinkState State, int BadRun = 0)
{
    public const int BadLimit = 3;       // consecutive bad frames that drop the link

    public Link Step(LinkEvent ev) => (State, ev) switch
    {
        (_, LinkEvent.Stop) => new(LinkState.Down),
        (LinkState.Down, LinkEvent.Start) => new(LinkState.Syncing),
        (LinkState.Syncing, LinkEvent.Good) => new(LinkState.Up),
        (LinkState.Up, LinkEvent.Good) => new(LinkState.Up),
        (LinkState.Up, LinkEvent.Silence) => new(LinkState.Syncing),
        (LinkState.Up, LinkEvent.Bad) when BadRun + 1 < BadLimit
            => this with { BadRun = BadRun + 1 },
        (LinkState.Up, LinkEvent.Bad) => new(LinkState.Syncing),
        _ => this,                       // the event does not apply in this state
    };
}
