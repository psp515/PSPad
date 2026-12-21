import { randomUUID } from 'node:crypto';
import { Locator, Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice } from '../helpers/api';
import { addDays, isoDate, utcToday } from '../helpers/dates';
import {
  accountChips, breakdown, breakdownFigure, openInvestments, portfolioTitle, showAllFigures, stubQuoteSeries, stubQuotes,
} from '../helpers/investments';
import { closePanel, panel } from '../helpers/panels';
import { desktopViewport, phoneViewport } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';

test.use({ serviceWorkers: 'block' });

async function paletteColor(page: Page, variable: string): Promise<string> {
  return page.evaluate((name) => {
    const probe = document.createElement('span');
    probe.style.color = `var(${name})`;
    document.body.append(probe);
    const color = getComputedStyle(probe).color;
    probe.remove();
    return color;
  }, variable);
}

async function figureValueColor(figure: Locator): Promise<string> {
  return figure.evaluate((group) => getComputedStyle(group.children[1]).color);
}

async function box(locator: Locator) {
  const found = await locator.boundingBox();
  expect(found).not.toBeNull();
  return found!;
}

test('an empty Portfolio offers Import from XTB and Add account and says what it will show', async ({ page, account }) => {
  await page.setViewportSize(desktopViewport);
  await signIn(page, account);
  await stubQuotes(page);
  await openInvestments(page);

  const empty = page.getByRole('region', { name: 'No investment accounts yet' });
  const importLink = empty.getByRole('link', { name: 'Import from XTB', exact: true });
  const addAccount = empty.getByRole('button', { name: 'Add account', exact: true });

  await test.step('the header reads Portfolio and the empty state says what to do first', async () => {
    await expect(page.getByText('Investment accounts', { exact: true }).filter({ visible: true })).toBeVisible();
    await expect(empty).toContainText('Import an XTB statement to see your positions, profit and dividends.');
    await expect(importLink).toBeVisible();
    await expect(addAccount).toBeVisible();
    expect(await importLink.innerText()).toBe('Import from XTB');
    expect(await addAccount.innerText()).toBe('Add account');
    const previews = empty.getByRole('list', { name: 'What you\'ll see' }).getByRole('listitem');
    await expect(previews).toHaveCount(3);
    await expect(previews.nth(0)).toContainText('Positions and profit');
    await expect(previews.nth(1)).toContainText('Dividends and operations');
    await expect(previews.nth(2)).toContainText('A link to your budget');
  });

  await test.step('Import from XTB is the one filled pill and the empty state is a centred 480px column', async () => {
    const primary = await paletteColor(page, '--mud-palette-primary');
    expect(await importLink.evaluate((link) => getComputedStyle(link).backgroundColor)).toBe(primary);
    expect(await addAccount.evaluate((button) => getComputedStyle(button).backgroundColor)).not.toBe(primary);
    const column = await box(empty);
    const main = await box(page.getByRole('main'));
    expect(column.width).toBeLessThanOrEqual(481);
    expect(Math.abs(column.x + column.width / 2 - (main.x + main.width / 2))).toBeLessThanOrEqual(40);
  });

  await test.step('on a phone the two pills stack, filled first, without a sideways scroll', async () => {
    await page.setViewportSize(phoneViewport);
    const filled = await box(importLink);
    const outlined = await box(addAccount);
    expect(outlined.y).toBeGreaterThan(filled.y + filled.height - 1);
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(phoneViewport.width);
    await page.setViewportSize(desktopViewport);
  });

  await test.step('Add account opens the new account panel', async () => {
    await addAccount.click();
    await expect(panel(page)).toContainText('New account');
    await closePanel(page);
  });

  await test.step('Import from XTB opens the import', async () => {
    await importLink.click();
    await expect(page.getByRole('heading', { name: 'Import from XTB', exact: true })).toBeVisible();
  });
});

