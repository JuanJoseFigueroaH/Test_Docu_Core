import { test, expect } from '@playwright/test';

test.describe('Record Type Workflows', () => {
  test.beforeEach(async ({ page }) => {
    // Login as admin before each test
    await page.goto('/login');
    await page.locator('input[formcontrolname="username"]').fill('admin');
    await page.locator('input[formcontrolname="password"]').fill('Admin123!');
    await page.locator('button[type="submit"]').click();
    await page.waitForURL('**/');
  });

  test('should navigate to record types list', async ({ page }) => {
    await page.goto('/record-types');
    await expect(page.locator('h1')).toContainText('Tipos de Expediente');
  });

  test('should navigate to create record type form', async ({ page }) => {
    await page.goto('/record-types/create');
    await expect(page.locator('h1')).toContainText('Crear Tipo de Expediente');
    await expect(page.locator('input[formcontrolname="name"]')).toBeVisible();
    await expect(page.locator('input[formcontrolname="prefix"]')).toBeVisible();
  });

  test('should validate required fields on create form', async ({ page }) => {
    await page.goto('/record-types/create');
    await page.locator('button[type="submit"]').click();
    await expect(page.locator('mat-error')).toBeVisible();
  });

  test('should add a field definition', async ({ page }) => {
    await page.goto('/record-types/create');
    await page.getByRole('button', { name: /Agregar Campo/i }).click();
    await expect(page.locator('[formcontrolname="fieldKey"]')).toBeVisible();
    await expect(page.locator('[formcontrolname="dataType"]')).toBeVisible();
  });

  test('should create a record type with fields', async ({ page }) => {
    await page.goto('/record-types/create');

    await page.locator('input[formcontrolname="name"]').fill('E2E Test Type');
    await page.locator('input[formcontrolname="prefix"]').fill('E2E');

    // Add a text field
    await page.getByRole('button', { name: /Agregar Campo/i }).click();
    const fieldCards = page.locator('.field-card');
    await fieldCards.first().locator('input[formcontrolname="fieldKey"]').fill('nombre');
    await fieldCards.first().locator('input[formcontrolname="name"]').fill('Nombre');
    await fieldCards.first().locator('input[formcontrolname="label"]').fill('Nombre Completo');

    await page.locator('button[type="submit"]').click();

    // Should navigate to detail or show success
    await page.waitForTimeout(2000);
    // Verify we're no longer on the create page
    await expect(page).not.toHaveURL(/\/create$/);
  });

  test('should view record type detail', async ({ page }) => {
    await page.goto('/record-types');
    // Click first record type link if available
    const firstLink = page.locator('table a.link').first();
    if (await firstLink.isVisible()) {
      await firstLink.click();
      await expect(page.locator('mat-tab-group')).toBeVisible();
    }
  });

  test('should navigate to evolution page', async ({ page }) => {
    await page.goto('/record-types');
    const evolveLink = page.locator('a[href*="evolve"]').first();
    if (await evolveLink.isVisible()) {
      await evolveLink.click();
      await expect(page.locator('h1')).toContainText('Evolucionar');
    }
  });
});
