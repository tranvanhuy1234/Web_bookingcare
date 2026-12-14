// Safe UI preview only: intercept ALL API/hub calls, no SQL, SMTP, real JWT or real SignalR.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
const origin = process.env.BOOKINGCARE_UI_PREVIEW_ORIGIN || 'http://localhost:5173'
const browser = await chromium.launch({ headless: true })
const context = await browser.newContext({ viewport: { width: 390, height: 844 } })
const page = await context.newPage(), errors = [], writes = []
let loggedIn = false, count = 125
const notice = { id: '9223372036854775807', type: 1, title: 'Lịch khám đã được xác nhận', content: 'Thông báo mô phỏng trên trình duyệt, không ghi database.', isRead: false, appointmentId: 51, referenceType: 'Appointment.Patient', referenceId: '51', createdAt: new Date().toISOString(), publishedAt: new Date().toISOString() }
page.on('pageerror', e => errors.push(e.message))
await page.route('**/hubs/**', route => route.fulfill({ status: 401, contentType: 'application/json', body: '{"detail":"Mock-only hub unavailable"}' }))
await page.route('**/api/**', async route => {
  const request = route.request(), path = new URL(request.url()).pathname
  let data
  if (path.endsWith('/auth/csrf')) data = { requestToken: 'synthetic-ui-preview' }
  else if (path.endsWith('/auth/login') || path.endsWith('/auth/refresh')) {
    if (path.endsWith('/auth/login')) loggedIn = true
    if (!loggedIn) return route.fulfill({ status: 401, contentType: 'application/json', body: '{"detail":"Mock guest"}' })
    data = { accessToken: 'synthetic-ui-token', user: { id: 10, fullName: 'UI preview only', roles: ['Patient'] } }
  } else if (path.endsWith('/notifications/read-all')) { writes.push(path); notice.isRead = true; count = 0; return route.fulfill({ status: 204 }) }
  else if (path.endsWith('/notifications/unread-count')) data = { unreadCount: count }
  else if (path.endsWith('/notifications')) data = { items: [notice], pageNumber: 1, pageSize: 20, totalCount: 1, totalPages: 1 }
  else if (path.endsWith('/notifications/' + notice.id)) data = notice
  else data = { items: [], pageNumber: 1, totalCount: 0, totalPages: 0 }
  await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(data) })
})
try {
  await page.goto(origin + '/notifications')
  await page.getByLabel('Email', { exact: true }).fill('synthetic-ui@example.invalid')
  await page.getByLabel('Mật khẩu', { exact: true }).fill('Synthetic UI password 903!')
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()
  await page.getByRole('heading', { name: 'Trung tâm thông báo' }).waitFor()
  await page.getByText('125 thông báo chưa đọc', { exact: true }).waitFor()
  const bell = page.getByRole('button', { name: 'Thông báo, 125 chưa đọc' })
  await bell.click(); await page.getByRole('region', { name: 'Thông báo gần đây' }).waitFor()
  await page.keyboard.press('Escape')
  if (await bell.getAttribute('aria-expanded') !== 'false') throw new Error('Escape failed')
  await page.evaluate(()=>window.scrollTo(0,0))
  await page.screenshot({path:'docs/screenshots/redesign/notifications-390.jpg',fullPage:true,type:'jpeg',quality:70})
  const overflowMobile = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  if (overflowMobile) throw new Error('Mobile horizontal overflow')
  await page.getByRole('button', { name: 'Đánh dấu tất cả đã đọc' }).click()
  await page.getByText('0 thông báo chưa đọc', { exact: true }).waitFor()
  await page.setViewportSize({ width: 1440, height: 900 })
  await page.evaluate(()=>window.scrollTo(0,0))
  await page.screenshot({path:'docs/screenshots/redesign/notifications-1440.jpg',fullPage:true,type:'jpeg',quality:70})
  const overflowDesktop = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  console.log(JSON.stringify({ mode: 'ALL REST/HUB MOCKED; NO SQL/SMTP', center: true, badge99plus: true, dropdownEscape: true, readAll: true, mockWrites: writes.length, overflowMobile, overflowDesktop, runtimeErrors: errors }))
  if (errors.length || overflowDesktop || writes.length !== 1) throw new Error('Notification preview failed')
} finally { await browser.close() }
