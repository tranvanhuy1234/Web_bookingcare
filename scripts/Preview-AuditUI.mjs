// UI preview only: all API/auth/Hub traffic intercepted. Never database, real login or audit writes.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
const origin = process.env.BOOKINGCARE_UI_PREVIEW_ORIGIN || 'http://localhost:5173'
const browser = await chromium.launch({ headless: true })
const errors = [], requests = [], forbiddenWrites = []
const id = '9007199254740993', correlationId = 'a'.repeat(32)
const row = { id, userId: 30, actorDisplayName: 'Synthetic admin', action: 'Entity.Deactivated', entityName: 'User', entityId: '10', isSuccess: true, createdAt: '2026-12-10T17:00:00', correlationId, httpMethod: 'PATCH', statusCode: null }
const pageResult = items => ({ items, pageNumber: 1, pageSize: 20, totalCount: items.length, totalPages: 1, hasPreviousPage: false, hasNextPage: false })
async function session(role) {
  const context = await browser.newContext({ viewport: { width: 390, height: 844 } })
  const page = await context.newPage(); page.on('pageerror', e => errors.push(e.message))
  await page.route('**/hubs/**', route => route.fulfill({ status: 401, contentType: 'application/json', body: '{}' }))
  await page.route('**/api/**', async route => {
    const req = route.request(), url = new URL(req.url()), path = url.pathname
    let data
    if (path.endsWith('/auth/csrf')) data = { requestToken: 'synthetic-only' }
    else if (path.endsWith('/auth/refresh')) data = { accessToken: 'synthetic-ui-only', user: { id: role === 'Admin' ? 30 : 10, fullName: 'Synthetic ' + role, roles: [role] } }
    else if (path.endsWith('/notifications/unread-count') || path.endsWith('/chat/conversations/unread-count')) data = { unreadCount: 0 }
    else if (path === '/api/admin/audit-logs') { requests.push(url.search); data = pageResult([row]) }
    else if (path === '/api/admin/audit-logs/' + id) data = { ...row, oldValues: '{"IsActive":true}', newValues: '{"IsActive":false}', requestPath: '/api/admin/users/10', ipAddress: '127.0.0.1', userAgent: 'Synthetic browser' }
    else data = pageResult([])
    if (path.includes('/audit-logs') && req.method() !== 'GET') forbiddenWrites.push(req.method())
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(data) })
  })
  return { context, page }
}
try {
  const admin = await session('Admin'), page = admin.page
  await page.goto(origin + '/admin/audit-logs')
  await page.getByRole('heading', { name: 'Nhật ký hoạt động', exact: true }).waitFor()
  await page.getByRole('button', { name: 'Xem chi tiết', exact: true }).click()
  await page.getByRole('dialog').getByText(id, { exact: true }).waitFor()
  await page.getByRole('dialog').getByText('Đã thay đổi', { exact: true }).waitFor()
  if (await page.getByRole('dialog').getByRole('button', { name: /^Sửa$|^Xóa$|Export/ }).count()) throw new Error('Unexpected audit mutation control')
  await page.evaluate(()=>window.scrollTo(0,0))
  await page.screenshot({path:'docs/screenshots/redesign/audit-390.jpg',fullPage:true,type:'jpeg',quality:70})
  const mobileOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.getByRole('button', { name: 'Xem hoạt động cùng Request', exact: true }).click()
  await page.waitForFunction(cid => document.querySelector('input') && [...document.querySelectorAll('input')].some(e => e.value === cid), correlationId)
  await page.getByRole('button', { name: 'Xem chi tiết', exact: true }).waitFor()
  await page.setViewportSize({ width: 1440, height: 900 })
  await page.evaluate(()=>window.scrollTo(0,0))
  await page.screenshot({path:'docs/screenshots/redesign/audit-1440.jpg',fullPage:true,type:'jpeg',quality:70})
  const desktopOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await admin.context.close()
  const patient = await session('Patient')
  await patient.page.goto(origin + '/admin/audit-logs')
  await patient.page.waitForURL('**/403')
  await patient.context.close()
  console.log(JSON.stringify({ mode: 'ALL API/AUTH/HUB MOCKED', bigintDetail: true, safeDiff: true, correlationFilter: requests.some(q => q.includes(correlationId)), patientRouteDenied: true, mobileOverflow, desktopOverflow, forbiddenWrites, runtimeErrors: errors }))
  if (mobileOverflow || desktopOverflow || errors.length || forbiddenWrites.length || !requests.some(q => q.includes(correlationId))) throw new Error('Audit UI preview failed')
} finally { await browser.close() }
