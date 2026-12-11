// UI preview only: intercept every /api request. Never connects to SQL or installs a browser.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
const browser = await chromium.launch({ headless: true })
const context = await browser.newContext({ viewport: { width: 390, height: 844 } })
const page = await context.newPage()
const errors = []
page.on('pageerror', e => errors.push(e.message))
const summary = { id: 30, doctorId: 20, doctorName: 'Synthetic UI Doctor', workDate: '2026-12-10', isActive: true, totalSlots: 1, availableSlots: 1, bookedSlots: 0, blockedSlots: 0, expiredSlots: 0, rowVersion: 'AAAAAAAAAAE=' }
const slots = [{ id: 40, doctorScheduleId: 30, startTime: '08:00:00', endTime: '08:30:00', isBlocked: false, isBooked: false, isExpired: false, status: 'Available', rowVersion: 'AAAAAAAAAAE=' }]
await page.route('**/api/**', async route => {
  const p = new URL(route.request().url()).pathname
  let data
  if (p.endsWith('/auth/csrf')) data = { requestToken: 'synthetic-csrf' }
  else if (p.endsWith('/auth/refresh')) data = { accessToken: 'synthetic-ui-only', user: { id: 10, fullName: 'Synthetic UI User', roles: ['Doctor', 'Admin'] } }
  else if (p.endsWith('/schedules/30')) data = { summary, note: 'Synthetic UI note', timeSlots: slots }
  else if (p.endsWith('/schedules')) data = { items: [summary], pageNumber: 1, pageSize: 100, totalCount: 1, totalPages: 1, hasNextPage: false, hasPreviousPage: false }
  else if (p.endsWith('/available-dates')) data = []
  else if (p.endsWith('/doctors/20')) data = { doctorId: 20, fullName: 'Synthetic UI Doctor', experienceYears: 5, consultationFee: 200000, specialties: [] }
  else data = { items: [], hasNextPage: false, pageNumber: 1, totalCount: 0, totalPages: 0 }
  await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(data) })
})
const origin = process.env.BOOKINGCARE_UI_PREVIEW_ORIGIN || 'http://localhost:5173'
try {
  await page.goto(origin + '/doctor/schedules')
  await page.getByRole('heading', { name: 'Lịch làm việc của tôi' }).waitFor()
  await page.getByRole('button', { name: 'Tạo lịch nhiều ngày' }).click()
  await page.getByRole('dialog').waitFor()
  console.log('Mobile batch form: visible')
  await page.getByRole('button', { name: 'Đóng', exact: true }).click()
  await page.goto(origin + '/doctor/schedules/30')
  await page.getByRole('heading', { name: 'Lịch ngày 10/12/2026' }).waitFor()
  console.log('Mobile slot detail: ' + await page.getByText('08:00–08:30', { exact: true }).count())
  console.log('Mobile document overflow: ' + await page.evaluate(() => document.documentElement.scrollWidth > innerWidth))
  await page.goto(origin + '/admin/schedules')
  await page.getByRole('heading', { name: 'Quản lý lịch làm việc' }).waitFor()
  console.log('Admin schedule table: visible')
  await page.goto(origin + '/doctors/20')
  await page.getByRole('heading', { name: 'Lịch khám', exact: true }).waitFor()
  console.log('Public availability: visible')
  console.log('Runtime page errors: ' + JSON.stringify(errors))
  if (errors.length) throw new Error('UI preview has runtime errors')
} finally { await browser.close() }
