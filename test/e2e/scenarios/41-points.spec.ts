import { expect, test } from '../fixtures/accounts';
import { createArea } from '../helpers/areas';
import { createList, openList } from '../helpers/lists';
import { chooseProperty } from '../helpers/panels';
import { addHabit, closeHabitSheet, enterPoints, openHabitSheet, openPointsFromMyDay, tickHabit, todayChip } from '../helpers/points';
import { signIn } from '../helpers/sign-in';
import { addTask, closeTask, completeTaskRow, openTask } from '../helpers/tasks';
import { goToMyDay, setDueDate } from '../helpers/today';

test('habits are ticked from My Day, a task earns points, pools are spent and an entry is deleted', async ({ page, account }) => {
  const water = `Water ${account.suffix}`;
  const cigarette = `Cigarette ${account.suffix}`;
  const task = `Pay the invoice ${account.suffix}`;

  await signIn(page, account);

  await test.step('two habits are created on the Points page', async () => {
    await openPointsFromMyDay(page);
    await addHabit(page, water, '2', true);
    await addHabit(page, cigarette, '-10', false);
  });

  await test.step('the habit sheet on My Day ticks Water twice', async () => {
    await page.getByRole('link', { name: 'My Day', exact: true }).first().click();
    await expect(page.getByRole('heading', { name: 'My Day' })).toBeVisible();
    await openHabitSheet(page);
    await expect(page.getByRole('button', { name: `Tick ${cigarette}` })).toHaveCount(0);
    await tickHabit(page, water);
    await expect(todayChip(page, '+2')).toBeVisible();
    await tickHabit(page, water);
    await expect(todayChip(page, '+4')).toBeVisible();
  });

  await test.step('a task with +20 points adds them when completed', async () => {
    await closeHabitSheet(page);
    await createArea(page, `Home ${account.suffix}`);
    await createList(page, `Errands ${account.suffix}`);
    await openList(page, `Errands ${account.suffix}`);
    await addTask(page, task);
    await openTask(page, task);
    await setDueDate(page, 'Today');
    await chooseProperty(page, 'Points', '+20');
    await closeTask(page);
    await goToMyDay(page);
    await expect(page.getByRole('article', { name: task }).getByLabel('Points +20')).toBeVisible();
    await completeTaskRow(page, task);
    await expect(todayChip(page, '+24')).toBeVisible();
  });

  await test.step('the Points page lists the task entry, then Spend and Pay off move the plus pool', async () => {
    await openPointsFromMyDay(page);
    await expect(page.getByText(`${task} · Task`)).toBeVisible();
    await enterPoints(page, 'Spend', 5);
    await expect(page.getByText('-5', { exact: true })).toBeVisible();
    await enterPoints(page, 'Pay off', 3);
    await expect(page.getByText('-8', { exact: true })).toBeVisible();
  });

  await test.step('deleting one Water entry lowers today to +22', async () => {
    await page.getByRole('button', { name: `Delete entry ${water}` }).first().click();
    const confirm = page.getByRole('dialog');
    if (await confirm.isVisible()) {
      await confirm.getByRole('button', { name: 'Delete', exact: true }).click();
    }
    await expect(page.getByRole('button', { name: `Delete entry ${water}` })).toHaveCount(1);
    await page.getByRole('link', { name: 'My Day', exact: true }).first().click();
    await expect(todayChip(page, '+22')).toBeVisible();
  });
});
