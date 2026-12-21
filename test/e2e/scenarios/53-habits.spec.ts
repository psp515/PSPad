import { Locator, Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import {
  addHabit, enterPoints, linkedTasks, openHabitsPage, openPointsMenu, owedFigure, pointsTile, tickHabit, toSpendFigure,
} from '../helpers/points';
import { desktopViewport, phoneViewport } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';

async function paletteColour(page: Page, variable: string) {
  return page.evaluate((name) => {
    const probe = document.createElement('span');
    probe.style.color = `var(${name})`;
    document.body.appendChild(probe);
    const colour = getComputedStyle(probe).color;
    probe.remove();
    return colour;
  }, variable);
}

async function valueColour(figure: Locator) {
  return figure.evaluate((group) => getComputedStyle(group.children[1]).color);
}

function subline(page: Page, text: string) {
  return page.getByText(text, { exact: true }).filter({ visible: true });
}

function habitsList(page: Page) {
  return page.getByRole('region', { name: 'Habits', exact: true });
}

function history(page: Page) {
  return page.getByRole('region', { name: 'History', exact: true });
}

function dailyScore(page: Page) {
  return page.getByRole('region', { name: 'Daily score', exact: true });
}

test('the Habits page ticks habits from open rows, keeps points in one tile and shows the last week', async ({ page, account }) => {
  const water = `Water ${account.suffix}`;
  const scrolling = `Doomscrolling ${account.suffix}`;

  await page.setViewportSize(desktopViewport);
  await signIn(page, account);

  await test.step('the header is a drawer destination: title, today subline, no back arrow', async () => {
    await openHabitsPage(page);
    await expect(subline(page, 'Today 0 · resets at midnight')).toBeVisible();
    await expect(page.getByRole('main').getByRole('link', { name: 'Back', exact: true })).toHaveCount(0);
    await expect(page.getByRole('main').getByRole('button', { name: 'New entry', exact: true })).toHaveCount(0);
  });

  await test.step('the daily score is one sentence until two days have a score, and the range is a set of chips', async () => {
    await expect(dailyScore(page).getByText('Your daily score appears after the first day closes.', { exact: true })).toBeVisible();
    await expect(dailyScore(page).getByRole('img', { name: 'Daily score' })).toHaveCount(0);
    const ranges = dailyScore(page).getByRole('group', { name: 'Chart range', exact: true });
    await expect(ranges.getByRole('button', { name: '14 days', pressed: true })).toBeVisible();
    await ranges.getByRole('button', { name: '30 days', exact: true }).click();
    await expect(ranges.getByRole('button', { name: '30 days', pressed: true })).toBeVisible();
    await expect(ranges.getByRole('button', { name: '14 days', pressed: false })).toBeVisible();
  });

  await test.step('New habit and Link a task are the last rows of their lists', async () => {
    await expect(habitsList(page).getByRole('button').last()).toHaveAccessibleName('New habit');
    await expect(linkedTasks(page).getByRole('button').last()).toHaveAccessibleName('Link a task');
    await addHabit(page, water, '2', true);
    await addHabit(page, scrolling, '-3', false);
    await expect(habitsList(page).getByRole('heading', { level: 2 })).toHaveText(/^Habits\s*2$/);
    await expect(habitsList(page).getByRole('button').last()).toHaveAccessibleName('New habit');
  });

  await test.step('each habit row has one outlined round tick on the left that stays outlined once ticked', async () => {
    const tick = page.getByRole('button', { name: `Tick ${water}`, exact: true });
    const edit = page.getByRole('button', { name: `Edit habit ${water}`, exact: true });
    await expect(edit).toContainText('not yet today');
    await expect(page.getByRole('button', { name: `Edit habit ${scrolling}`, exact: true })).toContainText('not today');
    const tickBox = (await tick.boundingBox())!;
    const editBox = (await edit.boundingBox())!;
    expect(tickBox.x + tickBox.width).toBeLessThanOrEqual(editBox.x);
    expect(Math.round(tickBox.width)).toBe(Math.round(tickBox.height));
    expect(await tick.evaluate((button) => getComputedStyle(button).borderRadius)).toBe('50%');

    await tickHabit(page, water);
    await expect(page.getByText(`Saved: ${water} +2`)).toBeVisible();
    await expect(edit).toContainText('today 1×');
    await expect(subline(page, 'Today +2 · resets at midnight')).toBeVisible();
    const primary = await paletteColour(page, '--mud-palette-primary');
    await page.mouse.move(0, 0);
    await expect.poll(() => tick.evaluate((button) => getComputedStyle(button).borderTopWidth)).toBe('1px');
    expect(await tick.evaluate((button) => getComputedStyle(button).backgroundColor)).not.toBe(primary);
    expect(await tick.evaluate((button) => getComputedStyle(button).color)).toBe(primary);
  });

  await test.step('the Points tile holds To spend and Owed as figures, never in the accent, and its menu holds the entries', async () => {
    await expect(toSpendFigure(page)).toHaveText(/^To spend\s*0\s*earned, not spent$/);
    await expect(owedFigure(page)).toHaveText(/^Owed\s*0\s*pay back with points$/);
    const primary = await paletteColour(page, '--mud-palette-primary');
    const ink = await paletteColour(page, '--mud-palette-text-primary');
    expect(await valueColour(toSpendFigure(page))).not.toBe(primary);
    expect(await valueColour(owedFigure(page))).toBe(ink);

    await openPointsMenu(page);
    await expect(page.getByRole('menuitem')).toHaveText(['Spend', 'Pay back', 'Add entry']);
    await page.keyboard.press('Escape');
    await expect(page.getByRole('menuitem')).toHaveCount(0);

    await enterPoints(page, 'Add entry', 4);
    await expect(subline(page, 'Today +6 · resets at midnight')).toBeVisible();
    await enterPoints(page, 'Spend', 1);
    await expect(toSpendFigure(page)).toHaveText(/^To spend\s*−1\s*earned, not spent$/);
  });

  await test.step('history lists today as open rows with each entry deletable', async () => {
    await expect(history(page).getByRole('heading', { level: 2 })).toHaveText(/^History\s*last 7 days$/);
    await expect(history(page).getByText('Today', { exact: true })).toBeVisible();
    await expect(history(page).getByText('3 entries · open until midnight', { exact: true })).toBeVisible();
    await expect(history(page).getByRole('button', { name: `Delete entry ${water}`, exact: true })).toBeVisible();
    await expect(history(page).getByRole('button', { name: 'Show older', exact: true })).toHaveCount(0);
    await history(page).getByRole('button', { name: 'Delete entry Spend points', exact: true }).click();
    await expect(toSpendFigure(page)).toHaveText(/^To spend\s*0\s*earned, not spent$/);
    await expect(history(page).getByText('2 entries · open until midnight', { exact: true })).toBeVisible();
  });

  await test.step('from 1280px the tiles sit in a 320px side column right of the lists', async () => {
    const tile = (await pointsTile(page).boundingBox())!;
    const list = (await habitsList(page).boundingBox())!;
    expect(Math.round(tile.width)).toBe(320);
    expect(tile.x).toBeGreaterThanOrEqual(list.x + list.width);
    expect(Math.abs(tile.y - list.y)).toBeLessThanOrEqual(24);
    const score = (await dailyScore(page).boundingBox())!;
    expect(score.y).toBeGreaterThan(tile.y + tile.height);
  });

  await test.step('on a phone the Points tile comes first, then the habits', async () => {
    await page.setViewportSize(phoneViewport);
    await expect(pointsTile(page)).toBeVisible();
    const tile = (await pointsTile(page).boundingBox())!;
    const list = (await habitsList(page).boundingBox())!;
    expect(tile.y + tile.height).toBeLessThanOrEqual(list.y);
    expect(tile.width).toBeLessThanOrEqual(phoneViewport.width);
    const score = (await dailyScore(page).boundingBox())!;
    const historyBox = (await history(page).boundingBox())!;
    expect(score.y).toBeGreaterThan(list.y);
    expect(historyBox.y).toBeGreaterThan(score.y);
  });
});
