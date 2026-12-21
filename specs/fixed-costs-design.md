# Fixed Costs Design

Monthly bills and incomes that follow a task. A fixed cost names a budget, an
amount and one task; each time the task is ticked, the server records the
amount in the budget as an expense or income on the day it was ticked.
Decision: `adr/0097`. Mockups: the "PSPad Fixed Costs" design canvas
(https://claude.ai/artifact/HAoVSAAV3poaLc84EKXbpz; layout only, styling
follows the app, `specs/ui-spec.md`). Builds on `specs/money-design.md` and
`specs/budget-overview-design.md`.

## 1. Scope

In:

- A **Fixed** view on the budget page listing its fixed costs, expenses and
  incomes, with what each one recorded this month.
- Create, edit, relink and delete a fixed cost: kind, name, category, amount
  in PLN, one linked task.
- Ticking the linked task, a one-time task or an occurrence of a repeating
  one, records one `MoneyEntry` for that completion.
- The task panel's **Budget** row shows the fixed cost that links the task,
  and opens the fixed-cost panel to link or edit it.
- An accrued entry shows a **Fixed** chip in Entries and can be edited or
  deleted like any other entry.

Out:

- Currencies other than PLN.
- A fixed cost without a task (recording on a day of the month by itself).
- Asking for the amount when the task is ticked. The fixed amount is
  recorded; a different bill is corrected in Entries.
- Removing the recorded entry when the task is unticked.
- Fixed costs in CSV import, statistics or the Stats forecast. The
  Overview's "Expected at month end" counts the ones still due
  (`budget-overview-design.md` §2.5).

## 2. Rules decided

| Question | Rule |
|---|---|
| Amount | Always the fixed cost's amount; corrected afterwards in Entries. |
| Task | Required. One task pays at most one fixed cost, across all budgets. |
| Untick | Keeps the entry. Ticking again never records a second one for the same completion. |
| Date | The day the task was ticked, in the ticking person's day as the client had it. |
| Currency | PLN only. |
| Who ticks | Anyone who completes the task records it, with or without access to the budget. |

## 3. Domain (`PSPad.Module.Money/FixedCosts`)

Money still references `PSPad.Abstractions` only and knows nothing of Tasks:
a fixed cost holds a task id, nothing more. Tasks gains no field and knows
nothing of budgets.

### 3.1 `FixedCost` aggregate

| Field | Notes |
|---|---|
| `Id` | `FixedCost.IdFor(taskId)`: the task id XOR a fixed salt, like `MoneyPreferences.IdFor`. One task, one id, so one fixed cost. |
| `UserId` | The budget's owner, always (`money-design.md` §3.2). |
| `BudgetId` | |
| `TaskId` | |
| `Kind` | `CategoryKind`: Expense or Income. |
| `Name` | Trimmed, 1–64 characters (`ContentLimits.Name`). |
| `Category` | A category name of that kind (`CategoryName`). |
| `Amount` | `decimal`, > 0, at most 2 decimal places, PLN. Stored as `Decimal128`. |
| `LinkedAt` | When the task was linked: set by create, revive and relink. A completion before it never accrues. |
| `Deleted` | Soft delete. |

Collection `fixedcosts`, synced like `moneyentries`: owned by the budget's
owner, and pulled whole for a budget the reader is a member of.

### 3.2 Commands

Every command except `AccrueFixedCost` loads the budget and passes
`BudgetAccess.To` before any fixed-cost rule. An archived budget rejects them
with "This budget is archived.".

| Command | Rules | Events |
|---|---|---|
| `CreateFixedCost(CommandId, UserId, BudgetId, TaskId, Kind, Name, Category, Amount)` | Id is `IdFor(TaskId)`. A live fixed cost with that id is rejected: "That task already pays a fixed cost.". A deleted one is revived with the new fields. A category the budget lacks is added (`CategoryAdded`), as `RecordExpense` does. | `FixedCostCreated` (+ `CategoryAdded`) |
| `EditFixedCost(CommandId, UserId, FixedCostId, Kind, Name, Category, Amount)` | Must exist and be live ("That fixed cost no longer exists."). Auto-adds a category. An edit that changes nothing emits nothing. | `FixedCostEdited` (+ `CategoryAdded`) |
| `RelinkFixedCost(CommandId, UserId, FixedCostId, TaskId)` | Moves a fixed cost to another task. The target id `IdFor(TaskId)` must not be live ("That task already pays a fixed cost."). In one unit of work: the old document is deleted, and the target is created or revived with the old fields. Relinking to the same task is a no-op. | `FixedCostDeleted` on the old, `FixedCostCreated` on the new |
| `DeleteFixedCost(CommandId, UserId, FixedCostId)` | Deleting a deleted one is a no-op. Entries it recorded stay. | `FixedCostDeleted` |
| `AccrueFixedCost(CommandId, UserId, FixedCostId, Occurrence?, Day)` — `IServerOnlyCommand` | §3.3. | `ExpenseRecorded` or `IncomeRecorded` (+ `CategoryAdded`) |

