# Goals by year — design

Issue #299. Mockup: Design canvas
https://claude.ai/artifact/S8aCGhxrCXYeGBYpS3kHMe. Visual rules: `DESIGN.md`.
Decision record: `adr/0100-a-goal-belongs-to-the-year-of-its-due-date.md`.

The Goals page (`/goals`) shows one year at a time, with a count of how many
of that year's goals were achieved. Goals of past years stay out of the
current year.

## 1. Scope

In:

- A year for every goal, computed by a pure rule in `PSPad.Module.Tasks`.
- `Goal.CreatedAt`, set from `GoalCreated`, backfilled for existing goals.
- A year switcher, a year summary tile and year-filtered sections on `/goals`.
- The chosen year in the address (`/goals?year=2025`).

Out:

- A stored year on the goal, or a command to set one.
- Closing goals automatically when a year ends.
- A year view in Statistics; a summary across all years.
- Changes to the goal page, the goal panel (beyond a draft due date from
  the address), the My Day goals tile
  (`GoalsDueSoon`) or Statistics.

## 2. The year of a goal

`GoalYear.Of(goal, zone, today)` in `PSPad.Module.Tasks/Goals/`:

1. `DueOn` is set → `DueOn.Year`.
2. Otherwise `CreatedAt` is set → the year of `CreatedAt` in the user's time
   zone (`TodayRule.TodayIn(createdAt, zone).Year`).
3. Otherwise (an orphan with neither) → `today.Year`.

The status plays no part: an in-progress goal due in 2025 stays in 2025
after the year ends, shown overdue there, and never appears in 2026. A goal
due next year belongs to next year even while it is worked on now. Moving
its due date moves it to another year.

`GoalYear.Years(goals, zone, today)`: the distinct years of the goals that
are not deleted, plus `today.Year`, ascending.

`GoalYearSummary.For(goals, year, zone, today)`: of the goals that are not
deleted and belong to `year`, the counts `Achieved`, `NotAchieved`,
`InProgress` and `Total`.

Both are pure and WASM-safe, next to the Today rule's other callers.

## 3. `Goal.CreatedAt`

`DateTimeOffset? CreatedAt`, `[JsonInclude]`, set in `When(GoalCreated)` from
the event's `At`. No new event, no command change.

`MongoBackfill.EnsureCreatedAtAsync` gains `goals` / `GoalCreated`, the same
backfill as for tasks, reference items and lists (ADR-0019): a goal document
without `createdAt` takes its `GoalCreated` event's `at` and a new `seq`, so
an already-synced replica receives it. A goal with no `GoalCreated` event is
left alone and falls under rule 3.

## 4. The Goals page

Order, top to bottom (mockup, both phone artboards):

1. `PageHeading` "Goals", with no actions: its "Add goal" button (computer
   widths) goes, like the floating add button (phone widths). The add row
   below is the one way to add a goal at every width.
2. **Year switcher** `pspad-goals-year`: a `MudIconButton` `ChevronLeft`
   (aria-label "Previous year"), the year as text (18px, 600), a
   `MudIconButton` `ChevronRight` ("Next year"). Each arrow steps to the
   neighbouring entry of `GoalYear.Years`, not to the neighbouring number,
   and is disabled at either end. Centred; 44px targets.
3. **Year summary** `pspad-goals-year-summary`: a flat outlined tile
   (`PanelTile` look, `DESIGN.md`). Label "YEAR 2025" (label style); the
   achieved count (28px, 600) followed by "of 9 achieved"; a 6px bar with an
   achieved segment (success green) and a not-achieved segment (error red)
   over the line colour; caption "2 not achieved · 3 in progress", omitting
   a zero part. Hidden when the year has no goals.
4. Sections In progress / Achieved / Not achieved, as now, holding only the
   chosen year's goals. A goal with no `DueOn` shows a "no due date" chip
   after its name (caption, outlined pill) in place of the due caption.
   In progress is shown whenever the year has any goal, even with no goal
   in progress, because it holds the add row.
5. **Add row** `pspad-goals-add`: the last row of In progress, an open row
   (`DESIGN.md`) that is a real button: accent `Add` icon in the status-icon
   column, then the label in the accent colour. In the current year the
   label is "Add goal" and the new goal has no due date, as today. In any
   other year it is "Add goal for 2025" and the new goal's draft due date is
   31 December of that year, so it lands in the year on screen; the date can
   be changed or cleared in the panel before saving. It opens
   `GoalQuery.ForNew(uri, dueOn)` (`?goal=new&due=2025-12-31`, the same
   `due` format as `TaskQuery`); `GoalDetailPanel` seeds `_draftDueOn` from
   it.
6. `EmptyState` (`NoGoalsYet`) when the chosen year has no goals; its
   create button carries the add row's label and does the same.

The year comes from `?year=` (`GoalQuery.Year(uri)`); missing, unparsable or
not in `GoalYear.Years` → `today.Year`. The arrows navigate with
`replace: false`, so Back returns to the previous year; Back from a goal's
page returns to the year it was opened from. `GoalQuery.For` / `ForNew`
today drop the whole query (`QueryString.Without`); on `/goals` they keep
`year`, so opening the goal panel does not jump back to the current year;
closing a panel (`AppShell.ClosePanel`) keeps `day` and `year`.

`today` and the zone are `AppState.Today` and `AppState.TimeZone`.

## 5. Strings

`GoalsStrings` (EN / PL):

| Key | EN | PL |
|-----|----|----|
| `PreviousYear` | Previous year | Poprzedni rok |
| `NextYear` | Next year | Następny rok |
| `YearLabel` | Year {0} | Rok {0} |
| `YearAchieved` | of {0} achieved | z {0} osiągniętych |
| `YearNotAchieved` | {0} not achieved | {0} nieosiągnięte (plural forms per `specs/localization-design.md`) |
| `YearInProgress` | {0} in progress | {0} w toku |
| `NoDueDate` | no due date | bez terminu |
| `AddGoalForYear` | Add goal for {0} | Dodaj cel na {0} |

## 6. Tests

- Unit (`PSPad.Module.Tasks.Tests`): `GoalYear.Of` (due date wins over
  creation; no due date → creation year in the zone, with a goal created
  2025-12-31 23:30 UTC in `Europe/Warsaw` landing in 2026; orphan → today's
  year); `GoalYear.Years` (deleted goals ignored, today's year always in,
  ascending); `GoalYearSummary.For`; `Goal` sets `CreatedAt` from
  `GoalCreated`.
- Integration (`PSPad.Api.Tests`): the backfill sets `createdAt` on a goal
  without it and gives it a new `seq`; a goal that has it is untouched.
- End-to-end: extend `28-goals-and-goal-pages.spec.ts` — goals due this
  year and last year; the page opens on this year with only its goals and
  the summary; Previous year shows last year's goals and `?year=` in the
  address; Next year is disabled on the current year when nothing is due
  later; a goal without a due date shows its chip in this year; the add
  row on last year opens New goal with 31 December of last year as its due
  date and the saved goal is counted in last year; on this year it opens
  New goal with no due date. The step that adds through the floating
  button / heading button moves to the add row.
- Existing scenarios keep goals they assert on `/goals` inside the current
  year (`inThisYear` in `helpers/dates.ts`), so they pass in late December.
- Screenshots: `npm run screenshots` in `test/e2e` for the goals page.

## 7. Docs

`docs/src/data/features.ts`: the Goals entry mentions the year view and its
count; "Annual plans" in `planned` loses "year-end summary" (now shipped)
and keeps "Yearly goals" as plans.