test('Portfolio with accounts shows a figure strip, view links, account chips, open holdings, a breakdown and the allocation', async ({ page, account }) => {
  await page.setViewportSize(desktopViewport);
  await signIn(page, account);
  await stubQuoteSeries(page, 'ACME', 'PLN', 60, []);

  const today = utcToday();
  const growth = randomUUID();
  const income = randomUUID();
  const device = await anotherDevice(page);
  const pln = (amount: number, day: Date) => ({ amount, currency: 'PLN', rateToPln: 1, rateDate: isoDate(day) });
  const operation = (accountId: string, kind: number, daysAgo: number, amount: number, trade?: { ticker: string; quantity: number; price: number }) => {
    const day = addDays(today, -daysAgo);
    return {
      operationId: randomUUID(), accountId, kind, at: `${isoDate(day)}T12:00:00Z`, ticker: trade?.ticker ?? null,
      quantity: trade?.quantity ?? null, price: trade?.price ?? null, money: pln(amount, day), positionId: null, source: 0,
      externalId: null, note: null,
    };
  };
  await device.send('CreateInvestmentAccount', { accountId: growth, name: 'Growth', currency: 'PLN', broker: 0, brokerAccountNumber: null });
  await device.send('CreateInvestmentAccount', { accountId: income, name: 'Income', currency: 'PLN', broker: 0, brokerAccountNumber: null });
  await device.send('EnsureInstrument', { ticker: 'ACME', name: 'Acme' });
  await device.send('EnsureInstrument', { ticker: 'BOLT', name: 'Bolt' });
  await device.send('EnsureInstrument', { ticker: 'ZETA', name: 'Zeta' });
  await device.send('RecordInvestmentOperation', operation(growth, 0, 40, 1_000));
  await device.send('RecordInvestmentOperation', operation(growth, 2, 30, 500, { ticker: 'ACME', quantity: 10, price: 50 }));
  await device.send('RecordInvestmentOperation', operation(income, 0, 40, 2_000));
  await device.send('RecordInvestmentOperation', operation(income, 2, 30, 500, { ticker: 'BOLT', quantity: 5, price: 100 }));
  await device.send('RecordInvestmentOperation', operation(income, 2, 20, 200, { ticker: 'ZETA', quantity: 2, price: 100 }));
  await device.send('RecordInvestmentOperation', operation(income, 3, 10, 220, { ticker: 'ZETA', quantity: 2, price: 110 }));
  await device.dispose();

  await openInvestments(page);
  const summary = page.getByRole('group', { name: 'Summary' });
  const views = page.getByRole('navigation', { name: 'Portfolio views' });

  await test.step('the figure strip shows value, total profit and net deposits in ink, profit in the success colour', async () => {
    await expect(page.getByText('2 accounts', { exact: true }).filter({ visible: true })).toBeVisible();
    const value = summary.getByRole('group', { name: 'Value', exact: true });
    const profit = summary.getByRole('group', { name: 'Total profit', exact: true });
    await expect(value).toContainText('3,120.00 PLN');
    await expect(profit).toContainText('+120.00 PLN');
    await expect(summary.getByRole('group', { name: 'Net deposits', exact: true })).toContainText('3,000.00 PLN');
    await expect(summary.getByRole('group', { name: 'Cash', exact: true })).toHaveCount(0);
    await expect(summary.getByRole('group', { name: 'Today', exact: true })).toHaveCount(0);
    const primary = await paletteColor(page, '--mud-palette-primary');
    expect(await figureValueColor(value)).not.toBe(primary);
    expect(await figureValueColor(profit)).toBe(await paletteColor(page, '--mud-palette-success'));
  });

  await test.step('the views are links with counts and the account chips sit beside them', async () => {
    await expect(views.getByRole('link', { name: 'Positions', exact: true })).toHaveAttribute('aria-current', 'page');
    await expect(views.getByRole('link', { name: 'Operations · 6', exact: true })).toBeVisible();
    await expect(views.getByRole('link', { name: 'Accounts · 2', exact: true })).toBeVisible();
    await expect(accountChips(page).getByRole('link', { name: 'All accounts', exact: true })).toHaveAttribute('aria-current', 'page');
    await expect(accountChips(page).getByRole('link', { name: 'Growth', exact: true })).toBeVisible();
    await expect(accountChips(page).getByRole('link', { name: 'Income', exact: true })).toBeVisible();
    const tabs = await box(views);
    const chips = await box(accountChips(page));
    expect(Math.abs(chips.y + chips.height / 2 - (tabs.y + tabs.height / 2))).toBeLessThan(24);
  });

  await test.step('the value chart takes its range from filter chips in its head', async () => {
    const chart = page.getByRole('region', { name: 'Value over time' });
    const ranges = chart.getByRole('group', { name: 'Range' });
    await expect(ranges.getByRole('button', { name: '1Y', pressed: true })).toBeVisible();
    await ranges.getByRole('button', { name: '3M' }).click();
    await expect(ranges.getByRole('button', { name: '3M', pressed: true })).toBeVisible();
    await expect(ranges.getByRole('button', { name: '1Y', pressed: false })).toBeVisible();
  });

  await test.step('holdings are open rows grouped by account, the closed positions fold shows the realised result', async () => {
    const growthGroup = page.getByRole('region', { name: 'Growth', exact: true });
    await expect(growthGroup.getByRole('heading', { name: /^Growth/, level: 2 })).toBeVisible();
    const acme = growthGroup.getByRole('button', { name: /^ACME Acme/ });
    await expect(acme).toContainText('600.00 PLN');
    await expect(acme).toContainText('+100.00 · +20.0%');
    const incomeGroup = page.getByRole('region', { name: 'Income', exact: true });
    await expect(incomeGroup.getByRole('button', { name: /^BOLT Bolt/ })).toContainText('500.00 PLN');
    const fold = incomeGroup.getByRole('button', { name: /^Closed positions/ });
    await expect(fold).toHaveAttribute('aria-expanded', 'false');
    await expect(fold).toContainText('+20.00 PLN');
    await expect(incomeGroup.getByRole('button', { name: /^ZETA / })).toHaveCount(0);
    await fold.click();
    await expect(fold).toHaveAttribute('aria-expanded', 'true');
    await expect(incomeGroup.getByRole('button', { name: /^ZETA Zeta/ })).toContainText('+20.00 · +10.0%');
  });

  await test.step('the breakdown leads with the result and keeps every other figure under Show all figures', async () => {
    await expect(breakdownFigure(page, 'Unrealized')).toContainText('+100.00 PLN');
    await expect(breakdownFigure(page, 'Realized result')).toContainText('+20.00 PLN');
    await expect(breakdown(page).getByText('Put in', { exact: true })).toHaveCount(0);
    await showAllFigures(page);
    await expect(breakdownFigure(page, 'Put in')).toContainText('3,000.00 PLN');
    expect(await breakdownFigure(page, 'Put in').evaluate((row) => getComputedStyle(row.children[1]).color))
      .not.toBe(await paletteColor(page, '--mud-palette-primary'));
  });

  await test.step('the allocation splits the holdings into one bar in the chart palette, largest first', async () => {
    const allocation = page.getByRole('region', { name: 'Allocation' });
    await expect(allocation.getByRole('img', { name: 'Allocation: ACME 55%, BOLT 45%' })).toBeVisible();
    const first = await allocation.getByRole('img').evaluate((bar) => getComputedStyle(bar.children[0]).backgroundColor);
    expect(first).toBe(await page.evaluate(() => {
      const probe = document.createElement('span');
      probe.style.backgroundColor = 'var(--pspad-chart-1)';
      document.body.append(probe);
      const color = getComputedStyle(probe).backgroundColor;
      probe.remove();
      return color;
    }));
  });

  await test.step('from 1280px the breakdown sits in a 320px column right of the holdings', async () => {
    const chart = await box(page.getByRole('region', { name: 'Value over time' }));
    const side = await box(breakdown(page));
    expect(side.x).toBeGreaterThanOrEqual(chart.x + chart.width + 16);
    expect(Math.abs(side.width - 320)).toBeLessThanOrEqual(1);
  });

  await test.step('an account opens as its own page: its name with a back arrow, currency and broker, cash, no chips', async () => {
    await accountChips(page).getByRole('link', { name: 'Growth', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'Growth', exact: true, level: 1 })).toBeVisible();
    await expect(page.getByText('PLN · XTB', { exact: true }).filter({ visible: true })).toBeVisible();
    await expect(accountChips(page)).toHaveCount(0);
    await expect(summary.getByRole('group', { name: 'Cash', exact: true })).toContainText('500.00 PLN');
    await expect(page.getByRole('button', { name: 'Add operation', exact: true })).toHaveCount(0);
  });

  await test.step('Add operation is the filled header pill on Operations only', async () => {
    await views.getByRole('link', { name: 'Operations · 2', exact: true }).click();
    await expect(page).toHaveURL(new RegExp(`/investments/${growth}/operations$`));
    await expect(views.getByRole('link', { name: 'Operations · 2', exact: true })).toHaveAttribute('aria-current', 'page');
    const add = page.getByRole('button', { name: 'Add operation', exact: true });
    await expect(add).toBeVisible();
    expect(await add.evaluate((button) => getComputedStyle(button).backgroundColor))
      .toBe(await paletteColor(page, '--mud-palette-primary'));
  });

  await test.step('the back arrow returns to Portfolio on the same view', async () => {
    await page.getByRole('link', { name: 'Back', exact: true }).click();
    await expect(page).toHaveURL(/\/investments\/operations$/);
    await expect(page.getByRole('heading', { name: portfolioTitle, exact: true, level: 1 })).toBeVisible();
    await expect(accountChips(page).getByRole('link', { name: 'All accounts', exact: true })).toHaveAttribute('aria-current', 'page');
  });

  await test.step('Accounts ends its list with an Add account row', async () => {
    await views.getByRole('link', { name: 'Accounts · 2', exact: true }).click();
    await expect(accountChips(page)).toHaveCount(0);
    await page.getByRole('button', { name: 'Add account', exact: true }).click();
    await expect(panel(page)).toContainText('New account');
    await closePanel(page);
  });

  await test.step('on a phone the page fits without a sideways scroll', async () => {
    await views.getByRole('link', { name: 'Positions', exact: true }).click();
    await page.setViewportSize(phoneViewport);
    await expect(page.getByRole('region', { name: 'Growth', exact: true })).toBeVisible();
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(phoneViewport.width);
  });
});

