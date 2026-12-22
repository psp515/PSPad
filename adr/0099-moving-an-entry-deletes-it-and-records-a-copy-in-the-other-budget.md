---
title: Moving an entry deletes it and records a copy in the other budget
tags: [money, domain, sync, sharing]
date: 2026-12-22
status: Active (amends [0059](0059-money-is-its-own-wasm-safe-module.md))
---

# ADR-0099: Moving an entry deletes it and records a copy in the other budget

## Context

An expense or income sometimes lands in the wrong budget, and the person
wants to move it rather than retype it (#298).

An entry belongs to its budget's owner (`MoneyEntry.UserId` is the budget
owner's id), and sync sends it to that owner and to the budget's members
(`SyncReader`, ADR-0066). Changing `BudgetId` in place would leave the
members of the old budget with a copy no pull ever updates: the changed
document no longer matches their filter, so they would keep seeing the entry
in the old budget. Its owner could change as well, when the two budgets have
different owners.

An entry can also be tied to things that live in its budget:

- a return points at its purchase in the same budget (ADR-0091);
- an entry recorded by a fixed cost has an id derived from the fixed cost and
  the day (ADR-0097), which is how the accrual stays idempotent.

## Decision

We will add a `MoveEntry(EntryId, ToBudgetId, NewEntryId)` command. In one
unit of work it:

- marks the entry deleted with a `MoneyEntryMoved` event naming the target
  budget and the new entry's id;
- records a new entry `NewEntryId` in the target budget with a
  `MoneyEntryMovedIn` event. The new entry keeps the kind, name, amount,
  currency, frozen rate, date and note, and names the entry it came from;
- resolves the category against the target budget's list for that kind, and
  adds it there when it is missing, as recording does.

The new entry belongs to the target budget's owner. Members of the old budget
pull the deletion, and members of the target budget pull the new entry.

A move is refused when:

- the person cannot write to either budget (missing, not a member, or
  archived);
- the entry is a return, or a purchase that has returns;
- the entry was recorded by a fixed cost.

Moving to the entry's own budget changes nothing.

## Considered alternatives

- **Change `BudgetId` in place.** Rejected: members of the old budget never
  learn about the change, so their replica keeps a stale entry (see Context).
- **Move a purchase together with its returns.** Rejected for now: it doubles
  the cases to handle, and returns are rare. The person can delete the
  return, move the purchase and record the return again.
- **Let the client send a delete and a record.** Rejected: two commands can
  half-succeed offline. The rules (returns, fixed costs, both budgets
  writable) belong in the domain, and the shared handler runs in WASM and on
  the server alike.

## Consequences

The moved entry gets a new id, so links to the old id (an open panel, a
`?entry=` address) stop resolving after a move. The client navigates to the
new entry instead. The event log keeps the trail: `MoneyEntryMoved` on the
old id names the new id, and `MoneyEntryMovedIn` names the old one.

A purchase with returns and fixed-cost entries cannot be moved yet.
