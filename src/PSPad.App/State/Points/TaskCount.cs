namespace PSPad.App.State.Points;

public sealed record TaskCount(Guid TaskId, string Name, int Points, int Today, int Week, int Month);