test('the Today figure shows how much the priced positions moved since the previous close', async ({ page, account }) => {
  await page.setViewportSize(desktopViewport);
  await signIn(page, account);
  await stubQuoteSeries(page, 'ACME', 'PLN', 60, [], 57);

  const today = utcToday();
  const daily = randomUUID();
  const device = await anotherDevice(page);
  const pln = (amount: number, day: Date) => ({ amount, currency: 'PLN', rateToPln: 1, rateDate: isoDate(day) });
  const buy = (ticker: string, quantity: number, price: number) => {
    const day = addDays(today, -30);
    return {
      operationId: randomUUID(), accountId: daily, kind: 2, at: `${isoDate(day)}T12:00:00Z`, ticker, quantity, price,
      money: pln(quantity * price, day), positionId: null, source: 0, externalId: null, note: null,
    };
  };
  await device.send('CreateInvestmentAccount', { accountId: daily, name: 'Daily', currency: 'PLN', broker: 0, brokerAccountNumber: null });
  await device.send('EnsureInstrument', { ticker: 'ACME', name: 'Acme' });
  await device.send('EnsureInstrument', { ticker: 'BOLT', name: 'Bolt' });
  await device.send('RecordInvestmentOperation', {
    operationId: randomUUID(), accountId: daily, kind: 0, at: `${isoDate(addDays(today, -40))}T12:00:00Z`, ticker: null,
    quantity: null, price: null, money: pln(2_000, addDays(today, -40)), positionId: null, source: 0, externalId: null, note: null,
  });
  await device.send('RecordInvestmentOperation', buy('ACME', 10, 50));
  await device.send('RecordInvestmentOperation', buy('BOLT', 5, 100));
  await device.dispose();

  await openInvestments(page);
  const summary = page.getByRole('group', { name: 'Summary' });
  const change = summary.getByRole('group', { name: 'Today', exact: true });

  await test.step('Today is the signed PLN change of the priced positions, red when down, with its share and coverage', async () => {
    await expect(change).toContainText('−30.00 PLN');
    await expect(change).toContainText('−5.0% · 1 of 2 positions');
    expect(await figureValueColor(change)).toBe(await paletteColor(page, '--mud-palette-error'));
  });

  await test.step('one account shows its own change beside its cash', async () => {
    await accountChips(page).getByRole('link', { name: 'Daily', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'Daily', exact: true, level: 1 })).toBeVisible();
    await expect(change).toContainText('−30.00 PLN');
    await expect(summary.getByRole('group', { name: 'Cash', exact: true })).toBeVisible();
  });
});
