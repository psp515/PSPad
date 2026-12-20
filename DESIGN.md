---
name: PSPad
description: Self-hosted GTD notepad; one home panel for tasks, money and investments
colors:
  garden-green: "#2E7D32"
  garden-green-deep: "#1B5E20"
  garden-green-night: "#81C784"
  garden-green-night-soft: "#C8E6C9"
  ground-light: "#F5F5F5"
  surface-light: "#FFFFFF"
  ink: "#212121"
  ink-muted: "#616161"
  ground-dark: "#121212"
  surface-dark: "#1E1E1E"
  raised-dark: "#1B1B1B"
  appbar-dark: "#272727"
  ink-night: "#EEEEEE"
  ink-night-muted: "#BDBDBD"
  overdue-red: "#D32F2F"
  overdue-red-night: "#E57373"
  warning-amber: "#E65100"
  warning-amber-night: "#FFB74D"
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
    fontSize: "14px"
    fontWeight: 600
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
    fontSize: "11px"
    fontWeight: 600
    letterSpacing: "0.06em"
rounded:
  sm: "8px"
  md: "12px"
  pill: "999px"
spacing:
  row-x: "14px"
  row-indent: "55px"
  gutter: "16px"
components:
  row-group:
    backgroundColor: "{colors.surface-light}"
    rounded: "{rounded.md}"
  row-group-dark:
    backgroundColor: "{colors.raised-dark}"
    rounded: "{rounded.md}"
  button-primary:
    backgroundColor: "{colors.garden-green}"
    textColor: "{colors.surface-light}"
    rounded: "{rounded.pill}"
  button-primary-dark:
    backgroundColor: "{colors.garden-green-night}"
    textColor: "{colors.ink}"
    rounded: "{rounded.pill}"
  bottom-nav:
    height: "72px"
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
smart-home app: tiles you operate in place, flat surfaces with a thin
outline, one accent that means "on".

The palette stays PSPad's own: neutral greys with a single user-chosen
accent (Garden Green by default) in light and dark themes. The look is
calm and practical, built for checking several times a day on a phone
and planning on a computer. Information sits in rounded groups; colour is
spent on state (overdue, scheduled time, selected, done), never on
decoration.

Rejected: warm brown or yellow grounds copied from the smart-home app
(PSPad keeps its colours); decorative gradients; heavy shadows.

**Key Characteristics:**
- One home panel as the centre; other screens are one step away.
- Flat tonal surfaces with a 1px line, no ambient shadow.
- One accent, chosen by the user, used for state and the main action.
- Rounded groups (12px) holding rows; pills (999px) for actions and tabs.
- Same rules on phone and desktop; layout adapts.

## Colors

Neutral Material greys carry everything; one accent carries meaning.

