namespace PSPad.Api.FixedCosts;

public sealed record FixedCostAccrualRequest(
    Guid FixedCostId, Guid EntryId, Guid UserId, DateOnly? Occurrence, DateOnly Day, long Seq);
