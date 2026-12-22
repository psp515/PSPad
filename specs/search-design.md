# Search — design

Status: Designed. Decision record: `adr/0098`.

## 1. Problem

`/search` exists but nothing links to it (`adr/0023`), and it finds only
lists, tasks and reference items by name. Opening a known task, budget,
investment account or area means walking the navigation tree.

Search becomes the quick way to open anything the person owns or shares.

## 2. Constraint: client only

The feature lives entirely in `src/PSPad.App`. It reads the local replica
through `IDocumentStore<T>`. It adds no endpoint, no command, no event, no
server projection, no change to any module and no new replica collection.
It works offline and sees changes that have not synced yet.

## 3. Entry points

| Width | Entry |
|-------|-------|
| Drawer, ≥1280px | `SearchField` under the account badge, placeholder "Search" |
| Rail, 960–1279.98px | magnifier icon link under the avatar, to `/search` |
| Phone, <960px | magnifier icon button in `MobileTopBar`, before `ConnectionStatus`, to `/search`; hidden on `/search` itself |

`/search` itself renders a `SearchField` at the top of the page at every
width below the drawer; with the drawer open the drawer field is the only
one. Arriving on `/search` focuses the field.

Keyboard: `/` and `Ctrl+K` (`Cmd+K` on macOS) focus the field, navigating to
`/search` first when no field is on screen. `/` is ignored while focus is in
an input, textarea, select or contenteditable element; `Ctrl+K` always
works. The listener is one small JS module, `wwwroot/js/searchShortcut.js`.

The rail link is active (`aria-current="page"`) on `/search`. The bottom bar
is unchanged; `/search` highlights no tab.

## 4. Typing

- The first character typed in the drawer field navigates to
  `/search?q=<text>`. Further typing replaces the history entry
  (`replace: true`), so Back leaves search in one step.
- Results refresh 150 ms after the last keystroke. `Enter` within those
  150 ms applies the typed text first and opens the best hit of the new
  results, never a hit of the previous query.
- The first visible hit is highlighted as soon as results arrive, so the
  hit `Enter` opens is always on screen. `ArrowDown` / `ArrowUp` move the
  highlight through the visible hits across groups. Focus stays in the
  field (`aria-activedescendant`); hits are not Tab stops.
- `Escape` clears a non-empty field; on an empty field it goes back to the
  last page that was not `/search`, however search was opened (drawer,
  rail, top bar, `/`, `Ctrl+K`); `/` when there is none (`SearchOrigin`).
  The field also has a clear button, for phones.
- An empty query shows an `EmptyState` with "Type to find tasks, lists,
  areas, goals, budgets and more. Press / or Ctrl+K on any page, ↑ ↓ to
  choose, Enter to open." While the first answer to a query is computed,
  three skeleton rows show; "Nothing matches" shows only once the answer is
  in. When only finished things match, it reads "Only finished things
  match. Turn on Show finished to see them." instead; the chip above is
  the one control that shows them.
- A visually hidden `role="status"` announces "N results" once per answer;
  the result list itself is not a live region.
- The query is trimmed and capped at 100 characters.

## 5. What is searched

| Kind | Source document | Matched text | Path shown | Finished when |
|------|-----------------|--------------|------------|---------------|
| Area | `Area` | name | — | never |
| List | `TaskList` | name | area | never |
| Task | `TodoTask` | name, step names, description | area › list | `CompletedAt` set (one-time); recurrence ended (recurring) |
| Reference item | `ReferenceItem` | name, description, field labels and values | area › list | never |
| Goal | `Goal` | name | — | `Achieved` or `NotAchieved` |
| Budget | `Budget` | name | — | `ArchivedAt` set |
| Budget entry | `MoneyEntry` | name, category, note | budget · date · amount | its budget is archived |
| Investment account | `InvestmentAccount` | name, broker account number | broker · currency | `ArchivedAt` set |
| Instrument | `Instrument` + `InvestmentOperation` | ticker, name | account | its account is archived |
| Inbox item | `InboxItem` | text | — | never |
| Habit | `Habit` | name | — | never |

