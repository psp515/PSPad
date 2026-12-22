import { randomUUID } from 'node:crypto';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice, idOf } from '../helpers/api';
import { createArea } from '../helpers/areas';
import { createBudgetOn } from '../helpers/budgets';
import { goTo } from '../helpers/nav';
import { closePanel, panel } from '../helpers/panels';
import { searchField, searchFor, searchGroup, searchHit, showFinished } from '../helpers/search';
import { phoneViewport, shellMenu, topBar } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';
import { syncNow } from '../helpers/sync';
import { createTasksOn } from '../helpers/tasks';

const desktop = { width: 1440, height: 900 };
const tablet = { width: 1100, height: 800 };

test('search in the drawer opens a task, a budget, an account and an area', async ({ page, account }) => {
  await page.setViewportSize(desktop);
  const area = `Żółw ${account.suffix}`;
  const list = `Renovation ${account.suffix}`;
  const paint = `Buy paint ${account.suffix}`;
  const kitchen = `Kitchen ${account.suffix}`;
  const finished = `Sell the ladder ${account.suffix}`;
  const budget = `Household ${account.suffix}`;
  const broker = `Retirement ${account.suffix}`;
  const step = `Order worktop ${account.suffix}`;

  await signIn(page, account);
  await createArea(page, area);
  const device = await anotherDevice(page);
  const listId = randomUUID();
  await device.send('CreateTaskList', { listId, areaId: await idOf(device, 'areas', area), name: list, kind: 0 });
  const tasks = await createTasksOn(device, listId, [{ name: paint }, { name: kitchen }, { name: finished, completed: true }]);
  await device.send('AddStep', { taskId: tasks[kitchen], stepId: randomUUID(), name: step });
  await device.send('AddStep', { taskId: tasks[paint], stepId: randomUUID(), name: `Ask the household ${account.suffix}` });
  await device.send('SetTaskDescription', { taskId: tasks[kitchen], description: `Quote from the joiner ${account.suffix}` });
  const budgetId = await createBudgetOn(device, budget);
  const accountId = randomUUID();
  await device.send('CreateInvestmentAccount', { accountId, name: broker, currency: 'PLN', broker: 1, brokerAccountNumber: null });
  await syncNow(page);

  await test.step('the drawer field fits the drawer', async () => {
    const field = await searchField(page).boundingBox();
    const drawer = await shellMenu(page).boundingBox();
    expect(field!.x).toBeGreaterThanOrEqual(drawer!.x);
    expect(field!.x + field!.width).toBeLessThanOrEqual(drawer!.x + drawer!.width);
  });

  await test.step('typing shows live results with the best hit chosen, and Enter opens it on its list', async () => {
    await goTo(page, 'Inbox');
    await searchFor(page, 'buy paint');
    await expect(searchHit(searchGroup(page, 'Tasks'), paint)).toBeVisible();
    await expect(searchHit(page, paint)).toHaveAttribute('aria-selected', 'true');
    await expect(page.getByRole('status').filter({ hasText: /^1 result$/ })).toHaveCount(1);
    await searchField(page).press('Enter');
    await expect(panel(page).getByPlaceholder('Task name')).toHaveValue(paint);
    await expect(page).toHaveURL(new RegExp(`/lists/${listId}\\?task=${tasks[paint]}$`));
    await closePanel(page);
    await expect(page.getByRole('heading', { level: 1, name: list })).toBeVisible();
  });

  await test.step('Escape clears the field, then returns to the page search started from', async () => {
    await goTo(page, 'Inbox');
    await searchFor(page, account.suffix);
    await searchField(page).press('Escape');
    await expect(searchField(page)).toHaveValue('');
    await expect(page.getByText(/^Type to find tasks, lists, areas, goals, budgets and more\. Press \/ or Ctrl\+K/)).toBeVisible();
    await searchField(page).press('Escape');
    await expect(page).toHaveURL(/\/inbox$/);
  });

  await test.step('a budget, an investment account and an area open from their hits', async () => {
    await searchFor(page, account.suffix);
    await searchHit(searchGroup(page, 'Budgets'), budget).click();
    await expect(page).toHaveURL(new RegExp(`/budgets/${budgetId}`));

    await searchFor(page, account.suffix);
    await searchHit(searchGroup(page, 'Portfolio'), broker).click();
    await expect(page).toHaveURL(new RegExp(`/investments/${accountId}`));

    await searchFor(page, 'zolw');
    await searchHit(searchGroup(page, 'Areas'), area).click();
    await expect(page).toHaveURL(/\/areas\/[0-9a-f-]{36}$/);
    await expect(page.getByRole('heading', { level: 1, name: area })).toBeVisible();
  });

  await test.step('the group holding the best hit comes first and its hit is chosen', async () => {
    await searchFor(page, `household ${account.suffix}`);
    await expect(searchHit(searchGroup(page, 'Tasks'), paint)).toBeVisible();
    await expect(page.getByRole('heading', { level: 2 }).first()).toHaveText(/^Budgets/);
    await expect(searchHit(searchGroup(page, 'Budgets'), budget)).toHaveAttribute('aria-selected', 'true');
  });

  await test.step('a step and a description word find their task', async () => {
    await searchFor(page, 'worktop');
    await expect(searchHit(page, kitchen)).toContainText(step);
    await searchFor(page, 'joiner');
    await expect(searchHit(page, kitchen)).toContainText('Quote from the joiner');
  });

  await test.step('a completed task shows only with Show finished', async () => {
    await searchFor(page, 'ladder');
    await expect(page.getByText('Only finished things match. Turn on Show finished to see them.')).toBeVisible();
    await expect(searchHit(page, finished)).toHaveCount(0);
    await showFinished(page).click();
    await expect(showFinished(page)).toHaveAttribute('aria-pressed', 'true');
    await expect(searchHit(page, finished)).toContainText('Done');
    await expect(page).toHaveURL(/done=1/);
  });

  await test.step('Ctrl+K focuses the field from another page', async () => {
    await goTo(page, 'Goals');
    await page.keyboard.press('Control+k');
    await expect(searchField(page)).toBeFocused();
  });
});

test('the rail and the phone top bar open search with the field focused', async ({ page, account }) => {
  await page.setViewportSize(tablet);
  await signIn(page, account);

  await test.step('the rail magnifier opens search, and Escape returns to the page it came from', async () => {
    await goTo(page, 'Goals');
    const link = page.getByRole('navigation', { name: 'Main', exact: true }).filter({ visible: true })
      .getByRole('link', { name: 'Search', exact: true });
    await link.click();
    await expect(page).toHaveURL(/\/search$/);
    await expect(searchField(page)).toBeFocused();
    await expect(link).toHaveAttribute('aria-current', 'page');
    await searchField(page).press('Escape');
    await expect(page).toHaveURL(/\/goals$/);
  });

  await test.step('the phone top bar magnifier opens search and the bar does not overflow', async () => {
    await page.setViewportSize(phoneViewport);
    await page.goto('/');
    const link = topBar(page).getByRole('link', { name: 'Search', exact: true });
    await link.click();
    await expect(page).toHaveURL(/\/search$/);
    await expect(searchField(page)).toBeFocused();
    await expect(link).toHaveCount(0);
    expect(await topBar(page).evaluate(bar => bar.scrollWidth <= bar.clientWidth)).toBe(true);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  });
});
