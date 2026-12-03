# Content limits — design

Status: Built. Issue #126 (OWASP A04), part of #118.

## 1. Problem

`Decide` rejected only blank names. Nothing bounded the length of a name,
label, field value or description, nor how many steps, fields or members an
aggregate holds. A member of a shared list could send multi-MB descriptions
or thousands of steps; the text lands twice (document and event) under the
owner's `UserId`, in the owner's sync and replica, and once the document nears
MongoDB's 16 MB limit every later command on it fails with a 500.

## 2. Decision

Limits are domain rules, checked in `Decide`, so the same check runs in WASM
and on the server (`adr/0003`, `adr/0004`). They live once, as constants on
`PSPad.Abstractions.ContentLimits`, shared by every module and read by the
client for its inputs.

| Limit | Value | Applies to |
|---|---|---|
| `Name` | 64 | area, list, goal, task, step, reference item, inbox item text, habit name |
| `PointEntry.Note` | 200 | note on a points entry |
| `Label` | 64 | reference field label |
| `FieldValue` | 1,024 | reference field value |
| `Description` | 8,192 | task and reference item description (Markdown) |
| `StepsPerTask` | 128 | `AddStep` |
| `FieldsPerItem` | 64 | `AddReferenceField` |
| `MembersPerList` | 100 | `JoinTaskList` |
| `MembersPerBudget` | 100 | `JoinBudget` |

- Lengths count UTF-16 code units after the existing trim — what
  `string.Length` and the HTML `maxlength` attribute both count.
- Over a limit is a `DomainRejectedException`; the outbox surfaces it like any
  other rejection.
- Inbox item text shares `Name` because organising an item makes it a task
  name.
- A member's display name and the owner name on a share come from the
  identity provider, not from typing. They are **truncated** to `Name`, never
  rejected, so a long Keycloak name cannot lock someone out of joining.
- A full list rejects a join; the join endpoint answers its usual `404`.
- Limits apply to writes only. A document already over a limit still loads;
  adding one more step or field to it is rejected, editing it down is not.

### 2.1 Money

Money applies the same limits through its own constants, which point at
`ContentLimits` where the meaning matches:

| Limit | Value | Applies to |
|---|---|---|
| `Budget.MaxNameLength` | 64 (`Name`) | budget name |
| `MoneyEntry.MaxNameLength` | 64 (`Name`) | expense and income name |
| `BalanceSnapshot.MaxHoldingNameLength` | 64 (`Name`) | holding name |
| `MoneyEntry.MaxNoteLength` | 1,024 (`FieldValue`) | entry note |
| `CategoryName.MaxLength` | 40 | category name (unchanged, already tighter) |
| `Budget.MaxCategoriesPerKind` | 64 | `AddCategory` and the auto-add on entries |
| `BalanceSnapshot.MaxHoldings` | 64 | `AddHolding` |

### 2.2 Investments

Investments follows the same rules (`specs/investments-design.md` §3.2).
Counts are checked inside one aggregate: the portfolio for accounts and
instruments, the account for its operations.

| Limit | Value | Applies to |
|---|---|---|
| `InvestmentAccount.MaxNameLength` | 64 (`Name`) | account name |
| `InvestmentAccount.MaxBrokerAccountNumberLength` | 32 | broker account number |
| `InvestmentOperation.MaxNoteLength` | 1,024 (`FieldValue`) | operation note |
| `InvestmentOperation.MaxPositionIdLength` | 32 | broker position id |
| `InvestmentOperation.MaxCounterpartyAccountNumberLength` | 32 | counterparty account number of a transfer |
| `Instrument.MaxTickerLength` | 24 | ticker |
| `Instrument.MaxQuoteSymbolLength` | 24 | Yahoo symbol |
| `Instrument.MaxNameLength` | 64 | instrument name |
| `InvestmentOperation.MaxQuantity`, `MaxPrice` | 1,000,000,000, at most 8 decimals | quantity and price |
| `InvestmentPortfolio.MaxAccounts` | 32, archived included, deleted not | `CreateInvestmentAccount` |
| `InvestmentPortfolio.MaxInstruments` | 500 | `EnsureInstrument` |
| `InvestmentAccount.MaxOperations` | 20,000, deleted included | `RecordInvestmentOperation` |
| `XlsxReader.MaxBytes`, `XtbParser.MaxRows` | 5 MB, 20,000 data rows | XTB import file |

## 3. Client

- Every name, label, value and description input sets `MaxLength` from
  `ContentLimits`; the description editor shows a counter.
- `SyncService` keeps its 50-command batch but also stops a batch once its
  serialized envelopes pass 512 KB (always sending at least one), so a
  batch always fits the server's body limit.

## 4. Server

- `KestrelServerOptions.Limits.MaxRequestBodySize` is 1 MB (default 30 MB).
  The largest single command — an 8,192-character description with every
  character JSON-escaped — stays well under it.

## 5. Out of scope

- Inbox item count. The Inbox is never shared; a user can only fill their own.
- Per-user aggregate counts (areas, lists, tasks). Each lives in its own
  document, so none can push another past 16 MB.
