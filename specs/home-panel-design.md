# My Day as the home panel — design

Brief: `.impeccable/surfaces/my-day-home-panel.md`. Visual rules:
`DESIGN.md` ("The Home Panel", flat outlined tiles, one accent).

My Day (`/`) becomes the one place the day is run. It keeps everything it
shows today and gains a row of quick actions and two tiles: the month of
one budget and the goals due soonest. Habits keep their place (the Habits
tab on a phone, the Habits card on a computer). Investments stay off the
panel.

## 1. Scope

In:

- **Quick actions**: four buttons above the day's sections (they replace
  My Day's floating add button since the Amber redesign).
- **Budget tile**: this month's net, income and expenses for the **home
  budget**.
- **Goals tile**: up to three in-progress goals with a due date, nearest
  first.
- **Home budget** setting in Settings, stored on `MoneyPreferences`.
- **Flat surfaces**: `--pspad-card-shadow` becomes `none` in both themes, so
  every row group and card is flat with its 1px line (`DESIGN.md`, The Flat
  Tile Rule).

Out:

- Changing the Today rule, sections, schedule, week strip, task panel,
  habits tab or card, or the floating add button (the Amber redesign later
  removed it, `specs/amber-redesign-design.md` §6).
- Investments on the panel.
- A tile on a past or future day that shows another month.

## 2. Quick actions

