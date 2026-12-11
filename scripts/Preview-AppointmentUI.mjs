// UI-only diagnostic. Every /api request is mocked, including writes and authentication.
// Never starts services, installs browsers, seeds records or connects to SQL.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
import { clinicToday, addDays } from '../frontend/src/utils/dateUtils.js'
const date = addDays(clinicToday(), 1)
const browser = await chromium.launch({ headless: true })
const context = await browser.newContext({ viewport: { width: 390, height: 844 } })
const page = await context.newPage(), errors = [], writes = []
let loggedIn = false
page.on('pageerror', e => errors.push(e.message))
const doctor = { doctorId: 20, fullName: 'Synthetic UI Doctor', qualification: 'BS', experienceYears: 5, consultationFee: 200000, specialties: [{ id: 1, name: 'Tim mạch', isPrimary: true }], primarySpecialty: { id: 1 } }
const appointment = { id: 51, appointmentCode: 'BC-UI-PREVIEW', doctorId: 20, doctorName: doctor.fullName, specialtyId: 1, specialtyName: 'Tim mạch', timeSlotId: 41, workDate: date, startTime: '09:00:00', endTime: '09:30:00', consultationFee: 200000, status: 0, rowVersion: 'AAAAAAAAAAE=', createdAt: new Date().toISOString(), canCancel: true }
await page.route('**/api/**', async route => {
  const p = new URL(route.request().url()).pathname
  let data
  if (p.endsWith('/auth/csrf')) data = { requestToken: 'synthetic-preview-csrf' }
  else if (p.endsWith('/auth/refresh') || p.endsWith('/auth/login')) {
    if (p.endsWith('/auth/login')) loggedIn = true
    if (!loggedIn) return route.fulfill({ status: 401, contentType: 'application/json', body: JSON.stringify({ detail: 'Preview guest' }) })
    data = { accessToken: 'synthetic-preview-only', user: { id: 10, fullName: 'Synthetic UI User', roles: ['Patient', 'Doctor', 'Admin'] } }
  }
  else if (p.endsWith('/doctors/20')) data = doctor
  else if (p.endsWith('/patients/me')) data = { fullName: 'Synthetic Patient', phoneNumber: '0912345678', dateOfBirth: '2000-01-01', gender: 0 }
  else if (p.endsWith('/available-dates')) data = [{ workDate: date, availableSlotCount: 1 }]
  else if (p.endsWith('/available-slots')) data = [{ timeSlotId: 41, startTime: '09:00:00', endTime: '09:30:00' }]
  else if (p.endsWith('/appointments') && route.request().method() === 'POST') { writes.push('create'); data = appointment }
  else if (p.endsWith('/appointments/51/history')) data = { items: [{ id: 1, oldStatus: null, newStatus: 0, changedAt: appointment.createdAt, changedBy: 'Synthetic UI User' }], pageNumber: 1, totalCount: 1, totalPages: 1 }
  else if (p.endsWith('/appointments/51')) data = { ...appointment, ...(p.includes('/patient/') ? {} : { patient: { id: 11, name: 'Synthetic Patient', phoneNumber: '0912345678', dateOfBirth: '2000-01-01', gender: 0 }, canConfirm: true, canReject: true }) }
  else if (p.endsWith('/appointments')) data = { items: [{ ...appointment, patient: { id: 11, name: 'Synthetic Patient' } }], pageNumber: 1, totalCount: 1, totalPages: 1 }
  else data = { items: [], pageNumber: 1, totalCount: 0, totalPages: 0 }
  await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(data) })
})
const origin = process.env.BOOKINGCARE_UI_PREVIEW_ORIGIN || 'http://localhost:5173'
try {
  await page.goto(origin + '/doctors/20')
  await page.getByRole('link', { name: /Chọn khám/ }).click()
  await page.getByLabel('Email', { exact: true }).fill('synthetic-preview@example.invalid')
  await page.getByLabel('Mật khẩu', { exact: true }).fill('Synthetic preview password 903!')
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()
  await page.getByRole('heading', { name: 'Đặt lịch khám', exact: true }).waitFor()
  console.log('Guest login return to booking: visible')
  if (writes.length) throw new Error('Login must not automatically create an appointment')
  await page.getByText('09:00–09:30', { exact: true }).waitFor()
  await page.getByRole('button', { name: 'Tiếp tục' }).click()
  await page.getByLabel('Lý do khám').fill('Synthetic UI reason')
  await page.getByRole('button', { name: 'Tiếp tục' }).click()
  if (writes.length) throw new Error('Unexpected early create')
  await page.getByRole('button', { name: 'Xác nhận đặt lịch' }).click()
  await page.getByRole('heading', { name: 'Đã tạo lịch hẹn', exact: true }).waitFor()
  console.log('Booking three steps and success: visible; mocked create count=' + writes.length)
  await page.goto(origin + '/patient/appointments')
  await page.getByRole('heading', { name: 'Lịch khám của tôi' }).waitFor()
  console.log('Patient cards: visible')
  await page.goto(origin + '/doctor/appointments/51')
  await page.getByRole('heading', { name: 'Chi tiết lịch hẹn', exact: true }).waitFor()
  await page.getByRole('button', { name: 'Từ chối', exact: true }).click()
  await page.getByLabel('Lý do từ chối').waitFor()
  console.log('Doctor reject modal: visible')
  await page.getByRole('button', { name: 'Đóng', exact: true }).click()
  console.log('Mobile detail overflow: ' + await page.evaluate(() => document.documentElement.scrollWidth > innerWidth))
  await page.goto(origin + '/admin/appointments')
  await page.getByRole('heading', { name: 'Quản lý lịch hẹn', exact: true }).waitFor()
  console.log('Admin appointment table: visible')
  console.log('Runtime errors: ' + JSON.stringify(errors))
  if (errors.length || writes.length !== 1) throw new Error('Appointment UI preview failed')
} finally { await browser.close() }