`UserId` on the four client commands is the person acting. On
`AccrueFixedCost` it is the budget's owner, set by the server.

Category cascades follow fixed costs: `RenameCategory` and `MergeCategory`
relabel live fixed costs of that kind in the same unit of work
(`FixedCostRecategorised`), and `RemoveCategory` is rejected while a live
fixed cost uses the name, the same way it is for a live entry.

### 3.3 Accrual

`AccrueFixedCost` records one entry for one completion:

- The entry id is `FixedCost.EntryIdFor(fixedCostId, occurrence)`: from the
  fixed cost id and the occurrence day for a repeating task; from the fixed
  cost id alone for a one-time task. Deterministic, so a replay, an
  untick-and-tick or a reopened task never records twice.
- If a document with that id exists, live or deleted, the command is a
  no-op. Deleting a recorded entry by hand is final for that completion.
- A completion whose event `At` is earlier than the fixed cost's `LinkedAt`
  is skipped by the bridge: a full replay of the event log (a statistics
  version bump, `adr/0037`) must not accrue ticks from before the link.
- A missing or deleted fixed cost, a missing budget or an archived budget
  rejects the command. The rejection is logged and nothing is recorded.
- The entry: `Kind`, `Name`, `Category` from the fixed cost; `Money` =
  `Amount` PLN, rate 1, dated `Day`; `Date` = `Day`; `Note` empty;
  `FixedCostId` set. A category the budget lacks by then is added.
- No access check: the server issues it, for whoever ticked (§2).

`MoneyEntry` gains `FixedCostId?`. It is set only by `AccrueFixedCost`, kept
by `EditEntry`, and it doesn't change any total or rule. A return of an
accrued expense works as for any expense.

### 3.4 Tasks: the day a task was ticked

So an offline tick synced the next day still lands on the day it happened:

- `TaskCompleted` gains `On` (`DateOnly?`), copied from `CompleteTask.On`.
- `CompleteOccurrence` gains `On` (`DateOnly?`, optional, last), which the
  client sets to `State.Today` as it does for `CompleteTask`.
  `OccurrenceCompleted` carries it.

Old events and old clients have no `On`. The bridge then takes the event's
`At` in the budget owner's stored time zone. An `On` more than 31 days
before or 1 day after `At`'s UTC date is replaced the same way, like points
(`habits-points-design.md` §2.4).

## 4. The bridge (`PSPad.Api/FixedCosts`)

`FixedCostAccrual : IDomainEventHandler`, registered beside the statistics
projections, replayed from the event marker after a restart (AD-10).

- `TaskCompleted` → occurrence `null`, task `AggregateId`.
- `OccurrenceCompleted` with `Completed = true` → occurrence `Day`.
- Any other event, including an untick, is ignored.

For each, it loads `FixedCost.IdFor(taskId)`. A missing or deleted fixed cost,
or one whose `LinkedAt` is after the event's `At`, ends there. Otherwise it
enqueues a request on `FixedCostAccrualQueue` (unbounded, in memory) and
returns; it never commits inside the pump. `FixedCostAccrualWorker`, a
background service, drains the queue and runs `AccrueFixedCost` through
`CommandDispatcher.RunAsync`, one scope per request, with:

- `UserId` = the fixed cost's `UserId`;
- `CommandId` = the entry id, so the processed-command check also stops a
  second run;
- `Day` per §3.4.

A rejection or failure is logged by the worker with the event's seq, and it
moves on. A request lost in a crash is recovered when the next start replays
the log from the marker.

The entry reaches every device of the budget's people through the normal
commit → SSE nudge → pull (AD-17). Offline, the entry appears after the tick
has synced.

## 5. Screens

Strings go to the Money feature's `.resx` in English and Polish
(`specs/localization-design.md`).

### 5.1 Budget page: **Fixed** view

- `BudgetPage` gains a fifth toggle item **Fixed** (icon `SyncAlt`) between
  Balance and Stats, route `/budgets/{id}/fixed`. Below `md` the toggle items
  show icons only, each with its name as `aria-label` and tooltip. From `md`
  up they show icon and text.
- The quick buttons on the right of the toggle become one filled
  **Fixed cost** button (`+`) while the Fixed view is open. On a phone the
  FAB adds a fixed cost. Hidden for an archived budget.
