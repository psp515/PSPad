import { randomUUID } from 'node:crypto';
import { Locator, Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import { anotherDevice, idOf } from '../helpers/api';
import { createArea } from '../helpers/areas';
import { createBudget } from '../helpers/budgets';
import { addDays, isoDate, utcToday } from '../helpers/dates';
import { createList } from '../helpers/lists';
import { goTo } from '../helpers/nav';
import { closePanel, panel } from '../helpers/panels';
import { bottomNav, phoneViewport, shellMenu } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';
import { createTasksOn } from '../helpers/tasks';
import { daySection, goToMyDay, quickActions, weekDay } from '../helpers/today';

const desktop = { width: 1440, height: 900 };
const tablet = { width: 1100, height: 800 };

function mainNav(page: Page) {
  return page.getByRole('navigation', { name: 'Main', exact: true }).filter({ visible: true });
}

async function rgb(page: Page, color: string) {
  return page.evaluate((value) => {
    const probe = document.createElement('span');
    probe.style.color = value.trim();
    document.body.appendChild(probe);
    const resolved = getComputedStyle(probe).color;
    probe.remove();
    return resolved;
  }, color);
}

async function rootVariable(page: Page, name: string) {
  return page.evaluate((variable) => getComputedStyle(document.documentElement).getPropertyValue(variable), name);
}

async function setDarkTheme(page: Page) {
  await goTo(page, 'Settings');
  await page.getByRole('combobox', { name: 'Theme' }).click();
  await page.getByRole('option', { name: 'Dark', exact: true }).click();
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
}

test('the desktop drawer groups Money and Areas and lists no budgets', async ({ page, account }) => {
  await page.setViewportSize(desktop);
  await signIn(page, account);
  const budget = `Household ${account.suffix}`;
  await createBudget(page, budget);
  const nav = shellMenu(page);

  await test.step('a created budget is not listed in the drawer', async () => {
    await expect(nav.getByRole('link', { name: budget })).toHaveCount(0);
  });

  await test.step('Money links sit in the drawer', async () => {
    await expect(nav.getByRole('link', { name: /^Budgets( \d+)?$/ })).toBeVisible();
    await expect(nav.getByRole('link', { name: 'Portfolio', exact: true })).toBeVisible();
  });

  await test.step('the Areas group ends with New area', async () => {
    await expect(nav.getByRole('link', { name: 'New area', exact: true }).or(nav.getByRole('button', { name: 'New area', exact: true }))).toBeVisible();
  });

  await test.step('Budgets and Portfolio open their pages', async () => {
    await nav.getByRole('link', { name: /^Budgets( \d+)?$/ }).click();
    await expect(page).toHaveURL(/\/budgets$/);
    await expect(page.getByRole('heading', { name: 'Budgets', exact: true })).toBeVisible();
    const active = nav.getByRole('link', { name: /^Budgets( \d+)?$/ });
    const fill = await active.evaluate((link) => getComputedStyle(link).backgroundColor);
    expect(fill).toBe(await rgb(page, await rootVariable(page, '--mud-palette-primary')));
    await nav.getByRole('link', { name: 'Portfolio', exact: true }).click();
    await expect(page).toHaveURL(/\/investments$/);
  });

  await test.step('the Areas and Money labels share one colour', async () => {
    const colour = (label: Locator) => label.evaluate((element) => getComputedStyle(element).color);
    const areas = nav.getByRole('link', { name: /^Areas/ });
    const money = nav.getByText('Money', { exact: true });
    expect(await colour(areas)).toBe(await colour(money));
  });
});

test('a tablet shows an icon rail instead of the drawer', async ({ page, account }) => {
  await page.setViewportSize(tablet);
  await signIn(page, account);
  const nav = mainNav(page);

  await test.step('every destination is a rail link', async () => {
    for (const name of ['My Day', 'Goals', 'Habits', 'Statistics', 'Budgets', 'Portfolio', 'Areas', 'Settings']) {
      await expect(nav.getByRole('link', { name, exact: true })).toBeVisible();
    }
    await expect(nav.getByRole('link', { name: /^Inbox( \d+)?$/ })).toBeVisible();
  });

  await test.step('the drawer text labels are hidden', async () => {
    await expect(shellMenu(page).getByText('Money', { exact: true })).toBeHidden();
  });

  await test.step('the rail is 76px wide and the page starts beside it', async () => {
    const rail = await page.getByRole('complementary').filter({ has: nav }).boundingBox();
    expect(rail!.width).toBe(76);
    expect((await page.getByRole('main').boundingBox())!.x).toBe(76);
  });

  await test.step('at 960px the rail still shows', async () => {
    await page.setViewportSize({ width: 960, height: 800 });
    await expect(nav.getByRole('link', { name: 'Settings', exact: true })).toBeVisible();
    await expect.poll(async () => (await page.getByRole('main').boundingBox())!.x).toBe(76);
  });

  await test.step('at 1280px the full drawer replaces the rail', async () => {
    await page.setViewportSize({ width: 1280, height: 800 });
    await expect(shellMenu(page).getByText('Money', { exact: true })).toBeVisible();
    await expect(nav).toHaveCount(0);
    await page.setViewportSize(tablet);
  });

  await test.step('the avatar opens the account drawer with App info', async () => {
    await nav.getByRole('button', { name: 'Account', exact: true }).click();
    await expect(shellMenu(page).getByRole('link', { name: 'App info', exact: true })).toBeInViewport();
  });
});

test('the phone bottom bar is a pill with a filled active link', async ({ page, account }) => {
  await signIn(page, account);
  await page.setViewportSize(phoneViewport);
  await page.goto('/budgets');
  await expect(page.getByRole('heading', { name: 'Budgets', exact: true })).toBeVisible();
  const active = bottomNav(page).getByRole('link', { name: 'Budgets', exact: true });

  await expect(active).toHaveAttribute('aria-current', 'page');
  const fill = await active.evaluate((link) => getComputedStyle(link).backgroundColor);
  expect(fill).toBe(await rgb(page, await rootVariable(page, '--mud-palette-primary')));
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
  expect(overflow).toBeLessThanOrEqual(0);
  const fab = await page.getByRole('button', { name: 'New budget', exact: true }).boundingBox();
  const bar = await bottomNav(page).boundingBox();
  expect(fab!.y + fab!.height).toBeLessThan(bar!.y);
});

for (const [label, viewport] of [['desktop', desktop], ['phone', phoneViewport]] as const) {
  test(`My Day on a ${label} has inline quick actions and open rows`, async ({ page, account }) => {
    await page.setViewportSize(desktop);
    await signIn(page, account);
    await createArea(page, `Errands ${account.suffix}`);
    await createList(page, `Town ${account.suffix}`);
    const device = await anotherDevice(page);
    const listId = await idOf(device, 'tasklists', `Town ${account.suffix}`);
    await createTasksOn(device, listId, [{ name: `Post a letter ${account.suffix}`, until: utcToday() }]);
    await device.dispose();
    await page.reload();
    await goToMyDay(page);
    await page.setViewportSize(viewport);

    await expect(page.getByRole('heading', { name: 'My Day', level: 1 })).toBeVisible();

    const add = page.getByRole('button', { name: 'Add task', exact: true });
    await expect(add).toHaveCount(1);
    await expect(quickActions(page).getByRole('button', { name: 'Add task', exact: true })).toHaveCount(1);
    await add.click();
    await expect(panel(page).getByText('New task', { exact: true })).toBeVisible();
    await closePanel(page);

    const pick = page.getByRole('button', { name: /^Pick a date/ });
    await expect(pick.first()).toBeVisible();
    await pick.first().click();
    await expect(page.getByRole('dialog').getByRole('button', { name: /^Next month \(/ })).toBeVisible();
    await page.keyboard.press('Escape');

    if ((page.viewportSize()?.width ?? 0) >= 960) {
      const title = (await pick.first().boundingBox())!;
      const day = (await weekDay(page, utcToday()).boundingBox())!;
      expect(day.x).toBeGreaterThan(title.x + title.width);
      expect(Math.abs(day.y + day.height / 2 - (title.y + title.height / 2))).toBeLessThan(24);
      expect(day.width).toBeLessThanOrEqual(46);
    }

    const group = daySection(page, 'anytime').getByRole('group').first();
    await expect(group.getByRole('article').first()).toBeVisible();
    await expectOpen(page, group);
  });
}

test('a narrow ledger wraps scheduled row details instead of clipping them', async ({ page, account }) => {
  await page.setViewportSize({ width: 1280, height: 800 });
  await signIn(page, account);
  await createArea(page, `Errands ${account.suffix}`);
  await createList(page, `Town ${account.suffix}`);
  const name = `Sort out the insurance renewal ${account.suffix}`;
  const device = await anotherDevice(page);
  const taskId = randomUUID();
  const stepId = randomUUID();
  await device.send('CreateTask', { taskId, listId: await idOf(device, 'tasklists', `Town ${account.suffix}`), name });
  await device.send('SetTaskDueDate', { taskId, dueOn: isoDate(utcToday()) });
  await device.send('SetTaskTime', { taskId, time: { start: '09:30:00', end: '10:15:00' } });
  await device.send('AddStep', { taskId, stepId, name: 'Compare the quotes from three insurers' });
  await device.send('SetStepDueDate', { taskId, stepId, dueOn: isoDate(addDays(utcToday(), 3)) });
  await device.dispose();
  await page.reload();
  await goToMyDay(page);

  const time = daySection(page, 'scheduled').getByRole('article', { name }).getByText('09:30–10:15', { exact: true });
  await expect(time).toBeVisible();
  const clipped = await time.evaluate((element) => [element, element.parentElement!]
    .map((box) => box.scrollWidth - box.clientWidth));
  expect(clipped).toEqual([0, 0]);
});

async function expectOpen(page: Page, group: Locator) {
  const style = await group.evaluate((element) => {
    const computed = getComputedStyle(element);
    return { border: computed.borderTopWidth, background: computed.backgroundColor, shadow: computed.boxShadow };
  });
  const ground = await page.evaluate(() => getComputedStyle(document.body).backgroundColor);
  expect(style.border).toBe('0px');
  expect([ground, 'rgba(0, 0, 0, 0)']).toContain(style.background);
  expect(style.shadow).toBe('none');
}

test('a fresh account gets the Amber palette', async ({ page, account }) => {
  await signIn(page, account);
  await setDarkTheme(page);

  expect(await rgb(page, await rootVariable(page, '--mud-palette-primary'))).toBe(await rgb(page, '#f2b84b'));
  const ground = await page.evaluate(() => getComputedStyle(document.body).backgroundColor);
  expect(ground).not.toBe('rgb(18, 18, 18)');
});
