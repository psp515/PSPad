import { Locator, Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import { env } from '../env';
import { anotherDevice } from '../helpers/api';
import { createArea } from '../helpers/areas';
import { addDays, isoDate, utcToday } from '../helpers/dates';
import { createList, listIdFromUrl, openList } from '../helpers/lists';
import { goTo } from '../helpers/nav';
import { chooseTheme, themeChoice } from '../helpers/settings';
import { desktopViewport, phoneViewport } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';
import { expectStat, statFigure, statRange, statView } from '../helpers/statistics';
import { createTasksOn } from '../helpers/tasks';

test.use({ serviceWorkers: 'block' });

const wide = { width: 1440, height: 900 };

async function rgb(page: Page, color: string) {
  return page.evaluate((value) => {
    const probe = document.createElement('span');
    probe.style.color = value.trim();
    document.body.appendChild(probe);
    const resolved = getComputedStyle(probe).color;
    probe.remove();
    return resolved;
  }, color);
}

async function paletteColor(page: Page, name: string) {
  const value = await page.evaluate((variable) => getComputedStyle(document.documentElement).getPropertyValue(variable), name);
  return rgb(page, value);
}

async function chartPaint(page: Page, tile: Locator) {
  const paints = await tile.evaluate((element) => {
    return [...element.querySelectorAll('svg [fill], svg [stroke]')]
      .flatMap((shape) => [shape.getAttribute('fill'), shape.getAttribute('stroke')])
      .filter((paint): paint is string => !!paint && paint !== 'none' && paint !== 'transparent' && !paint.startsWith('url('));
  });
  return Promise.all([...new Set(paints)].map((paint) => rgb(page, paint)));
}

function days(count: number, valueOf: (index: number) => number) {
  const today = utcToday();
  return Array.from({ length: count }, (_, index) => ({ day: isoDate(addDays(today, index - count + 1)), count: valueOf(index) }));
}

function overview(range: number, busy: boolean) {
  const today = utcToday();
  const value = (index: number) => (busy ? [2, 0, 3, 1, 0, 4][index % 6] : 0);
  return {
    tiles: busy ? { doneToday: 4, openedToday: 3, doneThisWeek: 27, netChange: -3 } : { doneToday: 0, openedToday: 0, doneThisWeek: 0, netChange: 0 },
    completions: days(range, value).map(({ day, count }, index) => ({
      day,
      planned: index === range - 2 ? (busy ? 3 : 0) : index === range - 1 ? (busy ? 4 : 0) : count,
      unplanned: busy && index % 3 === 0 && index < range - 2 ? 1 : 0,
    })),
    opened: days(range, value),
    outstanding: days(range, (index) => (busy ? 44 - Math.floor(index / 10) : 0)).map((point, index) =>
      index === range - 1 && busy ? { ...point, count: 41 } : point),
    byGoal: busy
      ? [{ goalId: null, name: 'No goal', count: 9 }, { goalId: crypto.randomUUID(), name: 'Run 10k', count: 3 }, { goalId: crypto.randomUUID(), name: 'Release 2.4', count: 18 }]
      : [{ goalId: null, name: 'No goal', count: 0 }],
    heatmap: days(range, value),
    inboxCaptures: Array.from({ length: 5 }, (_, week) => ({ weekStart: isoDate(addDays(today, 7 * (week - 4))), count: busy ? [6, 9, 0, 4, 9][week] : 0 })),
  };
}

async function answerOverview(page: Page) {
  await page.route('**/api/statistics/overview**', (route) => {
    const range = Number(new URL(route.request().url()).searchParams.get('days') ?? '30');
    return route.fulfill({
      status: 200,
      headers: { 'access-control-allow-origin': env.appUrl },
      json: overview(range, range === 30),
    });
  });
}

function tile(page: Page, title: string) {
  return page.getByRole('region', { name: title, exact: true });
}

test('Settings is one column of titled groups with Sync now as its only button', async ({ page, account }) => {
  await page.setViewportSize(wide);
  await signIn(page, account);
  await goTo(page, 'Settings');
  const main = page.getByRole('main');

  await test.step('the groups come in order, each titled by a second-level heading', async () => {
    await expect(main.getByRole('heading', { level: 2 })).toHaveText(
      ['Account', 'Appearance', 'Language and region', 'My Day', 'Money', 'Notifications', 'Sync']);
    const account = page.getByRole('group', { name: 'Account', exact: true });
    await expect(account.getByRole('link', { name: 'Change password' })).toHaveAttribute('target', '_blank');
    await expect(account.getByRole('button', { name: 'Sign out', exact: true })).toBeEnabled();
    expect((await account.boundingBox())!.width).toBeLessThanOrEqual(720);
  });

  await test.step('the theme is a three-way inline choice', async () => {
    await expect(themeChoice(page).getByRole('button')).toHaveText(['Light', 'Dark', 'System']);
    await chooseTheme(page, 'Light');
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'light');
    await expect(themeChoice(page).getByRole('button', { name: 'Dark', exact: true })).toHaveAttribute('aria-pressed', 'false');
    await chooseTheme(page, 'Dark');
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
  });

  await test.step('accent swatches are one row of 32px circles and the chosen one is pressed', async () => {
    const accents = page.getByRole('group', { name: 'Accent colour', exact: true });
    const amber = accents.getByRole('button', { name: 'Amber accent' });
    const teal = accents.getByRole('button', { name: 'Teal accent' });
    await expect(amber).toHaveAttribute('aria-pressed', 'true');
    const [amberBox, tealBox] = [(await amber.boundingBox())!, (await teal.boundingBox())!];
    expect(Math.round(amberBox.width)).toBe(32);
    expect(Math.abs(amberBox.y - tealBox.y)).toBeLessThanOrEqual(1);
  });

  await test.step('existing controls keep their names', async () => {
    await expect(page.getByRole('combobox', { name: 'Language' })).toBeVisible();
    await expect(page.getByRole('combobox', { name: 'Default currency' })).toHaveText('PLN');
    await expect(page.getByLabel('Time zone')).toHaveValue('Etc/UTC');
    await expect(page.getByRole('switch', { name: 'Keep finished tasks on the schedule' })).not.toBeChecked();
  });

  await test.step('Sync now is the only outlined button; the rest are quiet text buttons', async () => {
    const syncNow = page.getByRole('group', { name: 'Sync', exact: true }).getByRole('button', { name: 'Sync now', exact: true });
    const border = (button: Locator) => button.evaluate((element) => getComputedStyle(element).borderTopWidth);
    await expect(syncNow).toBeVisible();
    expect(await border(syncNow)).not.toBe('0px');
    expect(await border(main.getByRole('button', { name: 'Sign out', exact: true }))).toBe('0px');
    expect(await border(main.getByRole('button', { name: 'Delete account', exact: true }))).toBe('0px');
  });

  await test.step('Delete account is the last row, in the error colour', async () => {
    const remove = main.getByRole('button', { name: 'Delete account', exact: true });
    const sync = page.getByRole('group', { name: 'Sync', exact: true }).getByRole('button', { name: 'Sync now', exact: true });
    expect((await remove.boundingBox())!.y).toBeGreaterThan((await sync.boundingBox())!.y);
    expect(await remove.evaluate((element) => getComputedStyle(element).color)).toBe(await paletteColor(page, '--mud-palette-error'));
    await expect(page.getByText('Danger zone')).toHaveCount(0);
  });

  await test.step('on a phone the groups stack without sideways scrolling', async () => {
    await page.setViewportSize(phoneViewport);
    await expect(page.getByRole('group', { name: 'Appearance', exact: true })).toBeVisible();
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  });
});

