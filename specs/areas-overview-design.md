# Areas overview — design

Status: Designed. Mockup: artifact "Areas Overview"
(https://claude.ai/artifact/Brhjh7KZabzX6z9Wudbo18), board "Desktop · /areas".
Desktop only: the phone navigation is unchanged.

## 1. Problem

Budgets and Investments have an index page that sums them up; areas do not.
An area page shows only "3 lists · 5 open tasks". Nothing shows overdue work,
what is due today, or what was finished this week or month, per area or in
total.

## 2. Route and navigation

- New page `/areas/overview` (`AreasOverviewPage.razor`). `/areas` keeps
  redirecting to the last area, so the phone bottom bar's Areas tab is
  unchanged.
- The sidebar's **Areas** group header becomes a link to `/areas/overview`,
  as Budgets and Investments already link to their index pages
  (`NavSidebar.GroupHeader` with an href).
- Nothing on the phone links to it; opened directly on a phone it still
  renders (cards stack).

## 3. Reading (`PSPad.App/State/AreaOverview.cs`, pure, unit-tested)

`AreaOverview.For(ListPlacement placement, IReadOnlyList<Area> areas,
IEnumerable<TodoTask> tasks, DateOnly today, TimeZoneInfo zone, DateOnly
weekStart)` returns totals plus one row per live area in `Position` order,
then a **Shared with me** row when `placement.HasShared`.

A row: area id, name, list count (task lists only; reference lists are not
counted), open, overdue, due today, done this week, done this month.
Totals sum the rows; list count is the number of distinct lists.

Per live (not deleted) task of a list placed in that area:
- **Open:** a one-time task with no `CompletedAt`; a recurring task that is
  not `EndedBy(today)`.
- **Overdue / due today:** from `TodayRule.Select(tasks, today)` — an entry
  with `Overdue` counts as overdue, any other entry as due today (recurring
  occurrences open today count as due today, never overdue).
- **Done this week / this month:** one-time tasks whose `CompletedAt` day in
  `zone` falls in [`weekStart`, `today`] / [first of `today`'s month,
  `today`]; plus, for recurring tasks, each `CompletedDays` day in the same
  ranges.
- `weekStart` = `WeekDays` start of `today`'s week in the current culture
  (as the My Day week strip).

## 4. Screen (desktop)

As the mockup, with MudBlazor and existing `pspad-*` patterns:
- `PageHeading` "Areas" with subtitle "{n} areas · {m} lists".
- **Totals card:** "Open tasks · all areas" as the large number, then
  Overdue (error colour when > 0), Due today, Done this week, Done this month.
- **Area cards** in a two-column grid (`MudGrid`, `xs=12 md=6`): folder icon,
  name, "{n} lists", four figures (Open, Overdue, Done this week, Done this
  month), a `MudProgressLinear` of done this month / (done this month + open)
  and the caption "{x} done this month · {y} still open". The whole card is a
  link to the area (`AreaLinks.For`); Shared with me uses its own name and
  "Lists others shared with you".
- No areas: the existing empty state with New area.
- Strings in `SharedStrings`/`ListsStrings` en and pl.

## 5. Tests

- Unit: `AreaOverview` (open, overdue, due today, recurring never overdue,
  done this week/month incl. recurring days and zone, deleted tasks and
  areas ignored, reference lists not counted, shared bucket, totals).
- E2E: a scenario seeds two areas with tasks, clicks the sidebar Areas
  header, sees totals and per-area figures, and opens an area from its card.

## 6. Out of scope

- Phone entry points; charts; goals per area.
