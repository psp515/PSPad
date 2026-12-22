import { expect, test } from '../fixtures/accounts';
import { anotherDevice, idOf } from '../helpers/api';
import { createArea } from '../helpers/areas';
import { addDays, utcToday } from '../helpers/dates';
import { createList } from '../helpers/lists';
import { panel } from '../helpers/panels';
import { signIn } from '../helpers/sign-in';
import { closeTask, completeTaskRow, createTasksOn, openTask } from '../helpers/tasks';
import { dayShown, daySection, goToMyDay, pickWeekDay } from '../helpers/today';
import { foldToggle } from '../helpers/sections';

test('a repeat can be skipped today and past days show what was missed', async ({ page, account }) => {
  const today = utcToday();
  const yesterday = addDays(today, -1);
  const list = `Routines ${account.suffix}`;
  const task = `Stretch ${account.suffix}`;

  await signIn(page, account);
  await createArea(page, `Health ${account.suffix}`);
  await createList(page, list);
  const device = await anotherDevice(page);
  await createTasksOn(device, await idOf(device, 'tasklists', list), [{ name: task, repeatsFrom: addDays(today, -2) }]);
  await device.dispose();
  await page.reload();

  await goToMyDay(page);
  await expect(daySection(page, 'anytime')).toContainText(task);

  await test.step('skipping today moves the repeat from any time to a folded skipped group', async () => {
    await openTask(page, task);
    await panel(page).getByRole('button', { name: 'Skip today', exact: true }).click();
    await closeTask(page);
    await expect(daySection(page, 'anytime')).not.toContainText(task);
    await expect(daySection(page, 'skipped')).toContainText(/Skipped\s*1/);
    await expect(daySection(page, 'skipped').getByText(task, { exact: true })).toBeHidden();
    await foldToggle(daySection(page, 'skipped'), 'Skipped', 1).click();
    await expect(daySection(page, 'skipped').getByText(task, { exact: true })).toBeVisible();
  });

  await test.step('undoing the skip in My Day brings it back to any time', async () => {
    await daySection(page, 'skipped').getByRole('button', { name: 'Undo skip', exact: true }).click();
    await expect(daySection(page, 'anytime')).toContainText(task);
    await expect(daySection(page, 'skipped')).toHaveCount(0);
  });

  await test.step('yesterday shows the repeat as missed, and ticking it there completes that day', async () => {
    if (today.getUTCDay() === 1) {
      await page.getByRole('button', { name: 'Previous week', exact: true }).click();
    }
    await pickWeekDay(page, yesterday);
    await expect(dayShown(page, yesterday)).toBeVisible();
    await expect(daySection(page, 'missed')).toContainText(task);
    await expect(daySection(page, 'completed')).not.toContainText(task);
    await completeTaskRow(page, task);
    await expect(daySection(page, 'completed')).toContainText(task);
    await expect(daySection(page, 'missed')).toHaveCount(0);
  });
});
