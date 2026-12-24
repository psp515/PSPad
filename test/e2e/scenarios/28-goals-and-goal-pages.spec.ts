import { expect, test } from '../fixtures/accounts';
import { anotherDevice, idOf } from '../helpers/api';
import { createArea } from '../helpers/areas';
import { addDays, dayMonth, inThisYear, shortDate, utcToday } from '../helpers/dates';
import { addGoalAction, createGoalOn, editGoal, goalLink, goalRow, goToGoals, goToGoalsYear, linkTasksOn, openGoalMenu } from '../helpers/goals';
import { createList } from '../helpers/lists';
import { awaitNoDrawer, chooseProperty, clearProperty, closePanel, confirm, openFabAction, panel, propertyRow } from '../helpers/panels';
import { desktopViewport, phoneViewport } from '../helpers/shell';
import { signIn } from '../helpers/sign-in';
import { createTasksOn, taskRow } from '../helpers/tasks';
import { foldToggle } from '../helpers/sections';

function daysLeft(days: number): string {
  return days === 1 ? '1 day left' : `${days} days left`;
}

test('goals are listed by status and due date, the goal panel edits a goal, and a goal page tracks its tasks and pace', async ({ page, account }) => {
  const area = `Self ${account.suffix}`;
  const list = `Kitchen ${account.suffix}`;
  const bake = `Bake bread ${account.suffix}`;
  const late = `Fix the roof ${account.suffix}`;
  const later = `Learn Polish ${account.suffix}`;
  const undated = `Read more ${account.suffix}`;
  const learn = `Learn Polish well ${account.suffix}`;
  const today = utcToday();
  const lateDue = inThisYear(today, -3);
  const lateInThisYear = lateDue.getTime() === addDays(today, -3).getTime();
  const quickPicks = [/^Today/, /^Tomorrow/, /^In 2 days/];
  const daysTo = (day: Date) => Math.round((day.getTime() - today.getTime()) / 86_400_000);
  const dueText = (day: Date) => ['Today', 'Tomorrow'][daysTo(day)] ?? shortDate(day);
  const bakeDue = inThisYear(today, 2);
  const bakeDays = daysTo(bakeDue);
  const learnDue = inThisYear(today, 1);

  await signIn(page, account);
  await createArea(page, area);
  await createList(page, list);
  await goToGoals(page);

  await test.step('with no goals the add action opens a new goal that waits for a name and keeps a due date picked first', async () => {
    await expect(page.getByText('No goals yet.')).toBeVisible();
    await expect(page.getByRole('region', { name: 'No goals yet.' }).getByRole('button')).toHaveCount(0);
    await addGoalAction(page).click();
    await expect(panel(page).getByText('New goal', { exact: true })).toBeVisible();
    await expect(panel(page).getByRole('button', { name: 'Add goal' })).toBeDisabled();
    await expect(panel(page).getByRole('button', { name: 'Delete goal' })).toHaveCount(0);
    await expect(panel(page).getByLabel('Status')).toHaveCount(0);
    const name = panel(page).getByPlaceholder('Goal name');
    await name.fill('   ');
    await name.press('Enter');
    await expect(panel(page).getByText('New goal', { exact: true })).toBeVisible();
    await chooseProperty(page, 'Due', quickPicks[bakeDays]);
    await name.fill(bake);
    await name.press('Enter');
    await awaitNoDrawer(page);
    await expect(page).toHaveURL(/\/goals$/);
    await expect(goalRow(page, bake)).toContainText(`Due ${dueText(bakeDue)}`);
  });

  const device = await anotherDevice(page);
  const ids: Record<string, string> = {};
  await test.step('goals from another device appear without a reload, in progress ordered by due date, undated last', async () => {
    ids[undated] = await createGoalOn(device, undated);
    ids[later] = await createGoalOn(device, later, inThisYear(today, 30));
    ids[late] = await createGoalOn(device, late, lateDue);
    ids[bake] = await idOf(device, 'goals', bake);
    const names = page.getByRole('link', { name: new RegExp(`^(${[late, bake, later, undated].join('|')})$`) });
    await expect(names).toHaveText([late, bake, later, undated].map(goal => new RegExp(`^\\s*${goal}`)));
    if (lateInThisYear) {
      await expect(goalRow(page, late)).toContainText(`Overdue · ${dayMonth(lateDue)}`);
    }
  });

  await test.step('a row counts done tasks, an ended repeat among them, instead of previewing them', async () => {
    const tasks = await createTasksOn(device, await idOf(device, 'tasklists', list), [
      { name: 'Buy flour', completed: true },
      { name: 'Knead the dough' },
      { name: 'Feed the starter', repeatsFrom: addDays(today, -7), until: addDays(today, -1) },
      { name: 'Climb the ladder' },
    ]);
    await linkTasksOn(device, ids[bake], [tasks['Buy flour'], tasks['Knead the dough'], tasks['Feed the starter']]);
    await linkTasksOn(device, ids[late], [tasks['Climb the ladder']]);
    await expect(goalRow(page, bake)).toContainText('2/3');
    await expect(goalRow(page, bake)).not.toContainText('Knead the dough');
  });

  await test.step('a row menu offers only the status its row has no button for, and Not achieved gets its own section', async () => {
    await openGoalMenu(page, undated);
    await expect(page.getByRole('menuitem', { name: /^Mark/ })).toHaveText(['Mark not achieved']);
    await expect(page).toHaveURL(/\/goals$/);
    await page.getByRole('menuitem', { name: 'Mark not achieved' }).click();
    await expect(page.getByRole('heading', { name: 'Not achieved 1', exact: true })).toBeVisible();
    await expect(goalRow(page, undated)).toContainText('No tasks linked');
  });

  await test.step('the goal panel renames as you type, shows and saves the status, and sets or clears the due date', async () => {
    await editGoal(page, later);
    await expect(panel(page).getByText('Goal', { exact: true })).toBeVisible();
    await expect(panel(page).getByRole('button', { name: 'Add goal' })).toHaveCount(0);
    await expect(panel(page).getByLabel('Status')).toHaveValue('In progress');
    await panel(page).getByPlaceholder('Goal name').fill(learn);
    await panel(page).getByPlaceholder('Goal name').press('Tab');
    await expect(goalRow(page, learn)).toBeVisible();

    await editGoal(page, learn);
    await chooseProperty(page, 'Due', quickPicks[daysTo(learnDue)]);
    await expect(goalRow(page, learn)).toContainText(`Due ${dueText(learnDue)}`);
    await editGoal(page, learn);
    await expect(propertyRow(page, 'Due')).toContainText(dueText(learnDue));
    await clearProperty(page, 'Due');
    await expect(goalRow(page, learn)).not.toContainText('Due');
    await panel(page).getByLabel('Status').click();
    await page.getByRole('option', { name: 'Achieved', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'Achieved 1', exact: true })).toBeVisible();

    await panel(page).getByRole('button', { name: 'Delete goal' }).click();
    await expect(page.getByRole('dialog')).toContainText(`Delete “${learn}”? Its tasks stay, without a goal.`);
    await confirm(page, 'Cancel');
    await editGoal(page, learn);
    await expect(panel(page).getByLabel('Status')).toHaveValue('Achieved');
    await expect(propertyRow(page, 'Due')).toContainText('No due date');
    await closePanel(page);
    await expect(goalRow(page, learn)).toContainText('No tasks linked');
    await expect(goalRow(page, later)).toHaveCount(0);
  });

  await test.step('a goal page sums up its status, progress and pace, and lists its own tasks by list', async () => {
    await goalLink(page, bake).click();
    await expect(page).toHaveURL(new RegExp(`/goals/${ids[bake]}$`));
    await expect(page.getByRole('heading', { level: 1 })).toContainText(bake);
    await expect(page.getByText('In progress', { exact: true }).filter({ visible: true }).first()).toBeVisible();
    await expect(page.getByText('2 of 3 done')).toBeVisible();
    await expect(page.getByText(bakeDays === 0 ? 'Due Today' : `Due ${dueText(bakeDue)} · ${daysLeft(bakeDays)}`, { exact: true })).toBeVisible();
    await expect(page.getByText('Progress', { exact: true })).toHaveCount(0);
    await expect(page.getByText('On the goal', { exact: true })).toHaveCount(0);
    await expect(page.getByText('Recurring tasks not counted')).toBeVisible();
    await expect(page.getByText('Pace', { exact: true })).toBeVisible();
    await expect(page.getByText(bakeDays === 0 ? 'Due today' : daysLeft(bakeDays), { exact: true })).toBeVisible();
    await expect(page.getByText(/^Work done · /).locator('..').getByText('50%', { exact: true })).toBeVisible();

    await expect(taskRow(page, 'Knead the dough')).toContainText(list);
    await expect(taskRow(page, 'Knead the dough')).not.toContainText(bake);
    await expect(page.getByText('Climb the ladder')).toHaveCount(0);
    await expect(foldToggle(page, 'Completed', 2)).toBeVisible();

    await taskRow(page, 'Knead the dough').getByText('Knead the dough').click();
    await expect(page).toHaveURL(new RegExp(`/goals/${ids[bake]}\\?task=`));
    await expect(panel(page).getByPlaceholder('Task name')).toHaveValue('Knead the dough');
    await closePanel(page);

    await openFabAction(page, 'Edit goal');
    await expect(panel(page).getByPlaceholder('Goal name')).toHaveValue(bake);
    await closePanel(page);
  });

  await test.step('a goal page marks the goal not achieved from its summary, shows when, and undoes or reopens it', async () => {
    const card = page.getByRole('region', { name: 'Progress', exact: true });
    await expect(card.getByText('In progress', { exact: true })).toHaveCount(0);
    await expect(card.getByRole('button', { name: 'Mark achieved', exact: true })).toBeVisible();
    await expect(page.getByText('Pace', { exact: true })).toBeVisible();
    await card.getByRole('button', { name: 'Mark not achieved', exact: true }).click();
    await expect(page.getByText(`${bake} marked not achieved`, { exact: true })).toBeVisible();
    await expect(card.getByText(`Not achieved on ${dayMonth(utcToday())}`, { exact: true })).toBeVisible();
    await expect(page.getByText('Not achieved', { exact: true })).toHaveCount(0);
    const due = (await card.getByText(/^Due /).boundingBox())!;
    const count = (await card.getByText('2 of 3 done', { exact: true }).boundingBox())!;
    expect(Math.abs(due.y + due.height / 2 - (count.y + count.height / 2))).toBeLessThan(4);
    expect(count.x).toBeGreaterThan(due.x + due.width);
    expect(count.height).toBeLessThan(due.height * 1.5);
    await expect(page.getByText('Pace', { exact: true })).toHaveCount(0);
    await expect(card.getByText('Not achieved', { exact: true })).toHaveCount(0);
    await expect(card.getByRole('button', { name: 'Mark achieved', exact: true })).toHaveCount(0);
    await page.getByRole('button', { name: 'Undo', exact: true }).click();
    await expect(card.getByRole('button', { name: 'Mark achieved', exact: true })).toBeVisible();
    await expect(card.getByText(/^Not achieved on /)).toHaveCount(0);
    await expect(page.getByText('Pace', { exact: true })).toBeVisible();

    await card.getByRole('button', { name: 'Mark not achieved', exact: true }).click();
    await card.getByRole('button', { name: 'Reopen', exact: true }).click();
    await expect(page.getByText(`${bake} reopened`, { exact: true })).toBeVisible();
    await expect(page.getByText('In progress', { exact: true }).filter({ visible: true }).first()).toBeVisible();
    await expect(card.getByRole('button', { name: 'Reopen', exact: true })).toHaveCount(0);
    await expect(card.getByRole('button', { name: 'Mark achieved', exact: true })).toBeVisible();
    await expect(card.getByRole('button', { name: 'Mark not achieved', exact: true })).toBeVisible();
  });

  await test.step('an overdue goal says how late it is, an undated or empty one has no pace and says so', async () => {
    await page.goto(`/goals/${ids[late]}`);
    if (lateInThisYear) {
      await expect(page.getByText('3 days overdue')).toBeVisible();
    }
    await page.goto(`/goals/${ids[undated]}`);
    await expect(page.getByText('No tasks linked')).toBeVisible();
    await expect(page.getByText('No open tasks.')).toBeVisible();
    await expect(page.getByText('Pace', { exact: true })).toHaveCount(0);
    await expect(page.getByText('Progress', { exact: true })).toHaveCount(0);
    await page.getByRole('link', { name: 'Back to goals' }).click();
    await expect(page).toHaveURL(/\/goals$/);
  });

  await test.step('deleting a goal from its page asks first and goes back to Goals, and the gone goal says so', async () => {
    await goalLink(page, late).click();
    await openFabAction(page, 'Delete goal');
    await expect(page.getByRole('dialog')).toContainText(`Delete “${late}”? Its tasks stay, without a goal.`);
    await confirm(page, 'Delete');
    await expect(page).toHaveURL(/\/goals$/);
    await expect(goalRow(page, late)).toHaveCount(0);
    await page.goto(`/goals/${ids[late]}`);
    await expect(page.getByText('This goal is not there anymore.')).toBeVisible();
    await page.getByRole('link', { name: 'Back to goals', exact: true }).click();
    await expect(page).toHaveURL(/\/goals$/);
  });

  await test.step('deleting a list takes its tasks off the goal but keeps the goal', async () => {
    await goToGoals(page);
    await device.send('DeleteTaskList', { listId: await idOf(device, 'tasklists', list) });
    await expect(goalRow(page, bake)).toContainText('No tasks linked');
    await addGoalAction(page).click();
    await expect(panel(page).getByText('New goal', { exact: true })).toBeVisible();
    await expect(propertyRow(page, 'Due')).toContainText('No due date');
    await closePanel(page);
  });

  await test.step('goals show one year at a time in a strip of years with counts, a past year is closed out with undo, and next year drafts its own due date', async () => {
    const year = today.getUTCFullYear();
    const lastYearGoal = `Run a marathon ${account.suffix}`;
    const someday = `Learn to sail ${account.suffix}`;
    const years = page.getByRole('group', { name: 'Years' });
    const yearTile = (tileYear: number) => years.getByRole('button', { name: new RegExp(`^${tileYear}, `) });
    const summary = (summaryYear: number) => page.getByRole('region', { name: `Year ${summaryYear}`, exact: true });
    const lastYearId = await createGoalOn(device, lastYearGoal, new Date(Date.UTC(year - 1, 5, 15)));
    await createGoalOn(device, someday);
    await goToGoalsYear(page, year - 5);
    await expect(summary(year)).toBeVisible();
    await expect(summary(year)).not.toContainText(`Year ${year}`);
    await expect(goalRow(page, someday)).toContainText('no due date');
    await expect(goalRow(page, lastYearGoal)).toHaveCount(0);
    await expect(yearTile(year)).toHaveAttribute('aria-pressed', 'true');
    await expect(yearTile(year)).toHaveAttribute('aria-current', 'date');
    await expect(yearTile(year)).toContainText('1 of 4');
    await expect(yearTile(year)).toHaveAttribute('title', `${year}, 1 of 4 achieved, goals in progress`);
    await expect(yearTile(year - 1)).toHaveAttribute('aria-pressed', 'false');
    await expect(yearTile(year - 1)).toHaveAccessibleName(`${year - 1}, 0 of 1 achieved, goals in progress`);
    await expect(yearTile(year - 1)).toContainText('0 of 1');
    await expect(yearTile(year + 1)).toHaveAccessibleName(`${year + 1}, no goals yet`);
    await expect(yearTile(year + 1)).toContainText('\u2014');
    await expect(yearTile(year + 1)).not.toContainText('0 of 0');
    await expect(page.getByRole('button', { name: 'This year', exact: true })).toHaveCount(0);
    await goalRow(page, someday).getByText('no due date', { exact: true }).hover();
    await expect(page.getByText(`Counts toward ${year}, the year it was added`, { exact: true })).toBeVisible();
    await expect(years.getByRole('button', { name: 'Previous year' })).toBeEnabled();
    await expect(years.getByRole('button', { name: 'Next year' })).toBeEnabled();
    await expect(addGoalAction(page)).toHaveAccessibleName('Add goal');
    const title = (await page.getByRole('heading', { level: 1, name: 'Goals', exact: true }).boundingBox())!;
    const strip = (await years.boundingBox())!;
    expect(strip.x).toBeGreaterThan(title.x + title.width);
    expect(strip.y).toBeLessThan(title.y + title.height);
    expect(strip.y + strip.height).toBeGreaterThan(title.y);
    await expect(goalRow(page, someday).getByRole('button', { name: `Mark ${someday} not achieved`, exact: true })).toHaveCount(0);

    await yearTile(year - 1).click();
    await expect(page).toHaveURL(new RegExp(`/goals\\?year=${year - 1}$`));
    await expect(yearTile(year - 1)).toHaveAttribute('aria-pressed', 'true');
    await expect(goalRow(page, lastYearGoal)).toBeVisible();
    await expect(goalRow(page, someday)).toHaveCount(0);
    await expect(summary(year - 1)).toHaveText(/^\s*0\s*of 1 achieved/);
    await expect(summary(year - 1)).toContainText('1 in progress');
    await expect(addGoalAction(page)).toHaveCount(0);
    await expect(goalRow(page, lastYearGoal).getByRole('button', { name: `Mark ${lastYearGoal} not achieved`, exact: true })).toBeVisible();
    await expect(goalRow(page, lastYearGoal)).toContainText('Due 15 Jun');
    await expect(goalRow(page, lastYearGoal)).not.toContainText('Overdue');
    await openGoalMenu(page, lastYearGoal);
    await expect(page.getByRole('menuitem', { name: 'Edit', exact: true })).toBeVisible();
    await expect(page.getByRole('menuitem', { name: /^Mark/ })).toHaveCount(0);
    await page.keyboard.press('Escape');
    await expect(page.getByRole('menuitem', { name: 'Edit', exact: true })).toHaveCount(0);

    await expect(page.getByText(`1 goal from ${year - 1} is still open`, { exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Mark all not achieved', exact: true }).click();
    await expect(page.getByText(`${lastYearGoal} marked not achieved`, { exact: true })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Not achieved 1', exact: true })).toBeVisible();
    await expect(page.getByText(`1 goal from ${year - 1} is still open`, { exact: true })).toHaveCount(0);
    await expect(summary(year - 1)).toContainText('1 not achieved');
    await page.getByRole('button', { name: 'Undo', exact: true }).click();
    await expect(page.getByRole('region', { name: 'In progress', exact: true }).getByRole('link', { name: lastYearGoal, exact: true })).toBeVisible();
    await expect(page.getByText(`1 goal from ${year - 1} is still open`, { exact: true })).toBeVisible();
    await expect(summary(year - 1)).toContainText('1 in progress');

    await goalLink(page, lastYearGoal).click();
    await expect(page).toHaveURL(new RegExp(`/goals/${lastYearId}\\?year=${year - 1}$`));
    await page.getByRole('link', { name: 'Back to goals', exact: true }).click();
    await expect(page).toHaveURL(new RegExp(`/goals\\?year=${year - 1}$`));
    await page.goto(`/goals/${lastYearId}`);
    await page.getByRole('link', { name: 'Back to goals', exact: true }).click();
    await expect(page).toHaveURL(new RegExp(`/goals\\?year=${year - 1}$`));

    await page.setViewportSize(phoneViewport);
    const phoneRow = goalRow(page, lastYearGoal);
    await expect(phoneRow.getByRole('button', { name: `Mark ${lastYearGoal} not achieved`, exact: true })).toBeHidden();
    await expect(phoneRow.getByRole('button', { name: `Mark ${lastYearGoal} achieved`, exact: true })).toBeVisible();
    await openGoalMenu(page, lastYearGoal);
    await expect(page.getByRole('menuitem', { name: /^Mark/ })).toHaveText(['Mark not achieved']);
    await page.keyboard.press('Escape');
    await expect(page.getByRole('menuitem', { name: 'Edit', exact: true })).toHaveCount(0);
    await expect(async () => {
      const row = (await phoneRow.boundingBox())!;
      const name = (await goalLink(page, lastYearGoal).boundingBox())!;
      const lineHeight = await goalLink(page, lastYearGoal).evaluate(link => parseFloat(getComputedStyle(link).lineHeight));
      expect(name.width).toBeGreaterThanOrEqual(row.width * 0.4);
      expect(name.height).toBeLessThanOrEqual(lineHeight * 3.5);
    }).toPass();
    await page.setViewportSize(desktopViewport);

    await yearTile(year - 1).press('ArrowRight');
    await expect(page).toHaveURL(/\/goals$/);
    await expect(yearTile(year)).toBeFocused();
    await expect(goalRow(page, someday)).toContainText('no due date');

    await years.getByRole('button', { name: 'Next year' }).click();
    await expect(page).toHaveURL(new RegExp(`/goals\\?year=${year + 1}$`));
    await expect(page.getByText('No goals yet.')).toBeVisible();
    await page.getByRole('button', { name: `Add goal for ${year + 1}`, exact: true }).click();
    await expect(panel(page).getByText('New goal', { exact: true })).toBeVisible();
    await expect(propertyRow(page, 'Due')).toContainText(shortDate(new Date(Date.UTC(year + 1, 11, 31))));
    const added = `Plant a tree ${account.suffix}`;
    await panel(page).getByPlaceholder('Goal name').fill(added);
    await panel(page).getByPlaceholder('Goal name').press('Enter');
    await awaitNoDrawer(page);
    await expect(page).toHaveURL(new RegExp(`/goals\\?year=${year + 1}$`));
    await expect(goalRow(page, added)).toContainText(`Due ${shortDate(new Date(Date.UTC(year + 1, 11, 31)))} ${year + 1}`);
    await expect(summary(year + 1)).toContainText('of 1 achieved');
    await expect(yearTile(year + 1)).toContainText('0 of 1');

    await years.getByRole('button', { name: 'Previous year' }).click();
    await expect(page).toHaveURL(/\/goals$/);
    await expect(goalRow(page, someday)).toContainText('no due date');
  });

  await test.step('the check on an in-progress row marks it achieved without opening it, and Undo puts it back', async () => {
    const year = today.getUTCFullYear();
    const someday = `Learn to sail ${account.suffix}`;
    const summary = page.getByRole('region', { name: `Year ${year}`, exact: true });
    const yearTile = page.getByRole('group', { name: 'Years' }).getByRole('button', { name: new RegExp(`^${year}, `) });
    await expect(summary).toHaveText(/^\s*1\s*of 4 achieved/);
    await expect(goalRow(page, bake).getByRole('button', { name: `Mark ${bake} achieved`, exact: true })).toBeVisible();
    await expect(goalRow(page, learn).getByRole('button', { name: `Mark ${learn} achieved`, exact: true })).toHaveCount(0);
    await goalRow(page, someday).getByRole('button', { name: `Mark ${someday} achieved`, exact: true }).click();
    await expect(page).toHaveURL(/\/goals$/);
    await expect(page.getByText(`${someday} marked achieved`, { exact: true })).toBeVisible();
    await expect(page.getByRole('region', { name: 'Achieved', exact: true }).getByRole('link', { name: someday, exact: true })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Achieved 2', exact: true })).toBeVisible();
    await expect(summary).toHaveText(/^\s*2\s*of 4 achieved/);
    await expect(yearTile).toContainText('2 of 4');

    await page.getByRole('button', { name: 'Undo', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'Achieved 1', exact: true })).toBeVisible();
    await expect(goalRow(page, someday).getByRole('button', { name: `Mark ${someday} achieved`, exact: true })).toBeVisible();
    await expect(summary).toHaveText(/^\s*1\s*of 4 achieved/);
  });

  await device.dispose();
});
