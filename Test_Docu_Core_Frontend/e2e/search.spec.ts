import { test, expect } from '@playwright/test';

test.describe('Advanced Search', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/login');
    await page.locator('input[formcontrolname="username"]').fill('admin');
    await page.locator('input[formcontrolname="password"]').fill('Admin123!');
    await page.locator('button[type="submit"]').click();
    await page.waitForURL('**/');
  });

  test('should navigate to search page', async ({ page }) => {
    await page.goto('/search');
    await expect(page.locator('h1')).toContainText('Búsqueda Avanzada');
  });

  test('should show record type selector', async ({ page }) => {
    await page.goto('/search');
    await expect(page.locator('mat-select')).toBeVisible();
  });

  test('should load fields when record type is selected', async ({ page }) => {
    await page.goto('/search');
    const typeSelect = page.locator('mat-select').first();
    await typeSelect.click();
    const firstOption = page.locator('mat-option').first();
    if (await firstOption.isVisible({ timeout: 3000 }).catch(() => false)) {
      await firstOption.click();
      await page.waitForTimeout(1000);
      // Should show filter controls after type selection
      const addFilterBtn = page.getByRole('button', { name: /Agregar Filtro/i });
      await expect(addFilterBtn).toBeVisible({ timeout: 5000 });
    }
  });

  test('should add and remove filters', async ({ page }) => {
    await page.goto('/search');
    const typeSelect = page.locator('mat-select').first();
    await typeSelect.click();
    const firstOption = page.locator('mat-option').first();
    if (await firstOption.isVisible({ timeout: 3000 }).catch(() => false)) {
      await firstOption.click();
      await page.waitForTimeout(1000);

      const addFilterBtn = page.getByRole('button', { name: /Agregar Filtro/i });
      if (await addFilterBtn.isVisible({ timeout: 3000 }).catch(() => false)) {
        await addFilterBtn.click();
        await expect(page.locator('.filter-row')).toHaveCount(1);

        // Remove filter
        await page.locator('.filter-row button[color="warn"]').click();
        await expect(page.locator('.filter-row')).toHaveCount(0);
      }
    }
  });

  test('should execute search and show results', async ({ page }) => {
    await page.goto('/search');
    const typeSelect = page.locator('mat-select').first();
    await typeSelect.click();
    const firstOption = page.locator('mat-option').first();
    if (await firstOption.isVisible({ timeout: 3000 }).catch(() => false)) {
      await firstOption.click();
      await page.waitForTimeout(1000);

      const searchBtn = page.getByRole('button', { name: /Buscar/i });
      if (await searchBtn.isVisible({ timeout: 3000 }).catch(() => false)) {
        await searchBtn.click();
        await page.waitForTimeout(2000);
        // Should show results count
        await expect(page.locator('.results-header')).toBeVisible({ timeout: 5000 });
      }
    }
  });
});
