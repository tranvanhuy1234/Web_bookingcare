import { test, expect } from '@playwright/test'
const password = 'Bamboo river lantern 903!'
const email = () => crypto.randomUUID().replaceAll('-', '') + '@example.invalid'
async function emailLink(request, recipient) {
  let messages = []
  await expect.poll(async () => {
    messages = await (await request.get('http://127.0.0.1:1026/?to=' + encodeURIComponent(recipient))).json()
    return messages.length
  }).toBeGreaterThan(0)
  const html = messages.at(-1).body
  return html.match(/href="([^"]+)"/)[1].replaceAll('&amp;', '&')
}
async function register(page, recipient) {
  await page.goto('/register')
  await page.getByLabel('Họ và tên').fill('Người dùng kiểm thử')
  await page.getByLabel('Email', { exact: true }).fill(recipient)
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password)
  await page.getByLabel('Xác nhận mật khẩu').fill(password)
  await page.getByRole('button', { name: 'Tạo tài khoản bệnh nhân' }).click()
  await expect(page).toHaveURL(/\/login$/)
  await expect(page.getByRole('status')).toContainText('Đăng ký tài khoản thành công')
}
async function login(page, recipient, pass = password) {
  await page.goto('/login')
  await page.getByLabel('Email', { exact: true }).fill(recipient)
  await page.getByLabel('Mật khẩu', { exact: true }).fill(pass)
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()
  await expect(page).toHaveURL(/\/patient$/)
}
async function registeredUser(page) {
  const recipient = email()
  await register(page, recipient)
  await expect(page.getByLabel('Email', { exact: true })).toHaveValue(recipient)
  await expect(page.getByLabel('Mật khẩu', { exact: true })).toHaveValue('')
  await login(page, recipient)
  return recipient
}
test('register, immediate, login, F5, role guard, cursor-free sessions and logout', async ({ page, context }) => {
  const errors = []
  page.on('pageerror', error => errors.push(error.name))
  await registeredUser(page)
  await expect(page.getByRole('heading', { name: /Xin chào/ })).toBeVisible()
  await page.reload()
  await expect(page).toHaveURL(/\/patient$/)
  await expect(page.getByRole('heading', { name: /Xin chào/ })).toBeVisible()
  expect(await page.evaluate(() => [localStorage.length, sessionStorage.length])).toEqual([0, 0])
  const cookie = (await context.cookies()).find(item => item.name === 'BookingCare.Refresh')
  expect(cookie.httpOnly).toBe(true)
  expect(cookie.path).toBe('/api/auth')
  expect(cookie.sameSite).toBe('Strict')
  await page.goto('/admin')
  await expect(page).toHaveURL(/\/403$/)
  await page.goto('/account/sessions')
  await expect(page.getByText('Phiên hiện tại', { exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Đăng xuất', exact: true }).click()
  await expect(page).toHaveURL(/\/login$/)
  expect(errors).toEqual([])
})
test('parallel expired-token challenges produce one refresh in the same tab', async ({ page }) => {
  await registeredUser(page)
  let refreshes = 0
  page.on('request', outgoing => { if (outgoing.url().endsWith('/api/auth/refresh') && outgoing.method() === 'POST') refreshes++ })
  const results = await page.evaluate(async () => {
    const { authRuntime } = await import('/src/services/authRuntime.js')
    const { apiClient } = await import('/src/services/apiClient.js')
    authRuntime.setSession({ ...authRuntime.session, accessToken: 'intentionally-invalid-test-access' })
    return Promise.all([1, 2, 3].map(() => apiClient('/auth/me', { auth: true }).then(user => Boolean(user.id))))
  })
  expect(results).toEqual([true, true, true])
  expect(refreshes).toBe(1)
})
test('password recovery and change-password revoke prior sessions without auto-login', async ({ page, request }) => {
  const recipient = await registeredUser(page)
  await page.goto('/forgot-password')
  await page.getByLabel('Email', { exact: true }).fill(recipient)
  await page.getByRole('button', { name: 'Gửi yêu cầu' }).click()
  await expect(page.getByRole('status')).toBeVisible()
  const link = await emailLink(request, recipient)
  await page.goto(link)
  await expect(page).toHaveURL(/\/reset-password$/)
  await page.getByLabel('Mật khẩu mới', { exact: true }).fill('New blossom river 4488!')
  await page.getByLabel('Xác nhận mật khẩu').fill('New blossom river 4488!')
  await page.getByRole('button', { name: 'Đặt lại mật khẩu', exact: true }).click()
  await expect(page).toHaveURL(/\/login$/)
  await login(page, recipient, 'New blossom river 4488!')
  await page.goto('/account/change-password')
  await page.getByLabel('Mật khẩu hiện tại', { exact: true }).fill('New blossom river 4488!')
  await page.getByLabel('Mật khẩu mới', { exact: true }).fill('Another bamboo moon 5566!')
  await page.getByLabel('Xác nhận mật khẩu').fill('Another bamboo moon 5566!')
  await page.getByRole('button', { name: 'Đổi mật khẩu', exact: true }).click()
  await expect(page).toHaveURL(/\/login$/)
  await login(page, recipient, 'Another bamboo moon 5566!')
})
test('independent devices support session revocation and tabs coordinate restoration', async ({ page, browser, context }) => {
  const recipient = await registeredUser(page)
  const device = await browser.newContext()
  const second = await device.newPage()
  await login(second, recipient)
  await page.goto('/account/sessions')
  await expect(page.locator('.session-card')).toHaveCount(2)
  const other = page.locator('.session-card').filter({ has: page.getByText('Phiên đăng nhập', { exact: true }) })
  await other.getByRole('button', { name: 'Thu hồi phiên' }).click()
  await expect(page.locator('.session-card')).toHaveCount(1)
  const status = await second.evaluate(async () => {
    const { apiClient } = await import('/src/services/apiClient.js')
    try { await apiClient('/auth/me', { auth: true }); return 200 } catch (error) { return error.status }
  })
  expect(status).toBe(401)
  const tab = await context.newPage()
  await tab.goto('http://localhost:5173/patient')
  await expect(tab.getByRole('heading', { name: /Xin chào/ })).toBeVisible()
  await Promise.all([page.reload(), tab.reload()])
  await expect(page.getByText('Phiên hiện tại', { exact: true })).toBeVisible()
  await expect(tab.getByRole('heading', { name: /Xin chào/ })).toBeVisible()
  await tab.close(); await device.close()
})
test('responsive login form works on a mobile viewport', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/login')
  await expect(page.getByRole('button', { name: 'Đăng nhập', exact: true })).toBeVisible()
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
})
test('logout-all confirms the action and invalidates independent devices', async ({ page, browser }) => {
  const recipient = await registeredUser(page)
  const device = await browser.newContext()
  const other = await device.newPage()
  await login(other, recipient)
  await page.goto('/account/sessions')
  await expect(page.locator('.session-card')).toHaveCount(2)
  page.once('dialog', dialog => dialog.accept())
  await page.getByRole('button', { name: 'Đăng xuất tất cả thiết bị' }).click()
  await expect(page).toHaveURL(/\/login$/)
  const status = await other.evaluate(async () => {
    const { apiClient } = await import('/src/services/apiClient.js')
    try { await apiClient('/auth/me', { auth: true }); return 200 } catch (error) { return error.status }
  })
  expect(status).toBe(401)
  await device.close()
})
