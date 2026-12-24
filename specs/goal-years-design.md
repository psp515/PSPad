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
are not deleted, plus `today.Year` and `today.Year + 1` (so next year can be
planned before it starts), ascending.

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

## 3a. `Goal.ClosedAt`

`DateTimeOffset? ClosedAt`, `[JsonInclude]`: set from the event's `At` by
`GoalAchieved` and by `GoalStatusSet` to Achieved or NotAchieved; cleared by
`GoalReopened` and `GoalStatusSet` to InProgress. No backfill: goals closed
before this field show no closing date. The goal page shows it ("Achieved on
12 Dec" / "Not achieved on 12 Dec", year added when not the current year).

## 4. The Goals page

Order, top to bottom (mockup, "Cele · 2026" and "Cele · 2025" artboards;
amended 2026-12-24 after the first build was reviewed):

1. `PageHeading` "Goals", with no actions: its "Add goal" button (computer
   widths) goes, like the floating add button (phone widths). The add
   action below is the one way to add a goal at every width.
2. **Year strip** `pspad-goals-years`, built like My Day's `WeekStrip`
   (`DESIGN.md`, Week strip) so the two read as one control:
   - up to five years of `GoalYear.Years`, a window around the chosen
     year (start = clamp(index − 2, 0, count − 5));
   - each year is a `MudButton` tile: a caption "4/8" (achieved / total
     for that year) over the year number, and under it a 5px accent dot
     when the year has a goal in progress; the chosen year is filled with
     the accent (`aria-pressed="true"`), the current year ringed
     (`aria-current="date"`); accessible name "2025, 2 of 5 achieved"
     plus ", goals in progress" when the dot shows;
   - phone: circles (pill-shaped to fit four digits), no arrows, a
     horizontal swipe steps to the neighbouring year; from 960px: 52px
     tall Raised tiles with a 1px line and 12px radius, with
     `MudIconButton` `ChevronLeft` "Previous year" / `ChevronRight`
     "Next year" that step to the neighbouring entry of `GoalYear.Years`,
     disabled at either end;
   - shared tile/circle styling is lifted from the `pspad-week-*` rules
     rather than copied, so a change to one changes both.
3. **Year summary** `pspad-goals-year-summary`: a flat outlined tile
   (`PanelTile` look, `DESIGN.md`). Label "YEAR 2025" (label style); the
   achieved count (28px, 600) followed by "of 9 achieved"; a 6px bar with an
   achieved segment (success green) and a not-achieved segment (error red)
   over the line colour; caption "2 not achieved · 3 in progress", omitting
   a zero part. Hidden when the year has no goals.
4. **Add action** `pspad-goals-add`: one quick action under the summary,
   the same component look as My Day's quick actions (`DayQuickActions`:
   a 48px pill with a 32px tinted icon circle and the label; on a phone the
   same pill, not the four-column tile). In the current year the label is
   "Add goal" and the new goal has no due date, as today. In any other year
   it is "Add goal for 2025" and the new goal's draft due date is 31
   December of that year, so it lands in the year on screen; the date can
   be changed or cleared in the panel before saving. It opens
   `GoalQuery.ForNew(uri, dueOn)` (`?goal=new&due=2025-12-31`, the same
   `due` format as `TaskQuery`); `GoalDetailPanel` seeds `_draftDueOn` from
   it. Shown also when the year has no goals.
5. Sections In progress / Achieved / Not achieved, holding only the chosen
   year's goals; each section hides when empty. A goal with no `DueOn`
   shows a "no due date" chip after its name (caption, outlined pill) in
   place of the due caption. An in-progress row carries a 36px
   `MudIconButton` with the trophy icon (success colour), accessible name
   "Mark as achieved", before its "…" menu; it sends
   `SetGoalStatus(Achieved)` without opening anything. "Mark as not
   achieved" stays in the "…" menu only.
6. `EmptyState` (`NoGoalsYet`) when the chosen year has no goals, without
   its own create button (the add action above it does that).

