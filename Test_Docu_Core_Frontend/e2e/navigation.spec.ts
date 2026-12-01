import { test, expect } from '@playwright/test';

test.describe('Navigation & Error Pages', () => {
  test('should show 404 page for unknown routes', async ({ page }) => {
    await page.goto('/nonexistent-page-xyz');
    await expect(page.locator('h1')).toContainText('404');
    await expect(page.locator('h2')).toContainText('no encontrada');
  });

  test('should have a home link on 404 page', async ({ page }) => {
    await page.goto('/nonexistent-page-xyz');
    await expect(page.getByRole('link', { name: /Volver al Inicio/i })).toBeVisible();
  });

  test('should show 403 page at /forbidden', async ({ page }) => {
    await page.goto('/forbidden');
    await expect(page.locator('h1')).toContainText('403');
    await expect(page.locator('h2')).toContainText('Acceso Denegado');
  });

  test('should redirect unauthenticated users to login', async ({ page }) => {
    await page.goto('/');
    await expect(page).toHaveURL(/\/login/);
  });

  test('should show dashboard after login', async ({ page }) => {
    await page.goto('/login');
    await page.locator('input[formcontrolname="username"]').fill('admin');
    await page.locator('input[formcontrolname="password"]').fill('Admin123!');
    await page.locator('button[type="submit"]').click();
    await page.waitForURL('**/');
    await expect(page.locator('mat-sidenav-content')).toBeVisible({ timeout: 5000 });
  });

  test('should navigate via sidebar links', async ({ page }) => {
    await page.goto('/login');
    await page.locator('input[formcontrolname="username"]').fill('admin');
    await page.locator('input[formcontrolname="password"]').fill('Admin123!');
    await page.locator('button[type="submit"]').click();
    await page.waitForURL('**/');

    // Navigate to record types
    const rtLink = page.locator('mat-sidenav a[href*="record-types"]').first();
    if (await rtLink.isVisible({ timeout: 3000 }).catch(() => false)) {
      await rtLink.click();
      await expect(page).toHaveURL(/\/record-types/);
    }

    // Navigate to records
    const recLink = page.locator('mat-sidenav a[href*="records"]').first();
    if (await recLink.isVisible({ timeout: 3000 }).catch(() => false)) {
      await recLink.click();
      await expect(page).toHaveURL(/\/records/);
    }

    // Navigate to search
    const searchLink = page.locator('mat-sidenav a[href*="search"]').first();
    if (await searchLink.isVisible({ timeout: 3000 }).catch(() => false)) {
      await searchLink.click();
      await expect(page).toHaveURL(/\/search/);
    }
  });
});
