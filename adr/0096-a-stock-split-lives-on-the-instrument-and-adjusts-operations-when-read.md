---
title: A stock split lives on the instrument and adjusts operations when read
tags: [domain, investments, reading, quotes]
date: 2026-12-13
status: Active
---

# ADR-0096: A stock split lives on the instrument and adjusts operations when read

> Status: Active.

## Context

After a stock split the broker's new rows are in new shares, while older
operations keep the old quantity and price. Yahoo's daily closes are
split-adjusted over the whole history, so an old lot of 0.1 share bought at
1,000 is valued at today's post-split price and shows a tenth of its worth;
the value-over-time chart is wrong before the split as well. A person needs
to record a split (forward or reverse) once and see every figure in
post-split shares, and Yahoo already reports splits it knows about.

## Decision

We will store a ticker's splits on its `Instrument` (one per user and
ticker) as `StockSplit(On, Numerator, Denominator)`, written by
`RecordSplit`, `RemoveSplit` and `DismissSplit` (a dismissed Yahoo
suggestion is stored too, so it stays hidden on every device). Operations are
never rewritten: a pure `SplitAdjustment` step, run on the client before any
reader, turns each Buy, Sell and SharesReceived of that ticker dated before a
split's day (in the user's zone) into post-split shares — quantity ×
N/M, price × M/N, money unchanged — across every account. The Operations tab
keeps showing what was recorded. The quote proxy also asks Yahoo for split
events and returns them with the closes, so the client can suggest a split
that is not yet recorded or dismissed.

## Considered alternatives

- **Rewrite the operations with `EditInvestmentOperation`** — rejected:
  destructive, undo means editing every row back, and the record of what the
  broker reported is lost.
- **A split operation kind in one account** — rejected: a split happens to
  the company's shares, so it would have to be entered once per account, and
  a dated event in one timeline cannot fix the history that split-adjusted
  closes already rewrote.
- **A separate `Split` aggregate per ticker and day** — rejected: a new
  synced collection and handlers for data that always belongs to one
  instrument.

## Consequences

- Recording or removing a split changes figures on the next render; nothing
  to migrate. Older instruments load with no splits.
- Every client path that feeds operations to a reader must adjust them first
  (overview, budget link panel, import open-position check); a missed path
  shows unadjusted numbers.
- An operation dated on the split day is taken as already in new shares; a
  broker that books it otherwise needs the split dated a day later.
- Yahoo splits reach the client only through the quote cache; a cache
  document saved before this change is refetched once.
