import { test, expect } from '@playwright/test'
import { execFileSync } from 'node:child_process'
const password = 'Bamboo river lantern 903!'
const root = '/api/admin/specialties'
async function login(page, email) {
  await page.goto('/login'); await page.getByLabel('Email', { exact: true }).fill(email)
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()
}
async function png(page, color = '#18a58c') {
  return Buffer.from(await page.evaluate(color => {
    const c = document.createElement('canvas'); c.width = 1500; c.height = 1000
    const ctx = c.getContext('2d'); ctx.fillStyle = color; ctx.fillRect(0, 0, c.width, c.height)
    return c.toDataURL('image/png').split(',')[1]
  }, color), 'base64')
}
function seedDoctor(userId, specialtyId, active) {
  const database = process.env.BOOKINGCARE_E2E_TEST_DATABASE
  if (!database?.startsWith('BookingCareDB_Tests_') || !Number.isSafeInteger(userId) || !Number.isSafeInteger(specialtyId)) throw new Error('Unsafe fixture target')
  const sql = active ? `
    SET XACT_ABORT ON; BEGIN TRAN;
    IF DB_NAME() NOT LIKE 'BookingCareDB_Tests[_]%' THROW 51000,'Not a test database',1;
    IF NOT EXISTS(SELECT 1 FROM UserRoles WHERE UserId=${userId} AND RoleId=2)
      INSERT UserRoles(UserId,RoleId,AssignedAt) VALUES(${userId},2,SYSUTCDATETIME());
    INSERT Doctors(UserId,ExperienceYears,ConsultationFee,IsActive,IsDeleted,CreatedAt)
      VALUES(${userId},0,0,1,0,SYSUTCDATETIME());
    DECLARE @doctorId int=SCOPE_IDENTITY();
    INSERT DoctorSpecialties(DoctorId,SpecialtyId,IsPrimary,IsActive,AssignedAt)
      VALUES(@doctorId,${specialtyId},1,1,SYSUTCDATETIME());
    COMMIT;` : `
    IF DB_NAME() NOT LIKE 'BookingCareDB_Tests[_]%' THROW 51000,'Not a test database',1;
    UPDATE DoctorSpecialties SET IsActive=0 WHERE SpecialtyId=${specialtyId} AND DoctorId IN(SELECT Id FROM Doctors WHERE UserId=${userId});`
  execFileSync('sqlcmd', ['-S', 'localhost', '-E', '-C', '-I', '-d', database, '-b', '-Q', sql], { stdio: 'pipe' })
}
test('admin specialty create/image, guest home/detail/search, stable slug, guards, lifecycle and image removal', async ({ page, browser, request }) => {
  const errors = []; page.on('pageerror', e => errors.push(e.message))
  await login(page, process.env.BOOKINGCARE_E2E_ADMIN_EMAIL)
  await expect(page).toHaveURL(/\/admin$/)
  await page.goto('/admin/specialties')
  await page.getByRole('button', { name: 'Thêm chuyên khoa', exact: true }).click()
  const name = 'Chuyên khoa ' + crypto.randomUUID().slice(0, 8)
  await page.getByLabel('Tên chuyên khoa', { exact: true }).fill(name)
  await page.getByRole('textbox', { name: 'Mô tả', exact: true }).fill('Mô tả chuyên khoa thử nghiệm')
  await page.getByLabel('Ảnh chuyên khoa (không bắt buộc)').setInputFiles({ name: 'synthetic.png', mimeType: 'image/png', buffer: await png(page) })
  const createdPromise = page.waitForResponse(r => r.url().endsWith(root) && r.request().method() === 'POST')
  await page.getByRole('button', { name: 'Lưu chuyên khoa', exact: true }).click()
  const createdResponse = await createdPromise; expect(createdResponse.status()).toBe(201)
  const s = await createdResponse.json()
  await expect(page.getByRole('dialog')).toHaveCount(0)
  await page.getByLabel('Tìm chuyên khoa').fill(name)
  await expect(page.locator('tbody tr')).toHaveCount(1)
  const guestContext = await browser.newContext(); const guest = await guestContext.newPage()
  await guest.goto('http://localhost:5173/')
  await expect(guest.getByRole('heading', { name: 'Chuyên khoa khám bệnh' })).toBeVisible()
  await guest.getByRole('link').filter({ has: guest.getByRole('heading', { name, exact: true }) }).click()
  await expect(guest).toHaveURL(new RegExp('/specialties/' + s.slug + '$'))
  await expect(guest.getByText('Mô tả chuyên khoa thử nghiệm')).toBeVisible()
  await expect(guest.locator('main img')).toBeVisible()
  await guest.goto('http://localhost:5173/specialties')
  await guest.getByLabel('Tìm chuyên khoa').fill(s.slug)
  await expect(guest.locator('.specialty-card')).toHaveCount(1)
  await guest.setViewportSize({ width: 390, height: 844 })
  expect(await guest.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
  await page.getByRole('button', { name: 'Sửa thông tin', exact: true }).click()
  await page.getByLabel('Tên chuyên khoa', { exact: true }).fill(name + ' mới')
  await page.getByRole('textbox', { name: 'Mô tả', exact: true }).fill('Mô tả đã chỉnh sửa')
  await page.getByRole('button', { name: 'Lưu chuyên khoa', exact: true }).click()
  await expect(page.getByRole('dialog')).toHaveCount(0)
  await guest.goto('http://localhost:5173/specialties/' + s.slug)
  await expect(guest.getByRole('heading', { name: name + ' mới', exact: true })).toBeVisible()
  await page.getByRole('link', { name: 'Chi tiết và hình ảnh', exact: true }).click()
  const actor = await page.evaluate(async () => {
    const { apiClient } = await import('/src/services/apiClient.js')
    return (await apiClient('/auth/me', { auth: true })).id
  })
  seedDoctor(actor, s.id, true)
  await page.getByRole('button', { name: 'Xóa mềm', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByRole('alert')).toContainText('bác sĩ đang hoạt động')
  await page.getByRole('button', { name: 'Đóng', exact: true }).click()
  seedDoctor(actor, s.id, false)
  await page.getByRole('button', { name: 'Ngừng hoạt động', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByRole('button', { name: 'Kích hoạt', exact: true })).toBeVisible()
  expect((await request.get('/api/specialties/' + s.slug)).status()).toBe(404)
  await page.getByRole('button', { name: 'Xóa mềm', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByRole('button', { name: 'Khôi phục', exact: true })).toBeVisible()
  await page.getByRole('link', { name: '← Danh sách chuyên khoa' }).click()
  await page.getByLabel('Tìm chuyên khoa').fill(name)
  await expect(page.getByText('Chưa có chuyên khoa phù hợp.')).toBeVisible()
  await page.getByRole('combobox', { name: 'Bản ghi' }).selectOption('true')
  await expect(page.locator('tbody tr')).toHaveCount(1)
  await page.getByRole('button', { name: 'Khôi phục', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByText('Chưa có chuyên khoa phù hợp.')).toBeVisible()
  await page.getByRole('combobox', { name: 'Bản ghi' }).selectOption('false')
  await page.getByRole('button', { name: 'Kích hoạt', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByRole('button', { name: 'Ngừng hoạt động', exact: true })).toBeVisible()
  await page.getByRole('link', { name: 'Chi tiết và hình ảnh', exact: true }).click()
  await page.getByLabel('Chọn ảnh chuyên khoa').setInputFiles({ name: 'replacement.png', mimeType: 'image/png', buffer: await png(page, '#99bc65') })
  await page.getByRole('button', { name: 'Tải ảnh chuyên khoa', exact: true }).click()
  await expect(page.getByRole('button', { name: 'Xóa ảnh chuyên khoa', exact: true })).toBeEnabled()
  await page.getByRole('button', { name: 'Xóa ảnh chuyên khoa', exact: true }).click()
  await page.getByRole('button', { name: 'Xác nhận', exact: true }).click()
  await expect(page.getByRole('button', { name: 'Xóa ảnh chuyên khoa', exact: true })).toBeDisabled()
  await guest.goto('http://localhost:5173/specialties/' + s.slug)
  await expect(guest.getByLabel('Chưa có hình ảnh')).toBeVisible()
  expect(errors).toEqual([])
  await guestContext.close()
})
test('new unverified Patient can browse specialties but admin specialty API returns403', async ({ page }) => {
  const email = crypto.randomUUID().replaceAll('-', '') + '@example.invalid'
  await page.goto('/register'); await page.getByLabel('Họ và tên', { exact: true }).fill('Bệnh nhân chuyên khoa')
  await page.getByLabel('Email', { exact: true }).fill(email)
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password)
  await page.getByLabel('Xác nhận mật khẩu', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Tạo tài khoản bệnh nhân' }).click()
  await expect(page).toHaveURL(/\/login$/)
  await page.getByLabel('Mật khẩu', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click()
  await expect(page).toHaveURL(/\/patient$/)
  const statuses = await page.evaluate(async () => {
    const { apiClient } = await import('/src/services/apiClient.js')
    let admin
    try { await apiClient('/admin/specialties', { auth: true }); admin = 200 } catch (e) { admin = e.status }
    await apiClient('/specialties')
    return admin
  })
  expect(statuses).toBe(403)
  await page.goto('/specialties'); await expect(page.getByRole('heading', { name: 'Chuyên khoa khám bệnh' })).toBeVisible()
})

