namespace PSPad.App.State.Search;

public sealed record SearchScope(Guid UserId, DateOnly Today, string SharedWithMeName);
