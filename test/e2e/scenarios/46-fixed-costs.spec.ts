import { expect, test } from '../fixtures/accounts';
import { anotherDevice, idOf } from '../helpers/api';
import { createArea } from '../helpers/areas';
import {
  addFixedCost, budgetIdFromUrl, budgetViews, createBudget, entryRow, region, showView, viewToggle,
} from '../helpers/budgets';
import { dayMonth, utcToday } from '../helpers/dates';
import { createList, openList } from '../helpers/lists';
import { openInApp } from '../helpers/nav';
import { closePanel, confirm, panel, savePanel } from '../helpers/panels';
import { phoneViewport } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';
import { completeTaskRow, createTasksOn, openTask } from '../helpers/tasks';
import { daySection, goToMyDay } from '../helpers/today';

test('a fixed cost follows its task: ticking the task records the amount in the budget', async ({ page, account }) => {
  const today = utcToday();
  const month = today.toLocaleString('en-US', { month: 'long', timeZone: 'UTC' });
  const list = `Bills ${account.suffix}`;
  const task = `Pay the rent ${account.suffix}`;
  const landlord = `Pay the landlord ${account.suffix}`;
  const electricity = `Pay electricity ${account.suffix}`;
  const expenses = region(page, 'Expenses');
  const rent = () => entryRow(expenses, 'Rent');

  await signIn(page, account);
  await createArea(page, `Home ${account.suffix}`);
  await createList(page, list);
  const device = await anotherDevice(page);
  await createTasksOn(device, await idOf(device, 'tasklists', list), [{ name: task, repeatsFrom: today }, { name: landlord, repeatsFrom: today }, { name: electricity }]);
  await device.dispose();
  await page.reload();

  await createBudget(page, `Household ${account.suffix}`);
  const budgetId = budgetIdFromUrl(page);

  await test.step('an empty Fixed view explains what a fixed cost is', async () => {
    await showView(page, 'Fixed');
    await expect(page).toHaveURL(new RegExp(`/budgets/${budgetId}/fixed$`));
    await expect(page.getByText('Bills that follow a task. Tick the task and the amount lands in this budget.')).toBeVisible();
  });

  await test.step('a fixed cost linked to a task lists under Expenses, due on the task day', async () => {
    await addFixedCost(page, { name: 'Rent', category: 'Home', amount: '2600', task });
    await expect(rent()).toContainText('−2,600.00');
    await expect(rent()).toContainText(task);
    await expect(rent()).toContainText(`Due ${dayMonth(today)}`);
    await expect(page.getByText(
      `1 fixed cost · a month: income 0.00 · expenses 2,600.00 · net −2,600.00 PLN · ${month}: 0 of 1 recorded`)).toBeVisible();
  });

  await test.step('ticking the task records the expense, marked Fixed in Entries and Recorded in Fixed', async () => {
    await goToMyDay(page);
    await completeTaskRow(page, task);
    await expect(daySection(page, 'completed')).toContainText(task);
    await openInApp(page, `/budgets/${budgetId}/entries`);
    await expect(async () => {
      await expect(entryRow(page, 'Rent')).toBeVisible({ timeout: 3_000 });
    }).toPass({ timeout: 60_000 });
    await expect(entryRow(page, 'Rent')).toContainText('Fixed');
    await expect(entryRow(page, 'Rent')).toContainText(`from “${task}”`);
    await expect(entryRow(page, 'Rent')).toHaveAccessibleName(/−2,600\.00$/);

    await showView(page, 'Fixed');
    await expect(rent()).toContainText(`Recorded ${dayMonth(today)}`);
    await expect(page.getByText(`${month}: 1 of 1 recorded`, { exact: false })).toBeVisible();
  });

  await test.step('on a phone the views read as text tabs and the add button adds a fixed cost', async () => {
    await page.setViewportSize(phoneViewport);
    await expect(budgetViews(page).getByRole('link')).toHaveText(['Overview', 'Entries', 'Balance', 'Fixed', 'Stats']);
    await expect(viewToggle(page, 'Fixed')).toHaveAttribute('aria-current', 'page');
    await expect(viewToggle(page, 'Fixed')).toBeInViewport();
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
    await page.getByRole('button', { name: 'Add fixed cost', exact: true }).click();
    await expect(panel(page).getByText('New fixed cost', { exact: true })).toBeVisible();
    await closePanel(page);
    await page.setViewportSize({ width: 1280, height: 800 });
  });

  await test.step('moving the cost to another task and changing its amount saves both', async () => {
    await rent().click();
    const form = panel(page);
    const paidBy = form.getByRole('combobox', { name: 'Task that pays it', exact: true });
    await expect(paidBy).toHaveValue(task);
    await form.getByRole('spinbutton', { name: 'Amount', exact: true }).fill('2700');
    await paidBy.fill(landlord);
    await page.getByRole('option', { name: new RegExp(`^${landlord}`) }).first().click();
    await expect(paidBy).toHaveValue(landlord);
    await savePanel(page);
    await expect(form).toHaveCount(0);
    await expect(rent()).toContainText(landlord);
    await expect(rent()).toContainText('−2,700.00');
    await expect(rent()).toContainText(`Due ${dayMonth(today)}`);
  });

  await test.step('deleting the fixed cost from its panel empties the view and keeps the recorded entry', async () => {
    await rent().click();
    await expect(panel(page).getByRole('combobox', { name: 'Task that pays it', exact: true })).toHaveValue(landlord);
    await panel(page).getByRole('button', { name: 'Actions', exact: true }).click();
    await page.getByRole('menuitem', { name: 'Delete', exact: true }).click();
    await confirm(page);
    await expect(panel(page)).toHaveCount(0);
    await expect(page.getByText('Bills that follow a task. Tick the task and the amount lands in this budget.')).toBeVisible();
    await showView(page, 'Entries');
    await expect(entryRow(page, 'Rent')).toBeVisible();
  });

  await test.step('the task panel links a task to a fixed cost and shows it afterwards', async () => {
    await page.getByRole('link', { name: `Home ${account.suffix}`, exact: true }).click();
    await openList(page, list);
    await openTask(page, electricity);
    const budgetRow = () => panel(page).getByRole('button', { name: /^Budget/ }).first();
    await expect(budgetRow()).toContainText('Not in a budget');
    await budgetRow().click();
    await page.getByRole('menuitem', { name: `Household ${account.suffix}`, exact: true }).click();
    const form = panel(page);
    await expect(form.getByText('New fixed cost', { exact: true })).toBeVisible();
    await expect(form.getByRole('combobox', { name: 'Task that pays it', exact: true })).toHaveValue(electricity);
    await form.getByRole('textbox', { name: 'Name', exact: true }).fill('Electricity');
    const category = form.getByRole('combobox', { name: 'Category', exact: true });
    await category.fill('Home');
    await page.getByRole('option', { name: 'Home', exact: true }).first().click();
    await form.getByRole('spinbutton', { name: 'Amount', exact: true }).fill('210');
    await savePanel(page);
    await expect(form).toHaveCount(0);
    await openTask(page, electricity);
    await expect(async () => {
      await expect(budgetRow()).toContainText('−210.00 PLN · Electricity', { timeout: 2_000 });
    }).toPass({ timeout: 30_000 });
    await expect(budgetRow()).toContainText(`Household ${account.suffix}`);
    await closePanel(page);
    await openInApp(page, `/budgets/${budgetId}/fixed`);
    await expect(entryRow(expenses, 'Electricity')).toContainText('−210.00');
  });
});