### Primary
- **Garden Green** (#2E7D32, light theme): the default accent. Primary
  buttons, the picked day, active navigation, scheduled times, links.
- **Garden Green Deep** (#1B5E20, light theme secondary): week edges and
  the selected ring.
- **Garden Green Night** (#81C784, dark theme): the accent on dark
  grounds, with dark ink (#212121) on top.
- **Garden Green Night Soft** (#C8E6C9, dark theme secondary).

The accent is a user setting: seven presets (Green, Teal, Blue, Indigo,
Purple, Pink, Orange) or a custom colour, deepened or lightened until it
reaches 4.5:1 against the ground (`Theme/PSPadTheme.cs`). Every rule here
refers to "the accent", never to green by value.

### Neutral
- **Ground** (#F5F5F5 light, #121212 dark): page background.
- **Surface** (#FFFFFF light, #1E1E1E dark): drawers and panels.
- **Raised** (#FFFFFF light, #1B1B1B dark): row groups and cards.
- **Ink** (#212121 light, #EEEEEE dark) and **Ink Muted** (#616161 light,
  #BDBDBD dark): text and secondary text.
- **Line** (black 8% light, white 7% dark) and **Line Strong** (16% / 14%).
- **Tint**: the accent at 12% over transparent, for icon tiles and
  selected rows.

### Status
- **Overdue Red** (#D32F2F light, #E57373 dark): overdue headings and dates,
  errors, the now-line.
- **Warning Amber** (#E65100 light, #FFB74D dark), **Info Blue** (#1976D2
  light, #64B5F6 dark), success uses the green shades.

**The One Accent Rule.** Only the accent and the status colours carry hue.
If an element is coloured and it is not state or the main action, it is
wrong.

## Typography

**Font:** Roboto (300, 400, 500, 700, self-hosted in `wwwroot/fonts`),
fallback Helvetica, Arial, sans-serif. Plain and legible at small sizes.

### Hierarchy
- **Page title** (600, 20px, line-height 1.15): one per screen, beside
  the page icon tile.
- **Section** (600, 14px): My Day sections and card headings; overdue in
  Overdue Red, scheduled in the accent.
- **Row name** (400, 14–14.5px): task, entry and list names.
- **Row meta** (400, 11.5–12.5px, Ink Muted): dates, list name, counts;
  a scheduled time keeps the accent at weight 500.
- **Label** (600, 11px, tracking 0.06em): row subheads.

## Layout

Breakpoints follow MudBlazor: phone below 600px, the drawer layout from
960px, wider schedule from 1280px. Phone (390px) uses a top bar and a 72px bottom navigation with a raised
centre button for My Day plus a floating add button. Desktop keeps a 260px
left drawer with navigation, budgets and areas, and lays sections and the
day schedule side by side. Rows are 14px from the group edge; dividers
start at 55px so they line up with row text, not the tick. Area lists pack
into columns on wide screens and stack on a phone. 16px gutters at phone
width.

## Elevation & Depth

Flat, outlined, tonal (confirmed 2026-12-20). A group or card is one tone
above the ground with a 1px Line border. `--pspad-card-shadow` is `none` in both themes.

**Shadow Vocabulary**
- MudBlazor elevation on the floating add button only.

**The Flat Tile Rule.** Depth comes from tone and a 1px line, never from a
shadow; the floating add button is the only lifted element.

## Shapes

Rounded rectangles at 12px for groups, cards and page icon tiles (9px for
30px card-header tiles); 8px for a row on its own and small controls; 999px
pills for buttons, segmented tabs, count badges and filter chips. Ticks are
circles.

## Components

**Row group.** Rows inside one rounded Raised container, Line border,
dividers indented to the text. Hover: `--pspad-hover` (4% ink).

**Task row.** Circle tick on the left (accent `CheckCircle` when done),
name over meta; at 560px or wider the meta moves to a 280px right column
on one line. Opens the task panel on click.

**Section heading.** Title plus a muted pill count; Completed and Skipped
fold into collapsed panels on today and future days.

**Buttons.** Primary filled in the accent with contrast text, pill shape;
outlined pill for the secondary action (Expense beside Income); text
buttons for inline actions.

**Segmented tabs.** Pill track with the active segment filled in the accent
(My Day Tasks / Schedule; budget Overview / Entries / Balance / Fixed /
Stats).

**Page header.** 12px icon tile (Tint ground, accent icon), title, muted
subtitle, "Updated …" with a refresh button on the right.

**Bottom navigation (phone).** Five slots, 72px; the centre slot is a
raised accent circle; the active slot gets an accent icon, bold label and
tonal pill.

**Quick actions.** Outlined accent pills of equal width on one row, two by two on a
phone (Task, Expense, Income, Inbox).

**Panel tile.** Flat Raised tile with a Line border, a 30px Tint icon tile,
and a title link with a chevron.

**Week strip.** Seven day circles; today ringed in the accent, the picked
day filled with contrast text.

## Do's and Don'ts

### Do:
- **Do** reference the accent through `--mud-palette-primary`, never a hex,
  so every preset and custom colour works.
- **Do** build containers as Raised surfaces with a 1px `--pspad-line`
  border at 12px radius.
- **Do** keep both themes; check each screen in light and dark.
- **Do** keep the 4.5:1 contrast the accent derivation guarantees.
- **Do** prefer MudBlazor components over custom `pspad-*` markup.

### Don't:
- **Don't** import the smart-home app's warm brown grounds or yellow accent.
- **Don't** add new shadows; the floating add button is the only lifted
  element.
- **Don't** use colour for decoration; hue means state or the main action.
- **Don't** let a task row's details squeeze the name; they wrap under it.