Rules shared by every kind:

- Deleted documents are never found. A task or item whose list or area is
  gone is not found, as today. An entry whose budget is gone and an
  instrument whose account is deleted (`adr/0088`) are not found.
- Lists and budgets shared with the person are in the replica and are
  searched like their own. A shared list's path starts with "Shared with
  me".
- An instrument yields one hit per account that has an operation with its
  ticker. An instrument with no operation is not found.
- Descriptions are matched on their markdown source with link targets
  removed, so a URL does not produce hits.

## 6. Matching and ranking (`SearchMatcher`, pure)

- Normalisation: lower-case invariant, Unicode decomposition with combining
  marks dropped, and `ł` → `l`. "zolw" finds "Żółw".
- The query splits on whitespace into terms. A document matches when every
  term occurs as a substring somewhere in its matched text. Terms may hit
  different fields.
- Rank inside a group, best first:
  1. the name starts with the whole query;
  2. a word in the name starts with the first term;
  3. every term is in the name;
  4. a term is found only in a secondary field (step, category, ticker,
     field);
  5. a term is found only in the description or note.
  Ties: unfinished before finished, then newest first (task, list and item
  `CreatedAt`, entry `Date`, inbox capture time, area `Position`), then name
  order in the current culture.
- A hit ranked 4 or 5 carries a snippet: the matching step name, or up to
  80 characters of the description around the first matching term, with
  "…" where it is cut. The matched terms are marked with `<mark>` in the
  name and in the snippet.

## 7. Results page

`PageHeading` "Search". Under it, on one row: the `SearchField` (when the
drawer is closed) and the `FilterChip` **Show finished**.

Groups are ordered by their best hit's rank (§6), best first; groups whose
best hits rank the same keep this order: Areas, Lists, Tasks, Goals,
Budgets, Portfolio (accounts, then instruments), Reference items, Inbox,
Habits, Budget entries. Only groups with hits render. A group is a
`SectionHeading` with the hit count pill, then a `RowGroup` of open rows
(one `listbox` per group, labelled by its heading).

A group shows its five best hits and a text button "Show all (N)" that
expands it in place, replacing the history entry; the expanded groups are
kept in the query string (`all=tasks,entries`).

A row: kind icon (a task shows an empty circle, or a check when finished),
name, then path as the muted caption; the snippet on a second line when
there is one. Matched terms are set in weight 600 in the text colour. The
highlighted row has the tint ground with an 8px radius, no outline. A
finished hit has the muted colour and its state as a muted pill ("Done",
"Achieved", "Not achieved", "Archived"). The whole row is a link.

**Show finished** is off by default and lives in the query string
(`done=1`). Off, finished documents are left out before ranking.

## 8. Where a hit opens

| Kind | Href |
|------|------|
| Area | `/areas/{id}` (`AreaLinks.For`) |
| List | `/lists/{id}` |
| Task | `/lists/{listId}?task={id}` |
| Reference item | `ReferenceQuery.ForItem("/lists/{listId}", id)` |
| Goal | `/goals/{id}` |
| Budget | `/budgets/{id}` |
| Budget entry | `/budgets/{budgetId}/entries?entry={id}`; a return uses `?return={id}` |
| Investment account | `/investments/{id}` |
| Instrument | `/investments/{accountId}` |
| Inbox item | `/inbox?inbox={id}` |
| Habit | `/habits` |

A task no longer opens over `/search?task=`: closing its panel leaves the
person in the task's list. Each href is built by the existing `*Query` /
`*Links` helper where one exists.

## 9. Structure (`src/PSPad.App/State/Search/`)

