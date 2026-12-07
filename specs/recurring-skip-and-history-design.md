# Skip a repeat and see past repeats — design

Status: Designed. Issue #267. Decision:
`adr/0095-skipped-occurrence-days-are-stored-beside-completed-days.md`.

## 1. Problem

A repeating task's day can only be done or not done. Once a day passes, My
Day for that day lists only **Completed**, so a repeat that was not done
vanishes and a missed day looks like a day the task never fell on. There is
no way to set today's repeat aside without ticking it. The task panel's
7-day strip calls every past undone day "Skipped", which is really "missed".

## 2. Decisions

### 2.1 Domain (`PSPad.Module.Tasks`)

- `TodoTask.SkippedDays : IReadOnlySet<DateOnly>`, applied from
  `OccurrenceSkipped(TaskId, OwnerId, At, Day, Skipped, Name, ListId)`.
- Command `SkipOccurrence(CommandId, UserId, TaskId, Day, Skipped)` in
  `Tasks/SkipOccurrence/`, handler mirrors `CompleteOccurrenceHandler`
  without points.
- `Decide(SkipOccurrence)`:
  - task does not repeat → rejected "That task does not repeat.";
  - `Skipped` and the task does not occur on `Day` → rejected "That task
    does not repeat on that day.";
  - `Skipped` and `Day` is completed → rejected "That day is already done.";
  - already in the requested state → no events.
- `Decide(CompleteOccurrence)` with `Completed` on a skipped day emits
  `OccurrenceSkipped(false)` then `OccurrenceCompleted(true)`.
- Today-only is a client rule; the domain accepts any occurrence day.
- `OccurrenceStatus`: `Done`, `Pending`, `Skipped` (stored), `Missed`
  (derived: past, neither done nor skipped). `Occurrences.Between` returns
  these.
- `TodoTask.OpenOn(day)`: occurs on `day`, not completed, not skipped. Every
  "still to do that day" check uses it: `TodayRule`, `ReminderRule`,
  `ListCalendar`.
- `TodayRule` plan: today excludes skipped repeats from pending and lists
  them as `Skipped`; a past day lists `Completed`, `Missed`, `Skipped`.
- Unchanged: `RepeatTally` (a skip breaks the streak), points, statistics.

### 2.2 Client (`PSPad.App`)

- `RecurrenceEditor`: below the history strip, a text button **Skip today**
  when today is an open occurrence; **Undo skip** when today is skipped.
  Chips: Done primary, Skipped secondary, Missed error, Pending default.
- My Day today: skipped tasks leave Tasks, Anytime and Schedule; a
  **Skipped** section at the bottom of the Tasks tab lists them, each with an
  undo icon button. Hidden when empty.
- My Day past day: sections **Completed**, **Missed**, **Skipped** (last two
  hidden when empty). Missed and Skipped rows have a live checkbox; ticking
  records that day's occurrence. No skip on past days.
- Strings (en, pl): `SkipToday`, `UndoSkip`, `Skipped`, `Missed`,
  `OccurrenceMissed`.
- Docs: `docs/src/pages/features.astro` and the landing page.

## 3. Tests

- Unit: `Decide` for skip (each rejection, idempotence, undo), completing a
  skipped day; `Occurrences` statuses; `TodayRule` today and past-day lists;
  `ReminderRule` skips a skipped day.
- Integration: `SkipOccurrence` round-trip through the API and sync.
- E2E: skip today → Skipped section → undo; yesterday shows Missed and a
  catch-up tick moves it to Completed.

## 4. Out of scope

- Skipping future days; skipping from a row icon.
- A skip pausing the streak.
- Past occurrences on the list month calendar.
