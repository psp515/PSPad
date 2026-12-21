# Unified screens — design

Decision of the maintainer, 2026-12-21, after an impeccable critique of
Settings, Statistics, Portfolio, a budget and Habits. Proposal boards: Design
canvas https://claude.ai/artifact/Crjtyw5rWa61bobpBVUnaR, page "Proposal ·
21 Dec" (rendered copies in `.superpowers/design-v2/render/P_*.png` on the
maintainer's box). Builds on `specs/amber-redesign-design.md` and `DESIGN.md`.

## 1. Shared pieces (every screen uses these, none restyles them)

1. **Button casing**: `Typography.Button.TextTransform = "none"` in
   `PSPadTheme`; labels are sentence case, verb first. Per-class
   `text-transform: none` overrides go away.
2. **Page header** (`PageHeading`): back arrow only on child pages (a
   budget, an account, a goal); a 40px Tint icon tile (radius 12px); title
   20px/600 that matches the navigation label (the investments page is
   "Portfolio"); a 12.5px muted subline; on the right, in order: page
   actions (at most one filled accent pill, at most one outlined pill),
   the sync stamp and refresh, a `⋮` overflow.
3. **One primary action per screen**: Settings none; Statistics none;
   Portfolio empty "Import from XTB"; Portfolio "Add operation" on
   Operations only; a budget "Expense" (filled) with "Income" outlined;
   Habits the tick on each row.
4. **View tabs** (`ViewTabs`): underline tabs wherever a page has views
   (My Day below 1280px, a budget, Portfolio, Statistics): active tab
   text-primary 600 with a 3px accent underline, text only. The segmented
   `MudToggleGroup` is no longer used for views. Range selectors (30 days /
   90 days / Year; 3M / 1Y / All) are **filter chips** (`FilterChip`): 28px
   pills, selected = Tint ground and text-primary, `aria-pressed`.
5. **Tiles**: every non-list surface is a `PanelTile`. From 1280px a screen
   with a side column uses `minmax(0,1fr) 320px`, gap 24px.
6. **Figures** (`Figure`, `FigureStrip`): label 12px muted above, value in
   text-primary with tabular numerals (32px/700 hero, 24px/600 strip,
   14px/500 row), optional 12px meta. Colour only for state: profit/loss
   sign in success/error, over-pace in error. Never the accent. A figure
   strip is one Raised tile split into cells by 1px lines: 4 across from
   960px, 2×2 below.
7. **Rows**: lists are open rows (`RowGroup`) under `SectionHeading`
   (13px/600, muted count pill); "add" is a text row with a plus at the
   end of its list; folds use the My Day "Completed" pattern.
8. **Empty state** (`EmptyState`): no box, no dashed border; centred,
   max-width 480px: 48px Tint icon tile, title 20px/600, one sentence,
   then the primary pill and at most one outlined pill. Inside a tile an
   empty state is one muted sentence; a chart with fewer than two
   meaningful points or an all-zero range shows that sentence, never
   empty axes.
9. **Accent budget**: the accent marks the active nav item or tab, the one
   primary button, links and today/selected markers. Figures, category
   names, account names and captions are not accent-coloured.
10. **Charts** (`ChartTheme`): one helper builds `ChartOptions` and the
    palette from theme tokens for every `MudChart`; custom SVG charts read
    the same CSS variables. Single series: accent. Comparison: muted text
    colour. Diverging: success above zero, error below. Categorical (max 6
    then "Other"): accent, info blue, success green, purple
    `#B39DDB`/`#6A4FB3`, teal `#4DB6AC`/`#00796B`, warning (dark/light
    values). A colour within 20° of the accent's hue is skipped and pink
    (Pink Lighten3 / Darken3) then brown (Brown Lighten3 / Brown) fill in,
    so there are always six distinct colours. "Other" is Ink Muted. Each
    category and "Other" ≥3:1 on Raised, unit-tested. Horizontal gridlines only in
    `--pspad-line`, 4–5 y ticks, x labels culture-formatted and at most 6
    (3 on a phone), no legend for one series, otherwise swatches in the
    tile head. Height 200px (160px on a phone). Existing sr-only data
    tables stay.
11. **Tokens only**: no hex in `.razor` files.
12. **Heading levels**: section titles render as `h2`, tile titles `h2`,
    sub-sections `h3`; `Typo` is visual only (`HtmlTag` set explicitly).

## 2. Phone bottom bar (fix)

The raised My Day circle no longer covers its label and no longer touches
a neighbouring active pill: the circle is 46px, rises 16px above the bar,
and the "My Day" label sits fully visible under it; side slots' active pill
is at most 64px wide and centred in its slot, leaving at least 8px to the
circle's ring. Layout assertions cover both.

## 3. Settings

