import { randomUUID } from 'node:crypto';
import { Locator, Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice, idOf } from '../helpers/api';
import { createArea } from '../helpers/areas';
import { createBudgetOn, figure, pickOption, recordOn, showView, startBalanceOn, stubNbp } from '../helpers/budgets';
import { createGoalOn } from '../helpers/goals';
import { utcToday } from '../helpers/dates';
import { goTo } from '../helpers/nav';
import { pageActions, panel, savePanel } from '../helpers/panels';
import { chooseTheme } from '../helpers/settings';
import { signIn } from '../helpers/sign-in';
import { syncNow } from '../helpers/sync';
import { createTasksOn } from '../helpers/tasks';

const desktop = { width: 1440, height: 900 };
const narrowDesktop = { width: 1280, height: 900 };

function floatingButtons(page: Page) {
  return page.getByRole('main').getByRole('button').filter({ visible: true }).evaluateAll(buttons => buttons.filter(button => {
    for (let node: HTMLElement | null = button; node; node = node.parentElement) {
      if (getComputedStyle(node).position === 'fixed') {
        return true;
      }
    }
    return false;
  }).length);
}

async function box(locator: Locator) {
  const found = await locator.boundingBox();
  expect(found, 'element is not rendered').not.toBeNull();
  return found!;
}

async function themeColor(page: Page) {
  return page.evaluate(() => {
    const probe = document.createElement('span');
    probe.style.color = document.querySelector('meta[name="theme-color"]')?.getAttribute('content') ?? '';
    document.body.appendChild(probe);
    const meta = getComputedStyle(probe).color;
    probe.remove();
    return { meta, ground: getComputedStyle(document.body).backgroundColor };
  });
}

test('#298: wide figures, a themed title bar, a centred week strip and section-style finished tasks', async ({ page, account }) => {
  await page.setViewportSize(desktop);
  await stubNbp(page, { EUR: 4.4 });
  await signIn(page, account);
  const device = await anotherDevice(page);
  const budgetId = await createBudgetOn(device, `Household ${account.suffix}`);
  await startBalanceOn(device, budgetId, utcToday(), [
    { name: 'Wallet', type: 'Cash', amount: 1200 },
    { name: 'Euro savings', type: 'Savings', amount: 1000, currency: 'EUR', rate: 4.2 },
  ]);
  await createArea(page, `Home ${account.suffix}`);
  await syncNow(page);
  const listId = randomUUID();
  await device.send('CreateTaskList', { listId, areaId: await idOf(device, 'areas', `Home ${account.suffix}`), name: 'Chores', kind: 0 });
  await createTasksOn(device, listId, [{ name: 'Water the plants' }, { name: 'Take out the bins', completed: true }]);
  await syncNow(page);

  await test.step('the balance figures beside the chart are wide enough to read', async () => {
    await page.goto(`/budgets/${budgetId}`);
    await showView(page, 'Balance');
    for (const label of ['Net worth', 'At NBP today', 'Currency difference']) {
      expect((await box(figure(page, label))).width, label).toBeGreaterThanOrEqual(120);
    }
  });

  await test.step('the title bar colour follows the theme', async () => {
    let colours = await themeColor(page);
    expect(colours.meta).toBe(colours.ground);
    await goTo(page, 'Settings');
    await chooseTheme(page, 'Dark');
    await expect.poll(async () => {
      colours = await themeColor(page);
      return colours.meta === colours.ground;
    }).toBe(true);
    await chooseTheme(page, 'Light');
  });

  await test.step('the week strip sits in the middle of the My Day heading', async () => {
    await goTo(page, 'My Day');
    const first = await box(page.getByRole('button', { name: 'Previous week', exact: true }).filter({ visible: true }));
    const last = await box(page.getByRole('button', { name: 'Next week', exact: true }).filter({ visible: true }));
    const main = await box(page.getByRole('main'));
    const stripCentre = (first.x + last.x + last.width) / 2;
    const mainCentre = main.x + main.width / 2;
    expect(Math.abs(stripCentre - mainCentre)).toBeLessThan(40);
  });

  await test.step('completed tasks sit under a section heading that folds them away', async () => {
    const completed = page.getByRole('button', { name: /^Completed\s*1$/ });
    await expect(completed).toHaveAttribute('aria-expanded', 'false');
    await expect(page.getByText('Take out the bins', { exact: true })).toHaveCount(0);
    await completed.click();
    await expect(completed).toHaveAttribute('aria-expanded', 'true');
    await expect(page.getByText('Take out the bins', { exact: true })).toBeVisible();
    await expect(page.getByRole('heading', { level: 2, name: /^Completed/ })).toBeVisible();
  });
});

