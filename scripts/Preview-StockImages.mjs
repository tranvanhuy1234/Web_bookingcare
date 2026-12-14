// UI-only checks: all API/auth/Hub calls are mocked; no real login or SQL.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
const browser = await chromium.launch({ headless: true })
try {
  const page = await browser.newPage(), errors = []
  page.on('pageerror', e => errors.push(e.message))
  await page.route('**/hubs/**', r => r.fulfill({ status: 401, body: '{}' }))
  await page.route('**/api/**', r => r.fulfill({ status: r.request().url().includes('/auth/refresh') ? 401 : 200, contentType: 'application/json', body: JSON.stringify({ items: [], pageNumber: 1, totalCount: 0, totalPages: 0 }) }))
  for (const width of [390, 1440]) {
    await page.setViewportSize({ width, height: 900 })
    for (const [name, path, selector] of [['home', '/', '.bc-hero-visual>img'], ['login', '/login', '.bc-auth-image']]) {
      await page.goto('http://localhost:5173' + path, { waitUntil: 'networkidle' })
      const photo = page.locator(selector)
      if (await photo.isVisible()) await photo.scrollIntoViewIfNeeded()
      else await photo.evaluate(img => { img.loading = 'eager' })
      await photo.evaluate(img => img.decode())
      if (!await photo.evaluate(img => img.naturalWidth > 0 && img.currentSrc.includes('/stock/'))) throw new Error('Stock image not loaded')
      if (await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)) throw new Error('Horizontal overflow')
      await page.evaluate(() => window.scrollTo(0, 0))
      await page.screenshot({ path: 'docs/screenshots/redesign/stock-' + name + '-' + width + '.jpg', type: 'jpeg', quality: 70, fullPage: true })
    }
  }
  await page.route('**/stock/doi-ngu-y-te.jpg', r => r.abort())
  await page.goto('http://localhost:5173/', { waitUntil: 'networkidle' })
  await page.locator('.bc-hero-visual>img').evaluate(img => img.decode())
  if (!await page.locator('.bc-hero-visual>img').evaluate(img => img.currentSrc.includes('bookingcare-hero.webp') && img.naturalWidth > 0)) throw new Error('Fallback failed')
  if (errors.length) throw new Error(errors.join('\n'))
  console.log(JSON.stringify({ mode: 'ALL API/AUTH/HUB MOCKED', stockPhotosLoaded: true, mobileDesktopOverflow: false, fallback: true, runtimeErrors: errors }))
} finally { await browser.close() }
