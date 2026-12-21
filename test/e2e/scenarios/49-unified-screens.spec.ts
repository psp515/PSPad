import { Page } from '@playwright/test';
import { expect, test } from '../fixtures/accounts';
import { goTo } from '../helpers/nav';
import { bottomNav, desktopViewport, phoneViewport } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';

type Box = { x: number; y: number; width: number; height: number };

function intersects(a: Box, b: Box) {
  return a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height;
}

async function myDayParts(page: Page) {
  const myDay = bottomNav(page).getByRole('link', { name: 'My Day', exact: true });
  return myDay.evaluate((link) => {
    const rect = (element: Element) => {
      const box = element.getBoundingClientRect();
      return { x: box.x, y: box.y, width: box.width, height: box.height };
    };
    const circle = link.querySelector('button')!;
    const label = [...link.querySelectorAll('span')].find((span) => span.children.length === 0 && span.textContent?.trim() === 'My Day')!;
    return { circle: rect(circle), label: rect(label) };
  });
}

const ring = 4;

for (const viewport of [phoneViewport, { width: 360, height: 780 }]) {
  test(`the phone bottom bar at ${viewport.width}px keeps the My Day label clear of its circle and the active pill`, async ({ page, account }) => {
    await signIn(page, account);
    await page.setViewportSize(viewport);
    await page.goto('/budgets');
    await expect(page.getByRole('heading', { name: 'Budgets', exact: true })).toBeVisible();
    const active = bottomNav(page).getByRole('link', { name: 'Budgets', exact: true });
    await expect(active).toHaveAttribute('aria-current', 'page');

    const { circle, label } = await myDayParts(page);
    const pill = (await active.boundingBox())!;
    const bar = (await bottomNav(page).boundingBox())!;

    await test.step('the 46px circle rises 16px above the bar', async () => {
      expect.soft(circle.width).toBe(46);
      expect.soft(Math.abs(bar.y - circle.y - 16)).toBeLessThanOrEqual(1);
    });

    await test.step('the My Day label sits fully under the circle and its ring', async () => {
      expect.soft(intersects(label, circle)).toBe(false);
      expect.soft(label.y).toBeGreaterThanOrEqual(circle.y + circle.height + ring + 1);
      expect.soft(label.y + label.height).toBeLessThanOrEqual(bar.y + bar.height);
    });

    await test.step('the active pill keeps 8px clear of the circle and its ring', async () => {
      expect.soft(pill.width).toBeLessThanOrEqual(64);
      expect.soft(pill.x - (circle.x + circle.width)).toBeGreaterThanOrEqual(8 + ring);
    });
  });
}

test('buttons read in sentence case', async ({ page, account }) => {
  await page.setViewportSize(desktopViewport);
  await signIn(page, account);
  await goTo(page, 'Settings');
  const syncNow = page.getByRole('main').getByRole('button', { name: 'Sync now', exact: true }).filter({ hasText: /sync now/i });

  await expect(syncNow).toBeVisible();
  expect(await syncNow.evaluate((button) => getComputedStyle(button).textTransform)).toBe('none');
  expect(await syncNow.innerText()).toBe('Sync now');
});
