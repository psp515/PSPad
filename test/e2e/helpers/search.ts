import { expect, Locator, Page } from '@playwright/test';
import { escapeRegExp } from './text';

export type SearchGroup =
  'Areas' | 'Lists' | 'Tasks' | 'Goals' | 'Budgets' | 'Portfolio' | 'Reference items' | 'Inbox' | 'Habits' | 'Budget entries';

export function searchField(page: Page): Locator {
  return page.getByRole('combobox', { name: 'Search', exact: true }).filter({ visible: true });
}

export function searchGroup(page: Page, group: SearchGroup): Locator {
  return page.getByRole('region', { name: new RegExp(`^${escapeRegExp(group)} ?\\d*$`) });
}

export function searchHit(scope: Page | Locator, name: string): Locator {
  return scope.getByRole('option', { name });
}

export async function searchFor(page: Page, text: string) {
  await searchField(page).fill(text);
  await expect(page).toHaveURL(new RegExp(`/search\\?q=${escapeRegExp(encodeURIComponent(text))}(&|$)`));
}

export function showFinished(page: Page): Locator {
  return page.getByRole('button', { name: 'Show finished', exact: true });
}
