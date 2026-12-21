import { Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice } from '../helpers/api';
import { addEntry, createBudget, pickOption } from '../helpers/budgets';
import { addDays, utcToday } from '../helpers/dates';
import { createGoalOn } from '../helpers/goals';
import { inboxItem, goToInbox } from '../helpers/inbox';
import { goTo } from '../helpers/nav';
import { panel, savePanel } from '../helpers/panels';
import { goToSettings, setLanguage } from '../helpers/settings';
import { phoneViewport } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';
import { dayTile, goToMyDay, quickActions } from '../helpers/today';

test('My Day adds money and inbox items in place and shows the home budget and goals due soon', async ({ page, account }) => {
  const household = `Household ${account.suffix}`;
  const trip = `Trip ${account.suffix}`;
  const goal = `Run 10k ${account.suffix}`;
  const note = `Call the plumber ${account.suffix}`;

  await signIn(page, account);

  await test.step('with no budget the panel offers to create one and hides money actions', async () => {
    await goToMyDay(page);
    await expect(quickActions(page).getByRole('button', { name: 'Add task', exact: true })).toBeVisible();
    await expect(quickActions(page).getByRole('button', { name: 'Expense', exact: true })).toHaveCount(0);
    await expect(dayTile(page, 'Budgets').getByRole('link', { name: 'Create a budget' })).toBeVisible();
  });

  await test.step('an expense and an income added from My Day move the home budget tile', async () => {
    await createBudget(page, household);
    await createBudget(page, trip);
    await goToMyDay(page);
    const tile = dayTile(page, household);
    await expect(tile).toContainText('0.00 PLN');
    await addEntry(page, 'Income', { name: 'Salary', category: 'Salary', amount: '1000' });
    await addEntry(page, 'Expense', { name: 'Groceries', category: 'Food', amount: '250' });
    await expect(tile).toContainText('+750.00 PLN');
    await expect(tile).toContainText('1,000.00 PLN');
    await expect(tile).toContainText('250.00 PLN');
  });

  await test.step('the budget tile opens its budget', async () => {
    await dayTile(page, household).getByRole('link', { name: household }).click();
    await expect(page.getByRole('heading', { name: household, exact: true })).toBeVisible();
  });

  await test.step('Settings picks another home budget and My Day follows', async () => {
    await goTo(page, 'Settings');
    await pickOption(page, page.getByRole('combobox', { name: 'Budget on My Day' }), trip);
    await goToMyDay(page);
    await expect(dayTile(page, trip)).toBeVisible();
    await expect(dayTile(page, household)).toHaveCount(0);
  });

  await test.step('the Inbox quick action captures without leaving My Day', async () => {
    await quickActions(page).getByRole('button', { name: 'Inbox', exact: true }).click();
    await panel(page).getByLabel('Name').fill(note);
    await savePanel(page);
    await expect(page).toHaveURL(/\/$|\/\?/);
    await goToInbox(page);
    await expect(inboxItem(page, note)).toBeVisible();
  });

  await test.step('the goals tile lists a goal due in three days and opens it', async () => {
    const device = await anotherDevice(page);
    await createGoalOn(device, goal, addDays(utcToday(), 3));
    await device.dispose();
    await page.reload();
    await goToMyDay(page);
    const goals = dayTile(page, 'Goals');
    await expect(goals).toContainText(goal);
    await expect(goals).toContainText('3 days left');
    await goals.getByRole('link', { name: goal }).click();
    await expect(page.getByRole('heading', { name: goal, exact: true })).toBeVisible();
  });

  await test.step('on a phone the quick actions fit without horizontal scroll', async () => {
    await page.setViewportSize(phoneViewport);
    await goToMyDay(page);
    await expect(quickActions(page)).toBeVisible();
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
    const box = (await quickActions(page).boundingBox())!;
    expect(box.x + box.width).toBeLessThanOrEqual(phoneViewport.width);
    expect(await overflowingQuickActions(page)).toBe(0);
  });

  await test.step('on a phone the Polish quick action labels fit too', async () => {
    await goToSettings(page);
    await setLanguage(page, 'Polski');
    await page.goto('/');
    await expect(page.getByRole('heading', { name: 'Mój dzień', exact: true })).toBeVisible();
    await expect(quickActions(page).getByRole('button', { name: 'Przychód', exact: true })).toBeVisible();
    expect(await overflowingQuickActions(page)).toBe(0);
    await page.goto('/settings');
    await setLanguage(page, 'English');
    await expect(page.getByRole('heading', { name: 'Settings', exact: true })).toBeVisible();
  });
});

async function overflowingQuickActions(page: Page) {
  return quickActions(page).getByRole('button').evaluateAll(
    (buttons) => buttons.filter((button) => {
      const label = button.firstElementChild!;
      return label.scrollWidth > label.clientWidth;
    }).length);
}
