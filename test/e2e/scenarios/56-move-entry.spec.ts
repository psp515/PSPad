import { randomUUID } from 'node:crypto';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice } from '../helpers/api';
import { createBudgetOn, entryRow, pickOption, purchaseRow, recordOn } from '../helpers/budgets';
import { isoDate, utcToday } from '../helpers/dates';
import { panel, savePanel } from '../helpers/panels';
import { signIn } from '../helpers/sign-in';
import { syncNow } from '../helpers/sync';

test('an entry moves to another budget from its panel, and a purchase with returns offers no move', async ({ page, account }) => {
  await signIn(page, account);
  const device = await anotherDevice(page);
  const household = await createBudgetOn(device, `Household ${account.suffix}`);
  const holiday = await createBudgetOn(device, `Holiday ${account.suffix}`);
  await recordOn(device, household, [
    { kind: 'expense', name: 'Sunscreen', category: 'Food', amount: 35, date: utcToday() },
    { kind: 'expense', name: 'Kettle', category: 'Home', amount: 120, date: utcToday() },
  ]);
  const kettle = String((await device.documents('moneyentries')).find(entry => entry['name'] === 'Kettle')!['id']);
  await device.send('RecordReturn', { entryId: randomUUID(), purchaseId: kettle, amount: 20, date: isoDate(utcToday()), note: null });
  await syncNow(page);

  await test.step('moving an entry takes it out of one budget and into the other', async () => {
    await page.goto(`/budgets/${household}/entries`);
    await entryRow(page, 'Sunscreen').click();
    const budget = panel(page).getByRole('combobox', { name: 'Budget', exact: true });
    await expect(budget).toHaveValue(`Household ${account.suffix}`);
    await pickOption(page, budget, `Holiday ${account.suffix}`);
    await savePanel(page);
    await expect(panel(page)).toHaveCount(0);
    await expect(entryRow(page, 'Sunscreen')).toHaveCount(0);
    await page.goto(`/budgets/${holiday}/entries`);
    await expect(entryRow(page, 'Sunscreen')).toBeVisible();
  });

  await test.step('a purchase with returns has no budget field', async () => {
    await page.goto(`/budgets/${household}/entries`);
    await purchaseRow(page, 'Kettle').click();
    await expect(panel(page).getByRole('textbox', { name: 'Name', exact: true })).toHaveValue('Kettle');
    await expect(panel(page).getByRole('combobox', { name: 'Budget', exact: true })).toHaveCount(0);
  });
});
