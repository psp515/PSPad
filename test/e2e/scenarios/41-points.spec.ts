import { expect, test } from '../fixtures/accounts';
import { createArea } from '../helpers/areas';
import { createList, openList } from '../helpers/lists';
import { chooseProperty } from '../helpers/panels';
import {
  addHabit, cardResult, dayResult, enterPoints, habitsCard, linkedTasks, linkTask, openHabitsPage, openLinkTask, taskOption, tickHabit, toSpendFigure,
} from '../helpers/points';
import { phoneViewport } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';
import { addTask, closeTask, completeTaskRow, openTask } from '../helpers/tasks';
import { daySection, goToMyDay, quickActions, setDueDate } from '../helpers/today';

test('habits are ticked from the My Day card, tasks earn points, pools are spent and an entry is deleted', async ({ page, account }) => {
  const water = `Water ${account.suffix}`;
  const cigarette = `Cigarette ${account.suffix}`;
  const invoice = `Pay the invoice ${account.suffix}`;
  const gym = `Gym ${account.suffix}`;

  await signIn(page, account);

  await test.step('two habits are created on the Habits page', async () => {
    await openHabitsPage(page);
    await addHabit(page, water, '2', true);
    await addHabit(page, cigarette, '-10', false);
  });

  await test.step('the Habits card on My Day ticks Water twice', async () => {
    await goToMyDay(page);
    await expect(habitsCard(page)).toBeVisible();
    await expect(page.getByRole('button', { name: `Tick ${cigarette}` })).toHaveCount(0);
    await tickHabit(page, water);
    await expect(page.getByText(`Saved: ${water} +2`)).toBeVisible();
    await expect(cardResult(page, '+2')).toBeVisible();
    await tickHabit(page, water);
    await expect(cardResult(page, '+4')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Add task', exact: true })).toBeVisible();
  });

  await test.step('a task with +20 points adds them when completed', async () => {
    await createArea(page, `Home ${account.suffix}`);
    await createList(page, `Errands ${account.suffix}`);
    await openList(page, `Errands ${account.suffix}`);
    await addTask(page, invoice);
    await addTask(page, gym);
    await openTask(page, invoice);
    await setDueDate(page, 'Today');
    await chooseProperty(page, 'Points', '+20');
    await closeTask(page);
    await goToMyDay(page);
    await expect(page.getByRole('article', { name: invoice }).getByLabel('Points +20')).toBeVisible();
    await completeTaskRow(page, invoice);
    await expect(cardResult(page, '+24')).toBeVisible();
  });

  await test.step('Link a task finds a task by name and marks it linked', async () => {
    await openHabitsPage(page);
    await linkTask(page, 'gym', gym, '+10');
    await expect(linkedTasks(page).getByText(gym)).toBeVisible();
    const dialog = await openLinkTask(page);
    await dialog.getByLabel('Search tasks').fill('GYM');
    await expect(taskOption(page, gym)).toContainText('already linked +10');
    await dialog.getByRole('button', { name: 'Cancel', exact: true }).click();
    await expect(dialog).toBeHidden();
  });

  await test.step('the Habits page lists the task entry, then Spend and Pay back move the points to spend', async () => {
    await expect(page.getByText(`${invoice} · Task`)).toBeVisible();
    await expect(toSpendFigure(page)).toHaveText(/^To spend\s*0\s*earned, not spent$/);
    await enterPoints(page, 'Spend', 5);
    await expect(toSpendFigure(page)).toHaveText(/^To spend\s*−5\s*earned, not spent$/);
    await enterPoints(page, 'Pay back', 3);
    await expect(toSpendFigure(page)).toHaveText(/^To spend\s*−8\s*earned, not spent$/);
  });

  await test.step('deleting one Water entry lowers today to +22', async () => {
    await page.getByRole('button', { name: `Delete entry ${water}` }).first().click();
    await expect(page.getByRole('button', { name: `Delete entry ${water}` })).toHaveCount(1);
    await goToMyDay(page);
    await expect(cardResult(page, '+22')).toBeVisible();
  });
});

test('Link a task explains there is nothing to link, and a phone ticks habits from the Habits tab', async ({ page, account }) => {
  const water = `Water ${account.suffix}`;

  await signIn(page, account);

  await test.step('with no tasks Link a task points to the areas', async () => {
    await openHabitsPage(page);
    const dialog = await openLinkTask(page);
    await expect(dialog.getByText('No tasks to link yet')).toBeVisible();
    await dialog.getByRole('button', { name: 'Go to Areas', exact: true }).click();
    await expect(dialog).toBeHidden();
    await expect(page).toHaveURL(/\/areas/);
  });

  await test.step('My Day has no Habits tab until a habit shows on My Day', async () => {
    await page.setViewportSize(phoneViewport);
    await goToMyDay(page);
    await expect(page.getByRole('tab', { name: 'Tasks' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Habits' })).toHaveCount(0);
    await openHabitsPage(page);
    await addHabit(page, water, '2', true);
  });

  await test.step('the Habits tab replaces the task list under the quick actions and ticks Water', async () => {
    await goToMyDay(page);
    await expect(daySection(page, 'anytime')).toBeVisible();
    await page.getByRole('tab', { name: 'Habits' }).click();
    await expect(daySection(page, 'anytime')).toBeHidden();
    await expect(quickActions(page).getByRole('button', { name: 'Add task', exact: true })).toBeVisible();
    await tickHabit(page, water);
    await expect(page.getByText(`Saved: ${water} +2`)).toBeVisible();
    await expect(dayResult(page, '+2')).toBeVisible();
    await expect(page.getByRole('button', { name: `Tick ${water}` })).toContainText('today 1×');
    await page.getByRole('link', { name: /^All habits/ }).click();
    await expect(page.getByRole('heading', { name: 'Habits', exact: true })).toBeVisible();
  });
});