The year comes from `?year=` (`GoalQuery.Year(uri)`); missing, unparsable or
not in `GoalYear.Years` → `today.Year`. The strip navigates with
`replace: false` (arrows, tiles and swipes alike), so Back returns to the previous year; Back from a goal's
page returns to the year it was opened from. `GoalQuery.For` / `ForNew`
today drop the whole query (`QueryString.Without`); on `/goals` they keep
`year`, so opening the goal panel does not jump back to the current year;
closing a panel (`AppShell.ClosePanel`) keeps `day` and `year`.

`today` and the zone are `AppState.Today` and `AppState.TimeZone`.

## 4b. Critique amendments (2026-12-24, `/impeccable critique`, 22/40)

Applied on top of §4 and §4a; where they conflict, this section wins.

- **Strip** (F2, F9, F13, F20): caption "2 of 5" (`YearCount`), not "2/5";
  each tile has a `title` equal to its accessible name; on a past year the
  dot uses the warning colour; from 960px the strip sits inline in the
  `PageHeading` row like My Day's week strip (`pspad-day-week-inline`
  pattern); Left/Right arrow keys inside the group step years.
- **Summary tile** (F11): no "YEAR 2025" label; its region keeps the
  accessible name "Year 2025".
- **Add action** (F8): only for the current and future years; a past year
  shows none (and its empty state has no create button).
- **Close a past year** (F10): on a past year with goals in progress, a
  Raised outlined banner `pspad-goals-close-year` above the sections:
  "2 goals from 2025 are still open" (`CloseYearOpen`, plural), with a
  button "Mark all not achieved" (`CloseYearAll`); on a past year each
  in-progress row also shows a "Mark not achieved" icon button next to the
  achieve button. Every status change shows a snackbar with Undo (below).
- **Status action on rows** (F3, F6, F7): the action icon is the outlined
  check-circle (`Icons.Material.Outlined.TaskAlt`) in the default text
  colour, not the green trophy (green stays the achieved state); 44px
  targets with an 8px gap; accessible name "Mark {goal} achieved"
  (`MarkGoalAchieved`), likewise `MarkGoalNotAchieved`; tooltip = the same
  text.
- **Feedback and undo** (F4): every status change from the list, the banner
  or the goal page shows a MudSnackbar "Marked achieved" / "Marked not
  achieved" / "2 goals marked not achieved" with an Undo action that sends
  `ReopenGoal` for each goal changed.
- **Rows** (F5, F16, F17): achieved names at full text colour (only not
  achieved stay muted); the goal name is a real `<a href="/goals/{id}">`
  stretched over the row, buttons are siblings, not inside a `role=link`;
  due captions include the year when it differs from the current year.
- **Goal page** (F12, F14, F15, F18, F19, F6): the status chip goes; the
  summary card shows the closing date from `ClosedAt` when closed; the
  status buttons move inside the summary card under the progress bar, the
  achieve button uses the same outlined check-circle icon with the accent
  as a filled button (one colour story: accent = action, green = state);
  the phone FAB menu uses a "more" icon (`MoreVert`) instead of "+"; the
  Pace card shows an overdue goal as text ("5 days overdue") with no
  time-elapsed ring; "That goal is not there anymore." gets a "Back to
  goals" button.

## 4c. Second critique fixes (2026-12-24, 27/40)

- **Row layout** (F1): the due caption never takes the name's width; on a
  row it sits on the line under the name (with the progress count) at
  every width, and the name wraps by words with a minimum width. Below
  600px the past-year "Mark not achieved" icon moves into the row's "…"
  menu (the banner keeps the bulk action); the achieve icon stays. An e2e
  layout assertion checks at 390px that a past-year in-progress row's name
  box is at least 40% of the row width.
- **Pace on closed goals** (F2): the Pace card shows only for goals in
  progress.
- **Back keeps the year** (F3): the goal link on `/goals` carries
  `?year=` when a year other than the current one is chosen, and the goal
  page's back arrow and "Back to goals" return to `/goals?year=` of the
  goal's own year (`GoalYear.Of`), plain `/goals` for the current year.
- **Snackbar names the goal** (F6): one goal → "{goal} marked achieved" /
  "{goal} marked not achieved" / "{goal} reopened"; several keep the
  counted message.
- **Past-year due captions** (F7): on a past year, in-progress rows show a
  muted "Due 30 Nov" (no year, no red); red "Overdue" stays for the
  current year.

