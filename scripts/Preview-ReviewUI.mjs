// UI-only preview. All HTTP API + Hub traffic intercepted; never SQL/SMTP/real auth.
import { chromium } from '../frontend/node_modules/playwright/index.mjs'
const origin = process.env.BOOKINGCARE_UI_PREVIEW_ORIGIN || 'http://localhost:5173'
const browser = await chromium.launch({ headless: true })
const errors = [], writes = []
let review = null, version = 1
const date = new Date().toISOString().slice(0, 10), now = new Date().toISOString()
const appointment = { id: 50, appointmentCode: 'BC-UI-REVIEW', doctorId: 21, doctorName: 'Synthetic UI Doctor', specialtyId: 1, specialtyName: 'Synthetic specialty', timeSlotId: 41, workDate: date, startTime: '08:00:00', endTime: '08:30:00', status: 2, consultationFee: 200000, rowVersion: 'AAAAAAAAAAE=', createdAt: now }
const doctor = { doctorId: 21, fullName: 'Synthetic UI Doctor', qualification: 'BS', experienceYears: 5, consultationFee: 200000, specialties: [{ id: 1, name: 'Synthetic specialty', slug: 'synthetic-specialty', isPrimary: true }], primarySpecialty: { id: 1, name: 'Synthetic specialty' } }
const pageResult = items => ({ items, pageNumber: 1, pageSize: 10, totalCount: items.length, totalPages: 1, hasPreviousPage: false, hasNextPage: false })
const current = () => ({ ...review, expectedVersion: String(version).padStart(64, 'A'), canEdit: !review.isDeleted && review.moderationStatus !== 2, canDelete: !review.isDeleted, canRestore: review.isDeleted })
const totals = () => {
  const visible = review && review.moderationStatus === 1 && !review.isDeleted
  return { doctorId: 21, averageRating: visible ? review.rating : null, totalReviews: visible ? 1 : 0, ...Object.fromEntries(['oneStarCount', 'twoStarCount', 'threeStarCount', 'fourStarCount', 'fiveStarCount'].map((key, i) => [key, visible && review.rating === i + 1 ? 1 : 0])) }
}
async function session(role) {
  const context = await browser.newContext({ viewport: { width: 390, height: 844 } })
  const page = await context.newPage()
  page.on('pageerror', e => errors.push(e.message))
  await page.route('**/hubs/**', route => route.fulfill({ status: 401, contentType: 'application/json', body: '{"detail":"UI-only mock hub"}' }))
  await page.route('**/api/**', async route => {
    const request = route.request(), path = new URL(request.url()).pathname, method = request.method()
    let data, status = 200
    if (path.endsWith('/auth/csrf')) data = { requestToken: 'synthetic-ui' }
    else if (path.endsWith('/auth/refresh') || path.endsWith('/auth/login')) {
      if (!role) return route.fulfill({ status: 401, contentType: 'application/json', body: '{"detail":"Mock guest"}' })
      data = { accessToken: 'synthetic-ui-only', user: { id: { Patient: 10, Doctor: 20, Admin: 30 }[role], fullName: 'Synthetic UI ' + role, roles: [role] } }
    } else if (path.endsWith('/notifications/unread-count')) data = { unreadCount: 0 }
    else if (path.includes('/notifications')) data = pageResult([])
    else if (path.endsWith('/review-eligibility')) data = { appointmentId: 50, canReview: !review, existingReviewId: review?.id, canEdit: review && !review.isDeleted && review.moderationStatus !== 2, canRestore: review?.isDeleted || false, reasonCode: review?.moderationStatus === 2 ? 'REVIEW_HIDDEN' : null }
    else if (path === '/api/patient/reviews' && method === 'POST') {
      writes.push('patient-create'); const body = request.postDataJSON()
      review = { ...body, id: 100, appointmentId: 50, appointmentCode: appointment.appointmentCode, doctorId: 21, doctorName: doctor.fullName, moderationStatus: 0, isDeleted: false, createdAt: now, doctorReply: null }
      version++; data = current(); status = 201
    } else if (path === '/api/patient/reviews/100' && method === 'PUT') {
      writes.push('patient-edit'); Object.assign(review, request.postDataJSON(), { moderationStatus: 0, doctorReply: null, repliedAt: null, updatedAt: now }); version++; data = current()
    } else if (path === '/api/admin/reviews/100/approve' && method === 'PATCH') {
      writes.push('admin-approve'); review.moderationStatus = 1; review.moderatedAt = now; version++; data = { review: current(), patientId: 11, patientName: 'Synthetic private patient', canModerate: true }
    } else if (path === '/api/doctor/reviews/100/reply' && method === 'POST') {
      writes.push('doctor-reply'); review.doctorReply = request.postDataJSON().reply; review.repliedAt = now; version++; data = { ...current(), reviewerDisplayName: 'Bệnh nhân ẩn danh', canReply: true }
    } else if (path === '/api/patient/reviews/100') data = current()
    else if (path === '/api/admin/reviews/100') data = { review: current(), patientId: 11, patientName: 'Synthetic private patient', canModerate: true }
    else if (path === '/api/doctor/reviews/100') data = { ...current(), reviewerDisplayName: 'Bệnh nhân ẩn danh', canReply: true }
    else if (path === '/api/patient/appointments/50') data = appointment
    else if (path.endsWith('/appointments/50/history')) data = pageResult([])
    else if (path === '/api/doctors/21/reviews') data = pageResult(review && review.moderationStatus === 1 && !review.isDeleted ? [{ id: 100, rating: review.rating, comment: review.comment, reviewerDisplayName: 'Bệnh nhân ẩn danh', doctorReply: review.doctorReply, repliedAt: review.repliedAt, createdAt: now, isVerifiedReview: true }] : [])
    else if (path.endsWith('/rating-summary') || path.endsWith('/reviews/summary')) data = totals()
    else if (path === '/api/doctors/21') data = { ...doctor, ...totals() }
    else if (path.endsWith('/available-dates') || path.endsWith('/available-slots')) data = []
    else if (path === '/api/patient/reviews') data = pageResult(review ? [current()] : [])
    else if (path === '/api/doctor/reviews') data = pageResult(review && review.moderationStatus === 1 ? [{ ...current(), reviewerDisplayName: 'Bệnh nhân ẩn danh', canReply: true }] : [])
    else if (path === '/api/admin/reviews') data = pageResult(review ? [{ review: current(), patientName: 'Synthetic private patient' }] : [])
    else if (path === '/api/doctors') data = pageResult([{ ...doctor, ...totals() }])
    else data = pageResult([])
    await route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(data) })
  })
  return { context, page }
}
try {
  const patient = await session('Patient')
  await patient.page.goto(origin + '/patient/appointments/50')
  await patient.page.getByRole('button', { name: 'Đánh giá bác sĩ', exact: true }).click()
  await patient.page.getByRole('radio', { name: '4 sao — Hài lòng' }).check()
  await patient.page.getByLabel('Nhận xét (không bắt buộc)').fill('Synthetic UI review only')
  if (writes.length) throw new Error('Star selection must not submit')
  await patient.page.getByRole('button', { name: 'Gửi đánh giá', exact: true }).click()
  await patient.page.getByText('Đã gửi đánh giá, đang chờ kiểm duyệt.', { exact: true }).waitFor()
  await patient.context.close()
  const admin = await session('Admin')
  await admin.page.goto(origin + '/admin/reviews/100')
  await admin.page.getByRole('button', { name: 'Phê duyệt', exact: true }).click()
  await admin.page.getByRole('button', { name: 'Xác nhận quyết định', exact: true }).click()
  await admin.page.getByRole('button', { name: 'Ẩn đánh giá', exact: true }).waitFor()
  await admin.context.close()
  const publicView = await session(null)
  await publicView.page.goto(origin + '/doctors/21')
  await publicView.page.getByText('Bệnh nhân ẩn danh', { exact: true }).waitFor()
  if (await publicView.page.getByText('Synthetic private patient', { exact: true }).count()) throw new Error('Private reviewer leaked')
  if (await publicView.page.evaluate(() => document.documentElement.scrollWidth > innerWidth)) throw new Error('Public mobile overflow')
  await publicView.context.close()
  const doctorView = await session('Doctor')
  await doctorView.page.goto(origin + '/doctor/reviews/100')
  await doctorView.page.getByRole('button', { name: 'Tạo phản hồi', exact: true }).click()
  await doctorView.page.getByLabel('Phản hồi của bác sĩ', { exact: true }).fill('Synthetic UI reply only')
  await doctorView.page.getByRole('button', { name: 'Lưu phản hồi', exact: true }).click()
  await doctorView.page.getByText('Synthetic UI reply only', { exact: true }).waitFor()
  await doctorView.context.close()
  const editView = await session('Patient')
  await editView.page.goto(origin + '/patient/reviews/100')
  await editView.page.getByRole('button', { name: 'Chỉnh sửa đánh giá', exact: true }).click()
  await editView.page.getByText(/phản hồi cũ của bác sĩ sẽ bị xóa/).waitFor()
  await editView.page.getByRole('radio', { name: '3 sao — Bình thường' }).check()
  await editView.page.getByRole('button', { name: 'Lưu và gửi kiểm duyệt', exact: true }).click()
  await editView.page.getByText('Chờ kiểm duyệt', { exact: true }).first().waitFor()
  if (await editView.page.getByText('Synthetic UI reply only', { exact: true }).count()) throw new Error('Old reply retained')
  const mobileOverflow = await editView.page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await editView.page.setViewportSize({ width: 1440, height: 900 })
  const desktopOverflow = await editView.page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await editView.context.close()
  console.log(JSON.stringify({ mode: 'ALL API/HUB MOCKED, NO SQL/SMTP/AUTH WRITES', patientCreate: true, adminApprove: true, anonymousPublicReview: true, doctorReply: true, patientEdit: true, pendingAfterEdit: true, replyReset: true, mockWrites: writes, mobileOverflow, desktopOverflow, runtimeErrors: errors }))
  if (errors.length || mobileOverflow || desktopOverflow || writes.length !== 4) throw new Error('Review UI preview failed')
} finally { await browser.close() }
