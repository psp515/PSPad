---
title: Fixed costs accrue on the server from task completion events
tags: [architecture, modularity, money, domain, events, sync]
date: 2026-12-15
status: Active
---

# ADR-0097: Fixed costs accrue on the server from task completion events

> Status: Active (amends [0059](0059-money-is-its-own-wasm-safe-module.md))

## Context

People want monthly bills (rent, electricity) and incomes recorded in a
budget when the task that pays them is ticked. Money and Tasks are both
WASM-safe modules that reference `PSPad.Abstractions` only and know nothing
of each other (AD-1, AD-4, `adr/0059`). Points solved a similar need by
living inside Tasks and staging a `PointEntry` in the completing command's
own unit of work (`adr/0094`). A budget isn't a Tasks aggregate. Whoever
completes a task on a shared list, including a member with no access to the
budget, should record the bill. That person's replica doesn't hold the
budget. A task is linked to at most one fixed cost.

## Decision

We will keep the link loose and one-directional. Money holds a `FixedCost`
aggregate naming a budget, an amount in PLN and a task id. Its id is derived
from the task id (`FixedCost.IdFor(taskId)`), so one task pays at most one
fixed cost, enforced by an ordinary load. Tasks gains no field.

A server-side `IDomainEventHandler` in `PSPad.Api` reacts to `TaskCompleted`
and to `OccurrenceCompleted` with `Completed = true`. It loads the fixed cost
by the derived id, skips completions older than the link (`LinkedAt`, since
the log can be replayed whole), and hands an accrual request to a dedicated
unbounded in-memory queue. A background worker drains that queue and runs the
server-only command `AccrueFixedCost` as the budget's owner, one scope per
request, so no command commits inside the event pump: a commit publishes to the
pump's bounded channel, and the pump waiting on itself would deadlock. That
command records a `MoneyEntry` with a deterministic id built from the fixed cost and the occurrence. An existing document with that
id, even a deleted one, makes the command a no-op, so replays, untick-and-tick
and hand deletes never produce a second entry.

`TaskCompleted` and `OccurrenceCompleted` gain the client's day (`On`), so an
offline tick is dated the day it happened.

## Considered alternatives

- **A port in Abstractions that `CompleteTaskHandler` calls, like points.**
  The entry would appear at once, offline too. But the completing person's
  replica often lacks the budget, so nothing could be recorded for a member
  without budget access. Tasks would also start to depend on a money concept.
- **The link stored on `TodoTask`.** It inverts ownership: the task would
  name a budget it cannot see, and every Tasks screen would carry Money's
  data.
- **A bridge module referencing both Tasks and Money.** Clean, but it is a
  project for one handler. `PSPad.Api` already references every module and
  hosts the other cross-module server jobs (`PointsDayCloser`, reminders).
- **An index on `TaskId` to enforce one fixed cost per task.** The store
  abstraction loads by id or by user only, and the client replica can't
  query an index. The derived id gives the same rule everywhere.

## Consequences

- The entry appears only after the tick reaches the server. Offline it shows
  after sync, and online it arrives a moment later through the SSE nudge.
- Relinking a fixed cost to another task changes its id, so it is a
  delete-plus-create in one unit of work. Entries recorded under the old id
  keep it.
- A person who can't open the budget can't tell that a task is already
  linked. Linking it again is rejected only by the server.
- That "already pays" rejection is unrecoverable: it is surfaced once and
  dropped, so it never jams the outbox. The person's own device may keep the
  locally created fixed cost. It never records anything, and they can delete
  it. Known limitation.
- Money can't check that the person linking can see the task. A budget writer
  who knows a task id can link it. They would learn the days it is ticked and
  block its owner from linking it. Accepted for now; a server-side task-access
  check is the follow-up.
- The `LinkedAt` guard compares the server commit time, so an offline tick made
  before the link but synced after it still records.
- A tick still queued when its cost is relinked or deleted records nothing.
- A rejected accrual (for example an archived budget) is not marked processed,
  so a later full replay after unarchiving can back-fill it.
- Accrual rejections (archived budget, deleted cost) are only logged. Nobody
  is told that a tick recorded nothing.
- A queued accrual lost in a crash is recovered when the next start replays
  the log from the marker. The live pump never moves the marker, so every
  completion since the last start is replayed. A request queued during a
  startup catch-up whose batch marker was already written is the exception:
  if the process dies before the worker runs it, that accrual is lost.
- If this turns out wrong, removing it means dropping one handler, one
  aggregate and one nullable field on `MoneyEntry`. Recorded entries stay
  valid ordinary entries.