## 4d. Polish after the second critique (2026-12-24)

The findings left after §4c (critique snapshot 2026-12-24T13-30-00Z):

- **Empty year caption** (F8): a tile whose year has no goals shows "—"
  instead of "0 of 0"; its accessible name says "2027, no goals yet"
  (`YearTileEmpty`).
- **Snackbar icon** (F9): goal status snackbars use the `TaskAlt` icon.
- **Dots** (F10): a past year with open goals shows a hollow 6px ring in
  the warning colour; a current or future year with open goals keeps the
  filled accent dot. Shape, not hue alone, tells them apart.
- **Back to this year** (F13): when the current year is outside the strip's
  five-year window, a text button "This year" (`ThisYear`) after the strip
  jumps to it.
- **Menu without duplicates** (F11): a row's "…" menu lists only the status
  changes that have no visible button on that row at that width (so on a
  desktop past-year row neither achieve nor not-achieve; on a phone
  past-year row only not-achieve; on a current-year row only not-achieve).
- **Which year an undated goal counts in** (F14): the "no due date" chip
  has a tooltip "Counts toward 2026, the year it was added"
  (`NoDueDateYear`); the close-year banner names undated goals separately
  ("1 of them has no due date", `CloseYearUndated`, plural).
- **Status shown once** (F12): when a goal is closed the page subtitle is
  dropped; the summary card's "Achieved on …" carries it.
- **Summary card** (F15): due date on the left and "4 of 5 done" on the
  right of one row, the count never wrapping.
- **Progress chart** (F4, F5): shown only when there are at least three
  weekly points and the screen is at least 600px wide; otherwise the Pace
  card takes the full width.

## 4a. The goal page

Under the `PageHeading` of `/goals/{id}`, before the summary card, a row of
status buttons (`pspad-goal-status-actions`, wrapping on a phone):

- in progress: a filled accent `MudButton` "Mark as achieved" (trophy
  icon) and an outlined `MudButton` "Mark as not achieved" (cancel icon,
  error colour icon);
- achieved or not achieved: one outlined `MudButton` "Reopen" (the
  existing `MarkInProgress` text), which sends `ReopenGoal`.

They send `SetGoalStatus` / `ReopenGoal` like the panel's Status select;
no new command. The page's subtitle and status chip update from the sync
echo as today.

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
| `YearTile` | {0}, {1} of {2} achieved | {0}, osiągnięte {1} z {2} |
| `YearTileOpen` | {0}, {1} of {2} achieved, goals in progress | {0}, osiągnięte {1} z {2}, są cele w toku |
| `YearsLabel` | Years | Lata |

The goal page reuses `MarkAchieved`, `MarkNotAchieved` and `MarkInProgress`
("Reopen" in the button; check the existing EN/PL values read well as a
button and add `Reopen` / "Otwórz ponownie" if `MarkInProgress` does not).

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
  the summary; Previous year (or last year's tile) shows last year's goals and `?year=` in the
  address; Next year is disabled on the current year when nothing is due
  later; a goal without a due date shows its chip in this year; the add
  action on last year opens New goal with 31 December of last year as its due
  date and the saved goal is counted in last year; on this year it opens
  New goal with no due date. The step that adds through the floating
  button / heading button moves to the add action.
- Existing scenarios keep goals they assert on `/goals` inside the current
  year (`inThisYear` in `helpers/dates.ts`), so they pass in late December.
- End-to-end for the 2026-12-24 amendment (scenario 28): the strip shows
  last year and this year as tiles with their "achieved/total" captions,
  the chosen one pressed; picking last year's tile moves to `?year=`; the
  add action (not a row) opens New goal; the trophy on an in-progress row
  moves the goal to Achieved and updates the summary; on a goal's page
  "Mark as not achieved" closes it and "Reopen" puts it back in progress.
- Screenshots: `npm run screenshots` in `test/e2e` for the goals page.

## 7. Docs

`docs/src/data/features.ts`: the Goals entry mentions the year view and its
count; "Annual plans" in `planned` loses "year-end summary" (now shipped)
and keeps "Yearly goals" as plans.
