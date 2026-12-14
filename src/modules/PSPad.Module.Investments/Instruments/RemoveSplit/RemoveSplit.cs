using PSPad.Abstractions;

namespace PSPad.Module.Investments.Instruments;

public sealed record RemoveSplit(Guid CommandId, Guid UserId, string Ticker, DateOnly On) : ICommand;
