# Surface brief: My Day as the home panel

Status: draft for confirmation (2026-12-20). Mode: **Operate**.

## 1. Job and audience

The maintainer (and household members on their own accounts) opens `/`
several times a day: in the morning on the phone to see the day, during the
day to tick tasks and log a spend, in the evening at the computer to plan.
They want the one place where the day is run, without hopping between
My Day, Budgets and Habits.

## 2. Outcome and proof

From one screen, without leaving it:
- see the week strip and the chosen day's tasks; tick, skip, open a task;
- add a task, an expense, an income or an Inbox item in one tap;
- see this month's net, income and expenses for the panel budget;
- tick today's habits and see the day's points; see goals with a due date.

Success: a normal day needs no other screen except to open a task or a
budget's detail. PSPad-specific truth: a ticked task can book its fixed cost
and its points, and the budget tile shows it moving.

## 3. Selected direction

Inside the established world (`DESIGN.md`, "The Home Panel"): flat outlined
tiles, one user accent, colour only for state and main action. Structural
thesis: **tasks are the spine, tiles sit around them.** My Day keeps its
identity and route; it gains tiles rather than becoming a dashboard of
equals. Interaction is mixed: tasks and habits act in place; budget and
goals tiles preview and open their screen.

Phone, top to bottom:
1. Header and week strip (unchanged behaviour).
2. Quick actions: one row of four pill buttons (Task, Expense, Income,
   Inbox).
3. Day tasks: today's sections (Overdue, Scheduled, any time, Completed,
   Skipped) and the Tasks / Schedule switch, as today.
4. Tiles: Habits & points (tick in place), Budget this month (preview,
   tap opens the budget), Goals due soon (preview, tap opens the goal).

Desktop (from 960px): week strip across; a left column with quick actions
and day tasks; the schedule in the middle as today; a right column of tiles
(budget, habits & points, goals). Under 1280px the schedule goes back to a
tab and the tiles sit right of the tasks.

## 4. Scope and boundaries

- Production-ready My Day on phone and desktop, with e2e, spec update in
  `specs/ui-spec.md`, a new design spec `specs/home-panel-design.md`, and
  regenerated screenshots.
- Untouched: the Today rule (`adr/0078`), recurrence rules, what each section
  contains, the schedule timeline, task panel, offline behaviour, route `/`.
- Investments stay off the panel (confirmed).
- Other screens are reworked later in the same style; only shared pieces
  (tile component, flat groups) land now.
- Anti-goals: a wall of equal tiles that pushes tasks below the fold; any
  smart-home brown or yellow; new shadows.

## 5. States and ranges

- Tasks: 0 to ~40 on a day; empty day keeps "Nothing planned for today."
- Budgets: none (tile shows "Create a budget"), one (used by default), many
  (Settings picks the panel budget; default the first).
- Habits: none (tile hides or offers "Add a habit"), 1–10 shown on My Day.
- Goals: none (tile hides), several with dates (show the 3 nearest).
- Past day: tiles for habits and points show that day; quick actions add
  to the picked day where it applies; budget tile stays on the current month.
- Offline: all tiles render from the local replica; adds go to the outbox.
- Shared budget: totals as in the budget's Overview.

## 6. Interaction and layout

- Quick actions open the existing add flows (task panel with the picked day,
  expense/income dialog for the panel budget, Inbox capture) without
  navigation.
- Tiles are flat Raised surfaces, 12px radius, 1px line, icon tile in the
  accent tint, title, one key figure, a short caption; the whole tile is the
  target where it opens a screen; inner ticks are separate targets.
- Habits tile replaces today's Habits tab (phone) and card (desktop) on
  My Day, keeping their behaviour.
- Sections and tiles keep accessible names so e2e reads them by role.

## 7. Constraints and open decisions

- Blazor WASM + MudBlazor; prefer MudBlazor components (`MudPaper`,
  `MudButton`, `MudChip`).
- Panel budget choice is a per-user setting (Presentation `UserView`);
  needs a backend-spec check and, if it adds a stored field, an ADR note.
- My Day page reads Money documents from the local replica; confirm the App
  already references `PSPad.Module.Money` (it does for Budgets).
- English and Polish strings for every new label.
- Open: exact tile copy; whether the Income quick action is hidden when the
  panel budget is read-only for a member.
