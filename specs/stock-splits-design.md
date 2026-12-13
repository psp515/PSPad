# Stock splits — design

Status: Designed. Decision: `adr/0096-a-stock-split-lives-on-the-instrument-and-adjusts-operations-when-read.md`.
Mockups: artifact "Stock Splits" (https://claude.ai/artifact/QhKEYDPCaVXfH22NYDe4PU),
board "Splits on the real Positions screen" is the binding layout.

## 1. Problem

After a split, older operations keep their old quantity and price while
Yahoo's closes are split-adjusted for the whole history. A lot of 0.1 share
bought at 1,000 USD before a 10-for-1 split is valued at 0.1 × 80 = 8 USD
instead of 80 USD; average price, unrealized result, the value chart and the
buy markers are all off.

## 2. Domain (`PSPad.Module.Investments`, WASM-safe)

- `StockSplit(DateOnly On, int Numerator, int Denominator)` in
  `Instruments/`. 10 for 1 is `(10, 1)`; a 1-for-10 reverse split is `(1, 10)`.
  `Factor` = Numerator / Denominator.
- `Instrument` gains `Splits` (ordered by `On`) and `DismissedSplits`,
  both `[JsonInclude]` lists, empty on older documents.
- Commands (ticker addresses the instrument, like `SetQuoteSymbol`):
  - `RecordSplit(CommandId, UserId, Ticker, On, Numerator, Denominator)` →
    `SplitRecorded`;
  - `RemoveSplit(CommandId, UserId, Ticker, On)` → `SplitRemoved`;
  - `DismissSplit(CommandId, UserId, Ticker, On, Numerator, Denominator)` →
    `SplitDismissed`.
- Rules:
  - missing instrument or another user's → "That instrument does not exist."
    (unrecoverable);
  - numerator and denominator whole numbers 1–1000, not both equal →
    "A split is between 1 and 1000 new shares for 1 to 1000 old ones, and
    changes the count.";
  - `On` more than one day after the command's UTC day → "A split can't be in the future.";
  - a different split already on that day → "That ticker already has a split
    on that day."; the same one → no events;
  - at most 50 splits → "A ticker has at most 50 splits.";
  - `RemoveSplit` of a day with none → no events;
  - `DismissSplit` of one already dismissed → no events; at most 50.

## 3. Reading

- `SplitAdjustment.Apply(operations, instruments, zone)` (public, pure):
  for each live Buy, Sell or SharesReceived with a ticker whose instrument
  has splits, the product of the factors of every split whose `On` is after
  the operation's day in `zone` is applied: quantity × factor, price ÷ factor
  (rounded to `InvestmentOperation.MaxDecimals`), money unchanged. Untouched
  operations are returned as they are; adjusted ones are copies, never the
  stored document.
- The client adjusts once, before any reader:
  - `InvestmentQuery` builds figures, values, portfolio and closed positions
    from the adjusted list; `InvestmentOverview` keeps both `Operations`
    (as recorded, for the Operations tab and panels) and `Adjusted` (for
    positions, lots, markers, closed positions, exchanges);
  - `InvestmentLinkPanel` (`AccountValueOnDay`) and the import page's
    open-position check use adjusted operations too.
- Readers' signatures do not change.

## 4. Quotes

- `YahooQuoteClient` asks `events=div,split` and parses
  `chart.result[0].events.splits` entries (`date` unix seconds + gmt offset →
  day, `numerator`, `denominator`; non-integer or non-positive ones are
  skipped).
- `YahooChart`, `QuoteSeriesView` gain `Splits` (`QuoteSplitView(DateOnly On,
  int Numerator, int Denominator)`), an init property defaulting to empty so
  older payloads still deserialize.
- The `quotes` cache document stores the splits and a `WithSplits` flag; a
  document without it is a cache miss once.
- The client's `PriceHistory` carries `Splits` from the series.

## 5. Client

- `SplitSuggestions.For(instrument, quoteSplits, operations, ticker, zone)` in
  `PSPad.App/State/Investments/` (unit-tested): Yahoo splits that are not
  recorded (same day) or dismissed (same day and ratio), dated after the
  ticker's first live operation, with at least one adjustable operation dated
  before it. A recorded split on the same day with another ratio wins.
- Position row (`PositionRow.razor`), as on the real-screen board:
  1. **Warning row** (the existing `pspad-position-warning` row): per
     suggestion a warning chip "Split {N} for {M} on {day} not applied" with
     **Apply** (`RecordSplit` with Yahoo's values) and **Dismiss**
     (`DismissSplit`) text buttons.
  2. **Record split** text button in the detail footer, before Change symbol;
     opens `SplitDialog` (`MudDialog`): split date (`MudDatePicker`, default
     today, no future), "New shares" and "Old shares" numeric fields (default
     2 and 1), quick chips 2×, 3×, 5×, 10×, 1:10, a preview of the first lot
     before the date ("0.1 @ 1,000.00 → 1 @ 100.00, cost unchanged"), Cancel
     and Record split. Rejections show like other dialogs.
  3. **Splits line** above "Price symbol", hidden when empty: caption
     "Splits:" and a closable chip per split "{N} for {M} · {day}"; closing
     asks `ConfirmDialog` "Remove split {N} for {M} on {day}? {ticker} goes
     back to the figures before it." → `RemoveSplit`.
- The lots table, row, hero, tiles, chart and markers follow from the
  adjusted operations; no other control changes. Closed positions use
  adjusted operations; their rows get no split controls.
- Strings in `InvestmentsStrings` en and pl.
- Docs: `docs/src/data/features.ts` investments entry.

## 6. Tests

- Unit: `Instrument` decisions; `SplitAdjustment` (forward, reverse, two
  splits, split-day operation untouched, other ticker and cash kinds
  untouched, money unchanged, zone edge, removal); `SplitSuggestions`; Yahoo
  split parsing (via the quote endpoint integration test if parsing is not
  unit-reachable).
- Integration: the three commands through `/api/commands` and sync;
  `/api/investments/quotes` returning splits from a stubbed Yahoo, and a
  pre-change cache document refetched.
- E2E: a seeded SNDK position (0.1 @ 1,000 before, 0.5 @ 95 after) with a
  stubbed quote reporting a 10-for-1 split: the warning row shows, Apply
  fixes quantity and value, the Splits chip shows, removing it via the
  confirm restores the old numbers; Record split from the dialog works the
  same.

## 7. Out of scope

- Splits in the Operations tab or as operations.
- Adjusting operations dated on the split day.
- Server-side readers (none exist today).
