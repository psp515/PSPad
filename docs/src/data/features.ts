export interface Feature {
  id: string
  title: string
  does: string
  how: string
}

export interface Planned {
  title: string
  body: string
}

export const features: Feature[] = [
  { id: 'offline', title: 'Works offline',
    does: 'Opens with your data and syncs when you are back.',
    how: 'Every screen says when it last updated. Pull down on a phone or press refresh on a computer. A device untouched for 7 days asks you to sign in again.' },
  { id: 'today', title: 'My Day',
    does: 'Everything due today or earlier, from every area, on one screen.',
    how: 'Timed tasks come first in order, then anything-time tasks, with overdue pinned on top, in your own time zone. The schedule fits the screen with empty hours folded, runs left to right on a wide screen, and a click on an empty half hour adds a task there. A week strip opens any other day, and still shows what will be overdue by then; the add button puts a new task on the day you are looking at, in the list you pick. Finished tasks can stay on the schedule, faded, if you turn that on in Settings. Quick buttons add a task, an expense, an income or an Inbox item without leaving the page; tiles show this month for the budget you pick in Settings and the goals due soonest.' },
  { id: 'inbox', title: 'Inbox',
    does: 'Capture anything in one tap and sort it out later.',
    how: 'An item becomes a full task by setting list, date, priority, goal, steps, or just remove it.' },
  { id: 'areas', title: 'Areas and lists',
    does: 'Work, home, side projects: each area holds its own lists in your order.',
    how: 'Lists pack into columns on a big screen and stack on a phone. Filter a list by when it is due, priority, star or goal, sort it, or switch to a month calendar to see where the work falls; each list remembers your choice on this device. Deleting an area tells you how much goes with it. On a big screen the Areas header opens an overview of open, overdue and finished tasks in every area.' },
  { id: 'tasks', title: 'Tasks and steps',
    does: 'A due date, a priority, a goal and ordered steps on every task, steps included from the moment you add it; rename a step in place.',
    how: 'A step can carry its own deadline, even while you add the task. The earliest unchecked deadline puts the task on that day in My Day, with the steps due listed under it, each with its own tick.' },
  { id: 'descriptions', title: 'Descriptions',
    does: 'Markdown notes, links and checklists on every task and item.',
    how: 'Rendered the same online and offline.' },
  { id: 'repeats', title: 'Repeats',
    does: 'Daily, weekly, monthly, yearly or every third Monday, with an optional end.',
    how: 'Only today’s occurrence shows and a missed day stays missed, so a repeat is never overdue. Skip today’s repeat without marking it done; looking back at a past day in My Day shows which repeats were done, missed or skipped, and a missed one can still be ticked.' },
  { id: 'reminders', title: 'Reminders',
    does: 'Push reminders for tasks, a set number of days before, at your hour.',
    how: 'Turn notifications on per device in Settings; every member of a shared list is told. Needs HTTPS, and on an iPhone the app on the Home Screen.' },
  { id: 'goals', title: 'Goals',
    does: 'One goal, with tasks from any area pointed at it.',
    how: 'Every task row shows the goal it belongs to. A due date and a status: in progress, achieved or not achieved. Goals are private to you, even on shared lists. Goals show one year at a time — a goal belongs to the year it is due, or the year it was made when it has none — with how many of the year\'s goals you achieved. Plan next year ahead, tick a goal achieved straight from the list with an undo, and close out last year\'s open goals in one go.' },
  { id: 'references', title: 'Reference lists',
    does: 'Lists of things you look up rather than do: spools, documents, links.',
    how: 'Each item has labelled fields shown as links, copyable paths or quantities. They never land on My Day.' },
  { id: 'budgets', title: 'Budgets',
    does: 'Expenses, incomes and monthly balances, in PLN and 28 other currencies.',
    how: 'Every amount keeps the rate to PLN it was entered at, so history never shifts. Categories grow as you type. The Overview shows where the month is expected to end, from fixed costs still due and your usual pace. Charts cover any range.' },
  { id: 'returns', title: 'Returns',
    does: 'Record a full or partial return against a purchase, as many times as it takes to reach its amount.',
    how: 'The return lowers expenses in the month it happens, in the purchase’s category, at the purchase’s rate, so returning the whole amount in one return cancels it exactly. The purchase keeps its record and shows what came back.' },
  { id: 'fixed-costs', title: 'Fixed costs',
    does: 'Monthly bills and incomes, tied to the task that reminds you of them.',
    how: 'Give a fixed cost a name, a category and a PLN amount, and link it to a task. Tick the task and the amount lands in the budget as an expense or income on that day, once. The Fixed view shows what is due and what is already recorded this month, and the budget Overview lists the next ones still due with a tick to pay them there. If one month differs, correct that entry in Entries.' },
  { id: 'investments', title: 'Portfolio',
    does: 'Brokerage accounts, positions and profit, per account and in PLN.',
    how: 'Import one XTB export or several at once; a preview per file lists every wrong row before anything is saved. A price chart marks your buys and sells. Currency accounts count the PLN you actually paid for the currency, and transfers between your own accounts are not counted twice. Copy an account into a budget’s balance on a day you choose. Record a stock split, or apply one Yahoo Finance reports, and every figure follows it in post-split shares. The Portfolio page leads with value, total profit, net deposits and how much your positions moved today, keeps every other figure under Show all figures, and shows how your holdings split in one allocation bar.' },
  { id: 'import', title: 'Spreadsheet import',
    does: 'Bring a budget’s history in from two CSV files.',
    how: 'Comma or semicolon, Polish characters included. A preview shows every row before anything is saved.' },
  { id: 'search', title: 'Search',
    does: 'Type a few letters to open a task, list, area, goal, budget, entry or investment account.',
    how: 'Results appear as you type, grouped by kind, and work offline. Names, steps, descriptions, categories and tickers are searched, with or without Polish letters. Arrow keys and Enter open a result; press / or Ctrl+K to start. Finished and archived things stay hidden until you ask for them.' },
  { id: 'sharing', title: 'Share a list or budget',
    does: 'Keep one list or one budget with your household.',
    how: 'An invite is a link or QR code with a 6-character code, valid 30 minutes. Whoever joins works with you, offline included.' },
  { id: 'snapshots', title: 'Public snapshots',
    does: 'A read-only link to a list that anyone can open, no account needed.',
    how: 'Visitors tick things off and you see it on your copy. The link expires when you say: a day, a week, a month or a date.' },
  { id: 'habits', title: 'Habits and points',
    does: 'Habits and points for good and bad behaviour, a daily score, points to spend and points owed.',
    how: 'Tick a habit from My Day or the Habits page, or give a task points that it earns when you finish it. Each day closes into points to spend or points owed, which you pay back. The Habits page shows both, a daily score chart and the last week of entries, and entries from habits and hand entries can be deleted.' },
  { id: 'statistics', title: 'Statistics',
    does: 'Charts and a heatmap of the days you finished things.',
    how: 'Built from what actually happened, so a deleted task still counts the day it was done.' },
  { id: 'live', title: 'Live updates',
    does: 'Your other devices and list members see changes within a moment.',
    how: 'An open app receives a nudge and pulls the change; no refresh, no polling.' },
  { id: 'languages', title: 'English and Polish',
    does: 'One choice in Settings, followed on every device.',
    how: 'Dates, numbers and money follow the language, offline included.' },
  { id: 'phone', title: 'Made for a phone',
    does: 'A bottom bar puts Inbox, Areas, My Day, Budgets and Portfolio one tap away. Goals sit in the drawer.',
    how: 'Install it from the browser for the offline app. Areas switch with a row of chips.' },
  { id: 'yours', title: 'Yours',
    does: 'Your server, your Keycloak, your data, as many users as you invite.',
    how: 'Everyone gets private areas, lists, goals and an Inbox. Time zone, theme, accent colour and account deletion sit in Settings. Amber is the default accent; pick another preset or any colour and the whole palette follows it.' }
]

export const planned: Planned[] = [
  { title: 'Annual plans', body: 'Yearly plans beyond goals.' },
  { title: 'GitHub issues', body: 'GitHub issues as tasks.' },
  { title: 'Cloud storage', body: 'OneDrive and Google Drive.' },
  { title: '3D printing', body: 'Materials, parts, Thingiverse links.' },
  { title: 'Checklists', body: 'Reusable checklists.' }
]

export function feature(id: string): Feature {
  const found = features.find((item) => item.id === id)
  if (!found) throw new Error(`No feature with id "${id}" in docs/src/data/features.ts`)
  return found
}
