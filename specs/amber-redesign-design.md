# Amber redesign — design

Decision of the maintainer, 2026-12-20. Mockups: Design canvas
https://claude.ai/artifact/Crjtyw5rWa61bobpBVUnaR (pages My Day; Inbox,
areas, lists; Goals, habits, statistics; Money; Settings). Builds on
`specs/home-panel-design.md` (quick actions, budget and goals tiles) and
replaces the visual rules in `DESIGN.md`.

## 1. Scope

In:

- **Palette**: Amber becomes the default accent; grounds, surfaces, lines
  and secondary text take a faint tint of the accent's hue in both themes.
- **Open rows**: task, inbox, entry and goal rows sit on the page with a
  1px separator indented to the text, no boxed group.
- **Drawer** (≥1280px): sections Main, Money (Budgets, Portfolio), Areas
  (each area, Shared with me, New area), then Settings and App info; the
  active link is a filled accent pill.
- **Icon rail** (960–1279.98px): the drawer collapses to 76px of icons.
- **Phone bottom bar** (<960px): a floating pill; the active tab is a filled
  accent pill; My Day stays the raised centre circle.
- **My Day**: date as the title (opens the calendar), compact week strip,
  quick actions as icon buttons, underline tabs (Tasks, Schedule, Habits)
  on a phone, no floating add button, three columns on a computer.

Out: changing what any screen holds, routes, domain, sync. Screens other
than My Day change only through the palette, open rows, drawer, rail and
bottom bar; their per-screen mockups are direction for later work.

## 2. Palette

`Accent.Amber` is a new preset, first in `PSPadTheme.Presets`, and the
default in `ThemePreference` (a stored accent is kept; only devices with
none get Amber). Shades: light `#8A5A00` (secondary `#6B4500`), dark
`#F2B84B` (secondary `#F7CF7F`). Dark `PrimaryContrastText` is `#241A06`.

Neutrals come from the accent's hue `H` (HSL of the theme's light primary)
for every preset and custom colour, through `PSPadTheme`:

| Token | Dark | Light |
|-------|------|-------|
| Background | `hsl(H, 12%, 5%)` | `hsl(H, 30%, 95%)` |
| Surface / Drawer | `hsl(H, 10%, 8%)` | `#FFFFFF` |
| Appbar | `hsl(H, 10%, 12%)` | `#FFFFFF` |
| `--pspad-raised` | `hsl(H, 9%, 10%)` | `#FFFFFF` |
| TextPrimary | `hsl(H, 22%, 93%)` | `hsl(H, 15%, 10%)` |
| TextSecondary | `hsl(H, 8%, 69%)` | `hsl(H, 8%, 38%)` |

For Amber (H ≈ 39°) these come out as `#0E0D0B`, `#161512`, `#22201C`,
`#1C1A17`, `#F1EEE9`, `#B6B2AA` (dark) and `#F6F3EE`, `#1D1B16`, `#696359`
(light), the values `DESIGN.md` records.
The message ground (`--pspad-message-ground`, snackbars) is
`hsl(H, 8%, 17%)` (`#2F2C28`) dark and `#FFFFFF` light; `Components/ThemeGrounds.razor`
writes it and `--pspad-raised` as CSS variables from the current theme. An
achromatic custom accent (saturation 0: white, black, grey) gets untinted
neutrals (saturation 0 at the same lightness). The boot splash in
`index.html` paints Amber grounds (`#F6F3EE` light, `#0E0D0B` dark) before
the first Blazor render, so the first paint never flashes the old greys.

Lines: `--pspad-line` = `color-mix(in srgb, var(--mud-palette-text-primary) 9%, transparent)`,
`--pspad-line-strong` 16%, `--pspad-hover` 5%. Status: Error dark
`#F28B82` / light `#C62828`; Warning dark `#FF8A65` / light `#D84315`
(kept apart from Amber); Success unchanged. Text on the ground keeps at
least 4.5:1 (unit-tested for every preset in both themes).

## 3. Open rows

`RowGroup` (`.pspad-row-group`) loses its border, radius, background and
shadow. Rows keep their padding with 13px vertical; between rows a 1px
`--pspad-line` separator starts at the row text (the existing 55px indent),
none above the first row. Section headings: 13px, 600, letter-spacing .02em,
2px under, 18px between sections. Cards that are not lists (tiles, list
cards on an area board, budget panels, dialogs) keep their outlined
surface.

## 4. Drawer and rail

Drawer, ≥1280px, 260px, on the Surface:

1. Account badge, then the search field (`specs/search-design.md`).
2. My Day (count), Inbox (count), Goals, Habits, Statistics, List snapshots.
3. **Money** (section label, 11.5px caps): **Budgets** → `/budgets` (count of
   active budgets), **Portfolio** → `/investments` (count of open accounts).
   The per-budget and per-account links leave the drawer; each list page
   already has its add button (New budget; Add account, Import from XTB).