test('Statistics shows a figure strip and themed charts, with the log on its own tab', async ({ page, account }) => {
  const task = `Water the ferns ${account.suffix}`;
  await page.setViewportSize(wide);
  await signIn(page, account);
  await createArea(page, `Garden ${account.suffix}`);
  await createList(page, `Plants ${account.suffix}`);
  await openList(page, `Plants ${account.suffix}`);
  const device = await anotherDevice(page);
  await createTasksOn(device, listIdFromUrl(page), [{ name: task, completed: true }]);
  await answerOverview(page);
  await goTo(page, 'Statistics');

  await test.step('the header names the range and the range is a set of filter chips', async () => {
    await expect(page.getByRole('heading', { name: 'Statistics', level: 1 })).toBeVisible();
    await expect(page.getByText('Last 30 days', { exact: true }).filter({ visible: true })).toBeVisible();
    await expect(statRange(page, 30)).toHaveAttribute('aria-pressed', 'true');
    await expect(statRange(page, 365)).toHaveAttribute('aria-pressed', 'false');
    await expect(page.getByText(/updated/i).filter({ visible: true })).toHaveCount(1);
    await expect(statView(page, 'Overview')).toHaveAttribute('aria-selected', 'true');
  });

  await test.step('four figures sit in one strip, none of them in the accent', async () => {
    const strip = page.getByRole('group', { name: 'Summary', exact: true });
    await expect(strip.getByRole('group')).toHaveCount(4);
    await expectStat(page, 'Done today', '4');
    await expect(statFigure(page, 'Done today')).toContainText('+1 vs yesterday');
    await expectStat(page, 'Added today', '3');
    await expectStat(page, 'Done in 7 days', '27');
    await expect(statFigure(page, 'Done in 7 days')).toContainText('3.9 a day');
    await expectStat(page, 'Open tasks', '41');
    await expect(statFigure(page, 'Open tasks')).toContainText('−3 since');
    const primary = await paletteColor(page, '--mud-palette-primary');
    const valueColor = await statFigure(page, 'Done today').evaluate((figure) => getComputedStyle(figure.children[1]).color);
    expect(valueColor).not.toBe(primary);
  });

  await test.step('charts draw in the accent and muted ink, never the default blue', async () => {
    const accent = await paletteColor(page, '--pspad-chart-series');
    const muted = await paletteColor(page, '--pspad-chart-comparison');
    const done = tile(page, 'Done per day');
    await expect(done.getByText('Planned', { exact: true })).toBeVisible();
    await expect(done.getByText('Unplanned', { exact: true })).toBeVisible();
    await expect.poll(() => chartPaint(page, done)).toContain(accent);
    expect(await chartPaint(page, done)).not.toContain('rgb(41, 121, 255)');
    await expect.poll(() => chartPaint(page, tile(page, 'Open tasks'))).toContain(accent);
    await expect.poll(() => chartPaint(page, tile(page, 'Inbox captures per week'))).toContain(muted);
    await expect(page.getByRole('table', { name: 'Captured into the Inbox each week' })).toHaveCount(1);
  });

  await test.step('every chart draws across its tile, the side-column captures chart too', async () => {
    for (const name of ['Done per day', 'Open tasks', 'Inbox captures per week']) {
      const drawn = () => tile(page, name).evaluate((panel) => {
        const plot = [...panel.querySelectorAll('svg')]
          .sort((a, b) => b.getBoundingClientRect().width - a.getBoundingClientRect().width)[0];
        const boxes = [...plot.querySelectorAll('path')].map((path) => path.getBoundingClientRect());
        const width = Math.max(...boxes.map((box) => box.right)) - Math.min(...boxes.map((box) => box.left));
        return {
          share: width / panel.getBoundingClientRect().width,
          scale: plot.viewBox.baseVal.width / plot.getBoundingClientRect().width,
        };
      });
      await expect.poll(async () => (await drawn()).share).toBeGreaterThanOrEqual(0.6);
      expect(Math.abs((await drawn()).scale - 1)).toBeLessThan(0.05);
    }
  });

  await test.step('where the work went is ranked, and sits in the 320px side column', async () => {
    const goals = tile(page, 'Where the work went');
    await expect(goals.getByRole('listitem')).toHaveText([/^Release 2\.4\s*18/, /^No goal\s*9/, /^Run 10k\s*3/]);
    await expect(goals.getByRole('progressbar', { name: 'Release 2.4' })).toHaveAttribute('aria-valuenow', '18');
    const side = (await goals.boundingBox())!;
    const chart = (await tile(page, 'Done per day').boundingBox())!;
    expect(Math.round(side.width)).toBe(320);
    expect(side.x).toBeGreaterThan(chart.x + chart.width);
    expect(Math.abs(side.y - chart.y)).toBeLessThanOrEqual(1);
    const heatmap = (await tile(page, 'Consistency').boundingBox())!;
    expect(heatmap.width).toBeGreaterThan(chart.width + side.width);
  });

  await test.step('an empty range says so in a sentence instead of drawing axes', async () => {
    await statRange(page, 90).click();
    await expect(statRange(page, 90)).toHaveAttribute('aria-pressed', 'true');
    await expect(page.getByText('Last 90 days', { exact: true }).filter({ visible: true })).toBeVisible();
    await expect(tile(page, 'Done per day')).toContainText('Nothing done in this range yet.');
    await expect(tile(page, 'Open tasks')).toContainText('No open tasks in this range.');
    await expect(tile(page, 'Inbox captures per week')).toContainText('Nothing captured into the Inbox in this range.');
    expect(await chartPaint(page, tile(page, 'Done per day'))).toEqual([]);
    const goals = tile(page, 'Where the work went');
    await expect(goals).toContainText('Link tasks to goals to see where the work goes.');
    await expect(goals.getByRole('link', { name: 'Goals' })).toHaveAttribute('href', /\/goals$/);
  });

  await test.step('Activity holds the event log as rows by day, and a row opens its task from the keyboard', async () => {
    await statView(page, 'Activity').click();
    await expect(statView(page, 'Activity')).toHaveAttribute('aria-selected', 'true');
    await expect(tile(page, 'Done per day')).toHaveCount(0);
    const completed = page.getByRole('button', { name: `Completed — ${task}` });
    await expect(completed).toBeVisible();
    await completed.focus();
    await page.keyboard.press('Enter');
    await expect(page).toHaveURL(/\/statistics\?task=/);
  });

  await test.step('on a phone the figures fold into two by two and the range chips sit under the title', async () => {
    await page.goto('/statistics');
    await page.setViewportSize(phoneViewport);
    await expect(statRange(page, 30)).toBeVisible();
    const first = (await statFigure(page, 'Done today').boundingBox())!;
    const second = (await statFigure(page, 'Added today').boundingBox())!;
    const third = (await statFigure(page, 'Done in 7 days').boundingBox())!;
    expect(Math.abs(first.y - second.y)).toBeLessThanOrEqual(1);
    expect(third.y).toBeGreaterThan(first.y + first.height - 1);
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
    await page.setViewportSize(desktopViewport);
  });
});
