import { randomUUID } from 'node:crypto';
import type { Locator, Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice, Device, idOf } from '../helpers/api';
import { addDays, utcToday } from '../helpers/dates';
import { desktopViewport, shellMenu } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';
import { createTasksOn } from '../helpers/tasks';

test.use({ serviceWorkers: 'block', viewport: desktopViewport });

function figure(scope: Locator | Page, label: string) {
  return scope.getByRole('group', { name: label, exact: true });
}

async function expectFigures(scope: Locator | Page, figures: Record<string, string>) {
  for (const [label, value] of Object.entries(figures)) {
    await expect(figure(scope, label).getByText(value, { exact: true })).toBeVisible();
  }
}

async function createListIn(device: Device, area: string, name: string): Promise<string> {
  const listId = randomUUID();
  await device.send('CreateTaskList', { listId, areaId: await idOf(device, 'areas', area), name, kind: 0 });
  return listId;
}

test('the areas overview sums open, overdue and finished tasks per area and opens an area', async ({ page, account }) => {
  const today = utcToday();
  const chores = `Chores ${account.suffix}`;
  const garden = `Garden ${account.suffix}`;
  const reports = `Reports ${account.suffix}`;

  await signIn(page, account);
  const device = await anotherDevice(page);
  try {
    await test.step('another device fills Home with two lists and Work with one', async () => {
      const choresId = await createListIn(device, 'Home', chores);
      const gardenId = await createListIn(device, 'Home', garden);
      const reportsId = await createListIn(device, 'Work', reports);
      await createTasksOn(device, choresId, [
        { name: `Fix the tap ${account.suffix}`, until: addDays(today, -1) },
        { name: `Take out the bins ${account.suffix}`, until: today },
      ]);
      await createTasksOn(device, gardenId, [{ name: `Mow the lawn ${account.suffix}`, completed: true }]);
      await createTasksOn(device, reportsId, [{ name: `Write the summary ${account.suffix}` }]);
    });

    await test.step('the sidebar Areas header opens the overview with totals across areas', async () => {
      await shellMenu(page).getByRole('link', { name: 'Areas', exact: true }).click();
      await expect(page).toHaveURL(/\/areas\/overview$/);
      await expect(page.getByRole('heading', { name: 'Areas', level: 1 })).toBeVisible();
      await expect(page.getByText('3 areas · 3 lists', { exact: true }).filter({ visible: true })).toBeVisible();

      const totals = page.getByRole('region', { name: 'All areas', exact: true });
      await expectFigures(totals, {
        'Open tasks · all areas': '3',
        Overdue: '1',
        'Due today': '1',
        'Done this week': '1',
        'Done this month': '1',
      });
    });

    await test.step('each area card shows its own lists and figures', async () => {
      const home = page.getByRole('group', { name: 'Home', exact: true });
      await expect(home.getByText('2 lists', { exact: true })).toBeVisible();
      await expectFigures(home, { Open: '2', Overdue: '1', 'Done this week': '1', 'Done this month': '1' });
      await expect(home.getByText('1 done this month · 2 still open', { exact: true })).toBeVisible();

      const work = page.getByRole('group', { name: 'Work', exact: true });
      await expect(work.getByText('1 list', { exact: true })).toBeVisible();
      await expectFigures(work, { Open: '1', Overdue: '0', 'Done this week': '0', 'Done this month': '0' });
      await expect(work.getByText('0 done this month · 1 still open', { exact: true })).toBeVisible();

      const personal = page.getByRole('group', { name: 'Personal', exact: true });
      await expect(personal.getByText('0 lists', { exact: true })).toBeVisible();
    });

    await test.step('a card opens its area board', async () => {
      await page.getByRole('group', { name: 'Home', exact: true }).getByRole('link', { name: 'Home', exact: true }).click();
      await expect(page).toHaveURL(new RegExp(`/areas/${await idOf(device, 'areas', 'Home')}$`));
      await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
      await expect(page.getByRole('group', { name: chores, exact: true })).toBeVisible();
    });
  } finally {
    await device.dispose();
  }
});
