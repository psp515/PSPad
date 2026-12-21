---
name: PSPad
description: Self-hosted GTD notepad; one home panel for tasks, money and investments
colors:
  amber: "#8A5A00"
  amber-deep: "#6B4500"
  amber-night: "#F2B84B"
  amber-night-soft: "#F7CF7F"
  amber-night-ink: "#241A06"
  ground-light: "#F6F3EE"
  surface-light: "#FFFFFF"
  ink: "#1D1B16"
  ink-muted: "#696359"
  ground-dark: "#0E0D0B"
  surface-dark: "#161512"
  raised-dark: "#1C1A17"
  appbar-dark: "#22201C"
  message-dark: "#2F2C28"
  ink-night: "#F1EEE9"
  ink-night-muted: "#B6B2AA"
  overdue-red: "#C62828"
  overdue-red-night: "#F28B82"
  warning-orange: "#D84315"
  warning-orange-night: "#FF8A65"
  info-blue: "#1976D2"
  info-blue-night: "#64B5F6"
typography:
  page-title:
    fontFamily: "Roboto, Helvetica, Arial, sans-serif"
    fontSize: "20px"
    fontWeight: 600
    lineHeight: 1.15
  section:
    fontFamily: "Roboto, Helvetica, Arial, sans-serif"
    fontSize: "13px"
    fontWeight: 600
    letterSpacing: "0.02em"
  row-name:
    fontFamily: "Roboto, Helvetica, Arial, sans-serif"
    fontSize: "14px"
    fontWeight: 400
  row-meta:
    fontFamily: "Roboto, Helvetica, Arial, sans-serif"
    fontSize: "12px"
    fontWeight: 400
  label:
    fontFamily: "Roboto, Helvetica, Arial, sans-serif"
    fontSize: "11.5px"
    fontWeight: 600
    letterSpacing: "0.06em"
rounded:
  sm: "8px"
  md: "12px"
  tile: "14px"
  rail: "16px"
  nav: "22px"
  pill: "999px"
spacing:
  row-x: "14px"
  row-y: "13px"
  row-indent: "55px"
  gutter: "16px"
components:
  row-group:
    backgroundColor: "transparent"
  panel-tile:
    backgroundColor: "{colors.surface-light}"
    rounded: "{rounded.md}"
  panel-tile-dark:
    backgroundColor: "{colors.raised-dark}"
    rounded: "{rounded.md}"
  button-primary:
    backgroundColor: "{colors.amber}"
    textColor: "{colors.surface-light}"
    rounded: "{rounded.pill}"
  button-primary-dark:
    backgroundColor: "{colors.amber-night}"
    textColor: "{colors.amber-night-ink}"
    rounded: "{rounded.pill}"
  nav-link-active:
    backgroundColor: "{colors.amber}"
    textColor: "{colors.surface-light}"
    rounded: "{rounded.nav}"
  nav-link-active-dark:
    backgroundColor: "{colors.amber-night}"
    textColor: "{colors.amber-night-ink}"
    rounded: "{rounded.nav}"
  rail-link:
    size: "48px"
    rounded: "{rounded.rail}"
  bottom-nav:
    height: "68px"
    rounded: "34px"
  week-day:
    width: "44px"
    rounded: "{rounded.tile}"
  page-icon-tile:
    rounded: "{rounded.md}"
---

# Design System: PSPad

## Overview

**Creative North Star: "The Home Panel"**

PSPad opens on one panel that runs the day: today's tasks to see and tick,
a task or a budget entry added in one move, budgets and investments shown
at a glance. Every other screen is one step away from it and reads as a
room of that same house. The direction comes from the maintainer's own
smart-home app, and since 2026-12-20 that includes its colour: warm Amber
as the default accent, grounds and text faintly tinted with the accent's
hue, tiles you operate in place, flat surfaces with a thin outline, one
accent that means "on".

The accent stays the user's choice in Settings; whatever it is, the
neutrals take its hue, so the whole palette follows it. The look is calm
and practical, built for checking several times a day on a phone and
planning on a computer. Lists are open rows on the page; tiles and cards
are flat outlined surfaces; colour is spent on state (overdue, scheduled
time, selected, active, done), never on decoration.

