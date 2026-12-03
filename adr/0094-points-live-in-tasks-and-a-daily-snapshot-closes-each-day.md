---
title: Habits and points live in the Tasks module, and a daily snapshot closes each day
tags: [architecture, domain, modularity, offline, sync]
date: 2026-12-01
status: Active
---

# ADR-0094: Habits and points live in the Tasks module, and a daily snapshot closes each day

> Status: Active

## Context

Issue #264 asks to score behaviour: habits ticked many times a day, tasks
linked with a value, and hand-written entries make a day result; at the end
of the day a positive result joins a plus pool, a negative one a minus pool;
plus points can be spent, the minus pool paid off. Completing a linked task
must record its points once and keep them if the task is unticked, offline
as well (AD-5), whichever screen ticks it. The pools follow from every entry
ever made, and an entry can be deleted or synced late into a day that has
already ended.

## Decision

We will model `Habit`, `PointsBoard` (one per person, the linked tasks and
their values), `PointEntry` (one document per tick or hand entry) and
`PointsDay` (one per person per closed day) as aggregates in
`PSPad.Module.Tasks`, so the shared `CompleteTask` and `CompleteOccurrence`
handlers can stage a task's `PointEntry` in the same unit of work. The entry's
id is derived from the completer, the task and the occurrence, so a replay or
a re-tick never records twice.

The pools are never a stored balance: a pure `PointsLedger` computes them
from entries. A server `BackgroundService` writes a `PointsDay` snapshot for
each closed day in the person's stored zone through a server-only command; a
change to a closed day marks the person dirty from that day and the service
re-closes from there. Clients start from the latest snapshot they hold and
fall back to the full history when an entry may predate it.

## Considered alternatives

- **A server projection from `TaskCompleted` events.** No change to the task
  handlers, but a task completed offline shows no points until the next sync.
- **A second command from the client when a linked task is ticked.** Works
  offline, but every screen that ticks a task must remember it, and a missed
  or doubled command is a wrong score.
- **A new `PSPad.Module.Habits`.** Cleaner boundaries, but `Tasks` may only
  reference `Abstractions` (AD-4), so its handlers could not record points
  without an event round-trip through the server.
- **A stored balance updated by each entry.** Cheap to read, but a deleted or
  late entry needs a compensating update every time, and offline devices
  would race on one number.
- **No snapshot, always compute from all entries.** Simplest and always
  right; the snapshot exists because the maintainer asked not to recompute a
  long history on every open.

## Consequences

- Linked-task points appear the moment the task is ticked, on any screen,
  offline too.
- `PSPad.Module.Tasks` grows by four aggregates; points stay inside the
  WASM-safe module, with no new module edge.
- One document per tick: a heavy user adds a few thousand small documents a
  year to sync and the replica.
- The snapshot bounds the pool computation only: the client still reads the
  whole entry list from its replica. History and the day-result chart cover
  the last year (366 days up to today), so their work stays bounded too.
- Snapshots can lag a late entry by up to one scheduler run; the client's own
  computation hides the lag, because an entry newer than the snapshot makes
  the client compute from the first entry.
- A past-day entry deleted offline keeps the entry's old seq, so the client
  keeps using the snapshot and the deleted entry counts in the pools until
  the server re-closes that day and the next sync brings the new snapshot.
- A device can stage a `Task` entry the server never creates (a stale board,
  a task already completed on the server), and sync never removes it. The
  client counts a `Task` entry not yet synced (seq 0) only while its outbox
  holds pending commands; once the outbox is empty the server has decided,
  and the local copy is ignored.
- `CompleteTask` gains an optional client day so a task completed offline
  before midnight scores on that day; a day more than 31 days back or 1 ahead
  of the command's UTC date falls back to that date, so a completion is never
  rejected for its day.