- `BudgetFixedTab` (`.pspad-fixed`):
  - a summary line: count, monthly income, monthly expenses, net, and
    "{Month}: {recorded} of {count} recorded";
  - **Expenses** and **Income** groups, each with its monthly sum, rows
    sorted by name;
  - each row:
    - an avatar letter, the name, and the category (a link that opens the
      category's entries, as in Entries);
    - the linked task's name with its list path and repeat summary, from the
      reader's own replica;
    - a status chip: **Recorded {day}** when an entry with this
      `FixedCostId` falls in the current month, else **Due {day}** from the
      task's next due date, else nothing;
    - the signed amount;
  - a task the reader can't see, or a deleted one, reads "The linked task no
    longer exists · link another" in warning colour, with the amount greyed;
  - clicking a row opens the panel;
  - with no fixed costs, an empty state: "Bills that follow a task. Tick the
    task and the amount lands in this budget." and a **Fixed cost** button.

### 5.1a Budget Overview tile

The Overview's **Fixed costs due** tile lists the unrecorded fixed costs
nearest due first and ticks their tasks in place:
`specs/budget-overview-design.md` §3.2.

### 5.2 Fixed-cost panel (`FixedCostPanel`, right drawer like `BudgetEntryPanel`)

- Title **New fixed cost** or the fixed cost's name.
- Expense | Income toggle, Name, Category (the entry panel's category picker,
  with Create), Amount with the PLN suffix.
- **Task that pays it**: a `MudAutocomplete` over the reader's open, live
  tasks in lists they can write to. Each option shows the name, the list
  path, and "monthly, 10th" for a repeating task or the due date for a
  one-time one. A task that already pays a fixed cost in the replica is
  disabled with "already linked · {name} {amount}".
- An info alert: "Each time this task is ticked, {amount} PLN is recorded as
  an {expense|income} on that day. Change the amount of one month in
  Entries."
- **Save** sends `CreateFixedCost`, or for an existing cost `EditFixedCost`,
  plus `RelinkFixedCost` first when the task changed. The kebab menu holds
  **Delete**, with confirmation.
- Opened from a task, the task is preset and the budget comes from the
  caller.

### 5.3 Entries

An entry with `FixedCostId` shows an outlined **Fixed** chip after its name.
Its secondary line reads "from "{task name}"" when the task is in the replica.

### 5.4 Task panel: **Budget** row

A property row after Points, in `TaskDetailPanel`, for tasks on a list the
reader can see:

- No fixed cost with `IdFor(task.Id)` in the replica: "Not in a budget".
  Clicking opens a menu of the reader's live, unarchived budgets. Picking
  one opens `FixedCostPanel` with the task preset. With no budget the row is
  hidden.
- A fixed cost the reader's replica holds: "−2,600.00 PLN · Rent", with the
  budget name under it. Clicking opens `FixedCostPanel` for it.
- A fixed cost in a budget the reader can't open isn't in their replica, so
  the row reads "Not in a budget". Saving there is rejected by the server
  ("That task already pays a fixed cost."). That rejection is unrecoverable:
  it is surfaced once and dropped, so the outbox never jams. The person's own
  device may keep the locally created fixed cost, which never records
  anything, and they can delete it. Known limitation.

## 6. Testing

- **Unit** (`[UnitTest]`, `test/PSPad.Module.Money.Tests`):
  - each command's rules and events;
  - `IdFor` and `EntryIdFor` are stable and distinct;
  - revive after delete;
  - relink: target live is rejected, same task is a no-op;
  - category cascades relabel fixed costs, and remove is blocked;
  - accrual: kind, amount, date, category auto-add; the second accrual and
    the one after a hand delete are no-ops; deleted cost and archived budget
    reject.
- **Unit** (Tasks): `TaskCompleted.On` and `OccurrenceCompleted.On` carry the
  command's `On`.
- **Integration** (`[IntegrationTest]`, Testcontainers Mongo, `test/PSPad.Api.Tests`):
  - ticking a one-time task records one entry; ticking an occurrence records
    one;
  - untick plus tick records nothing more;
  - a replay of the event log records nothing more, and a completion from
    before the link records nothing;
  - a list member without budget access ticks and the entry is recorded;
  - `On` decides the date over a late `At`;
  - sync pulls `fixedcosts` for owner and member.
- **E2E** (`test/e2e/scenarios/46-fixed-costs.spec.ts`):
  - create a repeating task, add a fixed cost on the Fixed view linked to
    it, tick it on My Day;
  - Entries shows the entry with the **Fixed** chip, and the Fixed view shows
    **Recorded**;
  - link a second task from the task panel's Budget row;
  - at phone width the budget toggle shows icons only and fits without
    horizontal scroll.

## 7. Docs

- `docs/src/data/features.ts`: a fixed-costs line under budgets.
- `npm run screenshots` after the budget page changes.
- `specs/money-design.md` §1: "Recurring expenses" leaves Out and points
  here. `specs/modules-spec.md`: Money owns `FixedCost` and `fixedcosts`.
  `AGENTS.md` §3 gains this spec, and §4 AD-14 cites `adr/0097`.
