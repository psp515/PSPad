import { expect, Page } from '@playwright/test';
import { openFabAction } from './panels';

export function todayChip(page: Page, value: string) {
  return page.getByText(`today ${value}`, { exact: true });
}

export async function openPointsFromMyDay(page: Page) {
  await page.getByRole('button', { name: 'Points', exact: true }).or(page.getByRole('link', { name: 'Points', exact: true })).first().click();
  await expect(page.getByRole('heading', { name: 'Points', exact: true })).toBeVisible();
}

export async function addHabit(page: Page, name: string, points: string, showOnMyDay: boolean) {
  await page.getByRole('button', { name: 'New habit' }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Name', { exact: true }).fill(name);
  await dialog.getByLabel(/^Points per tick/).fill(points);
  await dialog.getByRole('switch', { name: 'Show on My Day' }).setChecked(showOnMyDay);
  await dialog.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('dialog')).toBeHidden();
  await expect(page.getByRole('button', { name: `Edit habit ${name}` })).toBeVisible();
}

export async function openHabitSheet(page: Page) {
  await openFabAction(page, 'Tick a habit');
}

export async function tickHabit(page: Page, name: string) {
  await page.getByRole('button', { name: `Tick ${name}` }).click();
}

export async function enterPoints(page: Page, button: 'Spend' | 'Pay off', points: number) {
  await page.getByRole('button', { name: button, exact: true }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Points', { exact: true }).fill(String(points));
  await dialog.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('dialog')).toBeHidden();
}

export async function closeHabitSheet(page: Page) {
  await page.getByRole('dialog').getByRole('button', { name: 'Close', exact: true }).click();
  await expect(page.getByRole('button', { name: /^Tick / })).toHaveCount(0);
}

export function plusTile(page: Page) {
  return page.getByRole('group', { name: 'Plus · to spend' });
}
