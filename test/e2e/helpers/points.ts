import { expect, Page } from '@playwright/test';
import { openInApp } from './nav';
import { shellMenu } from './shell';
import { escapeRegExp } from './text';

export function taskOption(page: Page, task: string) {
  return page.getByRole('dialog').getByRole('option', { name: new RegExp(`^${escapeRegExp(task)} · `) });
}

export function habitsCard(page: Page) {
  return page.getByRole('region', { name: 'Habits', exact: true });
}

export function cardResult(page: Page, value: string) {
  return habitsCard(page).getByText(`today ${value}`, { exact: true });
}

export function dayResult(page: Page, value: string) {
  return page.getByText(`Today ${value}`, { exact: true });
}

export async function openHabitsPage(page: Page) {
  const link = shellMenu(page).getByRole('link', { name: 'Habits', exact: true });
  if (await link.isVisible()) {
    await link.click();
  } else {
    await openInApp(page, '/habits');
  }
  await expect(page.getByRole('heading', { name: 'Habits', exact: true })).toBeVisible();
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

export async function tickHabit(page: Page, name: string) {
  await page.getByRole('button', { name: `Tick ${name}` }).click();
}

export async function openLinkTask(page: Page) {
  await page.getByRole('button', { name: 'Link a task', exact: true }).click();
  const dialog = page.getByRole('dialog');
  await expect(dialog).toBeVisible();
  return dialog;
}

export async function linkTask(page: Page, search: string, task: string, points: string) {
  const dialog = await openLinkTask(page);
  await expect(dialog.getByRole('button', { name: /^Link / })).toBeDisabled();
  await dialog.getByLabel('Search tasks').fill(search);
  await taskOption(page, task).click();
  await dialog.getByRole('checkbox', { name: points, exact: true }).click();
  await dialog.getByRole('button', { name: `Link ${points}`, exact: true }).click();
  await expect(dialog).toBeHidden();
}

export function pointsTile(page: Page) {
  return page.getByRole('region', { name: 'Points', exact: true });
}

export async function openPointsMenu(page: Page) {
  await pointsTile(page).getByRole('button', { name: 'Points actions', exact: true }).click();
}

export async function enterPoints(page: Page, action: 'Spend' | 'Pay back' | 'Add entry', points: number) {
  await openPointsMenu(page);
  await page.getByRole('menuitem', { name: action, exact: true }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Points', { exact: true }).fill(String(points));
  await dialog.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('dialog')).toBeHidden();
}

export function toSpendFigure(page: Page) {
  return pointsTile(page).getByRole('group', { name: 'To spend', exact: true });
}

export function owedFigure(page: Page) {
  return pointsTile(page).getByRole('group', { name: 'Owed', exact: true });
}

export function linkedTasks(page: Page) {
  return page.getByRole('region', { name: 'Tasks that earn points', exact: true });
}