| Type | Role |
|------|------|
| `SearchEntry` | one searchable thing: id, kind, name, path, secondary texts, long text, href, finished, finished label, sort key; holds its normalised texts |
| `ISearchSource` | `Task<IReadOnlyList<SearchEntry>> LoadAsync(Guid userId, CancellationToken)`; one class per row group in `Sources/` (`AreaSearchSource`, `ListSearchSource`, `TaskSearchSource`, `ReferenceItemSearchSource`, `GoalSearchSource`, `BudgetSearchSource`, `EntrySearchSource`, `PortfolioSearchSource`, `InboxSearchSource`, `HabitSearchSource`) |
| `SearchIndex` | scoped; loads every source once and keeps the entries in memory; rebuilds when `SyncCoordinator.Changed` or `CommandSender.Sent` fires, and when the user or the day changes |
| `SearchMatcher` | static, pure: normalise, match, rank, snippet |
| `SearchQuery` | the parsed `/search` query string: text, finished flag, expanded groups; builds the href back |
| `SearchSelection` | the highlighted hit shared by the field and the page, and the page search started from |
| `SearchShortcut` | the JS module wrapper: shortcut listener, focus, scroll a hit into view |
| `SearchResults` / `SearchGroup` / `SearchHit` | what the page renders |
| `ReplicaSearch` | facade: `FindAsync(SearchQuery)` → `SearchResults` |

`SearchHitKind` gains the new kinds. Components: `Components/SearchField.razor`
and `Components/SearchHitRow.razor`; `Pages/SearchPage.razor` is rewritten.

The first query after a rebuild pays for loading the replica; every
keystroke after it filters the in-memory entries only.

## 10. Limits and failures

- A source that throws is logged and contributes no hits; the other groups
  still render, followed by "Some results could not be loaded." and a
  **Try again** button that rebuilds the index.
- A query that arrives while the index is building waits for that build;
  the page shows only the answer to the newest query.
- No highlighting or ranking beyond §6, no search history, no saved
  searches, no filters by kind, no fuzzy matching. Operations, fixed costs,
  categories, point entries and statistics records are not searched.

## 11. Localization

New keys in `ListsStrings` (en, pl): field placeholder and aria label, page
title, empty hint, no-match text, "Show finished", "Show all ({0})", the
group headings, the state chips and "Shared with me" reuse. Group counts
use the plural rules in `specs/localization-design.md`.

## 12. Tests

Unit (`[UnitTest]`):

- `SearchMatcher`: case and diacritics, `ł`, several terms across fields,
  each rank tier and its tie-break, snippet cut and marks, empty query,
  100-character cap.
- Each source: deleted and orphaned documents left out, finished flag,
  path, href; `PortfolioSearchSource` one hit per account and none for a
  deleted account; `EntrySearchSource` return href.
- `SearchIndex`: one load for many queries, rebuild on a new revision.
- `SearchQuery`: round trip of text, `done` and `all`.

End-to-end (`test/e2e/`, written first):

- Drawer: typing shows live results on `/search` with the first hit
  highlighted and "1 result" announced; `Enter` opens a task's panel on its
  list; `Escape` clears, then returns to the starting page.
- A budget whose name matches comes before a task matched only by a step,
  and is the highlighted hit.
- A budget, an investment account and an area open from their hits.
- A step name and a description word find their task and show the snippet.
- A completed task is absent, then present with "Done" after the **Show
  finished** chip is pressed.
- At 1100px the rail magnifier opens `/search` with the field focused, and
  `Escape` returns to the page it came from; at phone width the top-bar
  magnifier does the same and is gone on `/search`.
- `Ctrl+K` focuses the field from another page.
- Layout: the drawer field stays inside the 260px drawer; the phone top bar
  and page do not scroll sideways with the magnifier added.

## 13. Docs

`specs/ui-spec.md` (sidebar paragraph, `/search` row, rail and top bar),
`specs/mobile-navigation-design.md` (search is reachable), `AGENTS.md` §3,
`docs/src/data/features.ts` (search), `npm run screenshots` for the drawer,
rail, phone top bar and the results page.
