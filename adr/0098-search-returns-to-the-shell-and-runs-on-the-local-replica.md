---
title: Search returns to the shell and runs on the local replica
tags: [ui, navigation, search, offline]
date: 2026-12-21
status: Active (amends [0023](0023-sidebar-search-removed-footer-added.md) and [0050](0050-phones-navigate-from-a-bottom-bar.md))
---

# ADR-0098: Search returns to the shell and runs on the local replica

## Context

ADR-0023 took the search field out of the sidebar and left `/search`
unreachable until it got a new home. The page still finds only lists, tasks
and reference items by name, and reloads every document on each query.

The app now holds budgets, investment accounts, goals, habits and an inbox
besides tasks. Opening a known one means walking the navigation tree. The
maintainer wants one search that opens any of them, and wants it to stay a
client feature.

## Decision

We will give search an entry point at every width: a field in the drawer
under the account badge, a magnifier link in the icon rail, and a magnifier
button in the phone top bar. Typing shows live results on `/search`.

We will run search entirely in the client over the local replica. An
in-memory index is built from the document stores and rebuilt when the sync
revision or a local command changes them. There is no search endpoint, no
server index and no stored index.

The account badge keeps the padding ADR-0023 gave it, and the drawer footer
stays.

## Considered alternatives

- **A server endpoint over a MongoDB text index** — rejected: it fails
  offline and cannot see changes still in the outbox, and it adds an HTTP
  contract for data the client already holds.
- **An index persisted in IndexedDB** — rejected: it saves only the first
  query after a start, and adds a second copy of the data to keep in step
  with the replica.
- **A command palette overlay instead of a page** — rejected by the
  maintainer in favour of a field with a results page.
- **A magnifier link at every width, no drawer field** — rejected: one more
  click on the widest layout, where there is room for the field.

## Consequences

Search works offline and needs no server change. Every searchable kind costs
one source class in the client.

The index holds the names, descriptions and notes of the whole replica in
memory, and the first query after a change pays for rebuilding it. A replica
far larger than today's would need an incremental index.

The drawer loses the vertical space ADR-0023 freed. Matching is plain
substring matching: no stemming, no typo tolerance.