Rejected: Material grey grounds that ignore the accent; boxed row groups;
decorative gradients; heavy shadows.

**Key Characteristics:**
- One home panel as the centre; other screens are one step away.
- Neutrals tinted with the accent's hue; Amber by default.
- Open rows for lists; flat tiles with a 1px line for everything else.
- One accent, chosen by the user, used for state, the active place and the
  main action; the active place is a filled accent pill.
- A shell that adapts: drawer from 1280px, icon rail from 960px, floating
  bottom bar on a phone.

## Colors

Tinted neutrals carry everything; one accent carries meaning.

### Primary
- **Amber** (#8A5A00, light theme): the default accent. Primary buttons,
  the picked day, active navigation, scheduled times, links.
- **Amber Deep** (#6B4500, light theme secondary).
- **Amber Night** (#F2B84B, dark theme) with **Amber Night Ink** (#241A06)
  on top.
- **Amber Night Soft** (#F7CF7F, dark theme secondary).

The accent is a user setting: eight presets (Amber first and default,
Green, Teal, Blue, Indigo, Purple, Pink, Orange) or a custom colour,
deepened or lightened until it reaches 4.5:1 against the ground
(`Theme/PSPadTheme.cs`). Every rule here refers to "the accent", never to
Amber by value.

### Neutral
Every neutral is the accent's hue `H` at a low saturation
(`Theme/Neutrals.cs`); the hex values below are Amber's (H ≈ 39°),
rounded. An achromatic custom
accent gets plain greys.

- **Ground** (`hsl(H,30%,95%)` #F6F3EE light, `hsl(H,12%,5%)` #0E0D0B
  dark): page background.
- **Surface** (#FFFFFF light, `hsl(H,10%,8%)` #161512 dark): drawer and
  panels.
- **Appbar** (#FFFFFF light, `hsl(H,10%,12%)` #22201C dark): top bar and
  the floating bottom bar.
- **Raised** (#FFFFFF light, `hsl(H,9%,10%)` #1C1A17 dark): tiles, cards,
  quick actions, week tiles.
- **Message** (#FFFFFF light, `hsl(H,8%,17%)` #2F2C28 dark): snackbars.
- **Ink** (`hsl(H,15%,10%)` #1D1B16 light, `hsl(H,22%,93%)` #F1EEE9 dark)
  and **Ink Muted** (`hsl(H,8%,38%)` #696359 light, `hsl(H,8%,69%)`
  #B6B2AA dark).
- **Line** (Ink at 9%), **Line Strong** (16%), **Hover** (5%), all
  `color-mix` on the text colour so both themes follow.
- **Tint**: the accent at 12% over transparent, for icon tiles and the
  quick action circles.

### Status
- **Overdue Red** (#C62828 light, #F28B82 dark): overdue headings and
  dates, errors, the now-line.
- **Warning Orange** (#D84315 light, #FF8A65 dark), kept apart from Amber.
- **Info Blue** (#1976D2 light, #64B5F6 dark); success uses Material green
  and never follows the accent.

**The One Accent Rule.** Only the accent and the status colours carry
real hue; the neutrals only whisper it. If an element is coloured and it is
not state, the active place or the main action, it is wrong.

**Public surfaces.** The docs and landing site (`docs/src/styles/theme.css`)
and the signed-out welcome page (`--pspad-welcome-*` in `app.css`) use the
same Amber tokens: Amber and Amber Night for links, focus rings and the one
filled call to action, Ground, Surface, Raised, Ink and Ink Muted as above,
lines as Ink at low alpha. They follow Amber by value, not the user's accent.

## Typography

**Font:** Roboto (300, 400, 500, 700, self-hosted in `wwwroot/fonts`),
fallback Helvetica, Arial, sans-serif. Plain and legible at small sizes.

### Hierarchy
- **Page title** (600, 20px, line-height 1.15): one per screen, beside
  the page icon tile. My Day's visible title is the picked day ("Sunday,
  20 December", 1.5rem from 960px) as a button that opens the calendar.
- **Section** (600, 13px, tracking 0.02em): My Day sections and list
  headings; overdue in Overdue Red, scheduled in the accent.
- **Row name** (400, 14–14.5px): task, entry and list names.
- **Row meta** (400, 11.5–12.5px, Ink Muted): dates, list name, counts;
  a scheduled time keeps the accent at weight 500.
- **Label** (600, 11.5px, uppercase, tracking 0.06em): drawer section
  labels (Money, Areas) and row subheads.

## Layout

Breakpoints follow MudBlazor: phone below 600px, rail from 960px, drawer
from 1280px. Phone (390px): a top bar whose title is the page's `h1`, and
a floating bottom bar (68px, 12px from the sides, 14px above the safe
area) with My Day raised in the centre. 960–1279.98px: a 76px icon rail.
From 1280px: a 260px drawer. My Day from 1280px is three columns,
`minmax(0,1fr) 320px 280px` (tasks, schedule, tiles); below that the
schedule is a tab and the tiles follow the tasks. Rows are 14px from the
edge with 13px vertical padding; dividers start at 55px so they line up
with row text, not the tick. Area lists pack into columns on wide screens
and stack on a phone. 16px gutters at phone width.

## Elevation & Depth

Flat, outlined, tonal (confirmed 2026-12-20). Lists sit directly on the
ground; a tile or card is one tone above the ground with a 1px Line
border. `--pspad-card-shadow` is `none` in both themes.

**Shadow Vocabulary**
- The floating phone bottom bar and the raised My Day circle in it; a
  page's floating add button (not on My Day).

**The Flat Tile Rule.** Depth comes from tone and a 1px line, never from a
shadow; only the floating phone bar, its raised My Day circle and a page's
floating add button lift.

## Shapes

Rounded rectangles at 12px for tiles, cards and page icon tiles (9px for
30px card-header tiles); 14px for desktop week-day tiles; 16px for rail
links and the phone quick actions tile; 22px radius for drawer pills;
999px pills for buttons, quick actions from 600px, count badges and filter
chips; 34px for the floating bottom bar. Ticks are circles.

## Components

**Open rows.** A list section is rows on the page (`RowGroup`, no border,
radius, background or shadow), 13px vertical padding, a 1px Line divider
starting at the row text, none above the first row. Hover: `--pspad-hover`.

**Task row.** Circle tick on the left (accent `CheckCircle` when done),
name over meta; when the group is 560px or wider the meta moves to a 280px
right column on one line. Opens the task panel on click.

**Section heading.** 13px, 600, tracking .02em, plus a muted pill count;
18px between sections. Completed and Skipped fold into collapsed panels on
today and future days.

**Drawer (≥1280px).** Account badge; My Day, Inbox, Goals, Habits,
Statistics, List snapshots; **Money** (Budgets, Portfolio, with counts);
**Areas** (each area, Shared with me, New area last; collapsible);
Settings, App info, footer. Links are 44px pills (40px in Money and Areas),
radius 22px; the active one is filled with the accent and its contrast
text, weight 600.

**Rail (960–1279.98px).** 76px: avatar (opens the account drawer), 48px
rounded-square icon links (radius 16px) with tooltips — My Day, Inbox
(badge), Goals, Habits, Statistics | Budgets, Portfolio | Areas — and
Settings at the bottom; the active one is filled with the accent.

**Floating bottom bar (phone).** Appbar ground, 1px line, radius 34px,
five slots (Inbox, Areas, My Day, Budgets, Portfolio). The active side slot
is a 56px filled accent pill centred in its slot; My Day is a raised 46px
circle with a 4px ring in the ground colour, rising 16px above the bar,
accent-filled on My Day, with its label fully visible under the ring and
at least 8px between the ring and a neighbouring active pill.

**Buttons.** Sentence case everywhere (`Typography.Button.TextTransform =
"none"` in the theme; no per-class overrides), verb first. Primary filled
in the accent with contrast text, pill shape; outlined pill for the
secondary action (Expense beside Income); text buttons for inline actions.
At most one filled pill per screen.

**Quick actions (My Day).** Task ("Add task"), Expense, Income, Inbox. On a
phone one Raised tile of four columns, each a 44px Tint circle with the
accent icon over a 12.5px label; from 600px 48px Raised pills with a 32px
Tint circle and the label, wrapping to two rows in a narrow column. They
replace My Day's floating add button.

**View tabs** (`ViewTabs`). Every page with views uses underline tabs
(My Day below 1280px, a budget, Portfolio, Statistics): `role="tablist"`,
text only, inactive Ink Muted 500, active Ink 600 over a 3px accent
underline, an optional " · N" count, an optional trail on the right of the
row (filter chips). Buttons, or links when each view is a route. The
segmented `MudToggleGroup` is not used for views.

**Filter chip** (`FilterChip`). Ranges and filters (30 days / 90 days /
Year; 3M / 1Y / All; account chips): 28px pill, 12.5px, Line Strong
outline; selected is the Tint ground with Ink text; `aria-pressed`.

**Page header** (`PageHeading`). Back arrow only on child pages; a 40px
Tint icon tile (radius 12px) with the accent icon; title 20px/600 matching
the navigation label; 12.5px muted subline; on the right, in order: page
actions, the sync stamp and refresh, an optional `⋮` overflow.

**Panel tile** (`PanelTile`). Every non-list surface: flat Raised tile with
a Line border, a 30px Tint icon tile, an `h2` title (14px/600, Ink), an
optional trail (count, chips, legend, `⋮`) and a chevron when it links.

**Figures** (`Figure`, `FigureStrip`). Label 12px muted above, value in
Ink with tabular numerals (hero 32px/700, strip 24px/600, row 14px/500),
optional 12px meta. Colour only for state (success/error), never the
accent. A figure strip is one Raised tile split into cells by 1px Lines:
one row across from 960px, 2×2 below.

**Setting rows** (`SettingGroup`, `SettingRow`). Titled groups (section
heading) of open rows: label 14.5px over a 12.5px muted hint, the control
on the right, min-height 56px, a Line between rows; a danger row has its
label in Overdue Red.

**Empty state** (`EmptyState`). No box, no dashed border: centred,
max-width 480px, a 48px Tint icon tile, a 20px/600 title, one muted
sentence, the primary pill and at most one outlined pill, then optional
body rows. Inside a tile (`Inline`) it is one muted sentence and an
optional text link; a chart with too little data shows that sentence, not
empty axes.

**Charts** (`ChartTheme`). One helper builds MudChart options and palettes
from the theme: single series in the accent; a comparison series in Ink
Muted; diverging success above zero and error below; categorical (six,
then "Other" in Ink Muted) accent, Info Blue, success green, purple
(#6A4FB3 / #B39DDB), teal (#00796B / #4DB6AC), Warning Orange, skipping
any within 20° of the accent's hue; pink (Pink Darken3 / Lighten3) then
brown (Brown / Brown Lighten3) fill in, so there are always six distinct
colours. Every category and "Other" is 3:1 on Raised. Horizontal gridlines only in Line; axis labels 11px Ink Muted; no
legend under the plot — a `ChartLegend` of 8px swatches sits in the tile
head when there are two or more series. Custom SVG charts read
`--pspad-chart-1..6`, `--pspad-chart-series`, `--pspad-chart-comparison`,
`--pspad-chart-positive`, `--pspad-chart-negative`, `--pspad-chart-other`.

**Week strip.** One row of seven days. Phone: day circles, today ringed in
the accent, the picked day filled. From 960px: in the header row beside the date title, 44×52px tiles
(radius 12px, Raised, Line), the picked one filled with the accent, with
previous/next week buttons.

## Do's and Don'ts

### Do:
- **Do** reference the accent through `--mud-palette-primary`, never a hex,
  so every preset and custom colour works.
- **Do** take neutrals from the theme (`--mud-palette-*`, `--pspad-*`);
  hex values live only in `Theme/`.
- **Do** put lists on the page as open rows; keep tiles and cards as Raised
  surfaces with a 1px `--pspad-line` border at 12px radius.
- **Do** mark the active place with a filled accent pill and contrast text.
- **Do** keep both themes; check each screen in light and dark.
- **Do** keep the 4.5:1 contrast the accent derivation and the neutrals
  guarantee.
- **Do** prefer MudBlazor components over custom `pspad-*` markup.

### Don't:
- **Don't** use untinted Material greys for grounds or text.
- **Don't** box a list in a card.
- **Don't** add new shadows beyond the floating phone bar, its My Day circle
  and a page's floating add button.
- **Don't** use colour for decoration; hue means state, the active place or
  the main action.
- **Don't** let a task row's details squeeze the name; they wrap under it.
