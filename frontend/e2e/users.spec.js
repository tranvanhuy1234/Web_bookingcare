import { test, expect } from '@playwright/test'
const password = 'Bamboo river lantern 903!'
async function publicPost(request, path, data) {
  const csrf = await (await request.get('/api/auth/csrf')).json()
  return request.post('/api/auth/' + path, { data, headers: { Origin: 'http://localhost:5173', 'X-CSRF-TOKEN': csrf.requestToken } })
}
async function createUser(request) {
  const email = crypto.randomUUID().replaceAll('-', '') + '@example.invalid'
  const r = await publicPost(request, 'register', { fullName: 'Người dùng giai đoạn năm', email, password, confirmPassword: password, phoneNumber: '0912345678' })
  expect(r.status()).toBe(201)
  const u = await r.json()
  return { email, id: u.userId }
}
async function login(page, email, admin = false) {
  await page.goto('/login'); await page.getByLabel('Email', { exact: true }).fill(email)
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()
  await expect(page).toHaveURL(admin ? /\/admin$/ : /\/patient$/)
}
test('profile, header synchronization, avatar upload/remove and backend patient rejection', async ({ page, request }) => {
  const u = await createUser(request); await login(page, u.email)
  await page.goto('/account/profile')
  await page.getByLabel('Họ và tên', { exact: true }).fill('Hồ sơ đã cập nhật')
  await page.getByRole('button', { name: 'Lưu thông tin' }).click()
  await expect(page.getByRole('status')).toContainText('Đã lưu')
  await expect(page.locator('header')).toContainText('Hồ sơ đã cập nhật')
  const png = Buffer.from(await page.evaluate(() => {
    const canvas = document.createElement('canvas'); canvas.width = 32; canvas.height = 32
    const ctx = canvas.getContext('2d'); ctx.fillStyle = '#18a58c'; ctx.fillRect(0, 0, 32, 32)
    return canvas.toDataURL('image/png').split(',')[1]
  }), 'base64')
  await page.getByLabel('Chọn ảnh đại diện').setInputFiles({ name: 'synthetic.png', mimeType: 'image/png', buffer: png })
  await page.getByRole('button', { name: 'Tải ảnh lên' }).click()
  await expect(page.locator('header img')).toBeVisible()
  await page.reload(); await expect(page.getByAltText('Ảnh đại diện')).toBeVisible()
  await page.getByRole('button', { name: 'Xóa ảnh', exact: true }).click()
  await expect(page.locator('header img')).toHaveCount(0)
  const status = await page.evaluate(async () => {
    const { apiClient } = await import('/src/services/apiClient.js')
    try { await apiClient('/users', { auth: true }); return 200 } catch (e) { return e.status }
  })
  expect(status).toBe(403)
  await page.setViewportSize({ width: 390, height: 844 })
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
})
test('admin filters detail edit roles revocation soft-delete restore activate and self protection', async ({ page, request, browser }) => {
  const u = await createUser(request)
  const userContext = await browser.newContext(); const userPage = await userContext.newPage()
  await login(userPage, u.email)
  await login(page, process.env.BOOKINGCARE_E2E_ADMIN_EMAIL, true)
  await page.goto('/admin/users')
  await page.getByLabel('Tìm kiếm').fill(u.email)
  await expect(page.locator('tbody tr')).toHaveCount(1)
  await page.getByRole('link', { name: 'Chi tiết', exact: true }).click()
  await expect(page).toHaveURL(new RegExp('/admin/users/' + u.id + '$'))
  await expect(page.getByRole('heading', { name: 'Người dùng giai đoạn năm' })).toBeVisible()
  await page.getByRole('link', { name: '← Danh sách người dùng' }).click()
  await page.getByLabel('Tìm kiếm').fill(u.email); await expect(page.locator('tbody tr')).toHaveCount(1)
  await page.getByRole('button', { name: 'Sửa', exact: true }).click()
  await page.getByLabel('Họ và tên', { exact: true }).fill('Tên quản trị cập nhật')
  await page.getByRole('button', { name: 'Lưu thông tin' }).click()
  await expect(page.getByRole('link', { name: 'Tên quản trị cập nhật' })).toBeVisible()
  await page.getByRole('button', { name: 'Vai trò', exact: true }).click()
  await expect(page.getByText('Cần hồ sơ tương ứng đang hoạt động.', { exact: false })).toBeVisible()
  await page.locator('.role-row').filter({ has: page.getByText('Admin', { exact: true }) }).getByRole('button', { name: 'Gán vai trò' }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByRole('dialog', { name: 'Quản lý vai trò' })).toBeVisible()
  await page.getByRole('button', { name: 'Đóng', exact: true }).click()
  await userPage.goto('/account/profile'); await expect(userPage).toHaveURL(/\/login$/)
  await login(userPage, u.email, true)
  await page.getByRole('button', { name: 'Vô hiệu hóa', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByText('Ngừng hoạt động', { exact: true })).toBeVisible()
  await userPage.goto('/account/profile'); await expect(userPage).toHaveURL(/\/login$/)
  await page.getByRole('button', { name: 'Xóa mềm', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByText('Không có tài khoản phù hợp.')).toBeVisible()
  await page.getByRole('combobox', { name: 'Tài khoản', exact: true }).selectOption('true')
  await expect(page.getByRole('cell', { name: 'Đã xóa mềm', exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Khôi phục', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByText('Không có tài khoản phù hợp.')).toBeVisible()
  await page.getByRole('combobox', { name: 'Tài khoản', exact: true }).selectOption('false')
  await page.getByRole('button', { name: 'Kích hoạt', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByRole('button', { name: 'Vô hiệu hóa', exact: true })).toBeVisible()
  await login(userPage, u.email, true)
  const self = await page.evaluate(async () => {
    const { apiClient } = await import('/src/services/apiClient.js')
    const me = await apiClient('/users/me', { auth: true })
    try { await apiClient('/users/' + me.id, { auth: true, method: 'DELETE' }); return 200 } catch (e) { return e.status }
  })
  expect(self).toBe(409)
  await userContext.close()
})

