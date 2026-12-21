import { expect, test } from '../fixtures/accounts';
import {
  accountChips, breakdownFigure, dollarAccount, openAccount, openInvestments, openXtbImport, plansAccount, showAllFigures, stubNbpSeries,
  stubQuotes, tradesAccount, xtbDollarStatement, xtbProductStatement,
} from '../helpers/investments';
import { confirm } from '../helpers/panels';
import { signIn } from '../helpers/sign-in';

test.use({ serviceWorkers: 'block' });

test('an XTB file with a second product feeds two new accounts, and the account stats show money put in, moved between own accounts, and the realized result; a USD account adds its value in PLN', async ({ page, account }) => {
  const tradesName = `My Trades ${tradesAccount}`;
  const plansName = `Investment Plans ${plansAccount}`;

  await signIn(page, account);
  await stubQuotes(page);

  await test.step('the preview groups the rows per target account and proposes an account for each product', async () => {
    await openXtbImport(page);
    await page.locator('input[type=file]').setInputFiles(xtbProductStatement());
    await expect(page.getByText(`Account ${tradesAccount} · 8 rows`)).toBeVisible();
    await expect(page.getByText('Errors · 0')).toBeVisible();
    const received = page.getByRole('row', { name: /Shares received/ });
    await expect(received).toContainText('NWC.PL');
    await expect(received).toContainText('KPA.PL spinoff');
    await expect(page.getByText(`No account has number ${tradesAccount} yet.`)).toBeVisible();
    await expect(page.getByText(`No account has number ${plansAccount} yet.`)).toBeVisible();
    const names = page.getByRole('textbox', { name: 'Name' });
    await expect(names).toHaveCount(2);
    await expect(names.nth(0)).toHaveValue(tradesName);
    await expect(names.nth(1)).toHaveValue(plansName);
    await expect(page.getByText('Rows: 7', { exact: true })).toBeVisible();
    await expect(page.getByText('Rows: 2', { exact: true })).toBeVisible();
  });

  await test.step('the import creates both accounts, and the Investment Plans account holds its own position', async () => {
    await page.getByRole('button', { name: 'Create account and import 9 operations' }).click();
    await expect(page).toHaveURL(/\/investments(\/[0-9a-f-]{36})?$/);
    await openInvestments(page);
    await expect(accountChips(page).getByRole('link', { name: tradesName, exact: true })).toBeVisible();
    await openAccount(page, plansName);
    await expect(page.getByRole('button', { name: /^ZTA\.PL / })).toBeVisible();
    await expect(page.getByRole('button', { name: /^KPA\.PL / })).toHaveCount(0);
    await showAllFigures(page);
    await expect(breakdownFigure(page, 'Moved in')).toContainText('1,000.00 PLN');
    await expect(breakdownFigure(page, 'Put in')).toContainText(/(^|\s)0\.00 PLN/);
  });

  await test.step('the trading account counts the conversion as taken out, the subaccount transfer as moved out, and nets its sale', async () => {
    await openAccount(page, tradesName);
    await expect(breakdownFigure(page, 'Realized result')).toContainText('274.99 PLN');
    await showAllFigures(page);
    await expect(breakdownFigure(page, 'Put in')).toContainText('4,000.00 PLN');
    await expect(breakdownFigure(page, 'Taken out')).toContainText(/(^|\s)400\.00 PLN/);
    await expect(breakdownFigure(page, 'Moved out')).toContainText('1,000.00 PLN');
  });

  await test.step('the closed positions line opens the sold-out instruments with their realized result', async () => {
    const toggle = page.getByRole('button', { name: /^Closed positions/ });
    await expect(toggle).toHaveAttribute('aria-expanded', 'false');
    await toggle.click();
    await expect(toggle).toHaveAttribute('aria-expanded', 'true');
    const kappa = page.getByRole('button', { name: /^KPA\.PL / });
    await expect(kappa).toContainText('+100.00');
    await expect(kappa).toContainText('+20.0%');
    await expect(page.getByRole('button', { name: /^NWC\.PL / })).toContainText('+174.99');
    await kappa.click();
    await expect(page.getByRole('cell', { name: '600.00 PLN', exact: true })).toBeVisible();
  });

  await test.step('a USD account shows a second line in the default currency under its value, and a PLN account shows none', async () => {
    await stubNbpSeries(page, { USD: 4 });
    await openXtbImport(page);
    await page.locator('input[type=file]').setInputFiles(xtbDollarStatement());
    await expect(page.getByText(`Account ${dollarAccount} · 1 rows`)).toBeVisible();
    await expect(page.getByText('The file says this account is in this currency.')).toBeVisible();
    await expect(page.getByText('Errors · 0')).toBeVisible();
    await page.getByRole('button', { name: 'Create account and import 1 operation' }).click();
    await expect(page).toHaveURL(/\/investments(\/[0-9a-f-]{36})?$/);

    const summaryValue = () => page.getByRole('group', { name: 'Summary' }).getByRole('group', { name: 'Value', exact: true });
    await openAccount(page, `My Trades ${dollarAccount}`);
    await expect(page.getByText('USD · XTB', { exact: true }).filter({ visible: true })).toBeVisible();
    const dollarValue = summaryValue();
    await expect(dollarValue).toContainText('100.00 USD');
    await expect(dollarValue.getByText('≈ 400.00 PLN', { exact: true })).toBeVisible();

    await openAccount(page, plansName);
    const plnValue = summaryValue();
    await expect(plnValue).toContainText('PLN');
    await expect(plnValue.getByText(/^≈ /)).toHaveCount(0);
  });

  await test.step('All accounts sums up the currency exchange: the PLN to USD conversion counts once, at its average rate', async () => {
    await openInvestments(page);
    const exchange = page.getByRole('region', { name: 'Currency exchange' });
    await expect(exchange).toContainText('USD · bought 100.00 for 400.00 PLN · avg 4.0000');
    await expect(exchange).toContainText('left from conversions 100.00 · NBP today 4.0000');
    await expect(exchange).toContainText('1 conversion');
  });

  await test.step('deleting an account asks first with its operation count, lands on All accounts, and the account is gone', async () => {
    await openInvestments(page, '/investments/accounts');
    const card = page.getByRole('group', { name: plansName });
    await card.getByRole('button', { name: 'Actions' }).click();
    await page.getByRole('menuitem', { name: 'Delete' }).click();
    await expect(page.getByRole('dialog')).toContainText(`Delete ${plansName}? Its 2 operations will be removed. This can’t be undone.`);
    await confirm(page, 'Delete');
    await expect(page).toHaveURL(/\/investments$/);
    await expect(accountChips(page).getByRole('link', { name: plansName, exact: true })).toHaveCount(0);
  });
});
