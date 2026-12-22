import { Locator, Page } from '@playwright/test';

export function foldToggle(scope: Page | Locator, title: 'Completed' | 'Skipped', count: number): Locator {
  return scope.getByRole('button', { name: new RegExp(`^${title}\\s*${count}$`) });
}
