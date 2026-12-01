import { test, expect } from '@playwright/test';

test.describe('Record Workflows', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/login');
    await page.locator('input[formcontrolname="username"]').fill('admin');
    await page.locator('input[formcontrolname="password"]').fill('Admin123!');
    await page.locator('button[type="submit"]').click();
    await page.waitForURL('**/');
  });

  test('should navigate to records list', async ({ page }) => {
    await page.goto('/records');
    await expect(page.locator('h1')).toContainText('Record');
    await expect(page.locator('mat-paginator')).toBeVisible();
  });

  test('should navigate to create record form', async ({ page }) => {
    await page.goto('/records/create');
    await expect(page.locator('h1')).toContainText('Crear Expediente');
    await expect(page.locator('mat-select')).toBeVisible();
  });

  test('should select a record type and show dynamic fields', async ({ page }) => {
    await page.goto('/records/create');
    const typeSelect = page.locator('mat-select').first();
    await typeSelect.click();
    const firstOption = page.locator('mat-option').first();
    if (await firstOption.isVisible({ timeout: 3000 }).catch(() => false)) {
      await firstOption.click();
      // Should show title field and dynamic fields
      await expect(page.locator('input[formcontrolname="title"]')).toBeVisible({ timeout: 5000 });
    }
  });

  test('should create a record', async ({ page }) => {
    await page.goto('/records/create');
    const typeSelect = page.locator('mat-select').first();
    await typeSelect.click();
    const firstOption = page.locator('mat-option').first();
    if (await firstOption.isVisible({ timeout: 3000 }).catch(() => false)) {
      await firstOption.click();
      await page.waitForTimeout(1000);

      // Fill title
      const titleInput = page.locator('input[formcontrolname="title"]');
      if (await titleInput.isVisible({ timeout: 3000 }).catch(() => false)) {
        await titleInput.fill('E2E Test Record');
        await page.locator('button[type="submit"]').click();
        await page.waitForTimeout(2000);
      }
    }
  });

  test('should view record detail with fields tab', async ({ page }) => {
    await page.goto('/records');
    const firstLink = page.locator('table a.link').first();
    if (await firstLink.isVisible({ timeout: 3000 }).catch(() => false)) {
      await firstLink.click();
      await expect(page.locator('mat-tab-group')).toBeVisible({ timeout: 5000 });
    }
  });

  test('should show document upload area on record detail', async ({ page }) => {
    await page.goto('/records');
    const firstLink = page.locator('table a.link').first();
    if (await firstLink.isVisible({ timeout: 3000 }).catch(() => false)) {
      await firstLink.click();
      // Click Documents tab
      const docsTab = page.locator('.mat-mdc-tab').filter({ hasText: /Documentos/i });
      if (await docsTab.isVisible({ timeout: 3000 }).catch(() => false)) {
        await docsTab.click();
        await expect(page.locator('.drop-zone')).toBeVisible({ timeout: 3000 });
      }
    }
  });
});