Amended by `specs/amber-redesign-design.md` §6 (2026-12-20). A
`pspad-day-actions` group of up to four text `MudButton`s: below 600px one
Raised tile of four columns, each a 44px tinted circle with the accent icon
over a 12.5px label; from 600px a row of 48px pills (Raised ground, 1px
line) with a 32px tinted icon circle and the label, wrapping to two rows
when its column is narrow. It sits above the Tasks / Schedule / Habits tabs
below 1280px, on every tab, and from 1280px in the top row of My Day, left
of the tiles (#298).

| Label | Icon (Material Outlined) | Opens |
|-------|--------------------------|-------|
| Task | `AddTask` | `TaskQuery.ForNewTask(uri, due: picked day, or today on a past day)` |
| Expense | `Remove` | `EntryQuery.ForNew(uri, homeBudget, Expense)` |
| Income | `Add` | `EntryQuery.ForNew(uri, homeBudget, Income)` |
| Inbox | `MoveToInbox` | `InboxQuery.ForNew(uri)` |

Each opens the existing panel over My Day; nothing navigates away. With no
home budget, Expense and Income are not shown. Accessible names are the
labels ("Expense", "Income", "Inbox"), except Task, whose accessible name
is "Add task": My Day has no floating add button, so this button stands in
for it.

## 3. Home budget

`MoneyPreferences` gains `Guid? HomeBudgetId`, set by
`SetHomeBudget(CommandId, UserId, Guid? BudgetId)` → `HomeBudgetSet(…,
Guid? BudgetId)`. Same document, same handler shape as `SetDefaultCurrency`;
setting the same value emits nothing; `null` clears it. The domain does not
check the budget exists (the preference is the user's own pointer; a stale
id falls back below).

`HomeBudget.Pick(budgets, me, preferred)` in `PSPad.App/State` returns:

1. the preferred budget when it is in `BudgetOrder.For(budgets, me)`, not
   deleted and not archived;
2. otherwise the first such budget in `BudgetOrder` order;
3. otherwise `null`.

Settings, under the default currency: a `MudSelect` "Budget on My Day"
listing the non-archived budgets in `BudgetOrder` order, value the picked
budget; changing it sends `SetHomeBudget`. Hidden when there is no budget.

## 4. Tiles

A `pspad-day-tiles` grid (amended by `specs/amber-redesign-design.md` §6):
below 1280px under the day's sections, one column below 600px and two from
600px; from 1280px in the top row of My Day beside the quick actions, side
by side (each at least 200px), holding the budget tile, the habits tile
(today only, when a habit shows on My Day) and the goals tile. Each tile is a `PanelTile`:
`MudPaper Outlined`, 12px radius, 1px `--pspad-line`, Raised ground, no
shadow, padding 12px 14px; header row with a 30px icon tile (9px radius,
`--pspad-tint`, accent icon), title (14px, 600) and an optional chevron;
`role="region"` with `aria-label` = the title. When the tile has an `Href`
the whole header is a link to it.

### 4.1 Budget tile

Title: the budget's name. Icon `AccountBalanceWallet`. Href
`/budgets/{id}`. Body: caption "{Month} · net so far" (localized month
title from `MoneyText.MonthTitle`), the net from
`MonthTotals.For(entries of the budget, current month)` as
`MoneyText.SignedPln`, `Color.Error` when negative, else primary, 22px 600;
then Income and Expenses as two `MoneyFigure`s side by side. Shown on every
day; always the current month in the user's zone.

No budget at all: the tile shows title "Budgets", the caption "Track
spending and income in one place." and a link "Create a budget"
linking to `/budgets`.

### 4.2 Goals tile

Title "Goals". Icon `Flag`. Href `/goals`. Body: up to three rows from
`GoalsDueSoon.Pick(goals)` — goals not deleted, status `InProgress`,
`DueOn` set, ordered by `DueOn` then name, first three; overdue goals sort
first, earliest `DueOn` on top. Each
row: name (14px, one line, ellipsis) and on the right the caption from
`GoalsStrings` `PaceOverdue`, `PaceDueToday` or `PaceDaysLeft` for
`DueOn − today` (overdue in `Color.Error`). A row links to `/goals/{id}`.
Hidden when the pick is empty.

## 5. Layout

Amended by `specs/amber-redesign-design.md` §6.

- Below 1280px (Tasks tab): quick actions → tabs → sections → tiles (one
  column below 600px, two from 600px). The Habits tab holds the habit
  tiles; the habits tile is not in the tiles grid at these widths.
- 1280px and up: two equal columns, `minmax(0,1fr) minmax(0,1fr)`, each
  flowing on its own. Left: quick actions, then the day's sections. Right,
  level with the quick actions: the tiles (budget, habits as a `PanelTile`
  with the day result and tick pills, goals) side by side, then the
  schedule (#298).
- No horizontal scroll at 390px; quick action labels never wrap.

## 6. Strings

`TodayStrings` (EN / PL): `QuickTask` Task / Zadanie, `QuickExpense`
Expense / Wydatek, `QuickIncome` Income / Przychód, `QuickInbox` Inbox /
Skrzynka, `QuickActions` Quick actions / Szybkie akcje, `BudgetMonthNet`
"{0} · net so far" / "{0} · bilans do dziś", `NoBudgetTitle` Budgets /
Budżety, `NoBudgetHint` "Track spending and income in one place." /
"Wydatki i przychody w jednym miejscu.", `CreateBudget` "Create a budget" /
"Utwórz budżet", `GoalsTile` Goals / Cele. `SettingsStrings`:
`HomeBudget` "Budget on My Day" / "Budżet na Moim dniu".

## 7. Tests

- Unit: `MoneyPreferences` set / clear / no-op / ownership; `HomeBudget.Pick`
  (preferred, archived preferred falls back, deleted, shared order, none);
  `GoalsDueSoon.Pick` (filters, order, limit).
- End-to-end `47-my-day-panel.spec.ts`: quick Expense from My Day lands in
  the budget tile's net; Income likewise; the tile opens the budget;
  Settings picks a second budget and the tile follows; Inbox quick action
  captures an item; the goals tile lists a goal due in 3 days and opens it;
  at 390px the actions row fits without horizontal scroll.

## 8. Docs

`specs/ui-spec.md` My Day section lists the actions row and tiles;
`docs/src/data/features.ts` My Day entry mentions quick adds and the
budget and goals tiles; `npm run screenshots` regenerates My Day.
