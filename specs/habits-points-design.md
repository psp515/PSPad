# Habits and Points — design

Issue #264. Decision of record: `adr/0094`. Mockups: artifact "PSPad Punkty i
nawyki", row "Telefon v2".

A person scores their own behaviour. Habits they tick any number of times a
day, tasks they link with a value, and hand-written entries add up to a
**day result**. When the day ends, a positive result goes into the **plus
pool**, a negative one into the **minus pool**. Plus points can be spent on
rewards; the minus pool is something to keep near zero, by paying it off with
plus points or reducing it by hand.

## 1. Scope

In:

- **Habit**: a name, a point value (−1000…1000, not 0) and "Show on My Day".
  Ticked any number of times a day; each tick is one entry.
- **Linked tasks**: any task on a list the person can access, linked with a value on their
  one **points board**, as a goal links tasks (ADR-0065). Completing it (or a
  recurring occurrence) records its value once.
- **Entries**, one document each, of six kinds (§2.3).
- **Day result and two pools**, closed per day in the person's stored time
  zone; a **daily snapshot** written by a background service (§3).
- **Habits page** (phone and desktop), a **Habits** tab (phone) and card
  (desktop) on My Day (§4).
- Everything works offline except the snapshot, which only the server writes.

Out:

- Sharing. Habits, the board and entries are private to their owner; nothing
  here joins the sharing model (ADR-0054).
- Streaks, schedules and penalties for a skipped habit.
- Any link to the Money module: points are not money.
- Statistics charts beyond the Habits page's own day-result chart.

## 2. Domain (`PSPad.Module.Tasks`, namespace `PSPad.Module.Tasks.Points`)

The aggregates live in the Tasks module so completing a task can record
points in the same command (ADR-0094). The module stays WASM-safe.

### 2.1 Habit