4. **Areas** (section label like Money, in secondary text, linking to
   `/areas`): each area, Shared with me (when any), **New area** last.
   Collapsing the section stays.
5. Settings, App info, then the sidebar footer.

Links are 44px (40px in Money and Areas) pills, 14px radius 22px; the
active one is filled with the accent and its contrast text, weight 600,
also while hovered or focused. Hover `--pspad-hover`; keyboard focus a 2px
accent outline.

Rail, 960–1279.98px, 76px: avatar, then 48px rounded-square icon links
(radius 16px) for Search, My Day, Inbox (badge), Goals, Habits, Statistics, a
divider, Budgets, Portfolio, a divider, Areas (→ `/areas`), a spacer,
Settings. Each link has an `aria-label` and a tooltip with its name; the
active one is filled with the accent.

## 5. Phone bottom bar

Below 960px the bottom bar floats: 12px from the sides, 14px above the safe
area, 68px tall, radius 34px, Appbar background, 1px line. Slots as today
(Inbox, Areas, My Day, Budgets, Portfolio). The active side slot is a 56px
filled accent pill with contrast text, weight 600; others secondary text.
My Day stays the raised 58px circle (accent on My Day, a muted circle with
an accent icon elsewhere) with a 4px ring in the ground colour. Page content
keeps bottom padding so nothing hides under the bar.

## 6. My Day

- **Title**: the page's `h1` reads "My Day" for assistive tech and tests
  (visually hidden). The visible title is the picked day as a button —
  "Sun, 20 Dec" below 1100px, "Sunday, 20 December" from 1100px — with a
  chevron, a caption "Today · Week 51 · 5 to do" (the day word as in
  `DueDayText.Describe`), and it opens the existing date dialog; its
  accessible name keeps "Pick a date". The hidden `h1` shows from 960px
  only; below it the phone top bar's title is the page's `h1`, so each
  width has exactly one `h1`.
- **Week strip**: one row of seven days, no month line, no arrows on a
  phone (swipe stays; the existing Previous/Next week buttons remain from
  960px). From 960px the strip sits in the header row, right of the date
  title, and the days are 44×52px tiles (radius 12px, Raised ground, line),
  the picked day filled with the accent.
- **Quick actions**: on a phone a Raised tile of four columns, each a 44px
  tinted circle with the accent icon over a 12.5px label; from 600px a row
  of four 48px pills with a 32px tinted icon circle and the label,
  wrapping to two rows when the task column is narrow (about 308px at
  1280px). Names
  unchanged ("Task" shows, accessible name "Add task" so it stands in for
  the removed floating button).
- **Tabs** (<1280px): underline tabs under the quick actions: Tasks,
  Schedule · N, Habits (only when a habit shows on My Day, as today); the
  active tab has text-primary weight 600 and a 3px accent underline.
- **No floating add button** on My Day at any width.
- **Columns**: ≥1280px two equal columns, each flowing on its own: quick
  actions then the day's sections on the left; the tiles (budget, habits
  as a tile with the day result and tick pills, goals) side by side, level
  with the quick actions, then the schedule on the right (#298). 960–1279.98px: tasks and schedule as
  tabs as on a phone, tiles in two columns under the tasks.
- **Row details** in a task column narrower than 560px sit under the name
  and wrap onto further lines; a time, date or step count is never
  clipped.
- **Completed and Skipped** sections are `FoldSection`s: a section heading
  that is a button with the count pill and a chevron, folded by default;
  the list and goal pages use the same for their completed tasks.
- **Page actions** from 960px: the primary action is a filled button in the
  page heading's "Page actions" group and the rest sit in its "More
  actions" menu; the floating add button and FAB menu are phone-only.

## 7. Tests

- Unit: Amber is the first preset and the default; neutrals follow the
  accent hue; contrast of TextPrimary/TextSecondary on Background ≥4.5 for
  every preset in both themes; Warning differs from the accent.
- End-to-end: drawer shows Money → Budgets and Portfolio opening their lists
  and Areas ending with New area; at 1100px the rail shows icon links by
  name; on a phone the bottom bar is a pill with the active tab filled and
  no horizontal scroll; My Day has no "Add task" floating button and the
  quick action "Add task" opens the task panel; the date title opens the
  calendar; task rows have no boxed group (layout assertion: the group's
  computed border width is 0); the active drawer link is filled with
  the accent and the Areas label shares the Money label's colour; a
  scheduled row's details are not clipped in the 1280px task column.

## 8. Docs

`DESIGN.md` rewritten for Amber (frontmatter tokens, rules); `PRODUCT.md`
Brand Commitments record the colour change; `specs/ui-spec.md`,
`specs/mobile-navigation-design.md` and `specs/home-panel-design.md` follow;
`docs/src/data/features.ts` mentions Amber and the accent choice;
screenshots regenerated.
