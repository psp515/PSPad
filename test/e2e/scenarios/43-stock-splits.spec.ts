import { randomUUID } from 'node:crypto';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice } from '../helpers/api';
import { addDays, isoDate, utcToday } from '../helpers/dates';
import { openInvestments, stubNbpSeries, stubQuoteSeries } from '../helpers/investments';
import { closeFilterChip } from '../helpers/lists';
import { signIn } from '../helpers/sign-in';
import { pickCalendarDay } from '../helpers/today';

test.use({ serviceWorkers: 'block' });

const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

function longDay(day: Date): string {
  return `${day.getUTCDate()} ${months[day.getUTCMonth()]} ${day.getUTCFullYear()}`;
}

function at(day: Date): string {
  return `${isoDate(day)}T12:00:00Z`;
}

test('a stock split reported by the quote feed is applied, removed, dismissed and recorded by hand from the position row', async ({ page, account }) => {
  const today = utcToday();
  const splitDay = addDays(today, -9);
  const firstBuy = addDays(today, -62);
  const secondBuy = addDays(today, -5);
  const warning = `Split 10 for 1 on ${longDay(splitDay)} not applied`;

  await signIn(page, account);
  await stubNbpSeries(page, { USD: 3.9 });
  await stubQuoteSeries(page, 'SNDK', 'USD', 80, [{ on: isoDate(splitDay), numerator: 10, denominator: 1 }]);

  const device = await anotherDevice(page);
  const accountId = randomUUID();
  const usd = (amount: number, day: Date) => ({ amount, currency: 'USD', rateToPln: 3.9, rateDate: isoDate(day) });
  const operation = (kind: number, day: Date, amount: number, trade?: { quantity: number; price: number }) => ({
    operationId: randomUUID(), accountId, kind, at: at(day), ticker: trade ? 'SNDK' : null, quantity: trade?.quantity ?? null,
    price: trade?.price ?? null, money: usd(amount, day), positionId: null, source: 0, externalId: null, note: null,
  });
  await device.send('CreateInvestmentAccount', { accountId, name: 'Brokerage', currency: 'USD', broker: 1, brokerAccountNumber: null });
  await device.send('EnsureInstrument', { ticker: 'SNDK', name: 'Sandisk' });
  await device.send('RecordInvestmentOperation', operation(0, addDays(today, -70), 1_000));
  await device.send('RecordInvestmentOperation', operation(2, firstBuy, 100, { quantity: 0.1, price: 1_000 }));
  await device.send('RecordInvestmentOperation', operation(2, secondBuy, 47.5, { quantity: 0.5, price: 95 }));
  await device.dispose();

  const row = page.getByRole('button', { name: /^SNDK / });

  await test.step('the position row warns about the split the quote feed reports', async () => {
    await openInvestments(page);
    await expect(row).toContainText('0.6');
    await expect(row).toContainText('48.00 USD');
    await expect(page.getByText(warning, { exact: true })).toBeVisible();
  });

  await test.step('Apply records the split: the quantity and value follow it and the Splits line shows it', async () => {
    await page.getByRole('button', { name: 'Apply', exact: true }).click();
    await expect(page.getByText(warning, { exact: true })).toHaveCount(0);
    await expect(row).toContainText('1.5');
    await expect(row).toContainText('120.00 USD');
    await row.click();
    await expect(row).toHaveAttribute('aria-expanded', 'true');
    await expect(page.getByText('Splits:', { exact: true })).toBeVisible();
    await expect(page.getByText(`10 for 1 · ${longDay(splitDay)}`, { exact: true })).toBeVisible();
  });

  await test.step('closing the split chip asks first, then the figures go back and the warning returns', async () => {
    await closeFilterChip(page, `10 for 1 · ${longDay(splitDay)}`);
    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText(`Remove split 10 for 1 on ${longDay(splitDay)}? SNDK goes back to the figures before it.`);
    await dialog.getByRole('button', { name: 'Remove', exact: true }).click();
    await expect(row).toContainText('0.6');
    await expect(page.getByText(warning, { exact: true })).toBeVisible();
    await expect(page.getByText('Splits:', { exact: true })).toHaveCount(0);
  });

  await test.step('Dismiss hides the warning without changing the figures', async () => {
    await page.getByRole('button', { name: 'Dismiss', exact: true }).click();
    await expect(page.getByText(warning, { exact: true })).toHaveCount(0);
    await expect(row).toContainText('0.6');
  });

  await test.step('Record split records a split by hand from the dialog', async () => {
    await page.getByRole('button', { name: 'Record split', exact: true }).click();
    const dialog = page.getByRole('dialog').filter({ hasText: 'New shares' });
    await expect(dialog).toBeVisible();
    await dialog.getByLabel('Split date').click();
    await pickCalendarDay(page, splitDay);
    await dialog.getByText('10×', { exact: true }).click();
    await expect(dialog.getByLabel('New shares')).toHaveValue('10');
    await expect(dialog.getByLabel('Old shares')).toHaveValue('1');
    await expect(dialog).toContainText('0.1 @ 1,000.00 → 1 @ 100.00, cost unchanged');
    await dialog.getByRole('button', { name: 'Record split', exact: true }).click();
    await expect(dialog).toBeHidden();
    await expect(row).toContainText('1.5');
    await expect(row).toContainText('120.00 USD');
    await expect(page.getByText(`10 for 1 · ${longDay(splitDay)}`, { exact: true })).toBeVisible();
  });
});