`Habit : Aggregate` — `Name` (trimmed, 1–64 chars, `ContentLimits.Name`), `Points` (int),
`ShowOnMyDay` (bool), `Deleted`. Commands, one folder each under
`Points/Habits/`: `CreateHabit(HabitId, Name, Points, ShowOnMyDay)`,
`RenameHabit`, `SetHabitPoints`, `ShowHabitOnMyDay(bool)`, `DeleteHabit`.
Owner only. `Points` outside −1000…1000 or 0 is rejected ("A habit is worth
−1000 to 1000 points, never 0."). Changing `Points` never touches past entries.

### 2.2 PointsBoard

`PointsBoard : Aggregate`, one per person, id `PointIds.Board(userId)`
(deterministic, like `MoneyPreferences`), created by its first command.
`_tasks: Dictionary<Guid, int>` — task id → value. Commands:
`LinkTaskPoints(TaskId, Points)` (adds or changes the value; the task must
be live and on a list the caller owns or is a member of; a person without
access to the list is rejected with the list-access message ("That list belongs to somebody else."; a missing or deleted task: "That task no longer exists.")), `UnlinkTaskPoints(TaskId)`.
A value outside −1000…1000 or 0 is rejected. Unlinking or deleting a task
keeps every entry it earned.

### 2.3 PointEntry

`PointEntry : Aggregate` — `Kind`, `Points` (signed int), `Day` (DateOnly,
the person's local day), `HabitId?`, `TaskId?`, `Note`
(0–200 chars), `Deleted`.

| Kind | Created by | Counts toward the day result | Pool effect | Deletable |
|------|-----------|------------------------------|-------------|-----------|
| `Habit` | `LogHabit(EntryId, HabitId, Day)` | yes, ± the habit's value then | — | yes |
| `Task` | completing a linked task (§2.4) | yes | — | no |
| `Behaviour` | `RecordBehaviour(EntryId, Points, Day, Note)` | yes | — | yes |
| `Spend` | `SpendPoints(EntryId, Points>0, Day, Note)` | no | plus − Points | yes |
| `PayOff` | `PayOffMinus(EntryId, Points>0, Day, Note)` | no | plus − Points, minus − Points | yes |
| `Reduce` | `ReduceMinus(EntryId, Points>0, Day, Note)` | no | minus − Points | yes |

`DeletePointEntry(EntryId)` removes any kind but `Task` ("Points from a task
stay."). `Day` comes from the client (the day shown, in the stored zone) so
an entry made offline at 23:58 and synced at 00:10 keeps its day; a `Day`
more than 1 day after or 31 days before the command's UTC date is rejected
("Points can be recorded from 31 days back to tomorrow."). Spending or paying off more than the plus pool
holds is allowed on the client's view and not re-checked on the server: the
pools are computed, never stored as a balance to guard (§3).
An entry command replayed from the outbox more than 31 days later is rejected and waits in the outbox until discarded (ADR-0067).

### 2.4 Points from tasks

`CompleteTaskHandler` and `CompleteOccurrenceHandler` (both shared) load the
completer's board. When the board links the task and the command completes
it, they stage a new `PointEntry` of kind `Task` in the same unit of work:

- id `PointIds.TaskEntry(userId, taskId, occurrence)` — deterministic, for a
  recurring task from the occurrence day, for a one-time task from the task
  id alone — so a replay on the server, or ticking, unticking and ticking
  again, never records twice. The entry is not staged when that id exists.
- `Day`: the occurrence day for a recurring task; for a one-time task the
  completion instant's day in the person's zone as the client has it
  (`CompleteTask` gains an optional `On` date the client sets; absent, the
  server's `at` in UTC). A day more than 31 days before or 1 day after the
  command's UTC date falls back to that UTC date; a completion is never
  rejected for its day.
- `Points`: the board's value at that moment. Unticking keeps the entry.

A task on a shared list completed by a member records points only on that
member's board, and only if they linked it.

### 2.5 The day result and the pools — `PointsLedger` (pure)

`PointsLedger.Compute(entries, snapshot?, today)`:

- Day result of day *d* = sum of `Points` of live entries with `Day == d`
  and a kind that counts (`Habit`, `Task`, `Behaviour`).
- The ledger walks days ascending. For each closed day (*d* < today): its
  result goes into a pool (result > 0 → plus += result; result < 0 → minus +=
  −result), then that day's live `Spend`, `PayOff`, `Reduce` move the pools as
  in §2.3. Moves dated today apply last. The minus pool never goes below 0 (a reduction past 0
  stops at 0); the plus pool may (spending is the person's call).
- Today's result is shown live and joins a pool only after midnight.

Starting from a snapshot (§3), only entries with `Day` after the snapshot's
day are added. Tested exhaustively in the module.

## 3. Daily snapshot (server)

`PointsDay : Aggregate`, one per person per closed day, id
`PointIds.Day(userId, day)` — `Day`, `Result`, `Plus`, `Minus` (the pools
after that day). Written only by the server-only command
`ClosePointsDay(UserId, Day)` (`IServerOnlyCommand`), whose handler computes
from the previous `PointsDay` and the day's entries with `PointsLedger`.
Synced to the client read-only.

`PointsDayScheduler : BackgroundService` (Api, `PeriodicTimer` of 5 min):
for each user with at least one `PointEntry`, closes every day from the day
after their latest `PointsDay` up to yesterday in their stored zone, oldest
first. Every run closes every finished day, not only when entries changed, and
a failure for one user is isolated: the others still close. A missed run
catches up on the next.

Changes to a closed day: the scheduler keeps one `pointsprogress` document
per user (`userId`, `seq`: the highest `PointEntry` seq it has seen). Each run
it reads the user's entries with a higher seq; when the earliest `Day` among
them is on or before the latest `PointsDay` (a late offline sync, a deletion
in History), it closes that day and every later closed day again, oldest
first. `ClosePointsDay` on an existing `PointsDay` replaces its values, so the
client receives the corrected snapshot through ordinary sync; nothing is
deleted.

The client never waits for a snapshot: it starts from the latest `PointsDay`
it holds and adds later entries; when it holds an entry with `Day` ≤ that
snapshot whose seq is after the snapshot's, or not yet synced (seq 0), it
computes from the first entry instead. A snapshot of today or later (a
device whose clock or zone runs behind the server) is not used. Correct in
every case, fast in the usual one.

The client's History and day-result chart cover the last 366 days up to
today; the pools still count every entry. A closed day with only pool moves
(`Spend`, `PayOff`, `Reduce`) stays in History with result 0. A `Task` entry
not yet synced (seq 0) counts only while the outbox holds pending commands:
once it is empty, the server either created that entry (it arrives with a
seq) or never will (a stale board, a task already completed on the server),
so the local copy is ignored. A deleted entry on a day the snapshot covers
still counts in the pools until the server re-closes that day and the
client syncs the new snapshot.

## 4. Client

- **Collections** in the replica and sync: `habits`, `pointsboards`,
  `pointentries`, `pointsdays` (owned by the user, like `goals`).
- The feature is called **Habits** in the UI (PL **Nawyki**), icon
  `EventRepeat`; code names (`PointEntry`, `PointsBoard`, `PointsPage`) stay.
- **My Day** (today only, and only when a live habit has "Show on My Day"):
  the FAB stays a plain **Add task**. Below 1280 px, where Tasks | Schedule
  tabs show, a third tab **Habits** shows "Today +12 · closes at midnight", a
  two-column grid of tiles (name, ± value, "today N×") and an **All habits**
  link; the FAB hides on that tab. From 1280 px a compact **Habits** card tops
  the task column: "today +12", **All habits ›**, one pill per habit
  ("Water +2 1×"). A tap sends `LogHabit` for today and shows a snackbar
  "Saved: Water +2 · History"; the History action opens `/habits`.
- **Habits page** `/habits`, in the desktop sidebar under Goals; layout and
  copy per `specs/screens-unify-design.md` §7:
  - Header: title, subline "Today +3 · resets at midnight"; no back arrow.
  - Main column: **Habits** as open rows (a round tick on the left, value,
    "today N× · this week N×", a pin when on My Day; the row opens the
    habit) ending in **New habit**; **Tasks that earn points** as open rows
    (the row opens the points editor, which also unlinks) ending in **Link a
    task**; **History** as open rows by day for the last 7 days (today open
    with its entries, each deletable but `Task`; closed days expandable) and
    **Show older**.
  - Side column (from 1280px): the **Points** tile (**To spend** and
    **Owed** figures; `⋮` with **Spend**, **Pay back**, **Add entry**) and
    the **Daily score** tile (bars up in success, down in error, today
    dashed; 14 days / 30 days / Year chips; the baseline sits where the data
    needs it; fewer than two scored days show one sentence).
  - A phone stacks Points, Habits, Tasks that earn points, Daily score,
    History.
- **Link a task**: a search field over the person's open tasks in live lists
  (empty search: the ten newest; otherwise name matches, those starting with
  the text first), each with "Area › List" and "due today" or "repeats"; a
  task already linked is disabled with "already linked +5". Points are preset
  buttons −20 −10 −5 +5 +10 +20 and **Custom…** (a number field); the save
  button reads "Link +20" and stays disabled until a task is picked. With no
  open task at all the dialog says "No tasks to link yet" with **Close** and
  **Go to Areas**. Opened from the task panel's Custom… the task is fixed and
  shown by name.
- **Entry sheet**: kind (Behaviour ±, Spend points, Pay back owed points,
  Reduce owed points), points, note, a before → after preview of To spend and
  Owed.
- **Linking from a task**: the task panel gets a **Points** property row
  (value or "Not counted"), which sends `LinkTaskPoints` / `UnlinkTaskPoints`;
  a linked task's row shows its value as a chip (+20).
- Texts in English and Polish.

## 5. Server

- Mongo class maps for the four aggregates; `MongoIndexes`: `pointentries`
  `{userId:1, day:1}`, `pointsdays` `{userId:1, day:1}` unique.
- `SyncReader` reads the four collections, owned by the user.
- Account deletion removes all four and `pointsprogress` (every document carries `userId`).
- `ClosePointsDay` is refused from clients (server-only).

## 6. Testing

- Module unit: each `Decide` (create, limits, owner, delete rules);
  `PointsLedger` (positive, negative and zero days, today excluded, spend and
  pay off and reduce, minus floor at 0, from a snapshot, a late entry before
  the snapshot); task points (linked, unlinked, recurring occurrence, replay
  and re-tick record once, member's board).
- API integration: commands through `/api/commands` persist and sync; the
  scheduler closes yesterday in the user's zone and only once; a late entry
  re-closes from its day; `ClosePointsDay` from a client is refused; account
  deletion removes the collections.
- App unit: the client's pool computation from snapshot + entries; texts EN
  and PL.
- E2E (`test/e2e/scenarios/41-points.spec.ts`): create a habit shown on My
  Day, tick it twice from the desktop Habits card, see today's result; give a
  task a value, complete it, see its entry; link a second task by searching
  for it and see it marked linked; spend and pay off from the entry sheet and
  see both pools; delete a habit entry in History. A second test: Link a task
  with no tasks shows the empty state and goes to Areas; on a phone viewport
  the Habits tab appears once a habit shows on My Day and ticks it.

## 7. Docs

- `AGENTS.md`: §1 drops habits from "Later"; §3 a row → this spec; AD-8 gains
  Habit, PointsBoard, PointEntry, PointsDay.
- `docs/src/data/features.ts` and the landing page: Habits becomes built.
- `specs/backend-spec.md` (collections, the scheduler), `specs/ui-spec.md`
  (Habits page, My Day Habits tab and card, Link a task).
