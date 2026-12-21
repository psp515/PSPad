import { randomUUID } from 'node:crypto';
import { Locator, Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice } from '../helpers/api';
import {
  budgetViews, chooseBudgetAction, createBudgetOn, figure, lastDayOf, monthOf, recordOn, region, showView, viewToggle,
} from '../helpers/budgets';
import { isoDate, monthTitle, utcToday } from '../helpers/dates';
import { goTo } from '../helpers/nav';
import { closePanel, panel } from '../helpers/panels';
import { bottomNav, phoneViewport, topBar } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';

const desktop = { width: 1440, height: 900 };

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

function valueColour(group: Locator) {
  return group.evaluate((element) => getComputedStyle(element.children[1]).color);
}

function background(button: Locator) {
  return button.evaluate((element) => getComputedStyle(element).backgroundColor);
}

test('a budget reads as one hero, open category rows and side tiles, with Expense as its one primary action', async ({ page, account }) => {
  const budget = `Household ${account.suffix}`;
  const today = utcToday();
  const previous = monthOf(today, -1);
  const primary = async () => rgb(page, 'var(--mud-palette-primary)');

  await page.setViewportSize(desktop);
  await signIn(page, account);
  const device = await anotherDevice(page);
  const budgetId = await createBudgetOn(device, budget);
  await recordOn(device, budgetId, [
    { kind: 'income', name: 'Salary', category: 'Salary', amount: 5000, date: today },
    { kind: 'expense', name: 'Rent', category: 'Home', amount: 2000, date: today },
    { kind: 'expense', name: 'Market', category: 'Food', amount: 300, date: today },
    { kind: 'expense', name: 'Fuel', category: 'Car', amount: 100, date: today },
  ]);

  await test.step('Budgets has a filled New budget pill in the header and no floating button', async () => {
    await goTo(page, 'Budgets');
    const add = page.getByRole('button', { name: 'New budget', exact: true });
    await expect(add).toHaveCount(1);
    expect(await background(add)).toBe(await primary());
    const heading = await page.getByRole('heading', { name: 'Budgets', exact: true }).boundingBox();
    const pill = await add.boundingBox();
    expect(Math.abs(pill!.y + pill!.height / 2 - (heading!.y + heading!.height / 2))).toBeLessThanOrEqual(24);
    await page.getByRole('link', { name: budget, exact: true }).first().click();
  });

  await test.step('the header holds the day, a filled Expense, an outlined Income and a More actions menu', async () => {
    await expect(page.getByRole('heading', { name: budget, exact: true })).toBeVisible();
    await expect(page.getByText(new RegExp(`^${monthTitle(today)} · day ${today.getUTCDate()} of \\d+$`)).filter({ visible: true })).toBeVisible();
    const expense = page.getByRole('button', { name: 'Expense', exact: true });
    const income = page.getByRole('button', { name: 'Income', exact: true });
    await expect(expense).toHaveCount(1);
    await expect(income).toHaveCount(1);
    expect(await background(expense)).toBe(await primary());
    expect(await background(income)).not.toBe(await primary());
    expect(await expense.innerText()).toBe('Expense');

    await page.getByRole('button', { name: 'More actions', exact: true }).click();
    await expect(page.getByRole('menuitem')).toHaveText(['Settings', 'Members', 'Import entries', 'Import balances']);
    await page.keyboard.press('Escape');
    await expect(page.getByRole('menuitem')).toHaveCount(0);
  });

  await test.step('the views are text links, Overview current', async () => {
    await expect(budgetViews(page).getByRole('link')).toHaveText(['Overview', 'Entries', 'Balance', 'Fixed', 'Stats']);
    await expect(viewToggle(page, 'Overview')).toHaveAttribute('aria-current', 'page');
  });

  const net = figure(page, 'Net so far');

  await test.step('the hero starts at its left edge with Income and Expenses beside the net, none of them in the accent', async () => {
    await expect(net).toContainText('+2,600.00 PLN');
    const offset = await net.evaluate((element) =>
      element.getBoundingClientRect().left - element.closest('section')!.getBoundingClientRect().left);
    expect(offset).toBeLessThanOrEqual(40);
    const netBox = (await net.boundingBox())!;
    const incomeBox = (await figure(page, 'Income').boundingBox())!;
    expect(incomeBox.x).toBeGreaterThan(netBox.x + netBox.width - 1);
    expect(incomeBox.y).toBeLessThan(netBox.y + netBox.height);
    expect(await valueColour(net)).toBe(await rgb(page, 'var(--mud-palette-success)'));
    expect(await valueColour(figure(page, 'Income'))).not.toBe(await primary());
    expect(await valueColour(figure(page, 'Expenses'))).not.toBe(await primary());
    await expect(page.getByText('Averages appear after a full month of entries.')).toBeVisible();
  });

  await test.step('Where money went lists open rows with distinct swatches and names in the text colour', async () => {
    const went = region(page, 'Where money went');
    const rows = went.getByRole('button');
    await expect(rows).toHaveText([/^\s*Home/, /^\s*Food/, /^\s*Car/]);
    const swatches = await rows.evaluateAll((buttons) =>
      buttons.map((button) => getComputedStyle(button.querySelector('span[aria-hidden="true"]')!).backgroundColor));
    expect(new Set(swatches).size).toBe(3);
    const nameColour = await rows.first().evaluate((button) => getComputedStyle(button).color);
    expect(nameColour).toBe(await rgb(page, 'var(--mud-palette-text-primary)'));
    expect(nameColour).not.toBe(await primary());
    await went.getByRole('button', { name: /^Food/ }).click();
    await expect(page).toHaveURL(new RegExp(`/budgets/${budgetId}/entries$`));
    await expect(page.getByText('Food', { exact: true }).getByRole('button', { name: 'Close' })).toBeVisible();
    await page.getByText('Food', { exact: true }).getByRole('button', { name: 'Close' }).click();
    await showView(page, 'Overview');
  });

  await test.step('Worth a look waits until there is something to say, and Net worth sits beside the hero', async () => {
    await expect(region(page, 'Worth a look')).toHaveCount(0);
    const worth = region(page, 'Net worth');
    await expect(worth.getByRole('heading', { name: 'Net worth', exact: true, level: 2 })).toBeVisible();
    await expect(worth.getByRole('link', { name: 'Net worth', exact: true })).toHaveAttribute('href', `/budgets/${budgetId}/balance`);
    const side = (await worth.boundingBox())!;
    const hero = (await net.boundingBox())!;
    expect(side.x).toBeGreaterThan(hero.x + hero.width);
    expect(side.width).toBeLessThanOrEqual(322);

    await recordOn(device, budgetId, [
      { kind: 'expense', name: 'Bread', category: 'Food', amount: 100, date: previous },
      { kind: 'expense', name: 'Rent', category: 'Home', amount: 2000, date: previous },
    ]);
    await expect(region(page, 'Worth a look')).toContainText('Food already past a usual month');
    await expect(page.getByText(/^Spent \d+% of a usual month · \d+% of the month passed$/)).toBeVisible();
    await expect(region(page, 'Where money went').getByRole('button', { name: /^Food/ })).toContainText('vs usual');
  });

  await test.step('Expected at month end adds a fixed cost still due and the usual pace for the days left to the net so far', async () => {
    const expected = figure(page, 'Expected at month end');
    const daysLeft = lastDayOf(today).getUTCDate() - today.getUTCDate();
    const usualPace = Math.round((210_000 * daysLeft) / lastDayOf(today).getUTCDate());
    const pln = (cents: number) => `+${(cents / 100).toLocaleString('en-US', { minimumFractionDigits: 2 })} PLN`;
    await expect(expected).toContainText(pln(260_000 - usualPace));
    await expect(expected).toContainText('usual pace · avg of last 1 month');

    const areaId = randomUUID();
    const listId = randomUUID();
    const taskId = randomUUID();
    await device.send('CreateArea', { areaId, name: `Bills ${account.suffix}`, position: 0 });
    await device.send('CreateTaskList', { listId, areaId, name: `Bills ${account.suffix}`, kind: 0 });
    await device.send('CreateTask', { taskId, listId, name: 'Pay internet' });
    await device.send('SetTaskDueDate', { taskId, dueOn: isoDate(lastDayOf(today)) });
    await device.send('CreateFixedCost', {
      budgetId, taskId, kind: 0, name: 'Internet', category: 'Home', amount: 250,
    });
    await expect(expected).toContainText(pln(260_000 - 25_000 - usualPace));
    await expect(expected).toContainText('fixed costs due + usual pace · avg of last 1 month');
    expect(await valueColour(expected)).toBe(await rgb(page, 'var(--mud-palette-success)'));
  });

  await test.step('at 1440px the net, Income, Expenses and Expected at month end share one row of the hero', async () => {
    await expect(figure(page, 'Expected at month end')).toBeVisible();
    const tops = await Promise.all(['Income', 'Expenses', 'Expected at month end']
      .map(async (label) => (await figure(page, label).boundingBox())!));
    const netBox = (await net.boundingBox())!;
    for (const box of tops) {
      expect(box.y).toBeLessThan(netBox.y + netBox.height);
      expect(box.x).toBeGreaterThan(netBox.x + netBox.width - 1);
    }
  });

  await test.step('Stats shows its averages as one figure strip, range chips and accent-led charts', async () => {
    await showView(page, 'Stats');
    const strip = page.getByRole('group', { name: 'Monthly averages', exact: true });
    for (const label of ['Avg income / month', 'Avg expenses / month', 'Avg saved / month', 'Savings rate']) {
      await expect(figure(strip, label)).toBeVisible();
      expect(await valueColour(figure(strip, label))).not.toBe(await primary());
    }
    const sixMonths = page.getByRole('button', { name: 'Last 6 months', exact: true });
    await expect(sixMonths).toHaveAttribute('aria-pressed', 'true');
    const byMonth = region(page, 'Income vs expenses by month');
    await expect(byMonth.getByRole('heading', { name: 'Income vs expenses by month', level: 2 })).toBeVisible();
    await expect(byMonth).toContainText('Income');
    const firstBar = await byMonth.evaluate((tile) => {
      const mark = [...tile.querySelectorAll('svg [fill]')]
        .filter((element) => element.getAttribute('fill') !== 'none')
        .map((element) => getComputedStyle(element).fill)
        .find((fill) => fill !== 'none' && !fill.startsWith('rgba(0, 0, 0, 0)'));
      return mark ?? '';
    });
    expect(firstBar).toBe(await primary());
    const forecastTitle = page.getByRole('heading', { name: /forecast$/, level: 2 });
    await expect(forecastTitle).toBeVisible();
    expect(await forecastTitle.evaluate((heading) => heading.scrollWidth <= heading.clientWidth)).toBe(true);
    await showView(page, 'Overview');
  });

  await test.step('on a phone the views are text tabs, Expense and Income sit under the hero, and nothing floats', async () => {
    await page.setViewportSize(phoneViewport);
    await expect(viewToggle(page, 'Overview')).toBeVisible();
    await expect(viewToggle(page, 'Overview')).toHaveText('Overview');
    const quick = page.getByRole('group', { name: 'Quick actions', exact: true });
    await expect(quick.getByRole('button')).toHaveText(['Expense', 'Income']);
    await expect(page.getByRole('button', { name: 'More actions', exact: true })).toBeVisible();
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
    await page.evaluate(() => window.scrollTo(0, 0));
    const hero = (await net.boundingBox())!;
    const pills = (await quick.boundingBox())!;
    expect(pills.y).toBeGreaterThan(hero.y + hero.height);
    expect(await background(quick.getByRole('button', { name: 'Expense', exact: true }))).toBe(await primary());
    await expect(page.getByRole('button', { name: 'Expense', exact: true })).toHaveCount(1);
    await expect(page.getByRole('button', { name: 'Add entry', exact: true })).toHaveCount(0);
    const bar = (await bottomNav(page).boundingBox())!;
    expect(pills.y + pills.height).toBeLessThan(bar.y);
    const title = topBar(page).getByRole('heading', { level: 1 });
    const titleBox = (await title.boundingBox())!;
    const firstAction = (await topBar(page).getByRole('button').filter({ visible: true }).first().boundingBox())!;
    expect(titleBox.x + titleBox.width).toBeLessThanOrEqual(firstAction.x);

    await quick.getByRole('button', { name: 'Expense', exact: true }).click();
    await expect(panel(page).getByText('New expense', { exact: true })).toBeVisible();
    await closePanel(page);

    await showView(page, 'Entries');
    await expect(quick.getByRole('button')).toHaveText(['Expense', 'Income']);
    await expect(page.getByRole('button', { name: 'Add entry', exact: true })).toHaveCount(0);
    await page.setViewportSize(desktop);
  });

  await test.step('the menu opens Settings and an import', async () => {
    await chooseBudgetAction(page, 'Settings');
    await expect(page).toHaveURL(new RegExp(`/budgets/${budgetId}/settings$`));
    await expect(region(page, 'Expense categories')).toBeVisible();
    await chooseBudgetAction(page, 'Import entries');
    await expect(page).toHaveURL(new RegExp(`/budgets/${budgetId}/import/entries$`));
  });

  await device.dispose();
});
