import { StrictMode } from 'react'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, expect, it, vi } from 'vitest'
import StarRating from '../components/review/StarRating.jsx'
import RatingDisplay from '../components/review/RatingDisplay.jsx'
import RatingSummary from '../components/review/RatingSummary.jsx'
import ReviewForm from '../components/review/ReviewForm.jsx'
import ReviewCard from '../components/review/ReviewCard.jsx'
import ReviewStatusBadge from '../components/review/ReviewStatusBadge.jsx'
import ReviewModerationModal from '../components/review/ReviewModerationModal.jsx'
import EditReviewModal from '../components/review/EditReviewModal.jsx'
import ReplyForm from '../components/review/ReplyForm.jsx'
import ReviewListPage from '../components/review/ReviewListPage.jsx'
import ReviewDetailPage from '../components/review/ReviewDetailPage.jsx'
import DoctorReviewsSection from '../components/review/DoctorReviewsSection.jsx'
import AppointmentReviewPanel from '../components/review/AppointmentReviewPanel.jsx'
const m = vi.hoisted(() => {
  const area = () => ({ list: vi.fn(), detail: vi.fn(), eligibility: vi.fn(), summary: vi.fn(), moderate: vi.fn(), update: vi.fn(), create: vi.fn(), remove: vi.fn() })
  return { patient: area(), doctor: area(), admin: area(), publicList: vi.fn(), publicSummary: vi.fn() }
})
vi.mock('../services/reviewService.js', () => ({ reviewService: m }))
const review = { id: 100, appointmentId: 50, appointmentCode: 'BC-UNIT', doctorId: 21, doctorName: 'Synthetic Doctor', rating: 4, comment: 'Review text', moderationStatus: 0, createdAt: '2026-12-10T01:00:00Z', expectedVersion: 'A'.repeat(64), canEdit: true, canDelete: true, canRestore: false }
const page = items => ({ items, totalCount: items.length, pageNumber: 1, pageSize: 10, totalPages: 1, hasPreviousPage: false, hasNextPage: false })
const summary = { averageRating: 4.4, totalReviews: 30, fiveStarCount: 20, fourStarCount: 6, threeStarCount: 2, twoStarCount: 1, oneStarCount: 1 }
beforeEach(() => {
  HTMLDialogElement.prototype.showModal = function () { this.open = true }
  HTMLDialogElement.prototype.close = function () { this.open = false }
  vi.clearAllMocks()
  for (const area of ['patient', 'doctor', 'admin']) { m[area].list.mockResolvedValue(page([])); m[area].detail.mockResolvedValue(review) }
  m.patient.eligibility.mockResolvedValue({ appointmentId: 50, canReview: true })
  m.patient.create.mockResolvedValue(review); m.patient.update.mockResolvedValue(review)
  m.publicList.mockResolvedValue(page([])); m.publicSummary.mockResolvedValue(summary); m.doctor.summary.mockResolvedValue(summary)
})
it('star rating is controlled, starts unselected and selection does not submit', () => {
  const change = vi.fn()
  render(<StarRating value={null} onChange={change} />)
  expect(screen.getAllByRole('radio').every(r => !r.checked)).toBe(true)
  fireEvent.click(screen.getByRole('radio', { name: '3 sao — Bình thường' }))
  expect(change).toHaveBeenCalledExactlyOnceWith(3)
})
it('review form cannot silently submit 5 stars and prevents duplicate sends', async () => {
  let resolve
  const submit = vi.fn(() => new Promise(r => { resolve = r }))
  render(<ReviewForm onSubmit={submit} />)
  fireEvent.click(screen.getByRole('button', { name: 'Gửi đánh giá' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Vui lòng chủ động chọn')
  expect(submit).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('radio', { name: '1 sao — Rất không hài lòng' }))
  fireEvent.change(screen.getByLabelText('Nhận xét (không bắt buộc)'), { target: { value: '   ' } })
  fireEvent.click(screen.getByRole('button', { name: 'Gửi đánh giá' }))
  expect(submit).toHaveBeenCalledExactlyOnceWith({ rating: 1, comment: null })
  expect(screen.getByRole('button', { name: 'Đang gửi…' })).toBeDisabled()
  await act(async () => resolve())
})
it('shows public privacy warning and counts comment characters', () => {
  render(<ReviewForm onSubmit={vi.fn()} />)
  fireEvent.change(screen.getByLabelText('Nhận xét (không bắt buộc)'), { target: { value: 'abc' } })
  expect(screen.getByText('3/2000 ký tự')).toBeInTheDocument()
  expect(screen.getByText(/Vui lòng không đưa số điện thoại/)).toBeInTheDocument()
})
it('rating summary uses whole summary and handles zero reviews without NaN or zero-star impression', () => {
  const view = render(<RatingSummary summary={summary} />)
  expect(screen.getByText('4,4/5')).toBeInTheDocument()
  expect(screen.getAllByRole('meter')).toHaveLength(5)
  view.rerender(<RatingSummary summary={{ averageRating: null, totalReviews: 0 }} />)
  expect(screen.getByText('Chưa có đánh giá')).toBeInTheDocument()
  expect(screen.getAllByRole('meter').every(meter => meter.getAttribute('value') === '0')).toBe(true)
})
it('display is read-only and does not round the data before backend sorting', () => {
  render(<RatingDisplay value={4.433333} total={30} />)
  expect(screen.getByText('4,4/5')).toBeInTheDocument(); expect(screen.queryByRole('radio')).toBeNull()
})
it('public card renders text safely and ignores private fields', () => {
  render(<MemoryRouter><ReviewCard review={{ ...review, comment: '<script>alert(1)</script>', reviewerDisplayName: 'Bệnh nhân ẩn danh', patientName: 'Private full name', moderationReason: 'Private moderation' }} /></MemoryRouter>)
  expect(screen.getByText('<script>alert(1)</script>')).toBeInTheDocument()
  expect(document.querySelector('script')).toBeNull(); expect(screen.queryByText('Private full name')).toBeNull(); expect(screen.queryByText('Private moderation')).toBeNull()
})
it.each([[0, 'Chờ kiểm duyệt'], [1, 'Đã công bố'], [2, 'Đã ẩn'], [3, 'Đã từ chối']])('status %s has a text label', (status, label) => {
  render(<ReviewStatusBadge status={status} />); expect(screen.getByText(label)).toBeInTheDocument()
})
it('admin reject requires reason and sends the viewed version exactly once on conflict', async () => {
  const conflict = vi.fn()
  m.admin.moderate.mockRejectedValue(Object.assign(new Error('Dữ liệu đã thay đổi'), { status: 409 }))
  render(<ReviewModerationModal review={review} action="reject" onClose={vi.fn()} onSaved={vi.fn()} onConflict={conflict} />)
  fireEvent.click(screen.getByRole('button', { name: 'Xác nhận quyết định' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Vui lòng nhập lý do')
  expect(m.admin.moderate).not.toHaveBeenCalled()
  fireEvent.change(screen.getByLabelText(/Lý do kiểm duyệt/), { target: { value: 'Private policy' } })
  fireEvent.click(screen.getByRole('button', { name: 'Xác nhận quyết định' }))
  await screen.findByText('Dữ liệu đã thay đổi')
  expect(conflict).toHaveBeenCalledTimes(1)
  expect(m.admin.moderate).toHaveBeenCalledExactlyOnceWith(100, 'reject', { expectedVersion: review.expectedVersion, reason: 'Private policy' })
})
it('published edit warns about pending moderation and losing reply', () => {
  render(<EditReviewModal review={{ ...review, moderationStatus: 1 }} onSaved={vi.fn()} onClose={vi.fn()} />)
  expect(screen.getByText(/phản hồi cũ của bác sĩ sẽ bị xóa/)).toBeInTheDocument()
})
it('reply requires text and forwards backend failure', async () => {
  const submit = vi.fn().mockRejectedValue(new Error('Không còn quyền phản hồi'))
  render(<ReplyForm onSubmit={submit} onCancel={vi.fn()} />)
  fireEvent.click(screen.getByRole('button', { name: 'Lưu phản hồi' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Phản hồi bắt buộc')
  fireEvent.change(screen.getByLabelText('Phản hồi của bác sĩ'), { target: { value: 'Thanks' } })
  fireEvent.click(screen.getByRole('button', { name: 'Lưu phản hồi' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Không còn quyền phản hồi')
})
it.each(['patient', 'doctor', 'admin'])('loads %s list with its scoped API and handles empty state', async role => {
  render(<MemoryRouter><ReviewListPage role={role} /></MemoryRouter>)
  await screen.findByText('Chưa có đánh giá phù hợp.')
  expect(m[role].list).toHaveBeenCalled()
  fireEvent.change(screen.getByLabelText('Lọc số sao'), { target: { value: '2' } })
  await waitFor(() => expect(m[role].list.mock.calls.at(-1)[0]).toMatchObject({ rating: '2', pageNumber: 1 }))
})
it('hidden review detail does not offer ordinary patient edit', async () => {
  m.patient.detail.mockResolvedValue({ ...review, moderationStatus: 2, canEdit: false, moderationReason: 'Privacy' })
  render(<MemoryRouter initialEntries={['/patient/reviews/100']}><Routes><Route path="/patient/reviews/:id" element={<ReviewDetailPage role="patient" />} /></Routes></MemoryRouter>)
  await screen.findByText('Lý do kiểm duyệt: Privacy')
  expect(screen.queryByRole('button', { name: 'Chỉnh sửa đánh giá' })).toBeNull()
})
it('public section calls one list page and one summary, never a summary per review', async () => {
  m.publicList.mockResolvedValue(page([{ ...review, reviewerDisplayName: 'Bệnh nhân ẩn danh' }]))
  render(<MemoryRouter><DoctorReviewsSection doctorId={21} /></MemoryRouter>)
  await screen.findByText('Review text'); expect(m.publicSummary).toHaveBeenCalledTimes(1)
  expect(m.publicList.mock.calls[0][1]).toMatchObject({ pageNumber: 1, pageSize: 10 })
})
it('eligibility renders create action but selecting a star does not create a review', async () => {
  render(<MemoryRouter><AppointmentReviewPanel appointment={{ id: 50, doctorName: 'Synthetic doctor' }} /></MemoryRouter>)
  fireEvent.click(await screen.findByRole('button', { name: 'Đánh giá bác sĩ' }))
  fireEvent.click(screen.getByRole('radio', { name: '5 sao — Rất hài lòng' }))
  expect(m.patient.create).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Gửi đánh giá' }))
  await screen.findByText('Đã gửi đánh giá, đang chờ kiểm duyệt.')
  expect(m.patient.create).toHaveBeenCalledExactlyOnceWith({ appointmentId: 50, rating: 5, comment: null })
})
it('StrictMode aborts discarded private list requests and all active reads on unmount', async () => {
  const view = render(<StrictMode><MemoryRouter><ReviewListPage role="patient" /></MemoryRouter></StrictMode>)
  await screen.findByText('Chưa có đánh giá phù hợp.')
  expect(m.patient.list.mock.calls.length).toBeGreaterThanOrEqual(2)
  expect(m.patient.list.mock.calls[0][1].aborted).toBe(true)
  view.unmount(); expect(m.patient.list.mock.calls.at(-1)[1].aborted).toBe(true)
})