test('#298: desktop pages put their actions in the heading, and My Day keeps tasks and schedule side by side', async ({ page, account }) => {
  await page.setViewportSize(narrowDesktop);
  await signIn(page, account);
  const device = await anotherDevice(page);
  const household = await createBudgetOn(device, `Household ${account.suffix}`);
  const holiday = await createBudgetOn(device, `Holiday ${account.suffix}`);
  await recordOn(device, household, [{ kind: 'expense', name: 'Bread', category: 'Food', amount: 6, date: utcToday() }]);
  await startBalanceOn(device, household, utcToday(), [{ name: 'Wallet', type: 'Cash', amount: 100 }]);
  const goalId = await createGoalOn(device, `Read more ${account.suffix}`);
  await createArea(page, `Home ${account.suffix}`);
  await syncNow(page);
  const listId = randomUUID();
  await device.send('CreateTaskList', { listId, areaId: await idOf(device, 'areas', `Home ${account.suffix}`), name: 'Chores', kind: 0 });
  await syncNow(page);

  await test.step('no page floats a round add button on a desktop', async () => {
    const checks: Array<[string, string[], string[]]> = [
      ['/inbox', ['Capture'], []],
      ['/goals', ['Add goal'], []],
      [`/goals/${goalId}`, [], ['Edit goal', 'Delete goal']],
      [`/lists/${listId}`, ['Add task'], ['Edit list', 'Delete list']],
      [`/budgets/${household}/balance`, ['Add holding'], ['Delete month']],
    ];
    for (const [path, buttons, menu] of checks) {
      await page.goto(path);
      for (const name of buttons) {
        await expect(pageActions(page).getByRole('button', { name, exact: true }), `${path} ${name}`).toBeVisible();
      }
      if (menu.length > 0) {
        await pageActions(page).getByRole('button', { name: 'More actions', exact: true }).click();
        for (const name of menu) {
          await expect(page.getByRole('menuitem', { name, exact: true }), `${path} ${name}`).toBeVisible();
        }
        await page.keyboard.press('Escape');
      }
      expect(await floatingButtons(page), path).toBe(0);
    }
    await page.getByRole('link', { name: `Home ${account.suffix}`, exact: true }).first().click();
    await expect(pageActions(page).getByRole('button', { name: 'New list', exact: true })).toBeVisible();
  });

  await test.step('at 1280px the budget and goal tiles sit beside the quick actions, above tasks and schedule', async () => {
    await goTo(page, 'My Day');
    const actions = await box(page.getByRole('group', { name: 'Quick actions', exact: true }));
    const budgetTile = await box(page.getByRole('region', { name: `Household ${account.suffix}`, exact: true }));
    const schedule = await box(page.getByRole('region', { name: 'Schedule', exact: true }));
    const anyTime = await box(page.getByRole('region', { name: /^Today, any time$/ }));
    expect(budgetTile.y).toBeLessThan(schedule.y);
    expect(Math.abs(budgetTile.y - actions.y)).toBeLessThan(40);
    expect(Math.abs(anyTime.width - schedule.width)).toBeLessThan(40);
    expect(anyTime.width).toBeGreaterThan(380);
  });

  await test.step('a new expense can go to another budget', async () => {
    await page.getByRole('group', { name: 'Quick actions', exact: true }).getByRole('button', { name: 'Expense' }).click();
    const form = panel(page);
    const budget = form.getByRole('combobox', { name: 'Budget', exact: true });
    await expect(budget).toHaveValue(`Household ${account.suffix}`);
    await pickOption(page, budget, `Holiday ${account.suffix}`);
    await form.getByRole('textbox', { name: 'Name', exact: true }).fill('Sunscreen');
    const category = form.getByRole('combobox', { name: 'Category', exact: true });
    await category.fill('Food');
    await page.getByRole('option', { name: 'Food', exact: true }).first().click();
    await form.getByRole('spinbutton', { name: 'Amount', exact: true }).fill('35');
    await savePanel(page);
    await expect(form).toHaveCount(0);
    await page.goto(`/budgets/${holiday}/entries`);
    await expect(page.getByText('Sunscreen', { exact: true })).toBeVisible();
    await page.goto(`/budgets/${household}/entries`);
    await expect(page.getByText('Bread', { exact: true })).toBeVisible();
    await expect(page.getByText('Sunscreen', { exact: true })).toHaveCount(0);
  });

});
