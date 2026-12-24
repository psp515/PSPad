---
title: A goal belongs to the year of its due date, else the year it was created
tags: [domain, goals, sync, persistence, ui]
date: 2026-12-22
status: Active
---

# ADR-0100: A goal belongs to the year of its due date, else the year it was created

## Context

Issue #299 asks to split goals by year, to see how many were achieved in a
year, with goals of past years kept out of the new one, and a goal aimed at
next year still worked on this year. `Goal` (ADR-0008, ADR-0065) holds a
name, a status and an optional `DueOn`; it records neither when it was
created nor when it was closed, so nothing on the document places a goal
without a due date in a year.

## Decision

We will compute a goal's year, never store it: the year of `DueOn` when it is
set, else the year of the new `Goal.CreatedAt` in the user's time zone, else
the current year. The rule (`GoalYear`) and the per-year counts
(`GoalYearSummary`) live in `PSPad.Module.Tasks` and run on the local replica,
so the year view works offline.

`Goal.CreatedAt` is set from `GoalCreated.At`; existing goals are backfilled
from their `GoalCreated` event with a new `seq`, the same boot-time backfill
ADR-0019 set up for `TodoTask.CreatedAt`.

The list of years always holds the current and the next year, so next
year can be planned in advance. `Goal.ClosedAt` records when a goal was last
achieved or marked not achieved (from the event's `At`, cleared on reopen);
it is display-only and never decides the year.

The status does not decide the year. A goal still in progress after its year
ends stays in that year, shown overdue, until it is closed or its due date
moves; it is not carried into the new year and not closed automatically.

## Considered alternatives

- **The year a goal was closed** (achieved or not achieved), open goals
  always in the current year — rejected by the maintainer: the count should
  read against what was planned for the year; it would also need a stored
  closing date.
- **A year field set by hand on the goal** — duplicates `DueOn` and drifts
  from it when the due date moves; one more command and field to sync.
- **Carry open past-year goals into the current year** — rejected: the issue
  asks that old goals stay out of new years.
- **Close open goals as not achieved when the year ends** — rejected: it
  changes documents with no user command and needs a server job.
- **A server-side view in Presentation** — would not work offline; the rule
  is cheap over the replica.

## Consequences

- No new command, event or wire field beyond `createdAt`; old clients ignore
  it.
- Moving a due date across a year boundary moves the goal between years and
  changes both years' counts; that is intended.
- A year's count is a live recomputation (AD-2): deleting a goal removes it
  from its year's count.
- An open goal from last year is only visible by switching to last year;
  the My Day goals tile still lists it as overdue, which is the reminder.
- A goal whose `GoalCreated` event is missing and which has no due date
  falls into whichever year is current.
- A goal with no due date created offline takes `GoalCreated.At` from the
  server when the command is replayed, so a goal made offline on 31 December
  and synced in January lands in January's year, the same as a task's
  `CreatedAt` (ADR-0019).