One column, max-width 720px, of titled groups of open setting rows (label,
muted hint, control on the right, min-height 56px): **Account** (avatar,
name, email; Password → "Change password"; This device → "Sign out"),
**Appearance** (Theme as a three-way inline choice; Accent swatches with
custom colour), **Language and region** (Language; Time zone), **My Day**
(Budget on My Day; Keep finished tasks on the schedule), **Money** (Default
currency), **Notifications** (state line and its action), **Sync** (status,
rejections, "Sync now" outlined: the page's only button), then **Delete
account** as a quiet error-coloured row at the bottom. Every existing
control, validation message and behaviour stays; only arrangement and
styling change. Accessible names of existing controls stay (e2e relies on
"Theme", "Language", "Default currency", "Budget on My Day").

## 4. Statistics

Header "Statistics" with the range as filter chips on the right. View tabs
**Overview · Activity** (Activity = the existing event log as open rows by
day). Overview: a figure strip (Done today, Added today, Done in 7 days,
Open tasks with the net change as meta); then `1fr 320px`: "Done per day"
(stacked bars, planned = accent, unplanned = accent at 45%) beside "Where
the work went" (ranked rows); "Open tasks" (accent line with a 16% area)
beside "Inbox captures per week" (muted bars); the consistency heatmap full
width in accent steps. One sync stamp only.

## 5. Portfolio

- Title "Portfolio" everywhere (page, nav, document title).
- **Empty**: the shared empty state: "No investment accounts yet", "Import
  an XTB statement to see your positions, profit and dividends.", filled
  "Import from XTB", outlined "Add account", then three "what you'll see"
  rows.
- **With accounts**: figure strip (Value; Total profit with %; Net
  deposits; Cash when one account is picked); view tabs **Positions ·
  Operations · N · Accounts · N** with the account filter chips on the
  right of the tab row; Positions: Value chart tile (range chips in its
  head), holdings as open rows grouped by account (section heading with
  the account total), "Closed positions" as a fold with the realised
  result; side column: **Breakdown** tile (grouped rows replacing the stat
  tiles, "Show all figures") and **Allocation** (one 100% bar in the
  categorical palette with legend rows).
- **One account**: the header becomes the account name with a back arrow
  and "currency · broker" as the subline; chips hidden.
- Only figures the app already computes are shown ("Today" change is a
  follow-up).

## 6. A budget

Header: back, icon, budget name, "Month · day N of M"; "Expense" filled,
"Income" outlined, `⋮` (Settings, Members, Import). View tabs Overview ·
Entries · Balance · Fixed · Stats. Overview `1fr 320px`: **hero** tile
(Net so far 32px/700, success when positive, error when negative; Income
and Expenses figures beside it; the pace bar and its sentence under them,
left-aligned — fixes the right-aligned hero); **Where money went** as open
rows (category swatch from the categorical palette, name in text colour,
delta vs usual as meta, amount right, a thin bar under the name);
**Recent entries** as open rows with "All {month} entries" as a link. Side:
**Net worth** tile, **Worth a look** tile only when it has findings. Phone:
text tabs, hero, then "Expense"/"Income" as two quick-action pills, no
floating button on Overview and Entries. Stats charts use `ChartTheme`.
The fourth hero figure is "Expected at month end" (`budget-overview-design.md` §2.5);
a "Fixed costs due" tile is a follow-up.

## 7. Habits

Header "Habits", subline "Today {result} · resets at midnight". `1fr
320px`: **Habits** (count) as open rows, each with one round tick button on
the left, name with its points, meta "today N× · this week N×"; "New
habit" as the list's last text row. **Tasks that earn points** (count) as
open rows with "Link a task" as the last row. **History** as open rows by
day (last 7 days, "Show older"). Side: **Points** tile (To spend | Owed as
two figures; `⋮` with Spend, Pay back, Add entry) and **Daily score** tile
(diverging bars from tokens, range chips, empty sentence). Copy: "Plus · to
spend" → "To spend"; "Minus · keep near 0" → "Owed"; "Pay off" → "Pay
back"; "Day results" → "Daily score"; Polish: "Do wydania", "Do spłaty",
"Spłać", "Wynik dzienny".

## 8. Follow-ups (separate pull requests after this one)

1. Budget: "Expected at month end" figure. Done:
   `budget-overview-design.md` §2.5 and §3.2.
2. Portfolio: "Today" change figure. Done: `investments-design.md` §5.7.
3. Budget overview: "Fixed costs due" tile with ticks. Done:
   `specs/budget-overview-design.md` §3.2.

## 9. Tests

Unit: `ChartTheme` palette contrast and series rules; theme button casing.
End-to-end `49-unified-screens.spec.ts`: per screen, the structure above
by role and name (groups, tabs, figure strip cells, the one primary
button), sentence-case labels, no accent colour on a figure value (computed
colour ≠ primary), Portfolio empty-state buttons work, budget hero is
left-aligned (its first figure's x is within 40px of the tile's left
edge), chart series use the accent (computed fill/stroke of the first
series), and the phone bar assertions of §2. Existing scenarios keep what
they prove; locators follow moved controls.
