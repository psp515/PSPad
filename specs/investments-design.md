# Investments — design

Status: Built. Issue #115. Decisions: `adr/0082` (the module), `adr/0083`
(`Money` and `Currencies` move to Abstractions), `adr/0084` (Yahoo quotes),
`adr/0085` (a holding links to an investment account), `adr/0086` (phone
bottom bar), `adr/0087` (FX cost from actual conversions). UI mockups: "PSPad Investments UI"
(https://claude.ai/artifact/4yhrKTbTaLfgYVvepAdqro).

## 1. Problem and scope

A budget's balance holds one number per investment holding, typed by hand.
The user keeps several brokerage accounts (XTB: an IKE in PLN, plus accounts
in USD and EUR), wants to see what each position is worth, what was earned
and lost, and wants that value in the budget's balance on a chosen day
without retyping it.

In:

- Investment accounts, each in one currency, private to their owner.
- Operations: deposits, withdrawals, transfers in and out (between own
  accounts, to an IKE, currency conversions), buys, sells, dividends,
  withholding tax and its refunds, interest and fees. Imported from XTB's xlsx export, incrementally and
  without duplicates, or entered by hand.
- Creating an account straight from an XTB file.
- Daily closing prices from Yahoo Finance, fetched by the server at most once
  a day per symbol, and cached on the client for offline use.
- Positions with their value and profit, per account and across all
  accounts in PLN.
- A summary: total profit, realized gains and realized losses kept apart,
  unrealized profit, passive income, fees, and the currency difference.
- A price chart per instrument with buy, sell, dividend and shares-received
  markers, and a value-over-time chart against net deposits.
- Copying accounts into a budget's balance on a chosen day, as one
  Investment holding per account, with prices refreshed first.

Out:

- Brokers other than XTB for import. Other brokers are entered by hand.
- Stock splits, ticker changes, options, CFDs, crypto. Spin-offs are in, as
  shares received (§4.2, `adr/0089`).
- Intraday charts, live prices, alerts.
- Tax reports (PIT-38).
- Sharing an account. Accounts are private; only the budget copy is shared.
- Live links: a linked holding is a copy, refreshed on demand only.

## 2. Module

`src/modules/PSPad.Module.Investments`. It references `PSPad.Abstractions`
only, so it compiles to WASM and its handlers run in the browser and on the
server, like Tasks and Money (AD-3, AD-4, `adr/0082`). No module references
it; only `PSPad.Api` and `PSPad.App` do. It knows nothing about Money: the
budget link is a `Guid` on the holding (§8), and the value is computed in
`PSPad.App`, which sees both modules.

`Money` and `Currencies` move from `PSPad.Module.Money` to
`PSPad.Abstractions`, keeping their namespaces (`PSPad.Module.Money` and
`PSPad.Module.Money.Values`), so no call site, contract or stored document
changes (`adr/0083`).

```
Portfolio/      InvestmentPortfolio.cs, PortfolioAccountAdded.cs, PortfolioTickerAdded.cs
Accounts/       InvestmentAccount.cs, Broker.cs, InvestmentAccountAccess.cs,
                Create/, Rename/, Archive/, Restore/, Delete/, SetBrokerAccountNumber/
Operations/     InvestmentOperation.cs, OperationKind.cs, OperationSource.cs,
                TransferType.cs, OperationValues.cs, Record/, Edit/, Delete/, Restore/
Instruments/    Instrument.cs, QuoteSymbols.cs, Ensure/, SetQuoteSymbol/
Import/         Xlsx/ (XlsxReader, XlsxBook, XlsxSheet, XlsxCell), ExcelTime.cs,
                XtbParser.cs, XtbFile.cs, XtbFileError.cs, XtbRow.cs, XtbRowKind.cs,
                XtbComment.cs, XtbTransferComment.cs, XtbOrderFills.cs, XtbTypeMap.cs,
                XtbOpenPosition.cs, OpenPositionCheck.cs, OpenPositionDifference.cs,
                ImportProbe.cs, ImportCommands.cs, ImportRateKey.cs, ImportRowPreview.cs,
                ImportRowStatus.cs, InvestmentImportPreviewer.cs, InvestmentImportPreview.cs,
                ImportAccountPreview.cs, NewAccountProposal.cs, NewAccountChoice.cs,
                InvestmentImportPlan.cs
Reading/        LiveOperations.cs, Lots.cs, LotBook.cs, Lot.cs, ClosedResult.cs,
                Position.cs, PositionWarning.cs, Valuation.cs, AccountFigures.cs,
                PortfolioFigures.cs, PriceHistory.cs, DailyClose.cs, FxBook.cs,
                DailyRate.cs, Dated.cs, ValueOverTime.cs, ValuePoint.cs,
                AccountValueOnDay.cs, PriceMarkers.cs, PriceMarker.cs, MarkerKind.cs
DeterministicId.cs, InvestmentsModuleMarker.cs
```

Grouping operations by the user's day (`OperationDays`) lives in
`PSPad.App/State/Investments`, next to the page that shows it.

## 3. Domain model

### 3.1 Aggregates

| Aggregate | Id | Fields | Collection |
|---|---|---|---|
| `InvestmentPortfolio` | `IdFor(userId)` | `UserId`, `AccountIds[]`, `Tickers[]` | `investmentportfolios` |
| `InvestmentAccount` | Guid | `UserId`, `Name`, `Currency`, `Broker` (Xtb, Other), `BrokerAccountNumber?`, `OperationCount`, `CreatedAt`, `ArchivedAt?` | `investmentaccounts` |
| `InvestmentOperation` | Guid (§3.3) | `UserId`, `AccountId`, `Kind`, `At` (UTC instant), `Ticker?`, `Quantity?`, `Price?`, `Money`, `PositionId?`, `TransferType?`, `CounterpartyAccountNumber?`, `CounterMoney?`, `Source` (Manual, Xtb), `ExternalId?`, `Note?`, `RecordedAt`, `Deleted` | `investmentoperations` |
| `Instrument` | `IdFor(userId, ticker)` | `UserId`, `Ticker`, `Name`, `QuoteSymbol`, `UpdatedAt` | `instruments` |

- `Money` is the operation's cash effect in the **account's** currency, with
  the NBP rate to PLN of the operation's day frozen in it (AD-14). `Amount`
  is always more than 0; `Kind` gives the sign. The one exception is
  SharesReceived: it moves no cash, its `Money` is the cost basis of the
  received shares (quantity × price, rounded to 2 decimals), and that amount
  may be 0.
- `Quantity` and `Price` are in the instrument's units and currency. They
  are required on Buy, Sell and SharesReceived, and absent elsewhere. `Price` is what the
  broker reported. It feeds chart markers only, never a sum: the `Money`
  amount is the truth.
- `Kind` is one of Deposit, Withdrawal, TransferIn, TransferOut, Buy, Sell,
  Dividend, Tax, TaxRefund, Interest, Fee, SharesReceived. Deposit,
  TransferIn, Sell, Dividend, TaxRefund and Interest add cash;
  SharesReceived leaves it alone (shares that arrived without a purchase,
  such as a spin-off); the rest take it out.
- `Ticker` is the broker's ticker (`ABC.US`, `DEF.PL`). It is required on
  Buy, Sell, SharesReceived and Dividend, optional on Tax, TaxRefund and Fee (interest tax
  and stamp duty name none, a fee may), and absent on the rest.
- **Transfers.** `TransferIn` and `TransferOut` move cash between accounts.
  `TransferType` (Subaccount, Ike, CurrencyConversion) is required on them
  and absent on every other kind. `CounterpartyAccountNumber` is the other
  account's broker number, optional, transfers only. `CounterMoney` is the
  other leg of a currency conversion: its amount and currency (never the
  account's), with a rate to PLN. It is allowed only on a CurrencyConversion
  transfer, and optional there. Imported, its amount is this leg's amount
  converted at the rate in the XTB comment, rounded to 2 decimals, and its
  rate to PLN is implied by the conversion (this leg's PLN value ÷ the
  counter amount), so no extra NBP rate is fetched. Documents stored before
  these fields read them as absent.
- `PositionId` is XTB's position id. Buys sharing one form one lot; a sell
  with one closes that lot (§5.1).
- An `Instrument` holds the per-user mapping from ticker to Yahoo symbol and
  a display name. Its currency is not stored: it comes with the price series
  (§6).
- `InvestmentPortfolio` is one document per user. It exists to count: it
  lists the user's accounts and instrument tickers, so the per-user caps
  (§3.2) are checked inside one aggregate. It is created by the user's first
  `CreateInvestmentAccount` or `EnsureInstrument`.
- `OperationCount` counts every operation ever recorded in the account,
  deleted ones included, so the per-account cap (§3.2) is checked inside the
  account.
- `UserId` is the owner on every document. Accounts are private:
  `InvestmentAccountAccess.Owned(account, actorId)` grants the owner only
  and treats a deleted account as missing, and `Writable` adds the archived
  check.

### 3.2 Values and limits

| Limit | Value | Applies to |
|---|---|---|
| `InvestmentAccount.MaxNameLength` | 64 (`ContentLimits.Name`) | account name |
| `InvestmentAccount.MaxBrokerAccountNumberLength` | 32 | broker account number |
| `InvestmentOperation.MaxNoteLength` | 1,024 (`ContentLimits.FieldValue`) | note |
| `Instrument.MaxTickerLength` | 24 | ticker |
| `Instrument.MaxQuoteSymbolLength` | 24 | Yahoo symbol |
| `Instrument.MaxNameLength` | 64 | instrument name |
| `InvestmentOperation.MaxQuantity` | 1 000 000 000, at most 8 decimals | quantity |
| `InvestmentOperation.MaxPrice` | 1 000 000 000, at most 8 decimals | price |
| `InvestmentOperation.MaxPositionIdLength` | 32 | broker position id |
| `InvestmentOperation.MaxCounterpartyAccountNumberLength` | 32 | counterparty account number |
| `InvestmentPortfolio.MaxAccounts` | 32, archived included, deleted not | `CreateInvestmentAccount` |
| `InvestmentPortfolio.MaxInstruments` | 500 | `EnsureInstrument` |
| `InvestmentAccount.MaxOperations` | 20,000, deleted included | `RecordInvestmentOperation` |

Lengths count after trimming, as in `specs/content-limits-design.md`. Over a
limit is a `DomainRejectedException`, surfaced like any rejection. Counts are
checked inside one aggregate, as every other count limit is: the portfolio
for accounts and instruments, the account for its operations. The handler
stages both documents in one unit of work, the cascade pattern of
`adr/0042`. On the server the handler reloads both, so two offline devices
cannot pass a cap together.

### 3.3 Commands and rules

**Accounts**

- `CreateInvestmentAccount(accountId, name, currency, broker,
  brokerAccountNumber?)`. The currency comes from `Currencies.All` and never
  changes. It emits `InvestmentAccountCreated` on the account and
  `PortfolioAccountAdded` on the portfolio; the 33rd account is rejected:
  "You can have at most 32 investment accounts."
- `RenameInvestmentAccount`, `ArchiveInvestmentAccount` and
  `RestoreInvestmentAccount` work like their budget counterparts: archiving
  twice is a no-op, and an archived account rejects every write except
  restore ("This account is archived.").
- `SetBrokerAccountNumber` sets the number when it is empty. Changing a set
  number is rejected; it guards the import (§4.3).
- `DeleteInvestmentAccount(accountId)`, owner only, archived or not. It
  emits `InvestmentAccountDeleted` (the account's `Deleted` flag) and
  `PortfolioAccountRemoved` on the portfolio, so the account no longer
  counts toward the 32 and its broker account number is free for a new
  account. Deleting twice is a no-op. A deleted account is "That account
  does not exist." to every other command, and so to its operations' writes.
  The operations are not rewritten (an account can hold 20,000): every read
  ignores operations whose account is deleted (§5, §9). The account
  document stays, with the flag, and syncs like any deletion. Re-importing
  the same file creates a new account; operation ids derive from the
  account id, so they do not collide with the deleted account's.

**Operations**

- `RecordInvestmentOperation(operationId, accountId, kind, at, ticker?,
  quantity?, price?, money, positionId?, source, externalId?, note?,
  transferType?, counterpartyAccountNumber?, counterMoney?)`. The last three
  are optional parameters, so commands queued before them still read.
  - The money's currency must be the account's ("An operation is in the
    account's currency.").
  - A transfer needs a type ("A transfer needs a type."); any other kind
    with a type, a counterparty number or a counter amount is rejected ("Only
    a transfer has a transfer type.", "Only a transfer has a counterparty
    account.", "Only a currency conversion has a counter amount."). A
    counter amount in the account's currency is rejected ("A currency
    conversion's other side is in another currency.").
  - A manual operation has no external id; an imported one has one.
  - Recording an id that already exists, live or deleted, is a no-op. That
    makes a repeated import harmless, even from two offline devices.
  - It also emits `AccountOperationCounted` on the account. The 20,001st
    operation is rejected: "An account can hold at most 20,000 operations."
  - An imported operation's id is `IdFor(accountId, externalId)`: the
    account id XORed with a fixed salt and the numeric XTB row id, the
    pattern `BalanceSnapshot.IdFor` uses, so every device derives the same
    one. (The module may not use `System.Security.Cryptography`, so no
    name-based UUID.) An XTB id must be digits that fit a `long`; anything
    else is a row error. An imported SharesReceived takes its id from the
    XTB position id instead, with its own salt
    (`ReceivedIdFor(accountId, positionId)`; its external id is the position
    id), so it never collides with a cash row's id and a re-import finds it.
    A manual operation's id is random.
- `EditInvestmentOperation` replaces kind, time, ticker, quantity, price,
  money, position id, note and the three transfer fields. `Source` and `ExternalId` never change, so an
  edited import row stays recognised on the next import.
- `DeleteInvestmentOperation` is a soft delete. `RestoreInvestmentOperation`
  undeletes it.
- Selling more than the account holds is **not** rejected. It depends on
  other documents, and an offline device may not have them all yet. The
  reading layer flags it (§5.1).

**Instruments**

- `EnsureInstrument(ticker, name)` creates the instrument with the default
  symbol (§6.3), or does nothing when it exists. Recording or importing an
  operation with a new ticker sends it first. A new instrument also emits
  `PortfolioTickerAdded`; the 501st is rejected: "You can have at most 500
  instruments."
- `SetQuoteSymbol(ticker, symbol)` changes the Yahoo symbol: the "Fix
  symbol" action on a position that has no prices.

### 3.4 Events

`PortfolioAccountAdded`, `PortfolioTickerAdded`,
`InvestmentAccountCreated`, `InvestmentAccountRenamed`, `AccountOperationCounted`,
`InvestmentAccountArchived`, `InvestmentAccountRestored`,
`InvestmentAccountDeleted`, `PortfolioAccountRemoved`,
`BrokerAccountNumberSet`, `InvestmentOperationRecorded`,
`InvestmentOperationEdited`, `InvestmentOperationDeleted`,
`InvestmentOperationRestored`, `InstrumentEnsured`, `QuoteSymbolSet`. Each
carries the full values its fold needs (`adr/0037`).

## 4. XTB import

The import runs on the client as ordinary commands, as the budget CSV import
does (`adr/0074`). It adds no endpoint except the quote and rate lookups
both features already use.

### 4.1 File

- An `.xlsx` of at most 5 MB, read in the browser: the file is a ZIP of
  XML parts. `System.IO.Compression` and `System.Xml` both run in WASM. The
  reader understands shared strings, inline strings and numbers. Styles,
  formulas and dates as styles are ignored; times are Excel serials.
- Sheets are found by their header row, not their names, because XTB
  localises sheet names. The **Cash Operations** sheet is the one whose
  header holds `Type`, `Instrument`, `Ticker`, `Time`, `Amount`, `ID`,
  `Comment`, `Product` and `Position ID`.
- The account number is the `Account number` cell above the header of
  Cash Operations. Other sheets are not used for it: in a real export the
  Open Positions sheet carried a different number.
- At most 20,000 data rows. The `Total` row and blank rows are skipped
  silently.
- A file without a Cash Operations sheet, or without an account number, is
  a file error.
- **Several files** (issue #257). The Investments page's Import takes up to
  10 files at once; more is a page-level error naming the limit, and the
  files past it are not added. Picking again adds to the list. Each file is
  read and previewed on its own, exactly as a single file (§4.3–§4.6), with
  its own target accounts, ticks, rates and new-account names. A file with a
  file error (unreadable, over 5 MB, no Cash Operations, or a preview file
  error such as a currency mismatch) is skipped and does not block the
  others. A second file with the account number of a file already in the
  list is the file error "This account is already in the list." and is
  skipped, so the same rows are never imported twice; removing the first
  lets it in. A new account fed by two files (several accounts in one
  workbook, or a file that holds one) is created once, with the name and
  currency of the first file that carries it. The caps of 32 accounts and 500
  instruments count across all files, new accounts and tickers counted once;
  past either, the limit error shows and Import stays disabled. An account's own Import action still takes one file, since
  its rows all go to that account.

### 4.2 Rows

| XTB `Type` | Kind | Notes |
|---|---|---|
| `Stock purchase` | Buy | quantity and price from the comment |
| `Stock sell`, `Stocks/ETF sale` | Sell | quantity and price from the comment; XTB names some sells `Stocks/ETF sale` (Dec 2026), buys keep `Stock purchase` |
| `Deposit`, `IKZE deposit` | Deposit | |
| `Withdrawal` | Withdrawal | |
| `IKE deposit` | TransferIn (+) / TransferOut (−) | type Ike |
| `Subaccount transfer` | TransferIn (+) / TransferOut (−) | type Subaccount |
| `Transfer` | TransferIn (+) / TransferOut (−) | type CurrencyConversion |
| `Dividend` | Dividend | |
| `Dividend from foreign company on PL market` | Dividend | a foreign company listed on the WSE (e.g. ASB.PL); issue #258 |
| `Withholding tax` | Tax (−) / TaxRefund (+) | a positive one is a refund ("US Dividends Reclassification") |
| `Free funds interest` | Interest | |
| `Free funds interest tax` | Tax | no ticker |
| `Commission`, `SEC fee`, `Stamp duty`, `Tax IFTT` | Fee | ticker optional |
| `Total` | — | skipped silently |
| anything else | — | row error naming the type |

- **Amount.** The absolute value of `Amount`, in the account currency.
  Its sign must match the kind (a purchase is negative, a sell positive);
  a mismatch is a row error. Transfers and withholding tax take their
  direction from the sign, so they never mismatch. Zero is a row error.
- **Time.** `Time` is an Excel serial in UTC: days since 1899-12-30.
- **Trade comment.** `OPEN BUY` on a purchase, `CLOSE BUY` on a sell, then
  an optional ticker, the quantity and `@ <price>`. The quantity is either
  plain (`3`, `0.5`) or `<fill>/<order total>` (`3/7`); the row's quantity is
  always the first number. Prices have any number of decimals. For example
  `OPEN BUY 3 @ 75.90`, `OPEN BUY 3/7 @ 75.30`, `OPEN BUY ABC.US 0.5 @
  120.10`, `CLOSE BUY ABC.US 4/15 @ 74.00`. The ticker in the comment is
  ignored. An unparsable comment on a buy or sell is a row error.
- **Partial fills.** An order filled in parts comes as one purchase row per
  fill (`q/total`), sometimes each with its own `Position ID`, while the
  Open Positions sheet and later sells treat the order as one position under
  the smallest of those ids. The fills of one order are the purchases of
  one ticker with the same order total, each within 5 minutes of the
  previous fill, adding up to at most the total. They all take the smallest
  position id, and a sell naming any of them takes it too, so the order is
  one lot (§5.1).
- **Transfer comments** give the counterparty number:
  - `IKE deposit`: `Transfer out operation on account with id 11111111`
    or `Transfer in operation on account with id 11111111`. Real exports
    name the account the row is in, not the other side, so a number equal
    to the file's account number is left out and the leg has no
    counterparty. The two legs of an IKE transfer carry the same amount and,
    in practice, the same time.
  - `Subaccount transfer`: `Transfer from 11111111 to 33333333`: the "to"
    number on the negative leg, the "from" number on the positive one.
  - `Transfer`: `Currency conversion, PLN to USD from TA: 11111111 to:
    22222222, Exchange rate:0.252903`: the "to" number on the negative leg,
    the "from" number on the positive one. The comment also gives the
    counter amount: the target amount is the source amount × rate, so a
    negative (source) leg's counter amount is |amount| × rate in the target
    currency, and a positive (target) leg's is |amount| ÷ rate in the source
    currency, both rounded to 2 decimals. The rate has 6 decimals, so a
    positive leg's counter amount can be a few hundredths off the other
    file's leg. A conversion comment that does not parse leaves the counter
    amount and number out; it is not an error.
- **Ticker and name** come from `Ticker` and `Instrument`.
- **Shares received without a purchase.** A corporate action such as a
  spin-off gives shares without any cash: Cash Operations has no `Stock
  purchase` row for them, only the later `Stock sell`. The position sheets
  still list them:
  - **Closed Positions** is the sheet whose header holds `Ticker`, `Volume`
    and `Position ID` (in the export: `Instrument | Ticker | Category | Type |
    Volume | Open Price | Open Time (UTC) | Close Price | … | Product | … |
    Position ID | Comment`). Each row with a position id and a volume is
    read: ticker, instrument, product, volume, open price, open time, comment.
    A missing sheet means none.
  - **Open Positions** lot rows (§4.4) also give `Open price`,
    `Open time (UTC)` and `Product`; the instrument name comes from the
    instrument's summary row above them.
  - Position ids may be written as floats (`7.00000001E8`); an integral
    number is read as the integer id.
  - Only stock lots count: a row whose `Type` is not `BUY`, or whose
    `Category` (on Open Positions, the instrument's summary row) names a
    CFD, is never received.
  - Every position id in either sheet that no `Stock purchase` row of the
    file names (before or after the fills merge), and that no Buy already in
    the target account names, becomes one **SharesReceived** row: quantity =
    the volumes of that id summed over both sheets (a partly sold position
    is in both), price = open price, time = open time, the sheet comment as
    the note, and the account picked by `Product` like any row. Its amount
    is quantity × price, rounded to 2 decimals. A position opened before the
    first or after the last Cash Operations row is skipped: its purchase is
    in another export (Open Positions is a snapshot from the export time, so
    an older file lists lots bought later). One with no open price is a row
    error.
  - A `Stock purchase` row naming a position that the target account already
    holds as shares received is a row error ("Position … was recorded as
    shares received."), so a file with a wider period cannot count the lot
    twice.
  - These rows show in the preview after the cash rows, under the kind
    "Shares received". They are numbered after the last cash row so they can
    be ticked; an error line names them by position ("Position 700000001")
    rather than a row number.
- **External id** is `ID`; a row without one is a row error.
- **Position id** is `Position ID`; a buy or sell without one is a row
  error.
- **Rate.** A PLN account needs none. Otherwise the NBP rate for the
  operation's day, fetched once per currency over the file's date range
  (§7.2). The day is the date of `Time` in the user's stored time zone.

### 4.3 Target accounts

One XTB login has several accounts, each exported as its own file. A file
can still feed more than one PSPad account: the PLN file also holds the
`Investment Plans` product, a separate XTB sub-account with its own number.

- **Product split.** Each `Subaccount transfer` leg tells which number its
  `Product` belongs to: the negative leg's product is the "from" number, the
  positive leg's the "to" number. A product with no such leg belongs to the
  file's account number. When legs disagree, the first one in the file
  wins. Every row goes to its product's number.
- From an account's Import action, the account takes the rows of the
  number it holds. An account without a number takes the file's (and
  `SetBrokerAccountNumber` is part of the import), unless another account
  already holds that number: then it is a file error, "This file belongs to
  account {name}.", and no number is set. A number that matches none of
  the file's numbers is a file error: "This file is from account 12345678."
  The file's other numbers go to their own accounts, as below.
- Otherwise each number picks the account holding it. An unknown number
  offers a new account in the preview: the name defaults to the `Product`
  value and the number ("Investment Plans 33333333"), editable. A new
  account takes the currency the file states for it (§4.6), fixed in the
  preview. When the file states none, the file's own number takes the
  currency the user picks (Settings → Default currency preselected), and
  every other new account takes the currency of the file's account.
- Deleted accounts are not targets: neither picked by number nor counted
  as holding it.
  Confirming sends `CreateInvestmentAccount` before the operations.
- The caps apply across all of them: the 32 accounts counts every account
  the file would create, and the 500 instruments every new ticker. The
  20,000 operations is per account.

### 4.4 Preview

The preview is grouped by target account: one section per number, the
file's own number first, each with its account (or the new account it
offers), its rows, its file error and its operation-cap error.

| Status | Meaning | Ticked |
|---|---|---|
| To import | valid, id unknown | yes, can be unticked |
| Already imported | id exists and is live | n/a |
| Deleted earlier | id exists and is deleted | no, can be ticked: sends `RestoreInvestmentOperation` |
| Error | breaks a rule; the message says which | never |
| Waiting for rate | an NBP rate is still being fetched | n/a; Import waits |

**Wrong rows are shown, never hidden.** The preview lists every Error row
first, each with its row number in the sheet, the values XTB gave (type,
time, ticker, amount, ID, comment) and the reason, for example "Row 41:
unknown type 'Stock split'" or "Row 87: the comment does not say how many
shares". A switch shows errors only. Errors never block the other rows:
Import sends the ticked rows and the error rows stay out. Fixing them means
entering the operation by hand or importing a corrected file later; a
re-import skips what already came in.

**Limits in the preview.** When the ticked rows would take an account past
20,000 operations, or the new tickers past 500 instruments, the preview says
so ("This import needs 1,240 more operations than the account can take")
and Import stays disabled until rows are unticked. When the file would take
the user past 32 accounts, the accounts over the cap are not offered and
Import stays disabled. A file error in any section disables Import too.

The preview also shows the counts per kind, the new instruments, and the
**check**: the open lots the import would leave in all the file's accounts
(§5.1) are compared with the file's Open Positions sheet, when it has one,
by position id and volume. The sheet is found by a header holding
`Instrument/Position` (or `Position`), `Ticker` (or `Symbol`) and `Volume`;
XTB lists a summary row per instrument and then one row per lot, and only
the rows whose position column is a number are lots. Matching shows "Open
positions match the file". Differences are listed and do not block the
import: the sheet is a snapshot from the export time, and operations
entered by hand may explain them.

### 4.5 Confirm

Commands in order: `CreateInvestmentAccount` or `SetBrokerAccountNumber`
for every section that needs one, `EnsureInstrument` per new ticker, then
`RestoreInvestmentOperation` per ticked deleted row and
`RecordInvestmentOperation` per ticked row, oldest first across the file,
sent with `CommandSender.SendManyAsync`. The outbox ships them like any
other commands (`adr/0074` consequences apply).

### 4.6 Currency

The file states its currency in up to three places; per target number the
first that says something wins, and later ones never raise an error:

1. **Open Positions summary.** A header row `Product | Metric | Amount |
   Currency` in a sheet other than Cash Operations, then one row per
   product (`My Trades | Open position value | 1234.5 | EUR`). Reading
   stops at the first row without a product or a known currency. A number
   takes the currency of its product. An account with no open positions
   has the header and no rows.
2. **Currency conversion comments** ("Currency conversion, PLN to USD from
   TA: … to: …, Exchange rate:…"). The negative leg's own currency is the
   "from" currency, the positive leg's the "to" currency; it applies to the
   number the row belongs to (§4.3).
3. **File name.** XTB names its exports `EUR_12345678_2006-01-01_2026-11-02.xlsx`;
   the prefix before the first `_` counts when it is a code in
   `Currencies.All` (so `IKE_…` says nothing). It applies to the file's own
   number only.

A new account takes the stated currency and the preview shows it fixed
("The file says this account is in this currency."). Importing into an
existing account in another currency is a file error that blocks the
import: "This file is in EUR, but account IKE is in PLN."

## 5. Reading (pure, in the module, shared by client and server)

All figures for one account are in the account's currency; the PLN totals
across accounts are in §5.3.

### 5.1 Lots and positions

- **Lots.** Buys with the same `PositionId` form one lot: quantity and cost
  (the buys' amounts) add up. A manual buy without a position id is its own
  lot. SharesReceived opens a lot like a buy, its cost being its `Money`
  amount (the received cost basis), without touching cash.
- **Closing.** A sell with a `PositionId` closes that lot. A sell without
  one (manual) closes the ticker's lots oldest first (FIFO). A partial close
  takes cost pro rata to quantity.
- **Realized result** of a sell = its amount − the cost it closed. A
  positive result counts as a realized gain, a negative one as a realized
  loss. Gains and losses are kept apart, and their sum is shown beside them
  as the netted realized result (§5.2).
- **Oversold.** A sell needing more than the lot or ticker holds closes what
  there is, and the position carries an "Oversold by n" warning. The import
  check (§4.4) shows the same.
- **Position** per ticker: open quantity, open cost, average price (open
  cost ÷ quantity), last close, value (quantity × last close, converted to
  the account currency), unrealized result (value − open cost), the day the
  price is from, and the lots.
- **No price.** An instrument with no price series yet is valued at cost,
  unrealized 0, and marked "No price". Its row offers "Fix symbol".

### 5.2 Account figures

- Put in = deposits + transfers in that are not internal transfers (§5.3).
  Taken out = withdrawals + transfers out that are not internal transfers.
- Moved in = internal transfers in; moved out = internal transfers out
  (money moved between the user's own accounts, §5.3). The pairing runs over
  all the user's accounts, archived ones included, so one account's figures
  know which of its transfers have their other leg recorded elsewhere.
- Net deposits = put in − taken out + moved in − moved out. Every transfer
  stays a cash flow like a deposit, never profit, so splitting moves out of
  put in and taken out changes neither net deposits nor total profit.
- Cash = Σ signed amounts of every operation.
- Positions value = Σ position values. Account value = cash + positions
  value.
- Total profit = account value − net deposits.
- Realized gains, realized losses, and the **realized result** = realized
  gains + realized losses: the clean profit or loss made by selling.
- Dividends net = dividends − dividend tax + tax refunds. Passive income =
  dividends net + interest − interest tax + shares received (all Tax
  operations are subtracted, all TaxRefund operations added). Shares
  received count at their cost basis: it is value that came in without
  cash, so it is income, and selling them later realizes proceeds − that
  cost. Shares received at 0.01 and sold for 175.00 show 174.99 realized
  and 0.01 passive income, together the 175.00 of cash profit
  (`adr/0089`). The parent's cost basis is not reduced: enter a spin-off
  at the broker's near-zero price, as XTB does; splitting the parent's
  basis is out of scope.
- Unrealized (Σ positions), fees.
- **Identity:** total profit = realized gains + realized losses + unrealized
  + passive income − fees. It holds exactly in the account currency, and a
  test asserts it on every fixture.

### 5.3 Across accounts (PLN)

- **FX cost** (`adr/0087`). A non-PLN account keeps a running pool of
  (currency units, PLN cost), in operation order. A CurrencyConversion
  TransferIn whose `CounterMoney` is in PLN adds (amount, counter PLN). A
  CurrencyConversion TransferOut to PLN removes units at the pool's average
  rate (pool PLN ÷ pool units). Every operation's PLN value is its amount ×
  the pool's average rate at its time; while the pool is empty (no
  conversion yet) the operation's frozen NBP rate is used. The frozen rate is
  still stored on every amount (AD-14).
- Values today are converted at today's NBP rate; net deposits, realized,
  passive income and fees at each operation's PLN value above; unrealized at
  today's rate.
- Currency difference = total profit in PLN − (the components in PLN). It
  is what today's NBP rate adds over the average rate actually paid, and it
  is shown as its own line, so the PLN identity holds too.
- A non-PLN account shows its average rate ("Average rate 1 USD = 3.6512
  PLN") and the PLN spent on its currency (the pool's PLN cost).
- PLN accounts have no currency difference.
- **Currency exchange** (`CurrencyExchanges.For`). One row per non-PLN
  currency the user converted into or out of, over the user's non-deleted
  accounts. Each CurrencyConversion leg with a counter amount counts once:
  a leg in a foreign account counts in that account's currency (TransferIn
  bought, TransferOut sold back; its PLN is the counter amount when that is
  PLN); a leg in a PLN account counts in its counter currency (TransferOut
  bought, TransferIn sold back; its PLN is its own amount), unless it is
  paired with the other leg (§5.3 internal transfers), which then counts
  instead. So a conversion counts once whether one file or both are
  imported. Bought and sold back each give units, PLN and the average rate
  (PLN ÷ units). A conversion between two foreign currencies adds its units
  to the account currency's row but no PLN, and is left out of the averages.
  "Left from conversions" is the FX cost pool above summed over the
  accounts in that currency: the units bought minus those sold back, at
  their PLN cost, with today's NBP rate, and what today's rate would make
  of them (units × today's rate − the pool's PLN cost). It is not the cash
  held: buying shares or receiving dividends does not touch the pool, and
  the account's currency difference (§5.3) also covers what the money
  earned in the currency. A currency with no account of its own, or whose
  pool is empty (only the PLN side imported), has no such line. A PLN
  account's own view keeps only the legs recorded in it; the conversions
  line stays the user's whole pool. Also the count of conversions and the
  first and last day.
- **Operation order.** Operations run by time; operations at the same
  instant run in the broker's order (numeric XTB id), then manual ones,
  then by id.
- **All accounts** covers every account, archived ones included. Archiving
  hides an account from the chips, the positions and the sidebar, but what
  it still holds and the money that went through it stay in the PLN totals,
  so money moved out of it before archiving is neither profit nor a
  withdrawal.
- **Internal transfers.** In "All accounts", a transfer out and a transfer
  in are one internal transfer when both legs are recorded, in two
  different accounts of the user, of the same transfer type, at most one
  day apart, with matching amounts, and either leg's
  `CounterpartyAccountNumber` is the other account's broker number. Amounts
  match when the legs share a currency and an amount, or when a leg's
  `CounterMoney` is within 0.05 of the other leg's amount (a conversion
  with no counter amount on either leg is not checked). An IKE transfer
  carries no counterparty number (§4.2), so two Ike legs pair without one.
  Pairing is one-to-one, the nearest leg in time first, and is computed once
  over all the user's accounts. Both legs are left out of Put in and Taken
  out, in "All accounts" and on each account alike, so money moved between
  own accounts is not counted twice and an account never shows a move as a
  withdrawal; on one account they show as Moved in and Moved out (§5.2). In
  "All accounts" any PLN gap between them (spread, rounding) falls into the
  currency difference. A leg whose other side is not recorded (its file is
  not imported yet, or it was deleted) counts as Put in or Taken out.
- **Per account in PLN.** The same PLN figures are kept for each account on
  its own (value, cash, put in, taken out, moved in, moved out, total
  profit, realized, unrealized, dividends net, passive income, fees,
  currency difference), computed the same way as the totals, so the
  accounts' put in, taken out and value add up to "All accounts" when every
  account has today's rate. An account's PLN net deposits include its
  moves; "All accounts" has none. An account without today's rate has no
  PLN figures.

### 5.4 Converting prices

A price is in the instrument's currency; the account may be in another.
Conversion goes through PLN with NBP rates of the same day: price ×
rate(instrument) ÷ rate(account). Yahoo's `GBp` and `ILA` are minor units
and are divided by 100 first.

### 5.5 Value over time

- One point per day from the first operation to today. With more than a
  year shown, one point per week (the week's last day).
- Each point: cash plus open lots valued at the close on or before that day,
  converted with the NBP rates on or before that day, and the net deposits
  that day.
- Before an instrument's first close, its lots count at cost.
- Profit on a day is that point's value − its net deposits
  (`ValueChartData`, the chart's Profit view).
- Range chips: 3M, 1Y, All. "All accounts" sums the accounts' values in PLN
  at each day's rate; its net deposits line adds each flow's PLN value
  (§5.3) up to that day, internal transfers left out, so the last point
  matches the PLN totals.

### 5.6 Value on a day

`AccountValueOnDay.For(account, operations, prices, fx, day)` is §5.5's
point for one day, plus the day each instrument's price is from. The budget
link (§8) uses it.

### 5.7 Change today

`DayChanges` gives how much the open positions moved today, from the price
series the client already holds (§6.4): Yahoo's daily bars plus the latest
market price, dated by day. No new quote field is needed, so no ADR.

For each open position (quantity above 0), with `today` in the user's time
zone and the last close on or before `today`:

- **Traded today** (the last close is dated `today`): change = (that close
  − the last close before `today`) × quantity, and its value yesterday =
  that earlier close × quantity. Without an earlier close it is left out.
- **Not traded yet** (the last close is older, and the symbol's quote was
  fetched today): change 0, value yesterday = its value now. Before a
  market opens, on a weekend or a holiday its positions add nothing.
- **Left out:** no price at all, or a quote not fetched today (offline
  with yesterday's cache), so an old close is never read as "unchanged".

Amounts follow §5.4: instrument currency (minor units scaled) to the
account currency at the close's day. One account gives its change in its
own currency; All accounts adds each account's change × today's NBP rate
to PLN, as §5.3 does with values (an account without a rate is left out).
The percentage is the change ÷ the counted positions' value yesterday;
cash is not in it. A position bought today counts from yesterday's close.

On the Positions page the strip shows a **Today** figure (PL "Dziś") after
net deposits: the signed change in the strip's currency, green when up and
red when down, its meta the percentage, followed by "· 3 of 5 positions"
(PL "· 3 z 5 pozycji") when some open positions were left out. It is
hidden when no position was counted, or when every counted position's
change is 0 (outside a trading day, or before the markets open).

## 6. Quotes

### 6.1 Endpoint

`GET /api/investments/quotes?symbol=ABC&from=2024-01-02&refresh=false`

- Authenticated, not a command, server-only in `PSPad.Api/Quotes`, built
  like the NBP client (`adr/0084`).
- Returns `{ symbol, currency, closes: [{ date, close }], latest: { at,
  price }?, fetchedAt }`, closes from `from` (or the earliest cached) to
  today. `latest` is the most recent market price when Yahoo reports one.
- Calls `https://query1.finance.yahoo.com/v8/finance/chart/{symbol}?period1=…&period2=…&interval=1d`
  with a 10 s timeout.
- Draws on a per-user `Quotes` token bucket (burst 100, 1/s, backend-spec
  rate limits); an empty bucket answers `429` and the client keeps its stored
  series.

### 6.2 Cache

- A Mongo collection `quotes`, one document per symbol, shared by all users
  of the instance: it holds public prices, not user data. It is not synced
  and not wiped with an account.
- A request is served from the cache when its range is covered and it was
  fetched today (UTC). Otherwise the server fetches from the earlier of
  `from` and the cached start, to today, and replaces the document.
- `refresh=true` refetches when the cached copy is more than 15 minutes
  old. The budget link (§8) and the page's refresh button send it.
- Unknown symbol (Yahoo 404, or a response with no result) gives `404`.
  Yahoo 5xx, 429, timeout, network error or malformed JSON gives `502`,
  unless the cache has the symbol: then the cached copy is returned with
  `stale: true`.

### 6.3 Symbols

The default Yahoo symbol from an XTB ticker: `.PL` → `.WA`, `.UK` → `.L`,
`.US` → no suffix, `.DE` → `.DE`, `.FR` → `.PA`, `.NL` → `.AS`, other
suffixes kept as they are. `SetQuoteSymbol` overrides it per user.

### 6.4 Client

- The client keeps the last response per symbol in an IndexedDB store
  `quotes`, beside the replica. It is a cache of public data, never synced,
  cleared on sign-out with the rest.
- Opening Investments requests every held symbol not fetched today, a few at
  a time. Offline, the page uses what is stored and shows "Prices from
  27 Oct".

## 7. Rates

### 7.1 Single day

The existing `GET /api/money/nbp-rate` gives the rate on or before a day.

### 7.2 Series

`GET /api/money/nbp-rates?currency=USD&from=2024-01-02&to=2026-10-30`, new
in `PSPad.Api/Rates`, returns every published rate in the range. NBP serves
at most 93 days per call, so the server splits the range and caches each
chunk like single rates. The import uses it for frozen rates, and §5.4–5.5
use it for conversion. The client caches series in the `quotes` store under
`fx:USD`.

## 8. Budget link

### 8.1 Holding

`Holding` gains `InvestmentAccountId?` (a `Guid`, `adr/0085`). `AddHolding`
and `EditHolding` carry it, `HoldingAdded` and `HoldingEdited` record it,
and `StartBalanceMonth` copies it with the rest. Money validates nothing
about it. A month holds at most one holding per linked account ("That
account is already in this month.").

### 8.2 Add from investments

On a budget's Balance tab: a button beside "Add holding" on desktop, a row
in the + menu on phones. It opens a side panel:

1. **Day.** Defaults to today when the month is the current one, else the
   month's last day. It must lie in the month and not after today.
2. **Accounts.** The user's own unarchived accounts, all ticked. An account
   already linked in this month shows "Update" instead of "Add".
3. **Prices.** The panel requests every held symbol of the ticked accounts
   with `refresh=true`, and shows "Updating prices…". Each account then shows
   its value and the day its prices are from ("Prices from 30 Oct, 16:05").
   - Yahoo or the network down: the last cached close, marked "Prices from
     27 Oct".
   - An instrument never priced: valued at cost, marked "No price".
4. **Rate.** A PLN account needs none. Otherwise the NBP rate on or before
   the day, frozen in the holding. Offline it falls back to
   `RateSuggestion`, as `HoldingPanel` does, and the field stays editable.
5. **Confirm** sends `AddHolding` (name = account name, type Investment,
   money = value in the account currency with that rate,
   `InvestmentAccountId` set) or `EditHolding` for an already linked
   account. An account worth 0 or less is skipped with "Nothing to add".

The month needs a snapshot first; the panel sends `StartBalanceMonth` when
it has none, as the holding panel does.

### 8.3 Refresh from investments

A month with linked holdings shows "Refresh from investments" in its header.
It opens the same panel with only the linked accounts ticked; confirming
sends `EditHolding` for each. The refreshed prices also update the client's
`quotes` store, so the Investments page shows the same values afterwards.

### 8.4 Shared budgets and editing

- In a shared budget, a linked holding is an ordinary holding to members.
  Only the account's owner sees it in the panel or can refresh it.
- A linked holding shows a link icon. For the owner, the row's menu offers
  "Open account" and "Unlink" (`EditHolding` with no id).
- A holding linked to a deleted account keeps its stored value, shows
  "Account deleted" beside its currency, has no account menu, and is
  skipped by "Refresh from investments".
- Editing a linked holding by hand keeps the link; the next refresh replaces
  the value.

## 9. Screens

The mockups are the layout; the look is the app's (MudBlazor, the existing
`pspad-*` classes, ui-spec). Edits happen in side panels (`adr/0052`), one
FAB per page (`adr/0033`).

### 9.1 Navigation (`adr/0086`)

- **Phone bottom bar:** Inbox, Areas, My Day (raised), Budgets, Portfolio.
  "Investments" does not fit at 390 px, so the slot's label is "Portfolio";
  the page title stays "Investments". Goals moves to `AccountDrawer`, as the
  first row above Statistics.
- **Desktop sidebar:** an Investments group after Budgets, built like it: a
  link to `/investments`, a chevron, and the unarchived accounts with their
  total profit.
- Routes: `/investments` (all accounts), `/investments/{accountId}`,
  `/investments/import`.

### 9.2 Investments page

- **Header** like the budget page. **Account chips** below it: "All" and
  one per unarchived account; the route follows the chip.
- **Tabs:** Positions, Operations, Accounts.
- **Positions:**
  - `MoneyHero` with the account value, total profit and net deposits,
    the change today (§5.7) and cash for one account, then a stat row: put in, taken out, moved in
    and moved out (one account only, each only when not zero), realized
    result, realized gains, realized losses, unrealized, dividends net,
    passive income, fees, currency difference (PLN view only), and for a
    non-PLN account its average rate and the PLN spent on its currency
    (§5.3).
  - **Second currency.** The display currency is the user's default
    currency (Settings, PLN when unset). When the figures shown are in
    another currency (one account in USD or EUR, or "All accounts" with a
    non-PLN default), each money figure gets a smaller muted line under it,
    "≈ 2,400.00 PLN", in the display currency: the hero (value, total
    profit, net deposits, cash), every money stat tile, the account card
    (value, profit), and position rows (value, unrealized). It is the
    account's PLN figure (§5.3), divided by today's NBP rate of the display
    currency when that is not PLN; a position row takes its value or
    unrealized × today's NBP rate. Operation rows, percentages, the average
    rate and the PLN spent get none. A missing rate leaves the line out.
  - **Currency exchange card** after the stat tiles, on All accounts and on
    a PLN account (only the currencies it converted into), hidden when there
    are no conversions (§5.3): per currency "USD · bought 2,500.00 for
    9,800.00 PLN · avg 3.9200", "sold back 100.00 for 400.00 PLN · avg
    4.0000", "left from conversions 2,400.00 · NBP today 3.6500 · currency
    result −648.00 PLN" (green or red), then the count and date range,
    muted. Units converted from another foreign currency are shown apart
    ("+110.00 from another currency") and are not in the PLN sentence.
    Rates show 4 decimals.
  - Value-over-time chart (`MudChart` line): value and net deposits, with
    the range chips, 352 px tall on a wide screen and 260 px on a phone. A
    Value / Profit toggle (`MudToggleGroup`) switches to one line of profit
    (value − net deposits per day, §5.5) on its own scale. The Y axis labels
    are compact ("40k", "1.5M"; "40 tys.", "1,5 mln"). An expand button
    ("Expand chart", `OpenInFull`) in the card header opens the same chart,
    with its chips and toggle, in a full-screen `MudDialog` with a close
    button. The chart sets `MatchBoundsToSize` inside a fixed-height box,
    so its plot fills that height rather than the default 2:1 view box.
  - Positions grouped by account, each row in the `pspad-holding-row`
    layout: ticker and name, quantity × average price, value, unrealized in
    amount and percent, price date, warnings.
  - An expanded row shows the price chart (custom SVG: the close line, green
    buy, red sell and blue dividend markers with a tooltip naming the
    operation, and an amber marker for shares received) and the open lots.
  - **Closed positions.** Each account group ends with a "Closed positions ·
    n instruments  +gains · −losses" line. It is a toggle, collapsed by
    default and remembered while the page is open, that lists the account's
    closed instruments: tickers sold with no open quantity left
    (`ClosedPositions.For(operations)`, built from the lot book's closed
    pieces). One `pspad-holding-row` per ticker, newest last sale first:
    ticker and name, "Sold n · first bought → last sold", quantity sold, the
    cost of what was sold (shares received count at their cost basis), the
    proceeds, and the realized result in amount and percent of the cost,
    green or red; proceeds and result get the second-currency line. A
    click expands it like an open position: the price chart with its
    markers, and its closed lots, one per lot a sell took from (quantity,
    opened day @ average buy price, closed day @ sell price, cost, proceeds,
    result). A sell's proceeds split over the lots it took from pro rata to
    quantity; an oversold part is a lot with no opening and no cost.
  - **Prices.** Every per-unit price shown (last close, average price,
    "@ price" on operations and chart tooltips, the chart's axis labels, the
    import preview) goes through `InvestmentText.Price`: 2 decimals when
    |price| ≥ 1, 4 significant digits below 1, grouped like other amounts.
    Display only; stored prices keep their 8 decimals. The chart's axis is
    as wide as its longest label.
- **Operations:** grouped by day, newest first, filtered by kind; each row
  opens the operation panel. The FAB adds an operation.
- **Accounts:** a card per account with currency, broker, number, value and
  profit, and Rename, Archive, Import and Delete actions (Delete on archived
  cards too). Delete asks first in a `ConfirmDialog`: "Delete {name}? Its
  {n} operations will be removed. This can't be undone." with a red Delete
  button; after it the page goes to All. Archived accounts are behind a
  "Show archived" switch. Deleted accounts, and their operations, are gone
  from every chip, tab, total, chart and panel.

### 9.3 Panels

- **Operation panel.** Kind first; the fields follow it (§3.1). Transfer in
  and Transfer out ask for the transfer type and an optional counterparty
  account number; Currency conversion also offers the other side's amount
  and currency. Time
  defaults to now. Money is the amount only; its currency is the account's,
  and its rate is fetched from NBP for the day, editable, as in the entry
  panel. Shares received ask for ticker, quantity, price per share, time
  and note; the amount is quantity × price, shown and not editable. On the
  price chart they are their own marker, "Shares received".
- **Account panel.** Name, currency (fixed after creation), broker, number.
- **Import page.** Pick one or more files → a list with, per file, a header
  (file name, account number and row count, a Remove button) and its preview
  (§4.4), one section per target account, each new account with its own
  editable name → one Import for every file without a file error. Its label
  counts the ticked operations of all of them. The files' commands are sent
  file after file; a new account that two files feed (the Investment Plans
  sub-account named in the main file and its own export) is created once and
  takes both files' rows. Progress counts the commands across all files,
  handed to the local outbox; when they are all in, the page goes back to the
  imported account (one file) or to Investments (several). What is still waiting for the server shows on the
  outbox chip, like any other offline write.

## 10. Sync, storage and API

- `investmentportfolios`, `investmentaccounts`, `investmentoperations` and `instruments` join delta
  sync by `seq` (AD-6), filtered by `UserId`, through `SyncReader`,
  `SyncService`'s collection map and `MongoIndexes`. Existing replicas pull
  them from zero once (`adr/0049`). The replica keeps them in its generic
  `documents` store.
- `investmentportfolios` syncs with them.
- `investmentoperations` gets an index on `(UserId, AccountId)`.
- Commands go through `/api/commands` and the outbox; the handlers are
  registered in both hosts.
- `UserDataWipe` wipes the four collections; `quotes` is not user data.
- **Self-hosting.** The API container needs outbound HTTPS to
  `query1.finance.yahoo.com` for prices, as it needs `api.nbp.pl` for rates.
  Without it, investments work with cost values and "No price". No new env
  var or port.

## 11. Testing

Unit tests (`[UnitTest]`), behaviour only (`adr/0080`):

- Each command's rules: currency match, archived account, no-op on a known
  id, deleted ids, edits keeping source and external id, length limits, and
  the count caps (32 accounts, 500 instruments, 20,000 operations, deleted
  and archived included).
- Lots: position-id lots, partial closes, FIFO for manual sells, oversold.
- Account figures on fixtures, with the identity asserted on each; PLN
  totals and the currency difference.
- Value over time: daily and weekly points, cost before the first close,
  conversion through PLN, `GBp`.
- XTB import on synthetic xlsx files built in the test: sheet found by
  header, account number above the header, type map, comment parsing with
  fractions, all four trade comment forms, transfer and conversion comments,
  partial fills, Excel serials, sign mismatches, the statuses, re-import, the
  account-number guard, account creation, the product split into several
  accounts, the Open Positions check (both sheet layouts), error
  rows listed with row number, values and reason while the valid rows still
  import, and the cap messages. The
  user's real export never enters the repository.
- Symbol mapping.
- Change today: traded and not-yet-traded positions, stale quotes left
  out, conversion to PLN, the hiding rule.
- Budget link: value on a day, stale and missing prices, one holding per
  account, `StartBalanceMonth` carrying the id.

Integration tests (`[IntegrationTest]`): the quote endpoint against a fake
Yahoo handler (cache hit, daily refetch, 15-minute refresh, stale on
failure, 404 and 502), the NBP series chunking, sync of the new collections,
and `UserDataWipe`.

E2E: import a synthetic file, see the positions, add the account to a budget
from the Balance tab.

## 12. Delivery slices

1. `Money` and `Currencies` move; module, accounts, operations, instruments,
   sync; Operations and Accounts tabs with manual entry.
2. XTB import.
3. Quotes and series endpoints, client cache, Positions tab, figures and
   charts.
4. Budget link and the phone bottom bar.
5. Docs: `self-host.astro`, `docker/.env.example`, `features.astro`, landing
   page.
