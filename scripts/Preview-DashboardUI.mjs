// UI-only. Every API/auth/Hub request mocked; never real login, audit writes or SQL.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
const origin = process.env.BOOKINGCARE_UI_PREVIEW_ORIGIN || 'http://localhost:5173'
const browser = await chromium.launch({ headless: true })
const errors = [], requests = []
const pageResult = items => ({ items, pageNumber: 1, pageSize: 20, totalCount: items.length, totalPages: 1 })
async function session(role) {
  const context = await browser.newContext({ viewport: { width: 390, height: 844 } }), page = await context.newPage()
  page.on('pageerror', e => errors.push(e.message))
  await page.route('**/hubs/**', route => route.fulfill({ status: 401, contentType: 'application/json', body: '{}' }))
  await page.route('**/api/**', async route => {
    const req = route.request(), url = new URL(req.url()), path = url.pathname
    let data
    if (path.endsWith('/auth/csrf')) data = { requestToken: 'synthetic-only' }
    else if (path.endsWith('/auth/refresh')) data = { accessToken: 'synthetic-ui-only', user: { id: role === 'Admin' ? 30 : 10, fullName: 'Synthetic ' + role, roles: [role] } }
    else if (path.endsWith('/dashboard')) {
      requests.push({ role, path, method: req.method(), query: url.search })
      data = { role, fromDate: url.searchParams.get('fromDate') || '2026-11-12', toDate: url.searchParams.get('toDate') || '2026-12-11', groupBy: url.searchParams.get('groupBy') || 'day', today: '2026-12-11', timeZone: 'Asia/Ho_Chi_Minh', generatedAtUtc: '2026-12-11T00:00:00Z',
        summary: { totalAppointments: 10, pending: 2, confirmed: 3, completed: 4, cancelled: 1, completionRate: 40 },
        byStatus: [{ status: 0, count: 2 },{ status: 1, count: 3 },{ status: 2, count: 4 },{ status: 3, count: 1 }], trend: [{ date: '2026-12-10', count: 6 },{ date: '2026-12-11', count: 4 }],
        bySpecialty: [{ specialtyId: 1, specialtyName: 'Synthetic specialty', count: 10 }], todayAppointments: 4,
        upcoming: [{ id: 50, appointmentCode: 'BC-SYNTHETIC', workDate: '2026-12-12', startTime: '08:00:00', endTime: '08:30:00', status: 1, specialtyName: 'Synthetic specialty' }],
        counts: role === 'Admin' ? { activeUsers: 6, activeDoctors: 2, activePatients: 3, activeSpecialties: 1 } : null }
    } else if (path.endsWith('/unread-count')) data = { unreadCount: 0 }
    else data = pageResult([])
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(data) })
  })
  return { context, page }
}
try {
  const outputs = []
  for (const role of ['Admin','Doctor','Patient']) {
    const { context, page } = await session(role)
    await page.goto(origin + '/' + role.toLowerCase()); await page.getByText('40%', { exact: true }).waitFor()
    if (role !== 'Admin' && await page.getByText('Đang hoạt động tại thời điểm xem').count()) throw new Error('Global counts leaked')
    await page.getByRole('button', { name: '7 ngày', exact: true }).click()
    await page.waitForFunction(() => [...document.querySelectorAll('input[type=date]')].some(n => n.value === '2026-12-05'))
    await page.getByText('40%', { exact: true }).waitFor()
    await page.getByRole('button', { name: 'Xem bảng số liệu', exact: true }).first().click()
    await page.getByRole('columnheader', { name: 'Số lịch hẹn', exact: true }).waitFor()
    await page.evaluate(()=>window.scrollTo(0,0))
    await page.screenshot({path:'docs/screenshots/redesign/dashboard-'+role+'-390.jpg',fullPage:true,type:'jpeg',quality:70})
    const mobileOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
    await page.setViewportSize({ width: 1440, height: 900 })
    await page.screenshot({path:'docs/screenshots/redesign/dashboard-'+role+'-1440.jpg',fullPage:true,type:'jpeg',quality:70})
    const desktopOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
    const target = await page.getByRole('link', { name: 'BC-SYNTHETIC', exact: true }).getAttribute('href')
    outputs.push({ role, mobileOverflow, desktopOverflow, target })
    if (mobileOverflow || desktopOverflow || target !== '/' + role.toLowerCase() + '/appointments/50') throw new Error('Dashboard layout/navigation failed')
    await context.close()
  }
  console.log(JSON.stringify({ mode: 'ALL API/AUTH/HUB MOCKED', outputs, filteredRequests: requests.filter(r => r.query.includes('2026-12-05')).length, runtimeErrors: errors }))
  if (errors.length || requests.some(r => r.method !== 'GET')) throw new Error('Unexpected runtime or write')
} finally { await browser.close() }
