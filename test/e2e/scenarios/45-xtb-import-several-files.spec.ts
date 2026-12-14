import { Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import {
  openInvestments, plansAccount, stubQuotes, tradesAccount, xtbAccount, xtbProductStatement, xtbStatement,
} from '../helpers/investments';
import { shellMenu } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';

test.use({ serviceWorkers: 'block' });

async function openImport(page: Page) {
  await openInvestments(page);
  await shellMenu(page).getByRole('link', { name: 'Import from XTB' }).click();
  await expect(page.getByRole('heading', { name: 'Import from XTB', exact: true })).toBeVisible();
}

test('several XTB files import at once, each with its own preview, and a second file for the same account is refused', async ({ page, account }) => {
  await signIn(page, account);
  await stubQuotes(page);

  await test.step('two files for two accounts show two previews and one Import button for all their operations', async () => {
    await openImport(page);
    await page.locator('input[type=file]').setInputFiles([xtbStatement('ike.xlsx'), xtbProductStatement('trades.xlsx')]);
    await expect(page.getByText('ike.xlsx', { exact: true })).toBeVisible();
    await expect(page.getByText('trades.xlsx', { exact: true })).toBeVisible();
    await expect(page.getByText(`Account ${xtbAccount} · 5 rows`)).toBeVisible();
    await expect(page.getByText(`Account ${tradesAccount} · 8 rows`)).toBeVisible();
    await expect(page.getByText('To import · 4')).toBeVisible();
    await expect(page.getByText('To import · 9')).toBeVisible();
    await expect(page.getByRole('textbox', { name: 'Name' })).toHaveCount(3);
    await expect(page.getByRole('button', { name: 'Remove ike.xlsx' })).toBeVisible();
    await expect(page.getByRole('button', { name: /^(Create account and import|Import) \d+ operations?$/ })).toHaveCount(1);
  });

  await test.step('Import brings in both files and goes back to Investments with every account', async () => {
    await page.getByRole('button', { name: 'Create account and import 13 operations' }).click();
    await expect(page).toHaveURL(/\/investments$/);
    await expect(page.getByRole('heading', { name: 'Investments', exact: true })).toBeVisible();
    const accounts = page.getByRole('navigation', { name: 'Accounts' });
    await expect(accounts.getByRole('link', { name: new RegExp(`^My Trades ${tradesAccount}`) })).toBeVisible();
    await expect(accounts.getByRole('link', { name: new RegExp(`^Investment Plans ${plansAccount}`) })).toBeVisible();
    await accounts.getByRole('link', { name: new RegExp(`^IKE ${xtbAccount}`) }).click();
    await expect(page.getByRole('button', { name: /^ACM\.PL / })).toBeVisible();
    await accounts.getByRole('link', { name: new RegExp(`^Investment Plans ${plansAccount}`) }).click();
    await expect(page.getByRole('button', { name: /^ZTA\.PL / })).toBeVisible();
  });

  await test.step('picking again adds to the list, a second file for the same account is refused, and removing the first lets it in', async () => {
    await openImport(page);
    const picker = page.locator('input[type=file]');
    await picker.setInputFiles(xtbStatement('first.xlsx'));
    await expect(page.getByText(`Account ${xtbAccount} · 5 rows`)).toBeVisible();
    await expect(page.getByText('Already imported · 4')).toBeVisible();
    await picker.setInputFiles(xtbStatement('second.xlsx'));
    await expect(page.getByText('second.xlsx', { exact: true })).toBeVisible();
    await expect(page.getByText('This account is already in the list.')).toBeVisible();
    await page.getByRole('button', { name: 'Remove first.xlsx' }).click();
    await expect(page.getByText('first.xlsx', { exact: true })).toHaveCount(0);
    await expect(page.getByText('This account is already in the list.')).toHaveCount(0);
    await expect(page.getByText(`Account ${xtbAccount} · 5 rows`)).toBeVisible();
    await expect(page.getByRole('button', { name: 'Import 0 operations' })).toBeDisabled();
  });

  await test.step('more than ten files at once are refused past the limit', async () => {
    await page.locator('input[type=file]').setInputFiles(
      Array.from({ length: 10 }, (_, index) => xtbStatement(`copy-${index + 1}.xlsx`)));
    await expect(page.getByText('At most 10 files can be imported at once.')).toBeVisible();
    await expect(page.getByText('copy-9.xlsx', { exact: true })).toBeVisible();
    await expect(page.getByText('copy-10.xlsx', { exact: true })).toHaveCount(0);
  });
});
