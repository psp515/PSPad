using PSPad.Abstractions;

namespace PSPad.Module.Investments.Instruments;

public sealed record DismissSplit(Guid CommandId, Guid UserId, string Ticker, DateOnly On, int Numerator, int Denominator) : ICommand;
