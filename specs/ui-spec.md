# UI Spec

Standing rules for building `PSPad.App` screens so every page looks and
behaves like it belongs to the same product. This is a rulebook, not a
history — it states what the client does now and how to extend it
consistently. For *why* a given rule exists, the superseded design
narratives (`ui-ux-redesign-design.md`, `ui-redesign-2-design.md`,
`ui-polish-design.md`, `statistics-design.md`) and the ADRs they cite are in
git history (`git log -- specs/`); the ADRs themselves stay in `adr/` and
remain the decision record where a rule traces back to one.

Where this spec and an ADR disagree, the ADR wins. Where this spec and the
code disagree, say so rather than silently following either.

---

## 1. Component choice

**Reach for a MudBlazor component before writing custom markup or a new
`pspad-*` CSS class.** A custom class is for things MudBlazor genuinely has
no component for — the brand mark, page-specific chrome — never a
substitute for a component that already exists.

| Need | Use | Not |
|---|---|---|
| A responsive card/row grid | `MudGrid` + `MudItem` | a hand-rolled CSS `display: grid` class |
| A bordered/elevated container (card, panel, row group) | `MudPaper` | a `<div>` with a custom border class |
| A button, icon button, floating action button | `MudButton` / `MudIconButton` / `MudFab` | a styled `<button>` |
| A dropdown of actions on one item | `MudMenu` + `MudMenuItem` | a custom popover |
| A modal confirmation or input | `MudDialog` via `IDialogService` | a hand-rolled overlay |
| A form field | `MudTextField` / `MudSelect` / `MudCheckBox` | a bare `<input>` |
| A loading placeholder | `MudSkeleton`, wrapped in `MudPaper` where the real content has a border | an empty `<div>` |
| Vertical/horizontal flex spacing | `MudStack`, or `d-flex`/`gap-*` utility classes | inline `style` margins |
| A chart | `MudChart` | a third-party charting library |
| A calendar-style heatmap (consistency) | a custom `pspad-heatmap` CSS grid | `MudChart`'s `ChartType.HeatMap` |
| A section that opens on click (the record feed, a list's Completed) | `MudExpansionPanels` + `MudExpansionPanel` | a hand-rolled show/hide flag |
| A section heading (My Day, Settings, Statistics, Goals, Goal, panel subsections) | `Components/SectionHeading.razor` (`h2`, `pspad-section-heading`; `Title`, `Count`, `Hint`, `Color`) | a `MudText Typo.subtitle2` or an overline |
| A card's collapse control | the header's icon tile in `ThingCard`, a `MudIconButton` with `aria-expanded` | a separate chevron or `ExpandMore` button |
| A task checkbox | `MudCheckBox` with `UncheckedIcon` `RadioButtonUnchecked` and `CheckedIcon` `CheckCircle` (round) | the square default |

Before adding a new `pspad-*` class, check this table first. If nothing
fits, the class is legitimate — but it means the styling is specific to
PSPad's brand or a one-off page need, not a generic layout or component
problem MudBlazor already solves.

A Mud component's `UserAttributes` dictionary cannot be combined with
another unmatched attribute (`aria-label`, say) on the same element in
MudBlazor 9 — the loose attribute wins and `UserAttributes` is dropped, so
an accessible label goes into the dictionary alongside everything else
rather than as a bare attribute beside it.

Not every `pspad-*` class carries a CSS rule. Several exist purely as a
stable selector for tests to find a MudBlazor element that has no other
reliable hook (`pspad-sign-out`, `pspad-change-password`, `pspad-account-card`, `pspad-delete-account`,
`pspad-confirm-email`, `pspad-confirm-delete`, `pspad-reauthenticate`). Don't "clean up" an
apparently-unstyled `pspad-*` class without checking whether a test depends
on it first.

**The one exception on record: the statistics screen's Consistency
heatmap** (`Statistics/ConsistencyHeatmap.razor` — one cell per day — over
`.pspad-heatmap*` in `wwwroot/css/app.css`). MudBlazor ships
`ChartType.HeatMap`, but it is a generic matrix chart — it gives no
per-cell `title`/`aria-label`, and without one the grid is a wall of
coloured squares a screen reader cannot read. A hand-rolled CSS grid earns
its place here for exactly the reason the table above says a custom class
ever can: MudBlazor genuinely has no component that does this.

It sits beside the Inbox-captures panel at `md` and up (`MudItem xs="12"
md="6"` each, matching the chart grid above them) and both stack to full
width below that breakpoint — the two still belong together conceptually,
even though only one of them is a `pspad-heatmap` grid (below). The
heatmap grid is a flowing `.pspad-heatmap-flow` (`display: grid;
grid-template-columns: repeat(auto-fill, minmax(30px, 44px))`) — cells wrap
to as many rows as the range needs, deliberately giving up day-of-week
alignment (the maintainer's call, 2026-09-25: "it doesn't have to reflect
how the month has days, it can just be squares that auto-fit to space") in
exchange for actually using the panel's width instead of leaving a
GitHub-style calendar stranded in one corner. `--pspad-heatmap-cell-min`
(30px) is the floor that keeps a long range legible instead of one row per
day; `--pspad-heatmap-cell-cap` (44px) is the ceiling. Both bounds live on
the track, and the track is deliberately **not** `1fr`: with month sections
(below) a grid can hold as few as one cell, and an `fr` track would hand
that one cell a quarter of the panel and strand it in the middle of its own
row — the same "spread and dead space" failure this design exists to avoid.
A bounded track keeps every square the same size whatever the month is
worth, at the cost of a little unused width where the last column does not
divide evenly into the panel.

**Month sections beyond 30 days, one grid each.** Above 30 cells the
component renders one `.pspad-heatmap-flow` **per month**, each inside a
`.pspad-heatmap-month` wrapper headed by a `.pspad-heatmap-month-label`
(`MMM yyyy`, uppercased by CSS). At 30 days or fewer it stays a single grid
with no heading: one month label over one short grid is noise, not
orientation. Separate grids are what makes this work at all — the earlier
attempt put the label *inside* one grid as a `grid-column: 1 / -1` row, which
forces every column track to register as "used", defeats `auto-fit`'s collapse
and leaves a short trailing group stranded at the minimum cell size with dead
space beside it. A grid per month has nothing to collapse around: each one
`auto-fit`s to the panel on its own, and a 24-day month simply fills fewer
rows than a 31-day one. Cost: at 365 days there are thirteen headings and
thirteen grids, so the panel is taller than one continuous flow would be —
accepted, because "which month am I looking at" was unanswerable before.
Each Sunday cell still carries a 3px accent border on its top edge
(`--mud-palette-secondary`) — the only left-to-right cue for where a week
starts, now that weekday rows are gone. Each cell also renders its
day-of-month number (`aria-hidden`, the accessible label is unaffected); text
colour switches from `--mud-palette-text-secondary` to the theme's computed
`--mud-palette-primary-text` at `data-level="3"`/`"4"` so it stays legible
against both the near-background and fully-saturated ends of the shade ramp.
The heatmap ends in a `HeatmapKey` — the conventional five-step ramp plus one
sentence saying what darker means. `HeatmapLevel.Of(count, maximum)` is the
shared five-step scale; a key's swatches deliberately do not carry the
`pspad-heatmap-cell` class, so they are never mistaken for data cells. Every
data cell keeps its `title`/`aria-label` (`2026-09-24: 3 completed`), which is
the accessibility reason the custom grid exists at all.

**A cell is a `<button>`, and a tap reads out its day and count.** `title` is
a hover tooltip: it never fires on touch, so on a phone the count in it was
unreachable — the maintainer reported exactly that. Each data cell is
therefore a `<button type="button">` that sets the selected day on click
(tapping it again clears it), and a `.pspad-heatmap-readout` line between the
grids and the key shows `24 Sep 2026 — 3 completed`, or the hint *"Tap a
square for the day and its count."* when nothing is selected. It is
`aria-live="polite"`, so a screen reader hears the change; the selected cell
also carries `data-selected="true"` (a 2px `--mud-palette-secondary` ring)
and `aria-pressed`. The readout keeps its line height when empty, so a tap
never shifts the grid under the finger that made it, and it is
`position: sticky; bottom: 0` **only while a day is selected**
(`[data-selected="true"]` on the readout itself): a year of month sections
is taller than a phone screen, so an answer left at the bottom of the panel
is an answer nobody sees — but a permanently pinned bar would cover a strip
of squares forever, so the idle hint stays in the flow and only an answered
readout floats. `title` stays on every
cell — this is an addition for touch, not a replacement for hover — and so
does `aria-label`. `MudTooltip` was the first thing considered and rejected:
`ShowOnClick` does exist in MudBlazor 9.9.0 (verified against the shipped
assembly's XML docs), but it wraps each child in its own `mud-tooltip-root`
element, which would take the cell's place as the grid item and break the
`auto-fit` sizing the grid depends on, and it would mean up to 365
`MudPopover`s registered with the popover provider for one panel. A selection
readout is one line of state and no popovers.

**The Inbox panel is a `MudChart` bar chart, not a heatmap**
(`StatisticsPage.razor`, inline alongside the page's other charts, not a
separate component — five to fifty-three weekly values with a trend in
them is what a bar chart is for, where a heatmap only earns its keep on
dense data scanned for a pattern; changed 2026-09-25 after the maintainer
saw the original heatmap in dark mode, where a handful of low counts all
landed in the bottom shade buckets and were indistinguishable from the
panel background). It is headed *"Captured into the Inbox each week"*: one
bar per week, height = **how many items were captured that week**, whatever
became of them afterwards (changed 2026-09-26 at the maintainer's request
from the backlog left at each week's end — see `adr/0039`). Built the same
way as the page's other three charts — see "Charts" below. `MudChart`
renders SVG with no per-bar accessible text, so the panel also carries a
`class="mud-sr-only"` (MudBlazor's own visually-hidden utility) `<table>` of
week/count pairs beside the chart, which is how a screen reader still gets
every week's number now that there is no per-cell `title`/`aria-label` to
read.

---

## 2. Layout & spacing

**Card/row grids.** Every place a list of cards or rows is drawn uses
`MudGrid Spacing="4"`, one `MudItem xs="12" sm="6" lg="4" xl="3"` per item:

```razor
<MudGrid Spacing="4">
    @foreach (var item in items)
    {
        <MudItem xs="12" sm="6" lg="4" xl="3">
            <Card ... />
        </MudItem>
    }
</MudGrid>
```

One column on a phone, two from `sm` (600px) — still two at `md` (960px),
where the permanent sidebar leaves too little width for three — three from
`lg` (1280px), four from `xl` (1920px). Row-flow, not
column-flow — DOM order stays reading order for keyboard and screen-reader
navigation.

**The area board is masonry, not a row grid.** List cards differ wildly in
height, so a row grid leaves an empty band under every short card.
`AreaBoard` renders its cards through `Components/MasonryGrid<TItem>`: the
same breakpoints decide a column count (`MasonryGrid.ColumnsFor`: 1 below
`sm`, 2 at `sm`/`md`, 3 at `lg`, 4 from `xl`, read from `IBreakpoints`), and
item *i* goes to column *i mod n* (`MasonryGrid.Columns`). Markup stays
MudBlazor: `MudGrid Spacing="4"` → one `MudItem xs="12" sm="6" lg="4"
xl="3"` per column → `MudStack Spacing="4"` of cards, no custom CSS. The
first row always holds the top *n* lists of the user's order, and a phone
shows the order top to bottom. This is the one exception to row-flow: DOM
order is column by column (`adr/0051`). The empty state stays a single
card in a plain `MudGrid`.

Applied on: `SettingsPage` (Account, Application settings, Notifications, Sync, Danger zone each their
own card), `AreaBoard` (list cards, masonry) and `CardSkeleton`.

**Row groups.** `GoalsPage`, `Today`, `InboxPage`, `ListPage` and `GoalPage`
do not draw a card per row. Each section is one `Components/RowGroup`
(`pspad-row-group`, the content width): open rows since the Amber redesign
(`specs/amber-redesign-design.md` §3) — no border, radius, background or
shadow; the rows sit on the page, 13px vertical padding, separated by a 1px
`--pspad-line` divider inset to the name (55px for task, reference and inbox
rows, 48px for goal rows), none above the first row. Cards that are not
lists (tiles, list cards, budget panels, dialogs) keep their outlined
surface. `Columns="true"`
(`pspad-row-group-cols`: list, inbox, goals, goal tasks) flows the rows into
2 columns from `md` and 3 from `xl`, each row drawing its own bottom divider
and a left hairline. `pspad-row-ledger` (My Day) puts the meta line beside the
name in a fixed right column when the group is at least 560px wide; it
stays one column at every width. A `pspad-row-subhead` inside a group
labels a day (Inbox). `RowSkeleton` is one `RowGroup` of 44px rows. Design and
reasoning: `specs/grouped-lists-design.md`.

**Spacing scale.**

| Use | Value |
|---|---|
| Grid gap between cards/rows | `Spacing="4"` on `MudGrid` |
| Card interior padding | `pa-3` |
| Row height | min 44px, 54px with a meta line; 4px side padding; divider inset 55px |
| Space below a page title | `mb-4` |
| Space between stacked sections | `mt-4` / `mb-4` |

**Containers.** Page content sits in the app's full-width
(`MaxWidth.False`) container, set once in `AppShell`, so it starts at the
sidebar's edge and uses the whole window instead of a centred column —
individual pages never set their own max width. The container
(`pspad-content`) carries 96px of bottom padding, the FAB's height plus its
inset, so the FAB never covers the last row. Below `md` that padding is
`calc(96px + var(--pspad-bottom-bar-space))`, the token being the floating
`BottomNav`'s 68px plus its 14px inset and the safe area, so the bar never
covers the last row either; the FAB and the snackbar sit above the same
token. Below `md`, every scrolling element
(`*`) hides its scrollbar
(`scrollbar-width: none`, `::-webkit-scrollbar { display: none }`) while
still scrolling.

**Top spacing.** The container's top margin is 16px below `md`; from `md`
up it has no top margin and a 24px top padding instead (`mt-4 mt-md-0
pt-md-6`). `MudMainContent` reserves top padding for the phone app bar;
from `md` up, where that bar is hidden, `app.css` removes it
(`.mud-main-content { padding-top: 0 !important; display: flow-root }` in a
`min-width: 960px` query). Desktop page and sidebar both start at y=0: a
top margin on the page's first child must never escape the main area —
with no padding above it, it collapses through `.mud-main-content`,
`.mud-layout` and `body`, pushing the body down and leaving a strip of
canvas at the top of the window. The `flow-root` keeps such margins inside
the main area, and `.mud-drawer.mud-drawer-persistent.mud-drawer-pos-left
{ top: 0 }` pins the sidebar, which MudBlazor otherwise leaves at its
static position (it sets no `top` on a persistent left drawer).

**Sidebar breakpoint.** The drawer is permanent at `md`+ (≥960px): from
960 to 1279.98px it is the 76px icon rail (`Layout/NavRail.razor`), from
1280px the 260px `NavSidebar` (§5); both live in the one `MudDrawer` and
switch by display utilities (`d-lg-flex` / `d-lg-none`). Below
`md` there is no navigation drawer at all: navigation is `MobileTopBar`
plus `BottomNav` plus `AccountDrawer` (`adr/0050`,
`specs/mobile-navigation-design.md`), using MudBlazor's display utilities
(`d-none d-md-flex` / `d-md-none`), never `MudHidden` — `MudHidden` resolves
through `IBreakpointService`'s JS round trip and renders its default branch
before the first callback, flashing the wrong navigation on load. Both
branches live in the DOM at all times, separated only by CSS resolved
before first paint.

**Mobile app bar.** Below `md`, `Layout/MobileTopBar.razor` is a
`MudAppBar` (`pspad-top-bar`, not `Dense`) `--pspad-top-bar-height` (64px) tall on the surface colour with a
`--pspad-line` bottom border, 16px side padding (4px on the left when a back
button shows) and a 12px gap; `MudMainContent`'s top padding follows the
same token, and the pull-to-refresh indicator sits 10px under the bar. A magnifier `MudIconButton` linking `/search` sits before `ConnectionStatus` (not shown on `/search` itself). Left to right: a back `MudIconButton` (`ArrowBack`) when the
current `PageHeading` set a `BackHref`; the page icon tile when the page has
one (`PageIcon`, 36px, radius 10px); the page title (18px, weight 600,
`TextPrimary`, one line with an ellipsis) over an optional subtitle (12.5px,
`TextSecondary`, one line with an ellipsis — a list screen shows its area's
name and open-task count); `ConnectionStatus` (a `CloudOff` icon with a tooltip, nothing while healthy; offline is confirmed by `/health`, `adr/0058`); `SyncButton WithStamp` (a `Sync` icon button, spinning while a sync runs, red after a
failed one, disabled offline; its tooltip and `aria-label` carry the stamp text); a 36px
`MudAvatar` in a 44px button that opens `AccountDrawer`. Every icon button in
the bar is 44px. Title, subtitle and icon come from
`State/PageHeader.cs`, a scoped service `PageHeading` writes to on every
parameter set, so the phone and desktop titles cannot drift.

**Last updated.** `Components/PageHeading.razor` carries it on every screen with
a heading. `Layout/SyncStamp.razor` is a caption — "Updated 2 min ago",
"Updating…" while a sync runs, "Offline · updated 3 days ago" (warning colour), "Couldn't update · updated
5 min ago" (error colour) when the last attempt failed,
"Not synced yet" — whose `title` holds the exact local time; it re-reads every
30 seconds. From `md` up it sits right-aligned in the heading beside
`Layout/SyncButton.razor` (a small `Sync` `MudIconButton`, spinning while a
sync runs, disabled offline). Below `md` the heading draws nothing: the same text
lives in the tooltip of the top bar's `SyncButton` (see above), and
`SyncStampText` builds it for both. The time
comes from `ISyncStatus.LastSyncedAt` (`SyncCoordinator`), set only when a
sync reached the server and kept in the replica's `meta` store so a cold,
offline start still shows it; `ClearAsync` purges it with the rest.
Settings → Sync (`id="sync"`) shows a status line ("Syncing…", "Couldn't sync." in the error colour, "N pending" or "Everything is synced."), "Last synced …" (re-read every 30 seconds), the messages of the last rejected changes when there are any, and a labelled `SyncButton` ("Sync now"). Every `SyncButton` turns `Color.Error` after a failed sync.
Below `md`, `Layout/PullToRefresh.razor` (mounted once in `AppShell`,
`wwwroot/js/pullrefresh.js`) is the refresh path: dragging down 80px from the
top of the page, with no panel, dialog or drawer open, runs the same sync;
offline it does nothing. Both call `ISyncTrigger.SyncNowAsync`.

Below `md`, `Layout/BottomNav.razor` is a floating `MudAppBar Bottom="true"`
(12px from the sides, 14px above the safe area, 68px tall, radius 34px,
Appbar background, 1px `--pspad-line`) with five equal slots — Inbox, Areas,
My Day, Budgets (`/budgets`), Portfolio (`/investments`; Goals lives in the
account drawer, `adr/0086`) — My Day raised as the centre 58px `MudFab` with
a 4px ring in the ground colour, filled with the accent on My Day and a
Raised circle with an accent icon elsewhere; the other four are `MudButton`s
(icon over label, the sidebar's own icons) whose active slot is a 56px pill
filled with the accent and its contrast text, label weight 600. The active slot is a
pure function of the path (`State/NavTab.cs`); query strings never change
it.

Below `lg`, the avatar in `MobileTopBar` (phone) or at the top of the rail
(960–1279.98px) opens `Layout/AccountDrawer.razor` — a `MudDrawer`,
`Anchor.End`, `DrawerVariant.Temporary`, 300px, `d-lg-none`, closed when
the window reaches 1280px — holding
`AccountBadge`, Goals, Statistics, List snapshots, Settings and App info as `MudNavLink`s, then
`Components/SidebarFooter.razor` (connection status, clock, "PSPad · GPL
v3"), the same footer component the permanent sidebar uses. Navigating
closes the drawer.

**Status belts.** The app's own state — a new version ready, the server
unreachable, changes the server rejected — shows as a belt, never a toast.
`State/StatusBelts.cs` (scoped) holds at most one belt per
`BeltKind { Update, Offline, Rejected }`, newest first; `Show` replaces a
kind's belt and moves it to the top, `Dismiss` hides it until `Clear` says
that state ended, after which the next `Show` appears again.
`Layout/StatusBeltStack.razor` renders them in `MudMainContent` before the
page container, in flow, so they push the page down and never cover it: a
`MudAlert` (`Variant.Text`, `Dense`, `role="status"`, the severity's icon)
holding the text (13.5px), an optional text action (13px, 600) and a
`Dismiss` ✕ icon button. Ground is the severity colour mixed 14% into the
page background, text is `TextPrimary`, icon and action are the severity
mixed 60% into `TextPrimary`, the ✕ is `TextSecondary` (`PSPadThemeTests`
checks text and action ≥ 4.5:1 and the ✕ ≥ 3:1, light and dark; status
colours, text and background do not follow the accent). Desktop (md+): 24px inset like the content, 8px
between belts, radius 10px, 12px above the page heading. Phone: directly
under `MobileTopBar`, edge to edge, no radius, a `--pspad-line` bottom
border.

| Kind | Severity | Text | Action | Ends |
|------|----------|------|--------|------|
| Update | Info | "A new version of PSPad is ready." | Reload — activates the waiting service worker and reloads (`adr/0040`) | never; ✕ leaves the old version running until every tab closes |
| Offline | Warning | "Can’t reach the server — working from local data. Changes sync when you’re back." | Retry — `SyncNowAsync` | `ServerReachability` reachable again clears it |
| Rejected | Error | "1 change couldn’t be saved." / "N changes couldn’t be saved." | Details — `/settings#sync` | never by itself; every newly rejected command (by command id) reopens it, even after a dismiss and even with the same reason; a domain rejection still queued and rejected again on the next sync stays dismissed |

`AppShell` raises Update and Offline; `SyncCoordinator` raises Rejected and
keeps the messages of the last sync that had rejections in `ISyncStatus.LastRejections` (a clean sync keeps them), which the
Settings Sync card (`id="sync"`) lists under "Couldn’t be saved". When the
rejected change is still queued and holding back the rest
(`ISyncStatus.HasStuckChange`, `adr/0067`), the card adds a caption ("It
holds back every change made after it. Discarding it puts the saved version
back.") and an outlined error button "Discard this change"
(`.pspad-discard-stuck`), which calls `DiscardStuckChangeAsync`.
`PublicLayout` shows neither state, so it has no stack.

**Small messages.** One action's outcome ("Couldn't star the item.",
"Copied", "Snapshot published. Link copied.") stays an `ISnackbar` message,
configured once in `Program.cs` through `Theme/SmallMessages.cs` so both
layouts share it: one at a time (`MaxDisplayedSnackbars = 1`,
`NewestOnTop`, `PreventDuplicates`), 4 s, a close icon, 150 ms in and out,
`Variant.Text` on an opaque `--pspad-message-ground` (white light,
`hsl(H, 8%, 17%)` dark, H the accent's hue), `TextPrimary` 13px, radius
10px, the icon in the severity colour.
`BottomCenter`: on phones above `--pspad-bottom-bar-space`, on desktop moved
to the bottom left of the content (past the open sidebar). App state never
goes through a snackbar.

---

## 3. Page structure

**Every page gated on `_loaded`.** A page carries `bool _loaded`, set true
only at the end of its data reload. Until then it renders a skeleton
(`RowSkeleton` or `CardSkeleton`), never an empty state or a "Nothing here"
message — a screen must never show an empty state it has not verified.

**Title pattern.** A page's title is `<PageHeading Title="…" />`
(`Components/PageHeading.razor`), with `BackHref`, `BackLabel`, `BackClass`,
`Subtitle` and `Icon` as needed, rendered both in the loading and
loaded branches so nothing jumps on load. Desktop row, `align-items: center`:
[back] [icon tile] [title over subtitle] … sync stamp and Sync button, on
the page background (no band), 14px gaps. The desktop row lines up with
the sidebar's `AccountBadge`: the badge's avatar row starts 28px from the
top (the nav's 12px padding plus the badge's 16px) and is 40px high, so
its centre is at 48px. The heading row starts 24px into the page (the
container's `pt-md-6`), is 48px high (`.pspad-page-heading { min-height:
48px }`) with its items centred — the 40px tile spans the avatar's 28–68px
and, with a subtitle, the title's centre meets the account name's (~38px).
The page content starts 20px under the row (`mb-5`). The
title is the page's one `h1` (`MudText Typo.h5 HtmlTag="h1"`, 20px,
line-height 1.15, `TextPrimary`, weight 600, `pspad-page-title`); the back `MudIconButton`
shows when `BackHref` is set — a screen nested under another, such as a list
under its area, links back to the parent screen. `Icon` (a MudBlazor icon
path) renders in `Components/PageIcon.razor`: a `pspad-page-icon` tile, 40px,
radius 12px, `--pspad-tint`, primary icon, `aria-hidden`. The title and
`Subtitle` (`pspad-page-subtitle`, 12.5px, `TextSecondary`, 2px under the
title) stack in one column (`pspad-page-heading-text`). It sits inside
`d-none d-md-flex` on desktop and feeds the phone top bar (`MobileTopBar`,
via `PageHeader`) the same title, subtitle, icon and back link below `md`.
The Area board passes `Icons.Material.Outlined.Folder` (Shared with me:
`People`) and an `AreaSummary` subtitle (below); the list screen passes its
`ListIcon.For(list)` with `IconLabel` `ListIcon.LabelFor(list)` (a
visually hidden `pspad-sr-only` span in the `h1`, since the tile is
`aria-hidden`) and "{area} · {m} open task(s)" (a reference list: the
area alone); the goal screen passes `Flag`; Settings passes `Settings` with the subtitle "Account, appearance and sync"; other screens have no icon.
Counts are singular for one, plural otherwise, and zero open tasks reads
"no open tasks" (`OpenTaskCount`): "1 list · no open tasks", "1 list · 1
open task", "2 lists · 2 open tasks". Open tasks are the ones a card counts:
not deleted, not completed, not ended. A reference list card counts its items
("7 items", `ItemCount`). One component means the two cannot
drift. The area subtitle (`AreaSummary`) depends on the list kinds: task
lists only, "{n} list(s) · {m} open task(s)" ("· no open tasks" at zero);
reference lists only, "{n} reference list(s) · {k} item(s)" ("· no items"
at zero); both, "{n} lists · {m} open task(s) · {k} item(s)" with n every
list, a zero part left out, except "no open tasks" stays when there are no
items either ("2 lists · 4 items", "2 lists · no open tasks"). Items are the
reference lists' items that are not deleted. A page's loading branch renders `<PageHeading Title="" />`
so the top bar never keeps the previous screen's title.

**My Day** shows one day (v2 since the Amber redesign,
`specs/amber-redesign-design.md` §6). `PageHeading Title="My Day"
TitleHidden="true"` keeps a visually hidden `h1` "My Day" from `md` up (the
phone top bar's title is the `h1` below `md`: one `h1` per width); its `Lead`
is `Components/DayTitle.razor`, the visible title: the picked day as a text
button with a chevron — "Sun, 20 Dec" below `md`, "Sunday, 20 December"
from `md` (`WeekHeading.ShortTitle` / `LongTitle`) — whose accessible name
starts "Pick a date, …" and which opens a `MudDialog` holding a static
`MudDatePicker` (actions **Today** and **Cancel**; picking a day closes it),
over a muted caption "Today · Week 51 · 5 to do" (`WeekHeading.Caption`,
the day word from `DueDayText.Describe`, the ISO week, the count of what is
still to do). A **Today** button (`pspad-week-today`, outlined, primary)
shows beside the title only when the day is not today.

Under it a `WeekStrip` (`Components/WeekStrip.razor`; `Day`, `Today`,
`DayChanged`, `Busy`) shows the Monday–Sunday week that holds the day as
one row of seven `MudButton`s (`pspad-week-day`, `aria-label` "Thu, 8 Oct"),
each the weekday initial, the day number and a 5px dot when the day is in
`Busy`; no month line. Today's button carries `pspad-week-day-today` and
`aria-current="date"`; the picked day carries `pspad-week-day-picked` and
`aria-pressed="true"`. Below `md` the day number sits in a 32px circle
(today ringed, picked filled with the accent) and there are no arrows; a
swipe turns the week (`WeekStrip.SwipeDirection(dx, dy)`: next on a swipe
left, previous on a swipe right, when the horizontal travel is at least 48px
and more than the vertical). From `md` the days are 52×64px tiles (radius
14px, Raised ground, 1px line), the picked one filled with the accent and
its contrast text, with the ‹ (`pspad-week-prev`, "Previous week") and ›
(`pspad-week-next`, "Next week") buttons moving the day by ±7 days.
Everything the strip renders is formatted in the invariant culture.

`Busy` is computed on the page from the already loaded tasks: each day of
the visible week whose `TodayRule.Plan` has a Scheduled or any-time entry,
or Overdue when the day is today. Past days are never busy, since their
plan holds only Completed.

The day lives in the URL as `/?day=yyyy-MM-dd`; `/` is today and a
malformed `day` falls back to today. Arrows, days, swipes and the picker navigate with
`replace: false`, so Back steps through visited days. `TaskQuery.For`,
`ForNewTask` and `Without` keep `day` (opening a task gives
`?day=…&task=…`, adding one `?day=…&task=new&due=…`, closing the panel
keeps the day).

**My Day adds tasks and ticks habits.** My Day has no floating add button at any width: the quick action **Task** (visible label "Task", accessible name "Add task") is its page-level action. Habits show on My Day only on today and only when a live habit has "Show on My Day" (`HabitTiles`, one component in two shapes). Where the Tasks | Schedule tabs show (below 1280 px), a third tab **Habits** holds "Today +N · closes at midnight", a two-column grid of tiles (name, ± value, "today N×"), and an **All habits** link to `/habits`. From 1280 px, where the tabs hide, the habits are a `PanelTile` in the tiles column (title Habits linking to `/habits`, the day result and one pill per habit, "Water +2 1×"). Tiles and pills are named "Tick {name}"; a tap sends `LogHabit` for today and shows the snackbar "Saved: {name} {+n}" whose History action opens `/habits`. My Day loads the points view once per reload, and only the points view after any sent command (a tick, a completion, a link in the task panel). The task panel carries a **Points** property row ("Not counted" or "+20"; presets, Custom…, Clear) for existing tasks, and a task row shows a "+N" chip. Add task opens the task panel's Add mode with no list and the due date
prefilled: `TaskQuery.ForNewTask(uri, due: day)` gives
`?task=new&due=yyyy-MM-dd` for the day on screen, or for today when the
day on screen is in the past — a task is never added into the past.

A quick actions group (`DayQuickActions`, group "Quick actions",
`pspad-day-actions`) sits under the week strip, above the tabs: Task,
Expense, Income and Inbox. Below 600px it is one Raised tile of four
columns, each a 44px tinted circle with the accent icon over a 12.5px label;
from 600px a row of 48px pills (Raised ground, 1px line) with a 32px tinted
icon circle and the label, wrapping to two rows when the task column is
narrow (about 308px at 1280px). Expense and Income show only when a home
budget is picked in Settings.

The day is three parts inside `pspad-day`: the task sections
(`pspad-day-lists`), the Schedule (`pspad-day-schedule`) and the tiles
(`pspad-day-side`). From 1280px they are a grid `minmax(0,1fr) 320px 280px`
— quick actions and sections, schedule, tiles. Below 1280px underline tabs
(`pspad-day-tabs`, `role="tablist"`: **Tasks**, **Schedule · N** with N the
pending scheduled count or plain **Schedule** at zero, and **Habits** when a
habit shows) pick one; the active tab has text-primary weight 600 and a 3px
accent underline. `pspad-day` carries `pspad-day-tab-tasks`,
`-schedule` or `-habits`, and the page opens on Tasks; the tiles follow the
sections on the Tasks tab.

Task sections, top to bottom, each hidden when empty:

1. **Overdue** (`Color.Error` heading) — on today, and on a future day for
   what will still be overdue then (`adr/0078`).
2. **Starred** — `SectionHeading` with `Hint` "· when you have time".
3. **Scheduled · N** (`pspad-day-scheduled`, `Color.Primary` heading) — the
   day's pending timed tasks by start, each row showing its time; on every
   width, beside the timeline.
4. **{Day}, any time** — "Today, any time", "Tomorrow, any time", "Fri, 9
   Oct, any time" (`DueDateRow.Describe`): the untimed tasks. When Schedule
   and this section are both empty (and Overdue on today) it stays with
   "Nothing planned for today." / "…for Fri, 9 Oct."
5. **Completed · N** — a collapsed `MudExpansionPanel` on today and future
   days. On a past day it is the only section, a plain open section with
   "Nothing completed on Wed, 7 Oct." when empty.
6. **Skipped · N** — a collapsed `MudExpansionPanel` under Completed on
   today and future days, each row with Undo skip. On a past day it is a
   plain open section after Missed.

Each section is one `RowGroup` of `TaskRow`s with `pspad-row-ledger`, a
size container: when the group is at least 560px wide a row is one line
with its details in a 280px right-hand column; narrower, the details sit
under the name and wrap onto further lines rather than clip, so a name is
never squeezed out and a time or date is never cut mid-character. A task
there because of a step deadline lists the steps due by the day under its
row, each with its own tick (`DayStepRow`, `step-deadlines-design.md` §2.5);
the task's tick still completes the task.

The tiles grid (`pspad-day-tiles`) holds `BudgetMonthTile` (this month for
the home budget), the habits tile (from 1280px, today only) and
`GoalsDueTile` (goals due soonest), all built on `PanelTile`. Below 1280px it
follows the sections with 1 column under 600px and 2 from 600px; from
1280px it is the 280px right column, one tile per row. See
`specs/home-panel-design.md`.

**Schedule** (`Color.Primary` heading, always present) is
`Components/DayTimeline`, under a muted "Schedule empty for today." /
"Schedule empty for Fri, 9 Oct." when the day has no timed task: a
timeline of the whole day that fits the screen and never scrolls — busy
hours larger, three or more empty hours folded into one band you can open,
hour labels in a 52px gutter, a dashed half-hour line, and a click on an
empty half hour adding a task at that time; it runs top to bottom at every
width (`my-day-schedule-design.md`). Each task is a block placed by its time
(`pspad-timeline-task`, at least 24px; a task without an end takes 30
minutes; an overnight end counts as 24:00 and adds the muted `(+1)`,
`pspad-schedule-nextday`), holding its checkbox, `09:30–11:00`
(`pspad-schedule-time`, `-start`, `-dash`, `-end`), its name and, from two hours, its list
name (one line under 90 minutes, only the start when it shares the width). Tasks are laid out by a span of at least 45
minutes; up to two overlapping tasks share the width side by side; three or
more starting within half an hour become one group block
(`pspad-timeline-group`) of 24px lines, its hour weighted larger;
tasks inside a long one sit beside it in the right half, grouped where they
overlap. On today a red line (`pspad-timeline-now`)
marks the current time in the user's zone. Ticking a block ticks the task
like a row does, and a recurring task off its day is read-only there as in a row.
Design: `specs/my-day-schedule-design.md`.

Membership comes from `TodayRule.Plan`, never from the page. The page does
not show Coming up; that rule (`adr/0093`) stays in the domain and
still feeds the sidebar count and the rule's tests. The goals summary is not
on the page.

Ticking: a recurring row ticks the occurrence on the day shown. A one-time
row completes now, so a future task ticked
from its day lands in today's Completed. The page re-plans on
`SyncRevision` and on day change; the sidebar's My Day count stays today's
`Select`.

**Goal screen.** `/goals/{goalId}` mirrors the list screen: back arrow to
`/goals`, the goal's name as title with a small outlined status `MudChip`
(In progress / Achieved — `Color.Success` — / Not achieved) and its due
date as a caption under it. Order: the summary card
(`pspad-goal-summary-card`: status chip, the due text with "N days left", a
progress bar with "{done} of {total} done"), the charts (`pspad-goal-charts`,
their own `MudGrid`: the **Progress** card and, for dated goals, the **Pace**
card, each half width from `md` up), a `SectionHeading` **Tasks** with the
open count, the open tasks in one `RowGroup Columns` (list name on each row),
then a collapsed **Completed · N**. Its tasks are the goal's `TaskIds` the
replica holds and has not deleted, shared tasks included. Tasks and charts
never share a grid. With no open tasks it shows an `EmptyState` "No open
tasks." with no create action — a task is created in a list, not a goal.
Every `GoalListRow` on the Goals page leads here, so a closed goal's tasks
stay reachable.

**Goal progress chart.** An outlined `MudPaper` in a half-width `MudItem`
(`xs="12" md="6"`) holding a `MudChart` line chart with two series: **On
the goal** (tasks created by the end of each week) and **Done** (of those,
completed by then), one point per Monday-start week in the user's time
zone, from the first task's week to the current week. `GoalProgress`
computes it; the page only draws. Recurring tasks are left out — they are
never completed as a whole — and a muted caption "Recurring tasks not
counted" says so when the goal has any. Deleted tasks are left out. A task
counts from its creation, not from when it was linked to the goal (the
link carries no time). With nothing to count the card is not rendered.
Axis ticks and labels come from `ChartAxis`, shared with Statistics.

**Goal pace card.** `GoalPaceCard`, in a `MudItem` (`xs="12" md="6"`)
beside the progress chart, shown only when the goal has a due date
and something to count. Two large `MudProgressCircular` rings: **time** —
share of the span from the first counted week's Monday to the due date
already used, `Color.Primary`, captioned "N days left" / "Due today" /
"N days overdue" (ring and text `Color.Error` once overdue); **work** —
done ÷ counted tasks from the latest progress week, `Color.Success` when
work ≥ time, `Color.Warning` when behind, captioned "Work done · on pace"
/ "· behind" so the state never rides on colour alone. `GoalPace` computes
it from the `GoalProgress` weeks.

**Shared row/card components, never duplicated per screen.** One
`TaskRow` renders in My Day, list cards, the list screen and search
results. One `ListCard`, one `GoalListRow`, one `InboxItemRow`. `ListCard` is a thin
wrapper over `ThingCard` — icon tile, title
link, open count, `⋯` menu, at most five open `TaskRow`s and a
**Show all N** link to the thing's own screen — and differ only in their
header extras and row caption: a goal card's rows name their list. The
header's 30px icon tile (radius 9px, `--pspad-tint`, primary icon) is the
collapse toggle: a button with `aria-expanded` and `aria-label` "Collapse
{name}" / "Expand {name}" (no chevron). The name stays the link to the
list, `TextPrimary`, 14.5px, medium. The count is a muted pill
(`--pspad-hover`, `TextSecondary`, 11px) showing the number alone, followed
by a visually hidden " open" (`pspad-sr-only`), so it reads "N open". The `+` and `⋯` actions are 28px, radius 8px,
`TextSecondary`. Rows have a divider between them, but none under the header or above **Show all
N**, a primary text link at 12.5px. The card's body sits in a
`MudCollapse`, so collapsing and expanding animate its height and the
cards below slide with it. A task card with no open tasks and no
`EmptyText` shows a muted row (`pspad-card-empty`): "No open tasks · " and
an **Add one** text button (`pspad-card-empty-add`, `aria-label` "Add a task
to {name}") raising `OnAdd`; the " · " is its own `aria-hidden` span drawn
only with `OnAdd` —
`ListCard` passes its header `+` callback, `OnAddTaskClick`. With no `OnAdd`
the row reads "No open tasks" alone; a card with `EmptyText` (a goal card,
an empty reference list) shows that text instead. A single component per
concept means a rule like never-overdue-for-recurring-tasks cannot drift
between the screens that display it.

**One row shape.** `TaskRow`, `ReferenceRow` and `InboxItemRow` share it
(`pspad-row`): at least 44px high, 54px with a meta line (`pspad-row-has-meta`).
Priority is a 3px stripe at the row's start (`pspad-priority-high` /
`-medium`, labelled "{Priority} priority"; rows without one keep a
`pspad-priority-slot` spacer), never a dot in the meta line. On devices with
hover, an unstarred star shows only on hover or focus. Rows in a group are
separated by dividers; a row on its own has an 8px radius and `--pspad-hover` on hover. The name is `TextPrimary`, 14px;
the second line 11.5–12px `TextSecondary` (the time keeps primary and medium
weight, an overdue date keeps the error colour); the star is
`TextSecondary` unstarred, primary filled when starred. `ReferenceRow` gets
the same row, star and meta treatment.
- A 40px leading slot: the task's round checkbox (`RadioButtonUnchecked` in
  `ActionDefault`, `CheckCircle` in primary when checked), or a muted icon
  (bookmark for a reference item, inbox tray for an Inbox item) so names
  line up.
- The name on one line, cut with an ellipsis, the full name as its `title`.
- A second line only when there is something to show; without one the name
  centres vertically in the same fixed height. It never wraps: what does
  not fit is clipped. The exception is a My Day ledger narrower than 560px,
  where the second line wraps (see My Day).
- Only the star on the right (none on an Inbox card).

A task's second line runs, in this order: the time (`TimeRow.Describe`:
`09:30–11:00`, `09:30` without an end, `22:00–01:00 (+1)` overnight; `Color.Primary`, medium weight; hidden in My Day's
Schedule, whose gutter shows it), due date (red when overdue,
"Until 12 Oct" on a repeat), the due step (`pspad-step-due-mark`, one-time
tasks only: `SubdirectoryArrowRight`, the name of `EarliestDueStep`, " · ",
its date as `d MMM`; all red once the date is past;
`step-deadlines-design.md`), step progress (checklist icon and `0/4`), the
repeat icon, the description icon, the snapshot mark, the goal where the
screen passes one, then the list name where the screen passes one (My Day,
goal screen and goal cards). Each piece keeps whole; only the due step's
name, the goal and the list name shrink, with an ellipsis. The day a task
was added is never on a row — the task panel's footer carries it.

**The goal on a row** (issue #200) is `Outlined.TrackChanges` — the icon
the panel's Goal row uses — and the goal's name in caption type, the full
name as its `title`. `TaskRow` takes it as a `GoalName` string, a render
parameter like `ListName`: the screen derives it from the goal documents
it loaded, `Goal.Holding(goals, task.Id)` over goals not deleted, so the
link lives only in `Goal.TaskIds` (`adr/0065`) and the task stores nothing
about its goal. It shows whatever the goal's status. My Day's rows,
`ListPage` (open and completed) and `ThingCard` — through `GoalNameOf`,
beside `ListNameOf`, filled by `ListCard` on the area board — pass it;
`GoalPage`
(every task there is that goal's), the signed-out Welcome demo and
`DayTimeline` blocks (no room) do not.

**Repeating rows.** `TaskRow` shows a repeating task's due date as
"Until 12 Oct", never red. A repeat past its Until (`TodoTask.EndedBy`)
renders checked; `ListPage` files it under Completed, list and goal cards
leave it out of their open tasks, and `GoalListRow` counts it done. My
Day never shows it — it has no occurrence left. Every tick handler (My Day,
list screen, area board, goals, panel) toggles the occurrence and does
nothing on a day the task does not occur on (an off-day of "every 2 days",
or past its Until) unless that day is already ticked. The rule is
`TaskTick.Toggles`; on such a day the row's and the panel's `MudCheckBox` is
`ReadOnly` (the My Day timeline blocks too), so a click leaves it as it was
instead of showing a tick that was never saved.

**Every repeated row or card carries `@key` on its entity id.** Ticking a
task moves it between sections, and without a key Blazor hands the vacated
row's component to the next task, whose `MudCheckBox` keeps its own ticked
state because its `Value` parameter did not change — two same-named tasks
then both look done (issue #44). Key on the id, never on the name.

**Task detail is an overlay, addressed by query string.** Clicking a task
appends `?task={taskId}` to the current route; `TaskDetailPanel` renders as
a slide-in overlay (full-screen below `md`) without reflowing the page. The
query string, not component state, so back-navigation closes the panel
without leaving the screen, and a task is linkable. Adding a task uses the
same panel in its new-task mode, addressed as `?task=new` with an
optional `&list={listId}` and an optional `&due=yyyy-MM-dd`
(`TaskQuery.ForNewTask(uri, listId?, due?)`) — never an inline field or a
dialog. A list page and an area board pass the list; My Day passes the day
and no list. A malformed `list` or `due` is ignored, as if absent. The
shell cascades `SyncRevision` to the panel as it does to the page, so an
open task re-reads on every pull and shows another device's name or
description without reopening; a description or a name being edited keeps
its draft (the name while the field has focus, until it is saved or left).

**Detail panels share one shell.** `Components/DetailPanel.razor` is the
only right-anchored detail drawer: 420px from `md` up, full width below it.
Below `md` the drawer's height and top follow `window.visualViewport`
(the `--pspad-visible-height`/`--pspad-visible-top` variables set in
`index.html`, with `interactive-widget=resizes-content` on the viewport
meta), so the on-screen keyboard shrinks the panel instead of covering its
footer — Add/Save stays reachable while typing. Its header row holds an X close button top-left, a title (`Typo.h5` from
`md` up, `Typo.h6` below) and a `HeaderActions` slot on the right for
toggles such as the star; the labelled name field sits under it (`Header`
slot), then scrolling content, then a footer pinned to the bottom of the
drawer (`Footer` slot plus an optional bar with Save on the left, filled
primary, and Delete on the right, text `Color.Error`). Dividers inside the
panel carry `flex-grow-0` — `MudDivider` grows by default and would
otherwise stretch into an empty band inside the flex column. Each
button renders only when its callback is bound. An existing thing's fields
save as they change — each edit is its own command, so there is no Save for
it. Save exists only while creating, where nothing is written until the
whole draft is committed.

**One task form for add, edit and view.** `TaskDetailPanel` is a single
component whose mode follows from its parameters — *Add* (`?task=new`),
*Edit* (an existing task), *View* (an existing task while the shell is not
ready: every control disabled). Modelled on Microsoft To Do's detail pane
and Todoist's task view: the task itself on top, its properties as
one-line rows under it, nothing boxed in a form. Top to bottom:

1. Header — X, the task's place as `Area › List` (`New task · Area › List`
   in Add, plain `New task` in Add with no list yet — the title follows the
   List row once one is picked) in `Typo.body2`, star on the right.
2. Done checkbox (outside Add) beside the name, an unboxed `Typo.h6`
   `MudTextField` with no underline or label.
3. **Steps** — `StepList`: `MudCheckBox` rows with a remove
   icon, then an unboxed "Add step"/"Next step" field (Enter adds).
   Each step's name is itself an unboxed `MudTextField` (`Underline=false`,
   `pspad-step-name`, `MaxLength` `ContentLimits.Name`), always editable —
   no click-to-edit mode (issue #199). It commits on blur or Enter: a
   trimmed name that differs sends one `RenameStep`; an unchanged name
   sends nothing; an empty name, or Escape, puts the stored name back
   (removing a step stays the ✕). A checked step keeps its strikethrough
   and muted colour while editable. `Disabled` (View mode) makes the field
   read-only.
   Each unchecked step on a one-time task ends, before the ✕, with its
   deadline (`pspad-step-due`): the date read relatively, red when past,
   or a muted `Event` icon when empty (shown on hover on desktop). Both open
   `DueDateMenu` (built on `DueDateItems` and `DueDatePicker`, which the
   Due row shares) — the Due row's quick picks, "Pick a date…", and
   "Clear date" when set — and send `SetStepDueDate`. Checked steps,
   repeating tasks and View mode show no control (`step-deadlines-design.md`).
   Given `Draft` (a `List<StepDraft>`, name and optional deadline) instead
   of `Task`, it edits that list in place and sends nothing — rows show a
   muted empty-box icon rather than a checkbox, and the name field edits the
   draft entry with the same empty/Escape rules. Add mode (from every page)
   and the Inbox convert form use it this way; `TaskDraft.Steps` holds
   Add's list. A draft step's deadline is sent as `SetStepDueDate` right
   after its `AddStep`.
4. Property rows, each a `PropertyRow` — icon · label · value, the whole
   row a `MudMenu` activator; the label sits in a fixed 88px column, never
   wraps, and a long value wraps beneath itself rather than running into
   the label; an empty value reads in the muted text colour
   ("No due date", "No goal"), a clearable one carries a trailing
   ✕:
   - **Kind** (`MudToggleGroup<bool>`, `pspad-task-kind`, above the rows) —
     One-time | Repeating; its value is whether the task (or Add's draft)
     has a rule. One-time shows Due; Repeating shows Repeat then Until.
     Switching to Repeating sets Daily from today and clears the due date;
     switching to One-time clears the repeat and Until (`adr/0053`).
   - **Due** (`DueDateRow`) — on a repeating task labelled **Until**,
     empty as "No end date" and never red when past (`FlagsPast`). Today / Tomorrow / In 2 days / Next week (the
     next Monday), each with its date, then "Pick a date…" opening a
     `MudDialog` (`pa-0`) holding a static, flat, toolbar-less
     `MudDatePicker` so only one frame shows (never a hidden
     dialog-variant picker, whose overlay renders inside its `d-none` host
     and never shows); picking a day sets it and closes; the value reads relatively (Today, Tomorrow,
     Yesterday, `ddd, d MMM`), in `Color.Error` when overdue.
   - **Repeat** (`RecurrenceEditor`, Add included — the draft's rule is
     sent as `SetTaskRecurrence` after `CreateTask`, before the due date) —
     Daily, Weekdays, Weekly on today's weekday, Monthly on today's day,
     Yearly on today's date, Custom… Presets start today. Custom… opens a `MudDialog`:
     Every [1–99] [days | weeks | months | years], weekday chips (weeks, Monday
     first), On day 1–31 (months), Starts (date picker, default the current
     rule's start or today; years show no weekday chips or day field); moving Starts moves the weekday chip or
     day-of-month default with it until the user has picked one; Save
     stays disabled until the fields are valid. Setting a repeat on a task
     whose due date falls before the rule's start clears that date (sent
     after `SetTaskRecurrence`), so the repeat does not start already
     ended. The value reads "Daily", "Weekly on Mon, Thu", "Every 3 weeks
     on Mon", "Every 2 days", "Every 6 months on day 15", "Yearly on 15 Mar",
     "Every 2 years on 15 Mar". A repeating task
     shows its last seven occurrences as chips under the row, then a muted
     tally caption: "Not done yet", "Done N times", or "Done N times · M in
     a row" (`RepeatTally`).
   - **Time** (`TimeRow`, `pspad-task-time`, under Due/Until; shown when
     Due/Until is set, the task repeats or it has a reminder) — the clock icon
     and "Time" label on the left (`pspad-time-head`), and on the right two
     stacked rows (`pspad-time-line`): **From** and **To** labels (12.5px,
     `TextSecondary`, 40px wide) each followed by an outlined, dense
     `MudTextField` (`InputMode.numeric`) filling the rest of the row,
     `aria-label` Start / End (`pspad-time-start`, `pspad-time-end`), showing
     the time as `HH:mm` and ending in a `Schedule` adornment icon that opens
     a hidden 24-hour `MudTimePicker` in its `Dialog` variant
     (`pspad-time-clock`, its own input hidden by CSS): the hour click moves to minutes,
     the minute click or a click outside commits once and closes the clock
     by itself, and the row sends the time on `PickerClosed` when it differs.
     (A static clock inside a `MudDialog` would submit on the hour click.)
     Typing commits on Enter or blur
     and is read leniently (`TimeText.TryParse`): `14` → 14:00, `9:30`,
     `09.30`, `930` and `1430` → the obvious times; anything else keeps the
     typed text, marks the field in error and shows "Enter a time like 14:30"
     under the row; an empty Start clears the time, an empty End drops only
     the end. (An editable `MudTimePicker` cannot take Enter: MudBlazor
     prevents the keydown, so the browser never fires `change`.) The From row sits on the Time line,
     its field starting in the value column like Due's "Tomorrow"; the To row
     appears under it, same column and width, only once Start has a value. A ✕ (`pspad-property-clear`, `Size.Small`, the shared
     `PropertyRow` clear) on the From row clears both and lines up with
     Due's ✕; with no time an empty placeholder of its width keeps the
     column, and the To row keeps the same right inset. The layout is the
     same at every width — no stacking on phones. End equal to Start shows
     "End must differ from start" under the row and sends nothing; an End
     before Start is sent and shows a muted "Ends the next day (+1)" under
     the row. Edit
     mode sends `SetTaskTime` on each valid change; Add keeps it in
     `TaskDraft.Time`, sent after `SetTaskDueDate`.
   - **Remind me** (`ReminderRow`, `pspad-task-reminder`, icon
     `NotificationsNone`, under Time; shown with Time) — laid out like Time:
     the bell and label on the left, lines on the right. Off reads "Off" in
     the muted colour. Set, it shows a **Days** line (an outlined numeric
     `MudTextField` ending in the text "before", `aria-label` "Days before",
     0–99, a ✕ that clears the reminder) and an **At** line, both labels in
     Time's 40px From/To column, holding the same `TimeField` as
     Time's From (`aria-label` "Reminder time", typed `HH:mm` or the clock
     behind the `Schedule` adornment, "Pick reminder time"). Under both, a
     `MudToggleGroup` of quick choices — On the day, 1 day, 2 days, 1 week, in
     sentence case, each as wide as its text —
     sets the days in one tap and turns an Off reminder on at the task's
     start time, or 09:00 with none; the chosen one is checked. Days outside
     0–99 keep the typed text and show "Enter 0 to 99 days". Captions under
     the row: "Needs a due date" (no due date or repeat), "Before each
     occurrence" (repeating), "Reminders go by {zone} time · Change" linking
     to Settings when the account's zone keeps a different clock from the
     browser's, and, when this device has notifications off,
     "Notifications are off on this device · Turn on" linking to Settings.
     Edit sends `SetTaskReminder` on each change; Add keeps it in
     `TaskDraft.Reminder`, sent after `SetTaskTime`. Both the Time and
     Remind me rows build each change on the value they last sent, so a
     quick second edit never undoes the first. `specs/reminders-design.md`
     §4.1.
   - **Priority** — the four fixed levels with coloured dots.
   - **Goal** — the user's goals.
   - **List** — lists grouped under area headings; picking
     one moves the task at once. There is no Move button. In Add it shows
     only when the route names no list (My Day's FAB): the same lists Move
     offers (task lists in the user's areas plus lists shared with them),
     empty as "No list" in the muted colour, picking one sets
     `TaskDraft.ListId` and sends nothing. A route that names a list keeps
     it fixed and shows no List row, as before.
5. **Description** (outside Add) — a `PanelSection` titled "Description"
   holding the task's `MarkdownField` (see below).
6. Footer — "Created …" on the left, a red trash `MudIconButton` on the
   right that asks via `ConfirmDialog` before deleting. In Add the footer
   holds only **Add task**, and Enter in the name field adds too. **Add
   task** (and Enter) is disabled until the draft has a non-blank name
   *and* a list. A `due` in the route prefills Add's Due row
   (`TaskDraft.DueOn`); it clears like any due date, and switching to
   Repeating clears it as it always does.

**Add sends the draft in a fixed order**, each command through the outbox,
so adding works offline: `CreateTask`, then one `AddStep` per draft step
in the draft's order (each with a fresh step id), then
`SetTaskRecurrence`, `SetTaskDueDate`, `SetTaskTime`, `SetTaskReminder`,
`SetTaskPriority`, `AddTaskToGoal` and `StarTask` for whichever the draft
sets. Steps go first so the task's first sync already carries them.

**Edit reloads the task after every command, and only the newest reload
lands.** Each row's change sends its command and reloads the task from the
replica; a parameter change (another task, the shell becoming ready) starts
a reload of its own, and a sync pull does not. A reload that began before a
later one finished is discarded, otherwise its copy of the task, read before
the last command, would replace the newer one on screen and the change would
look as if it had silently failed.

**An existing area's panel orders its lists.** Under the Name field,
`AreaDetailPanel` shows a `PanelSection` **Lists · N** (`pspad-area-lists`)
with one row per list in board order (`ListOrder.InArea`): `ListIcon`, the
name, then a `DragIndicator` handle (`pspad-drag-handle`) as the last
element — the `ReferenceFieldList` row pattern. Rows reorder by drag only,
through `MudDropContainer`/`MudDropZone AllowReorder`: a drop sends
`ReorderLists` with the displayed order and the zone index, and saves at
once, like every edit of an existing thing; drops while one is in flight
are ignored. `MudDropZone` keeps its own per-item index, so the container
is re-keyed after each reload to render the new order. Drag relies on the
browser's HTML5 drag events — there is no button fallback. No lists → a muted
"No lists yet.". A new area has no Lists section. Every other list picker
(task, Inbox and reference-item panels) groups lists by area in the same
order through `ListOrder.Arrange`.

**Creating and editing always happen in a side panel, never a popup.**
Every thing — area, list, task, reference item, goal, Inbox item — is
created and edited in its `DetailPanel`, addressed by query string. Every
panel opens the same way: the small `Typo.body2` title, then the unboxed
name field (`Typo.h6`, no underline, `Placeholder="{Thing} name"`, autofocus
and Enter-adds in add mode) directly under the header, then everything else
— kind, area, status, due date, labels, lists — below it. Editing an
existing thing saves each change; adding closes the panel and never opens
the new thing (a new area is the one exception: it lands on its own board,
where its first list gets added). A card's `⋯` menu offers **Edit** (opens
the panel) and **Delete**, via `ThingMenu`. Popups are only for confirming
a delete (`ConfirmDialog`, `DeleteAccountDialog`) and for pickers opened
from inside a panel (due date, custom repeat, custom accent).

**Area and goal detail use the same shell.** `Layout/AreaDetailPanel.razor`
is addressed as `?area=new` (sidebar **+ New area**) or `?area={areaId}`
(the area's **Edit area** FAB item), via `AreaQuery`.
`Layout/GoalDetailPanel.razor` is addressed as `?goal=new` (the Goals Add goal action,
or the empty state; `&due=` seeds the draft due date, `specs/goal-years-design.md` §4) or `?goal={goalId}` (a goal card's **Edit**, or the goal screen's **Edit goal**), via `GoalQuery`. Both open with the unboxed name
field ("Area name" / "Goal name") under the header. A goal adds a **Status** `MudSelect` (In progress /
Achieved / Not achieved, existing goals only) and a **Due** `DueDateRow`
(in add mode too). The Goals page shows in-progress goals as `GoalListRow`s in one `RowGroup`,
ordered by due date, undated last. A row shows its due text on the name's
line ("Due …", or "Overdue · 1 Sep" in `Color.Error`), a 4px progress bar
and "done/total". Its `⋯` menu offers the two closing statuses, Edit and
Delete, and never opens the goal.
- **Sections:** Achieved and Not achieved goals get their own always-visible
  sections below. Each section heading is a `SectionHeading` with a count
  pill and no icons. An "In progress" heading
  appears once any goal is closed.
- **Closed goals:** render as a muted `GoalListRow` with the status icon,
  the name and "N of M tasks done". No progress bar and no due date. The
  whole row opens the goal screen. An in-progress goal (My Day only) gets a primary accent
  and a flag icon, and adds a "Due …" caption (`Color.Error` once passed,
  omitted when undated) and a thin `MudProgressLinear` when tasks are
  linked.
- New: **Add area** / **Add goal** sits on the left of the footer, and
  Enter also adds. A new area then opens its screen; a new goal closes the
  panel.
- Existing: fields save as they change, with no Save. **Delete area** /
  **Delete goal** sits on the right and asks via `ConfirmDialog` first.
  Deleting an area goes home; deleting a goal closes the panel.

**Lists use the same shell.** `Layout/ListDetailPanel.razor` is addressed
as `?list=new&inarea={areaId}` (`ListQuery.ForNewList`) from the area's
**New list** FAB item or its empty state, and as `?list={listId}`
(`ListQuery.For`) from a list card's **Edit** or the list screen's **Edit
list** FAB item — full screen below `md`, a side panel from `md` up.
`ListQuery.From` ignores URLs carrying `task=` or `item=`, whose `list=`
names a target list rather than opening one. Under a `New list · Area` /
`List · Area` title sits the unboxed "List name" field, then:
- New: a `MudToggleGroup<ListKind>` (`pspad-list-kind`, outlined,
  **Tasks** / **Reference**, default Tasks), with **Add list** at the bottom
  left; Enter also adds. The panel closes, leaving the area board, and the
  new list sorts last there by creation date.
- Existing: the kind read-only (`pspad-list-kind-readonly`, `ListIcon` and
  its label — `Kind` is fixed at creation, so a list's screens never handle
  a mid-life change), an **Area** `MudSelect` (`pspad-list-area`) that sends
  `MoveTaskListToArea`, and **Delete list** at the bottom right, confirmed by
  `ConfirmDialog` and then going to the list's area. The name saves as it
  changes (`RenameTaskList`).

**List kind shows as an icon, not a label, everywhere a list is listed.**
`Components/ListIcon.For(list)` picks `Icons.Material.Outlined.Checklist`
for `Tasks` and `Icons.Material.Outlined.LibraryBooks` for `Reference`
(`.LabelFor` gives the matching `aria-label`/tooltip text: "Task list" /
"Reference list"). Used on area-board list cards, the list screen's header
and search results — one place decides the mapping so a future third kind
adds one icon, not N call sites.

**A `Reference` list's page and card render `ReferenceRow`s, never
`TaskRow`s.** `ListPage` and `ListCard` branch on `list.Kind`: a `Reference`
list has no Done/open split (an item is never finished) and no add-task FAB
action — its FAB item is "Add item," opening `ReferenceItemPanel` in Add
mode instead of `TaskDetailPanel`. `ReferenceRow` shows the item's name, a
star toggle and — when the item has fields — one small `MudChip` per field
on its second line, in field order, as many as fit: the chips wrap onto a
clipped line, so a chip is shown whole or not at all. A link
(`FieldKind.Link` that passes `LinkSafety`) is a chip with a link icon and
only its label, a real `<a>` opening the URL in a new tab; a path is a chip
with a folder icon and its label that copies the path (snackbar "Copied");
anything else reads `Label: value`, quantities normalized
(`FieldDisplay.NormalizeQuantity`), cut with an ellipsis. Tapping a chip
never opens the item. The empty-list and delete-confirmation
copy read "items" instead of "tasks" for a `Reference` list
(`DeleteWarning`).

**A task list filters, sorts and shows a month.** A `Tasks` list screen
carries `ListToolbar` under its heading: **Filter** and **Sort**, two
separate `MudMenu`s, then a **List | Calendar** `MudToggleGroup`. Filter
narrows the rows by When, Priority and Other (starred, goal), and Sort
orders them by Date (the default), Priority, Name or Recently added. The
Calendar view is `ListMonthView`, a month grid with a day detail of normal
`TaskRow`s. The choices are kept per list on this device. The heading's
open count never filters. Reference lists have no toolbar. Design:
`specs/list-filter-and-calendar-design.md`.

**Sharing opens from the list panel's Details view as two nav rows.**
`ListDetailPanel` shows the name, the kind label, the owner's **Area**
`MudSelect`, then one `MudPaper` holding a `MudList` of rows: **Members**
(secondary text "Only you", "Nobody joined yet", "N joined", or for an
owner with a live invite "N joined · link M min left") and — owner only —
**Public snapshots** (secondary text "None live", "1 live link", "N live
links", or "Needs a connection" offline or when the request fails; the
summary loads once per list and tolerates failure). A row navigates to
`?view=members` or `?view=snapshots` (`ListPanelView`, `ListQuery`); the
sub-view replaces the Details body, takes the row's name as its title and
shows a back arrow (`DetailPanel.OnBack`) returning to `?view=`-less
Details. A non-owner asking for `?view=snapshots` falls back to Details.
On a phone the panel is full width, so each sub-view is its own full-screen
page.

**Members sub-view** (`Components/ListMembersView.razor`) branches on
ownership.

- **Owner.** `InviteLinkCard`, then **People · N** (owner plus members): a
  `MudList` of rows with initials avatar (`AvatarColor`), "You" for the
  owner, an **Owner** chip, and for each member their name, join date and a
  remove icon (`PersonRemove`, confirmed via `ConfirmDialog`). **Stop
  sharing · remove everyone** (confirmed) shows while there are members or a
  live invite.
- **Member.** A "Shared by {OwnerName}" card with a "You can edit" chip, the
  same people list without remove icons and "Only {OwnerName} can invite
  people.", the **Show in my area** `MudSelect` (filing, see below) and
  **Leave list** (`Color.Error`, confirmed, sends `LeaveTaskList` and
  navigates to "Shared with me"). A member never sees the invite link or
  code — the server does not sync them.

**`InviteLinkCard`** is a `MudPaper` titled "Invite link" with a state chip.
An invite is a link plus a 6-character code and lives 30 minutes
(`TaskList.InviteLife`). Four states:

- **None** (never shared): "Only you use this list", explanation, **Create
  invite link** (`ShareTaskList` with a fresh `InviteToken` and
  `InviteCode`).
- **Live:** chip "N min left" (re-rendered every 30 s), a
  `MudProgressLinear` and "Works until HH:mm" in the user's time zone, the
  `QrCode` of the join link, the read-only link field with **Copy** — both
  carry the code (`InviteCode.JoinLinkFor`, `#code=` fragment) — the code
  (`InviteCodes.Format`, "K7M-4PX") in its own card with its own copy
  button, **New link** (confirmed — the old link stops, members stay) and
  **End link now** (`StopSharingTaskList`).
- **Expired:** chip "Expired HH:mm", an info alert that nobody can join with
  the old link and code and the people already in stay, **Create link ·
  30 min**.
- **Closed:** chip "Closed", a warning alert that five wrong codes closed
  the link, **Create link · 30 min**.

Every action reloads the list from the replica so the card reflects the
fresh token and code.

**`QrCode`** renders a QR PNG (QRCoder, ECC level M) as a data URI in an
`<img class="pspad-qr">` inside a `MudPaper` with a hard-coded white
background, so the code stays dark on white in the dark theme too — a
scanner needs the contrast.

**A member's list panel hides owner-only controls; its own filing picker
takes their place.** `ListDetailPanel`'s kind icon/label render for owner
and member alike — only the owner's name field, **Area** `MudSelect` and
**Delete list** check `IsMine` (the panel's own `_list.UserId ==
State.UserId`, not `ListPlacement`). A member's **Show in my area**
`MudSelect` (in the Members sub-view, not on Details) takes the owner's
**Area** one's place: the member's own live
areas plus "Shared with me" (`null`), sending `PlaceList` on change and
preselecting whatever `ListView` already has on file for that
`(user, list)`. `ListPage`'s FAB Menu drops **Edit list** / **Delete list**
for a member, keeping **Add task**/**Add item**; `AreaBoard`'s FAB Menu
carries only the area's own actions (New list, Edit area, Delete area) —
it has no per-list items to drop. `ListCard`'s `⋯` menu (`ThingMenu`) keeps
**Edit** for everyone — it opens the panel, which restricts itself — and
drops only **Delete** for a list the viewer does not own (`OnDelete` left
unbound). `TaskDetailPanel`'s goal row shows only when the open task is
the viewer's own (`task.UserId == me`) — a member edits a shared task but
never its owner's goal.

**A shared list carries a marker wherever it is a card.** `ListCard` shows
a `People` icon in its actions when `List.IsShared` (members or an active
token), with a `MudTooltip` reading "Shared · N people" (one more than
`Members.Count`, the owner included) or "Shared · 1 person" for a list with
no joiners yet.

**"Shared with me" is a virtual area, not an `Area` document.** A
client-side constant (`State/SharedWithMe`, id
`0000000a-0000-0000-0000-000000000001`) for member lists nobody has filed
elsewhere (`ListPlacement`, `PlaceList`). It shows last: a `People`-icon
row in the desktop sidebar after the user's own areas (`NavSidebar`), the
last chip in the phone's `AreaChips`, and the areas index falls back to it
when the user owns no area but has a shared list. Its board
(`/areas/{SharedWithMe.AreaId}`, `AreaBoard`) is the same `MasonryGrid` as
any area, but carries no FAB — a member cannot create a list here — and an
empty board reads "Nothing is shared with you right now." instead of "No
lists yet."

**`/join/{token}`** (`Pages/JoinPage.razor`, signed-in only) asks for the
invite code. A `#code=` fragment (from the shared link or QR) that is well-formed fills it
in and joins at once; otherwise a card reads "Enter the invite code" with a
monospace code `MudTextField` and **Join list**, enabled once the code is
well-formed. Outcomes: success triggers a sync and navigates to
`/lists/{listId}`; a wrong link or code shows an error alert "That link or
code doesn't work." (one message for both — the server answers one 404);
an expired invite replaces the card with `EmptyState` "This invite has
expired" and "Invites work for 30 minutes."; too many tries (429) shows a
warning alert "Too many tries. Wait a few minutes and try again."; offline
shows `EmptyState` "Joining needs a connection." with "Try again".

**Public snapshots are the owner-only `?view=snapshots` sub-view.**
`Components/SnapshotPublisher.razor` offers expiry presets in a
`MudToggleGroup` (1 day / 7 days / 30 days) plus a **Date…** item that
opens a `MudDatePicker` capped at 365 days out; **Publish
snapshot** flushes the outbox first (`ISyncTrigger.SyncNowAsync` — a
snapshot is built from server state) and is disabled outright while
offline, with a caption explaining why. A published snapshot copies its
link to the clipboard and shows a success snackbar. Below, "Live links · N"
lists each active snapshot: days left (warning colour when urgent),
"Published {date}", chips "N ticked" / "No ticks yet" and "N entries", a
copy button and a QR toggle that expands the `QrCode`, **Copy link**,
**Open** and **Revoke** (`ConfirmDialog`, "The link stops working."); none
live reads "No live links. Published copies show up here." A custom date resolves to
the end of that day in the user's own time zone, not UTC midnight.

**`SnapshotMarkChip`** — a small outlined `MudChip`, "Marked on a
snapshot" — renders in a task, step or reference item's panel whenever it
carries at least one snapshot mark. On a task or reference item's row it is
`Compact`: one icon-only chip (`pspad-snapshot-mark-compact`, 20px high,
`aria-label`/`title` "Marked on a snapshot") shown once however many marks
the task or any of its steps carries. The public snapshot page's logo box is
`pspad-snapshot-brand`, never the chip's class. The panel offers
**Dismiss**, sending `ClearTaskSnapshotMarks` or
`ClearReferenceItemSnapshotMarks`; completing the task itself is a
separate, deliberate action the chip never triggers.

**`/public/snapshot/{token}`** (`Pages/SnapshotPage.razor`, `PublicLayout`,
anonymous — outside `AppShell` like `/welcome`) is themed with the app's
palette. A slim top bar (brand mark, **Log in** or **Open PSPad** depending
on whether a local session exists); a hero `MudPaper` on `mud-theme-primary`
with "Public snapshot · shared by {OwnerName}" (owner omitted when blank),
the list's name, outlined chips "Copy from {date}" and "Link works until
{date}", and "N of M ticked by visitors" over a `MudProgressLinear`; an info
alert explaining that a tick is seen by everyone with the link and by the
owner. A `Tasks` snapshot shows **To do · N** (each open task a `MudPaper`
with its own `MudCheckBox`, star, due chip, a "ticked" chip, `MarkdownField`
`ReadOnly` description and indented steps with their own checkboxes), then
**Already done by {owner} · N** (struck-through names, no checkboxes); a
`Reference` snapshot lists items with their checkbox, description and fields
(`ReferenceFieldValue`). A footer reads "A read-only copy made with PSPad."
with a "What is PSPad?" link to `/welcome`. Ticks are optimistic, reverting
with a snackbar ("Couldn't save that tick. Try again.") on failure, and
disabled while offline. An unknown or expired token renders one
`EmptyState` ("This snapshot has expired or never existed.") with a link to
`/welcome` — the two cases are deliberately indistinguishable. Offline with
no cached copy shows a different `EmptyState` ("Connect to the internet to
open this snapshot."); offline with a cached copy shows the snapshot behind
a warning `MudAlert` ("Offline — showing the copy from {date}. Ticks are
paused.") with every checkbox disabled. A signed-in visitor's open is
recorded (`POST /api/me/snapshot-visits`) and the snapshot cached to
IndexedDB for that offline path.

**`/snapshots`** (`Pages/SnapshotsPage.razor`, signed-in) is **List
snapshots**: a `MudList` of every snapshot the caller has opened, newest
first, name plus "Expires {date} · Opened {date}", each row linking to
`/public/snapshot/{token}`. An empty list shows `EmptyState` ("Snapshots you open while
signed in show up here."). Online it reads `/api/me/snapshot-visits`;
offline, or on request failure, it falls back to the IndexedDB cache,
pruning expired entries from both sources before display. A sidebar row
(desktop, after Statistics) and an `AccountDrawer` row (phone, before
Settings) link here.

**Inbox items use the same shell.** `Layout/InboxItemPanel.razor` is
addressed as `?inbox=new` (the Inbox FAB or its empty state) or
`?inbox={itemId}` (tapping an item card), via `InboxQuery`.
- **Capture:** only a Name field, with **Add** at the bottom left; Enter
  also adds. The item keeps the time it was captured, which its card shows.
- **An existing item** opens as a convert-to-task form: Name, then a
  draft `StepList`, then `ListRow`, `DueDateRow`, `PriorityRow` and
  `GoalRow`, then a Description `PanelSection` holding `MarkdownField`,
  plus a star in the header — the same order as `TaskDetailPanel`. Draft
  steps and the description live only in the panel until conversion;
  closing without converting drops them, as it drops the other draft
  edits. Draft steps have no checkbox and may carry a deadline; their names
  edit in place like a task's steps. The Name field is the item's own text and saves as it commits
  (`RenameInboxItem`), so an item can be reworded without being converted.
  - **Convert to task** on the left sends `OrganiseInboxItem` and then only
    the edits that differ from the defaults — one `AddStep` per draft step
    in order, each followed by `SetStepDueDate` when it has a deadline, and `SetTaskDescription` for a non-blank description — so one
    tap files a finished task.
  - **Discard** on the right removes the item.
  - The List row starts on the list used for the previous conversion
    (`AppState.LastInboxListId`), falling back to the first list.
- `PriorityRow`, `GoalRow` and `ListRow` are shared with `TaskDetailPanel`.
  `GoalRow` offers only In progress goals, but still names a linked goal
  that has since closed. It lists the user's own goals for every task they
  can open, shared ones included; picking a goal sends `AddTaskToGoal`
  (moving the task out of the user's other goal), clearing sends
  `RemoveTaskFromGoal`. The task's current goal is the user's goal whose
  `TaskIds` hold it (`Goal.Holding`, `adr/0065`).
  The Inbox never uses a dialog to capture.

**Reference items use the same shell, addressed like a task.**
`Layout/ReferenceItemPanel.razor` is addressed as `?item=new&list={listId}`
(the list or area board's "Add item" FAB action) or `?item={itemId}`
(tapping a `ReferenceRow`), mirroring `TaskDetailPanel`/`TaskQuery`'s
`?task=` pattern. Header: X, star toggle on the right (`HeaderActions`, only
once the item exists — no star while still adding). An unboxed `Typo.h6`
name field sits under the header, same as a task's name. Below it, in every
mode (Add included), mirroring the task panel's content → divider →
property rows → Description order:

1. **Labels** — a `PanelSection` titled "Labels" holding `ReferenceFieldList`
   (the type and its fields stay named `ReferenceField`/`Fields` — only the
   UI wording changed), laid out like `StepList` (the same `pspad-step` rows,
   dense, no big buttons): each row a caption `Label` over a
   `ReferenceFieldValue` (rendering per its `FieldKind`, below), a Close
   icon removing it ("Remove {label}") and a `DragIndicator` handle as the
   last element — rows reorder by drag only (`MudDropContainer`, keyed on
   the field order), disabled while a field is being edited; a tap on the row body opens `ReferenceFieldEditor`
   (compact: label, value, display kind, Save/Cancel/Remove) in the row's
   place. The last row is the add row — a `+` lead and two unboxed dense
   fields, **Label** and **Value**. Enter in **Label** never adds — it moves
   focus to **Value**; Enter in **Value** sends `AddReferenceField` with an
   automatic display kind (blank label re-focuses Label instead of sending),
   clears both and puts focus back on Label; a rejection restores the typed
   text. Each field row carries the same 44px lead column, holding a muted
   icon for its kind, so labels line up with the add row. A click on a link
   or the copy button inside a row does not open the editor. The kind select
   lives only in the editor of an existing field.

   **Dropping onto the Value input** (add row, and the inline editor's Value
   input) accepts a dragged link or text: a `text/uri-list` payload fills it
   with the first non-comment (`#`) URI, `text/plain` otherwise, then focuses
   Value. A dropped local file cannot be filled — browsers never expose a
   file's full path — so the drop is prevented (no navigation, no upload) and
   an Info snackbar says so, directing Windows users to Shift+right-click →
   Copy as path. Implemented as a small JS module
   (`wwwroot/js/drop.js`, `attach(element, dotnetRef)`) imported and attached
   to the input's element reference on first render, calling back into
   `[JSInvokable] OnDropped(string? uriList, string? text, bool hadFiles)`;
   import or attach failure degrades silently (`ILogger` warning, never
   thrown, never `stderr`). Disposed with the component.
2. A `MudDivider`, then the property rows: the same **`ListRow`** the task
   panel uses (folder icon, "List", `Area › List`), offering only
   non-deleted `Reference` lists — an item never crosses into a `Tasks`
   list. Picking one sends `MoveReferenceItemToList`.
3. **Description** — a `PanelSection` holding the item's `MarkdownField`
   (see below).
4. Footer (existing items only): "Created {ddd, d MMM yyyy}" as a muted
   `Typo.caption` on the left — absent for an item stored before
   `CreatedAt` existed — and a red trash `MudIconButton` on the right, same
   layout and delete-confirmation pattern as the task footer.

As with a task, an existing item's fields save as they change — no Save
button outside Add. **Add mode holds a local draft** and sends nothing until
**Add item**: `ReferenceFieldList` is given a draft list instead of an item
(same rows, same add row — Enter there adds a draft field and never creates
the item), the list row starts on the target list and picking another one
changes where the item will be created, and the `MarkdownField` saves into
the draft. **Add item** (or Enter in the name) sends `CreateReferenceItem`;
once accepted it sends `AddReferenceField` for each draft field in order
(fresh ids, the draft's display hint), then `SetReferenceItemDescription`
if the draft description is not blank, then closes the panel — adding
never opens the new item. A rejected create shows a Warning snackbar and
keeps the whole draft; a rejected follow-up shows a Warning snackbar and
still closes, since the item exists. The draft resets when the target list changes or
the panel closes.

**Panel subsections share `PanelSection`.** `Components/PanelSection.razor`
is a `MudDivider` (`--pspad-line`) followed by a `SectionHeading`
(`pspad-panel-section-title`, the same caption style as page sections, not
overline or uppercase) over its content, with `px-3` padding. It
heads "Description" in both panels and "Labels" in the reference panel.

**Descriptions are a shared `MarkdownField`, on tasks and reference items
alike, always present and saved as focus leaves.** There is no
Add-a-description button and no Save/Cancel. An empty, editable description
shows an outlined multi-line `MudTextField` directly (3 lines, auto-sizing,
placeholder "Add a description…"). A filled one renders `Value` through
`MarkdownRenderer.ToHtml` (Markdig, `DisableHtml()`, pipe tables, task lists
with checkboxes disabled, links restricted to `http`/`https`/`mailto`,
`target="_blank" rel="noopener noreferrer"` added to safe links) inside an
outlined `MudPaper` with a small edit `MudIconButton` top-right; a click on
the rendered text, or the icon, opens the raw text, focused. A click on a
link inside the text follows the link and does not open the editor — the
click is read through a custom `markdownviewclick` event
(`Markdown/EventHandlers.cs`, registered in `wwwroot/PSPad.App.lib.module.js`)
whose `OnLink` says whether the target sits inside an `<a>` and
`HasSelection` whether text is selected — a drag-selection does not open the
editor either. If the registration throws, the initializer only warns, so
the app still boots and the edit icon remains the way in. Leaving the
field (blur) calls `OnSave` if the text changed and returns to the rendered
view; unchanged text sends nothing. Escape discards the draft and returns to
the view. If the caller rejects the save or it throws, the field stays in
edit mode with the typed draft, so a rejected write never silently discards
what was typed; the editor takes focus back and the panel shows the
Warning snackbar. The draft survives an
outside `Value` change while editing. Closing the `DetailPanel` by overlay
click blurs the field first, so an open edit is saved rather than dropped.
`ReadOnly` and `Disabled` never edit: a filled value shows rendered, an
empty one reads "No description".

**Rendered Markdown never makes the browser fetch anything** (`adr/0068`) —
it holds text, links and disabled checkboxes, never an `<img>`, frame, media,
stylesheet or inline style, in every place it shows (owner panels, shared
lists, the public snapshot page). An image `![alt](url)` renders as a plain
link to `url` labelled by its alt text (the URL when the alt is empty), under
the same scheme filter as links; an image with any other scheme, `data:`
included, shows its alt text only; an image inside a link becomes that link's
label. Clicking a link is the only way a description reaches another host.

**Field display kinds are detected, not chosen by default, and stay a
client-side hint.** `State/FieldDisplay.Of(field)` reads the field's stored
`Display` hint if present and valid, otherwise detects one from the value:
an `http(s)://` value is `Link`, a path-shaped value (`C:\`, `\\`, `/`,
`~/`) is `Path`, a `<number><unit>` value (`2.5kg`, `-10 C`) is `Quantity`,
anything else is `Text`. `ReferenceFieldEditor` lets a field's display be
overridden explicitly, stored back as the same lowercase-name hint
(`FieldDisplay.HintFor`) — the domain never interprets it (`adr/0047`).
`ReferenceFieldValue` renders per kind: `Link` as a `MudLink` opening in a
new tab when the scheme is safe (plain text otherwise), `Path` as `<code>`
with a copy `MudIconButton` next to it, `Quantity` normalized to `"<number>
<unit>"` spacing, `Text` as pre-wrapped plain text. The copy button
(`pspad-field-copy`) calls the `Clipboard` service and shows a snackbar —
`Severity.Success` "Copied" on success, `Severity.Warning` "Could not copy —
select the path instead." on failure (clipboard permission denied or
unavailable).

**Empty states share one component.** A page or board with no items yet
shows `Components/EmptyState.razor` as the first cell of its grid, sized
like one card (`MudItem xs="12" sm="6" lg="4" xl="3"`): an outlined
`MudPaper` with a dashed border, an icon and a message. The whole card is
the create action — `role="button"`, focusable, Enter/Space or a click
starts creating the first item; no separate button. Only after `_loaded` —
see above.

**The statistics screen (`StatisticsPage`, `/statistics`) is server-rendered
data over plain REST, not the replica** — no IndexedDB, no outbox, no
command pipeline. It is its own layout, not the §2 card grid: a `MudGrid`
of tiles (`sm="3" xs="6"`), four charts (`md="6" xs="12"`), then the
Consistency heatmap and Inbox-captures chart side by side (`md="6" xs="12"`,
see §1) and the record feed full width below them. The feed is a
`MudExpansionPanel` ("Everything that happened") **collapsed by default** —
it is the raw log, not the summary someone opens the screen for — and the
page holds its loaded pages in its own state, so opening, paging with *load
older* and collapsing again never loses a record or breaks pagination. The last
successful payload is cached in `localStorage` keyed by payload shape and
range (`pspad.statistics.2.{days}` — the shape version is what stops an
overview cached before a new series existed from rendering as a null
series), rendered
immediately on load, then refreshed behind it — an *updated
&lt;relative time&gt;* stamp and an offline banner cover the gap when a
refresh fails. That cache is user data: it purges on the same
signed-in/owner-mismatch path ADR-0018 and ADR-0025 already purge the
replica and outbox on, so a second user on the same device never sees the
first user's numbers before the first fetch lands.

**Every page has a page-level action set** — creating the thing the page
is about, renaming or deleting that thing — distinct from the item-level
actions each card or row already carries (a list card's own `⋯`/`+`, a
goal card's achieve/reopen, an inbox item's open). A page's action set
drives exactly one bottom-right affordance, a bare `MudFab` or a `MudFab`
wrapped in a `MudMenu`, both pinned with the `pspad-fab` CSS class. Built
directly on each page, not through a shared component — each page's FAB is
a handful of lines specific to that page's own actions:

- **Zero actions** → no FAB — "Shared with me" is this case: a member
  cannot create a list there.
- **One action** → a plain `MudFab`, performing the action directly
  (typically opening a dialog).
- **Two or more actions** → one `MudFab` opening a `MudMenu` ("FAB Menu")
  listing every action. Never a second FAB, never a header `⋯` competing
  with it.

FAB Menu items (`MudMenuItem`) are icon-only, wrapped in `MudTooltip` for
the accessible label — a visible text label is a last resort, only when no
icon reads unambiguously on its own.

| Page | Page-level actions | Result |
|---|---|---|
| Area | New list, Edit area & order lists (→ area panel), Delete area | FAB Menu |
| My Day | Add task (→ new-task panel) | no FAB: the quick action Task ("Add task") |
| Goals | Add goal (→ new-goal panel) | no FAB: the Add goal quick action under the year summary (`specs/goal-years-design.md` §4) |
| Goal | Edit goal (→ goal panel), Delete goal | FAB Menu |
| List | Add task (→ new-task panel) or Add item (→ new-item panel) for a `Reference` list, plus Edit list (→ list panel) and Delete list for the owner | FAB Menu |
| Inbox | Capture (→ capture panel) | plain `MudFab` |
| Settings, Statistics | none | no FAB |

Below `md`, the page FAB is a Material-3 tonal container — a 24%
primary/surface mix with a primary-coloured icon — rather than a solid
accent circle; the raised My Day button (`BottomNav`) is the only solid
accent circle on a phone.

`+ New area` stays pinned in the sidebar — it is not a page's own action,
it belongs to the sidebar's area list. Item-level rename/delete stays on
the item's own `⋯` (`ThingMenu`) wherever the item is a card or row inside
a page, e.g. `ListCard`'s and `GoalCard`'s own menus on `AreaBoard` and
`GoalsPage` — those are untouched by the page-level rule above.

Deleting an area or a list takes its contents with it (`adr/0042`), so its
`ConfirmDialog` counts what goes: "Delete “Dom” and its 2 lists and 5
tasks? This can’t be undone." Every delete entry point (the area FAB Menu,
the area panel, a `ListCard`'s menu, the list FAB Menu) builds the text with
`State/DeleteWarning`, counting live children from the replica; an empty
container drops the "and its …" clause.

---

## 4. Visual & theming

**Palette.** Defined once in `Theme/PSPadTheme.cs`; hex literals live only
there and in `Theme/Neutrals.cs`, never in a component. Since the Amber
redesign (`specs/amber-redesign-design.md` §2) the neutrals carry a faint
tint of the accent's hue `H` (the HSL hue of the theme's light primary), for
every preset and custom colour, through `Neutrals.Light` / `Neutrals.Dark`:

| Token | Light | Dark |
|---|---|---|
| Primary | accent (Amber `#8A5A00`) | accent (Amber `#F2B84B`, ink `#241A06`) |
| Secondary | accent, one step deeper (Amber `#6B4500`) | accent, lighter (Amber `#F7CF7F`) |
| Error | `Red.Darken3` `#C62828` | `#F28B82` |
| Warning | `DeepOrange.Darken3` `#D84315` | `DeepOrange.Lighten2` `#FF8A65` |
| Success | `Green.Darken3` (never follows the accent) | `Green.Lighten2` |
| Background | `hsl(H,30%,95%)` | `hsl(H,12%,5%)` |
| Surface, drawer | `#FFFFFF` | `hsl(H,10%,8%)` |
| Appbar | `#FFFFFF` | `hsl(H,10%,12%)` |
| Lines | `Gray.Darken1` | `Gray.Darken1` |
| TextPrimary | `hsl(H,15%,10%)` | `hsl(H,22%,93%)` |
| TextSecondary | `hsl(H,8%,38%)` | `hsl(H,8%,69%)` |

For Amber that is `#F6F3EE`, `#1D1B16`, `#696359` light and
`#0E0D0B`, `#161512`, `#22201C`, `#F1EEE9`, `#B6B2AA` dark (as `DESIGN.md`
records). An achromatic
custom accent (saturation 0) gets untinted greys at the same lightness.

**Accent** is one of eight presets — **Amber** (default, first), Green,
Teal, Blue, Indigo, Purple, Pink, Orange — or a **custom** colour, picked in
Settings. `ThemePreference` falls back to Amber only when the device has no
stored accent; a stored one is kept. `PSPadTheme.For(accent)` hands back one
cached `MudTheme` per preset; `PSPadTheme.ForCustom(hex)` derives the four
accent shades from the picked colour by moving only its HSL lightness —
deepened for light mode until it holds 4.5:1 on the tinted background,
lightened for dark mode until dark text holds 4.5:1 on it — so the hue the
user picked survives and contrast still holds. `ThemePreference` builds the
theme once per change and the `MudThemeProvider` takes
`ThemePreference.Theme`. `PSPadThemeTests` checks every preset and a set of
awkward custom colours (yellow, white, black, grey, pure primaries) in both
modes: 4.5:1 for text (primary on every ground, text on a filled accent,
drawer and appbar text, TextPrimary and TextSecondary on the background),
3:1 for lines and drawer icons; the neutrals share the accent's hue; Warning
differs from the accent. A new preset that fails these does not ship.

**Surface tokens.** `wwwroot/css/app.css` defines the line and tint tokens
on `:root` from MudBlazor's palette variables, so they follow the theme
without a dark override; `Components/ThemeGrounds.razor` (rendered by
`AppShell` and `PublicLayout`) writes `--pspad-raised` and
`--pspad-message-ground` from the current theme's `Neutrals`. `index.html`
sets `data-theme` and paints the boot splash on Amber grounds (`#F6F3EE`
light, `#0E0D0B` dark) before Blazor boots; `ThemePreference` resets
`data-theme` to the effective mode on every initialise (including an OS
flip in System mode) and every mode change:

| Token | Light | Dark | Use |
|---|---|---|---|
| `--pspad-line` | TextPrimary 9% over transparent | same | card and panel edges, dividers |
| `--pspad-line-strong` | TextPrimary 16% | same | hover border, the empty state's dashed border |
| `--pspad-hover` | TextPrimary 5% | same | row hover, count pills, inactive chips |
| `--pspad-tint` | primary 12% over transparent | same | selected fills, icon tiles, quick action circles |
| `--pspad-raised` | `#FFFFFF` | `hsl(H,9%,10%)` | card surface, quick actions, week tiles |
| `--pspad-message-ground` | `#FFFFFF` | `hsl(H,8%,17%)` | snackbars |
| `--pspad-card-shadow` | `none` | `none` | flat cards |

`LayoutProperties.DefaultBorderRadius` is 12px.

**Decorative lines are exempt from the 3:1 rule.** `LinesDefault`,
`TableLines` and the divider colour keep their 3:1 line: inputs, checkboxes
and toggles must stay identifiable. `--pspad-line` is only for card edges,
panel edges and dividers, which are told apart by surface and spacing, so it
is exempt. Text and icons keep 4.5:1 / 3:1, asserted for every preset and
awkward custom accent, light and dark, in `PSPadThemeTests`:
- selected chip or toggle text, `TextPrimary` on `--pspad-tint`: 4.5:1;
- round checkbox outline, `ActionDefault` on `--pspad-raised`: 3:1;
- unstarred star, `TextSecondary` on `--pspad-raised`: 3:1;
- muted meta text, `TextSecondary` on `--pspad-raised`: 4.5:1.

**Surfaces.** Every `MudPaper Outlined="true"` is `--pspad-raised` with a
`1px solid var(--pspad-line)` border, 12px radius and no shadow.
Clickable cards (`pspad-day-task`, `pspad-task-card`, `pspad-goal-card`,
`pspad-inbox-card`) take a stronger border on hover and on keyboard focus
(`:focus-visible`, or a focused control inside); `.pspad-row` likewise takes
`--pspad-hover` on hover and on keyboard focus within. Inside a `MudDrawer`
outlined papers and expansion panels sit on `--mud-palette-surface` with no
shadow, so they do not look sunken below the drawer. `MudExpansionPanels`
(a list's Completed, a goal's Completed, Today's Completed, the Statistics
feed) is one rounded card with a soft border and no hard rules; `MudDivider`
inside cards and panels uses `--pspad-line`. Outlined inputs are 10px radius;
`MudButton` (not icon buttons) and `MudChip` are pills (`999px`), except the
`WeekStrip` day buttons (12px on a phone, 14px tiles from `md`), the
quick actions (a 16px tile on a phone), the rail links (16px rounded
squares) and the card's "Show all" text link. The card icon tile deepens its tint to 20% on hover
and shows a 2px primary outline on keyboard focus.

**Chips and toggles.** `AreaChips` are pill chips without outline: the
current area `--pspad-tint` with `TextPrimary` and medium weight, the rest
`--pspad-hover` with `TextSecondary`, "New area" a text-style primary chip.
`MudToggleGroup` (list kind, task kind One-time / Repeating, Statistics days,
snapshot days, budget views) is a pill whose selected item is `--pspad-tint` with
`TextPrimary`.

**Panel rows and empty states.** The `PropertyRow` activator has an 8px
radius and `--pspad-hover` on hover. `EmptyState` puts its icon in a 48px
circle of `--pspad-tint`; the dashed border uses `--pspad-line-strong` so it
still reads as a target.

Theme mode (**System / Light / Dark**) and accent are per device, held in
`localStorage` (`pspad.theme`, `pspad.accent`, `pspad.accent.custom`) via
`ThemePreference` — never on the `User` aggregate. A custom colour is kept
after switching back to a preset, so the edit swatch reopens on it.

**Notifications card.** A `MudPaper` (`pspad-notifications`) between Application settings and Sync, driven by `PushState`: unsupported (on iOS outside the Home Screen: add PSPad to it), off (**Turn on for this device**), blocked, on (**Send test**, **Turn off**), offline (buttons disabled, "Needs a connection"). `specs/reminders-design.md` §4.3.

**Application settings card.** Time zone, theme mode, accent, the default
currency select and the "Keep finished tasks on the schedule" `MudSwitch`
(`pspad-keep-finished`) share one
`SettingsPage` card titled "Application settings", not the account badge or
any menu (a control nested in a menu item is not reliably
keyboard-reachable). Time zone and theme mode are labelled outlined fields:
theme mode a `MudSelect`, not a button group. Accent is `AccentPicker`: a row
of round filled `MudIconButton` swatches, one per preset (a tick on the active
one, `aria-pressed` on each), then a last swatch with an edit icon that opens
`AccentColorDialog` — a static `MudColorPicker` (spectrum field, hue slider,
RGB/HSL/hex inputs via the mode switch, no alpha) with Cancel/Apply. The
dialog is `FullScreen` below the `md` breakpoint (`IViewport`), a small
centred dialog above it.

Time zone uses `MudAutocomplete` (type-to-filter over
`TimeZoneInfo.GetSystemTimeZones()`), not a plain `MudSelect` — a flat,
alphabetical list of 400+ IANA zone ids is unusable without narrowing by
typing.

**Typography scale.**

| Typo | Use |
|---|---|
| `Typo.h5` as `h1` | page title, 20px, `TextPrimary`, weight 600, with a muted 12.5px subtitle under it |
| `Typo.h6` as `SectionHeading` | section heading: 13px, weight 600, `h2`, count as a muted pill |
| `Typo.subtitle2` | card header link (list name, goal name), 14.5px medium |
| `Typo.body1` / `Typo.body2` | primary row/card content |
| `Typo.caption` | metadata (due date, counts, timestamps) |

**Color usage.** `Color.Primary` for the interactive/brand accent,
`Color.Error` for overdue and destructive affordances, `Color.Default` for
neutral icons. Never an inline hex color in markup — go through a `Color`
enum value or a palette-driven CSS variable.

**Icons.** Material icons via `Icons.Material.Filled.*` / `Icons.Material.Outlined.*`.
Filled = active/set state, Outlined = inactive/unset state — e.g. a starred
task shows `Filled.Star`, an unstarred one shows `Outlined.StarBorder`.

**One brand mark, boot to first screen.** `wwwroot/index.html` inlines the
`brand/icon.svg` mark (three tiles on a dark ground forming a P, two lit
in Amber; the third lights up and dims as the boot animation) as the boot
splash, painted before `MudBlazor.min.css` and before WASM starts. The same
mark renders inside the app via `Components/BrandLoader.razor` wherever the
shell would otherwise show a bare spinner, and on the four `Authentication.razor`
fragments (`LoggingIn`, `CompletingLoggingIn`, `LogOut`, `LogOutSucceeded`) —
never the library's default unstyled text. A `data-theme` attribute is
stamped on `<html>` from `localStorage["pspad.theme"]` before first paint
(falling back to `prefers-color-scheme`) so the boot splash never flashes
the wrong theme.

**Charts.** `MudChart` (bundled with MudBlazor, no extra dependency) takes
the active accent palette for free — the statistics screen's charts (daily
completions, tasks opened, outstanding-open, Inbox captures per week) are
the example. The Consistency heatmap is not a `MudChart` — see §1.

---

## 5. Navigation & auth screen shapes

**Sidebar** (`Layout/NavSidebar.razor`), from `lg` (≥1280px), 260px on the
Surface, top to bottom (`specs/amber-redesign-design.md` §4): a
non-interactive `AccountBadge` (avatar, display name, email — a label, not
a control); **My Day** (count) / **Inbox** (count) / **Goals** / **Habits** /
**Statistics** / **List snapshots**; a **Money** section (label 11.5px caps)
with **Budgets** → `/budgets` (count of active budgets) and **Portfolio** →
`/investments` (count of open accounts) — no per-budget or per-account
links, New budget and Import from XTB live on those pages; an **Areas**
section whose label links `/areas` and whose chevron collapses it (expanded
state per device in local storage key `pspad.navgroups`; collapsed it reads
"Areas · N"; `adr/0060`), holding the user's areas in `Position` order, then
**Shared with me** (`People` icon) when the user has a member list, then
**+ New area** last; divider, **Settings** / **App info**, a spacer, then
the footer (connection status, current date/time, "PSPad · GPL v3"). A
`SearchField` sits under the account badge (`specs/search-design.md`,
`adr/0098`); there is no dropdown on the account badge.

It is `MudNavMenu`/`MudNavLink`, styled through a `pspad-nav` class: 12px
padding inside the drawer, links are pills (44px tall, 40px in Money and
Areas, radius 22px, 14px text, 2px apart), outlined icons
(`Icons.Material.Outlined.*`), counts as a right-aligned muted number (not
in the label). The active link is filled with the accent and its contrast
text (`--mud-palette-primary` / `--mud-palette-primary-text`), weight 600,
icon and count included; hover is `--pspad-hover`.

**Rail** (`Layout/NavRail.razor`), 960–1279.98px, 76px: a `nav` landmark
"Main" holding the avatar button (opens `AccountDrawer`), then 48px icon
links with radius 16px — My Day, Inbox (error `MudBadge` with the count),
Goals, Habits, Statistics, a divider, Budgets, Portfolio, a divider, Areas
(→ `/areas`), a spacer, Settings. Each has an `aria-label` (Inbox adds its
count) and a right-hand `MudTooltip` with its name; the active one (a pure
function of the path's first segment, `/lists/…` counting as Areas) is
filled with the accent and carries `aria-current="page"`. A 2px accent
outline shows on keyboard focus.

Below `md` there is no drawer: phones navigate through `MobileTopBar` and
`BottomNav`, with the account badge, Goals, Statistics, List snapshots,
Settings, App info and the footer in `AccountDrawer` (`adr/0050`).

**Budgets** (`adr/0059`, `adr/0060`; full design `specs/money-design.md` §6).
`/budgets` lists budget cards with a "Show archived" switch, an empty state and
a New budget FAB; `BudgetPanel` creates and renames (`?budget=new|{id}`). Cards
show the current month's income, expenses and net in PLN, and the latest net
worth or a "Start {month}" link to the Balance tab. The whole card is the
link to the budget (the name's link covers the card; the Start link sits above
it); hover outlines it in the primary and tints its chevron.
`/budgets/{id}/{tab}` (contract: `specs/budget-overview-design.md`) is full
width with a back arrow to `/budgets`. Its view row is a `MudToggleGroup` of
five icon tabs (Overview, Entries, Balance, Fixed, Stats; `CheckMark="true"`
draws the icons) plus a Settings gear. Below md the tabs show icons only, the
labels staying as aria-label and tooltip; from md up the icons carry their
labels. The view lives in the URL (`overview` default, `entries`, `balance`,
`fixed`, `stats`, `settings`; `month` and `summary` are aliases of `entries` and
`stats`). On Overview and Entries the Expense / Income quick actions sit in the
row from 960px, a FAB menu below. The Fixed view has a "Fixed cost" quick
button in the row from 960px and a FAB below (none when the budget is
archived). Overview is the current month at a glance
(pace hero, insights, where money went, recent entries, net worth); Entries is
one month's entries with kind, category, search and sort; Stats is a ranged view with averages, a
forecast and monthly charts. The shared `MonthSwitcher` shows on Entries and
Balance (with Balance's "Month actions" menu) and is one pill, ‹ month ›, the
month title in the middle a button opening a bottom-sheet month grid with
‹ year ›, This month and Cancel. Settings holds the category lists (add,
rename, merge, remove — disabled while a category has entries), the default
currency, Archive/Restore and the import cards. `EntryPanel` opens from
`?entry={id}`, `?expense={budgetId}` or `?income={budgetId}`; its rate field
is hidden for PLN and its NBP button is disabled offline. Balance
(`BudgetBalanceTab`): a "{Month} has no balance yet" banner with a Start
button (none when archived), a `MoneyHero` card (Net worth; vs previous, At
NBP today, Currency difference — the NBP pair online only; a by-type bar), a
twelve-month net-worth-by-type history, holdings grouped by type as button
rows that line up as columns from 960px, an Add holding FAB and a "Month
actions" menu with Delete month. `HoldingPanel` opens from
`?balance={snapshotId}&holding={id|new}`: name, a Cash/Savings/Investment
`MudToggleGroup`, amount, currency, rate with NBP, In PLN, Remove. Every
chart has a `mud-sr-only` table; everything works offline.

**Budget sharing** (`adr/0066`; full design `specs/budget-sharing-design.md` §4).
A shared budget's view row gains a **Members** `MudIconButton` (`People`,
`aria-label` "Members, N people") inside a `MudBadge` with the head count,
before the gear (`.pspad-budget-members-button`). Settings gains a
**Sharing** card (`.pspad-budget-sharing`) with one **Members** row whose
caption reads "Only you", "Nobody joined yet", "N joined", "N joined · link M
min left" (owner) or "N people" (member). Both open `BudgetMembersPanel`
from `?members={budgetId}`: a `DetailPanel` titled "Members" holding
`BudgetMembersView`, which mirrors `ListMembersView` — the owner sees the
kind-neutral `InviteCard` (its None state reads "Only you use this budget";
an archived budget shows "Restore the budget to invite people." and a
disabled create button), `SharePeople` with remove icons and **Stop sharing
· remove everyone**; a member sees "Shared by {OwnerName}" with "You can
edit", `SharePeople` read-only and **Leave budget** (confirmed, then
`/budgets`). Every membership control is disabled offline under "Sharing
changes need a connection.". For a member, Settings' Budget card reads
"Shared by {OwnerName}." instead of Rename/Archive, and an archived budget's
banner reads "{OwnerName} archived this budget. It is read-only.". The
sidebar Budgets group and `/budgets` list the user's own budgets by creation,
then shared ones by join date (`BudgetOrder`); a shared budget's sidebar row
ends in a `People` icon, an owner's card shows a `People` chip with the head
count, and a member's card a "Shared by {OwnerName}" caption.
`/budgets/join/{token}` is `JoinPage` with budget wording ("Join budget") and
lands on the budget. `InviteLinkCard` is now the list wrapper over
`InviteCard`; `SharePeople` is the people list both views share.

**Routes:**

| Route | Screen |
|---|---|
| `/` | My Day |
| `/inbox` | Inbox |
| `/areas` | opens the last-used area on this device, else the first; empty state when there are none |
| `/areas/{areaId}` | area screen — list cards |
| `/areas/shared` | the same screen for `SharedWithMe.AreaId` — "Shared with me", no FAB |
| `/join/{token}` | join a shared list by its invite token, then opens it |
| `/lists/{listId}` | list screen |
| `/goals` | Goals |
| `/goals/{goalId}` | goal screen — every task of one goal |
| `/snapshots` | List snapshots — public snapshots the caller has opened while signed in, newest first |
| `/public/snapshot/{token}` | a public snapshot, anonymous, outside `AppShell` |
| `/habits` | Habits (sidebar link with `EventRepeat`) — under the heading "Today +N closes at midnight" and **New habit**; left column the habits (each with **Tick**) and **Tasks that count** with **Link a task**; right column the pool tiles (Plus · to spend with Spend, Minus · keep near 0 with Pay off), the day-result chart (14 days / 30 days / Year, baseline fitted to the data) and History by day; a phone stacks the same order in one column. "New entry" opens `EntrySheet` (Behaviour ±, Spend, Pay off, Reduce), a habit opens `HabitDialog`. **Link a task** (`LinkTaskDialog`) searches the person's open tasks by name (empty search: the ten newest), each with "Area › List" and "due today" / "repeats"; a linked task is disabled with "already linked +N"; points are presets −20…+20 or Custom…, and the save button reads "Link +N". With no open task at all it says "No tasks to link yet" with **Close** and **Go to Areas**; from the task panel's Custom… the task is fixed and shown by name (`specs/habits-points-design.md` §4) |
| `/statistics` | Statistics — tiles, charts, Consistency heatmap and Inbox-captures bar chart, collapsed record feed |
| `/history` | redirects to `/statistics` (its own `HistoryRedirect` page, so Statistics loads as usual), for bookmarks predating the rename (`adr/0038`) |
| `/settings` | Settings (account + change password + sign-out; application settings: language, time zone, theme, accent, default currency, keep finished tasks on the schedule; sync status; delete account) |
| `/app-info` | version, license, docs/repo links |
| `/search` | Search (`specs/search-design.md`): live results from the local replica in row groups by kind, **Show finished**, five hits per group with **Show all (N)**; reached from the drawer field, the rail and phone top-bar magnifier, `/` and `Ctrl+K` |
| `/welcome` | public, signed-out landing screen |
| `/authentication/{action}` | OIDC login/logout flow, branded fragments |
| `?task={taskId}` | task detail overlay, on any of the above |
| `?area={areaId}`, `?area=new` | area detail overlay, on any of the above |
| `?goal={goalId}`, `?goal=new` | goal detail overlay, on any of the above |
| `?inbox={itemId}`, `?inbox=new` | inbox item overlay, on any of the above |
| `?item={itemId}`, `?item=new&list={listId}` | reference item detail overlay, on any of the above |

**Signed-out visitors land on `/welcome`**, not a bare login redirect.
`RedirectToLogin` puts the address they were going to in `returnUrl`; Welcome
keeps it only when it lies inside the app and is not Welcome or an
`authentication/` route (`ReturnUrlQuery.SafeFrom`), shows it on the Log in
link and starts the login with `NavigateToLogin`, whose `ReturnUrl` is where
the login lands (the login route ignores a `returnUrl` query since .NET 7).
A login callback that could not capture a session (token exchange or
`/api/me` failed), or that Keycloak answered with an error (`login-failed`
redirects to `/welcome`), leaves `SignInFailure` set; `/welcome` shows a
warning `MudAlert` that sign-in did not finish above Log in, which retries
it, and takes the flag (`SignInFailure.Take`) on each arrival at `/welcome`,
also when an in-app navigation reuses the open Welcome, so the warning shows
once per failed sign-in.
Sign-out ends the Keycloak session directly rather than only clearing local
state. The boot splash is held — no application chrome renders — until the
first screen is ready to draw: the signed-in shell once its data is loaded,
or the welcome and sign-in screens. Each of those renders
`Components/BootSplashRelease`, which tears the splash down; a new layout
must render it too, or the splash covers it until `index.html`'s 20-second
fallback (ADR-0044). See `specs/backend-spec.md` §6 for the session decision
itself.

**Never build a second settings surface.** Account-level config (time zone,
theme, sign-out, account deletion) belongs on `/settings`. Per-item actions
belong on the item (`⋯` menu, or the page's own FAB per §3). There is no
third pattern.

**Sign-out lives inside the Account card**, under the avatar/name/email
block — not a standalone button elsewhere on the page.
It needs a connection (ADR-0073). Offline, the button is disabled and a caption
(`pspad-sign-out-offline`) says the device can't be signed out securely
until it connects. With pending outbox commands, a `ConfirmDialog` ("N
unsynced changes haven't reached the server yet…", confirm text "Sign out")
comes first, and Cancel changes nothing. If Keycloak can't be reached to
revoke the refresh token, a warning snackbar says the user is still signed
in, and nothing is cleared.

**Change password is a link out, beside sign-out.** PSPad keeps no
passwords, so the Account card's "Change password" button opens Keycloak's
own Account Console (`{authority}/account/`, the console root — its
sub-page routes shift between Keycloak versions) in a new tab, riding the
existing browser session. No in-app `kc_action=UPDATE_PASSWORD` round trip:
it would re-enter the login-callback route ADR-0027 guards.

**Account deletion is a "Danger zone" card**, last on the page, `Color.Error`
styling. Its button opens a `MudDialog` that asks the person to type their
own email address before the delete button enables (type-to-confirm, exact
match on `State.Email` trimmed and case-insensitive — there is no password
to check; see `specs/backend-spec.md` §6). The dialog awaits the delete call
inline (spinner, no redirect) and requires connectivity — same online check
as sign-out. A `keycloakRemoved: false` response still counts as success —
the dialog says the account's data is gone and sign-in removal needs an
administrator — and either way the client clears everything local: the
replica, the outbox too (as sign-out does, but without asking), and the session
store/tokens — composing the three existing `IReplica`/`IOutbox`/
`ILocalSessionStore.ClearAsync()` calls rather than adding new storage
interop — then reloads the app on `/welcome`, same destination as sign-out,
with no return address: announcing the sign-out on Settings would send
the visitor to Welcome with Settings as the return address.
When the server answers the step-up challenge (sign-in older than five
minutes, `adr/0072`), the dialog deletes nothing locally and instead says a
fresh sign-in is needed, with a "Sign in again" button (`pspad-reauthenticate`)
that starts an interactive Keycloak login with `prompt=login` and `max_age=0`.
The login returns to `/settings?deleteAccount=confirm`; Settings replaces that
URL with `/settings` and, once that location change lands (`MudDialogProvider`
closes every dialog on a location change), reopens the delete dialog, empty — the person types
their email again to delete.
