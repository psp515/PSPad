---
title: Store skipped occurrence days beside completed days
tags: [domain, recurrence, today, sync]
date: 2026-12-07
status: Active
---

# ADR-0095: Skipped occurrence days are stored beside completed days

> Status: Active. Amends [ADR-0007](0007-recurrence-as-template-and-occurrences.md).

## Context

ADR-0007 stores only completed days of a repeating task and derives every
other day: Pending from today on, "Skipped" for any past day not done. Issue
#267 asks to skip today's repeat on purpose, so it leaves today's list without
being done, and to see afterwards which past repeats were done, skipped or
missed. A deliberate skip cannot be derived from the rule, so it has to be
stored, and the derived past state needs its own name.

## Decision

We will store a task's skipped days in a `SkippedDays` set beside
`CompletedDays`, written by a new `SkipOccurrence` command and its
`OccurrenceSkipped` event. A day is never both: skipping a done day is
rejected, and completing a skipped day clears the skip in the same decision.
`Done` and `Skipped` are read from storage; `Pending` (today and later) and
`Missed` (a past day neither done nor skipped) stay derived. Restricting a
skip to today is a client rule, so an offline skip that syncs after midnight
is still accepted.

## Considered alternatives

- **Replace `CompletedDays` with a day-to-outcome map** — rejected: a
  document migration and a synced shape change that touches every reader of
  completed days, for no behaviour the additive set cannot express.
- **Widen `CompleteOccurrence` with an outcome instead of a bool** —
  rejected: it changes a shared command contract that queued offline outboxes
  already hold, and the points logic treats that command as a plain tick.
- **Keep everything derived and only rename "Skipped" to "Missed"** —
  rejected: it cannot tell a deliberate skip from a forgotten day, which is
  what the issue asks for.

## Consequences

- Old documents load with an empty `SkippedDays`; no migration.
- The Today rule, reminder rule and occurrence statuses read two sets
  instead of one; every place that asks "is this day still to do" must check
  both.
- A skip counts like a miss for the streak and earns no points, so
  statistics and points need no change. If a skip should later pause a
  streak, only `RepeatTally` changes.
- Skipped days grow with use like completed days do; bounded by days a
  person actually skipped.
