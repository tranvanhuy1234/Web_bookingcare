import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, expect, it, vi } from 'vitest'
import AuditLogPage from '../pages/admin/AuditLogPage.jsx'
import AuditLogDiffViewer from '../components/audit-logs/AuditLogDiffViewer.jsx'
import AuditLogStatus from '../components/audit-logs/AuditLogStatus.jsx'
const mock = vi.hoisted(() => ({ list: vi.fn(), detail: vi.fn(), auth: { user: { id: 30 }, accessToken: 'fake', roles: ['Admin'], isAuthenticated: true } }))
vi.mock('../hooks/useAuth.js', () => ({ useAuth: () => mock.auth }))
vi.mock('../services/auditLogService.js', () => ({ auditLogService: { getAuditLogs: mock.list, getAuditLogById: mock.detail } }))
const row = { id: '9007199254740993', userId: 30, actorDisplayName: 'Synthetic admin', action: 'Entity.Deactivated', entityName: 'User', entityId: '10', isSuccess: true, createdAt: '2026-12-10T17:00:00', correlationId: 'a'.repeat(32) }
const page = items => ({ items, pageNumber: 1, pageSize: 20, totalCount: items.length, totalPages: 1, hasNextPage: false, hasPreviousPage: false })
beforeEach(() => {
  vi.clearAllMocks()
  HTMLDialogElement.prototype.showModal = function () { this.open = true }
  HTMLDialogElement.prototype.close = function () { this.open = false }
  mock.list.mockResolvedValue(page([row])); mock.detail.mockResolvedValue({ ...row, oldValues: '{"IsActive":true}', newValues: '{"IsActive":false}', statusCode: null })
})
it('page loads list only; opens selected bigint detail, supports correlation filter and has no mutation controls', async () => {
  render(<AuditLogPage />)
  await screen.findByText('Synthetic admin'); expect(mock.detail).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Xem chi tiết' }))
  await screen.findByText(row.id); expect(mock.detail).toHaveBeenCalledWith(row.id, expect.any(AbortSignal))
  expect(screen.getByText('Đã thay đổi')).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: /^Sửa$|^Xóa$|Export/ })).not.toBeInTheDocument()
  fireEvent.click(screen.getByRole('button', { name: 'Xem hoạt động cùng Request' }))
  await waitFor(() => expect(mock.list.mock.calls.at(-1)[0].correlationId).toBe(row.correlationId))
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
})
it('filters reset page and send server-side actor/action/entity/date/success/sort values', async () => {
  render(<AuditLogPage />); await screen.findByText('Synthetic admin')
  for (const [label, value] of [['Mã người thực hiện','10'], ['Hành động','Appointment.Cancelled'], ['Định danh đối tượng','50'], ['Từ ngày','2026-12-10'], ['Đến hết ngày','2026-12-12']]) fireEvent.change(screen.getByLabelText(label), { target: { value } })
  fireEvent.change(screen.getByLabelText('Đối tượng'), { target: { value: 'Appointment' } })
  fireEvent.change(screen.getByLabelText('Kết quả'), { target: { value: 'false' } })
  fireEvent.change(screen.getByLabelText('Thời gian'), { target: { value: 'asc' } })
  await waitFor(() => expect(mock.list.mock.calls.at(-1)[0]).toMatchObject({ userId: '10', entityName: 'Appointment', action: 'Appointment.Cancelled', isSuccess: 'false', fromDate: '2026-12-10', toDate: '2026-12-12', sortDirection: 'asc', pageNumber: 1 }))
})
it('detail request is aborted when modal closes and stale result is not displayed', async () => {
  let finish
  mock.detail.mockImplementation(() => new Promise(resolve => { finish = resolve }))
  render(<AuditLogPage />); await screen.findByText('Synthetic admin'); fireEvent.click(screen.getByText('Xem chi tiết'))
  await screen.findByText('Đang tải nhật ký…'); const signal = mock.detail.mock.calls[0][1]
  fireEvent.click(screen.getByRole('button', { name: 'Đóng' })); expect(signal.aborted).toBe(true)
  await act(async () => finish({ ...row, userAgent: 'stale agent' })); expect(screen.queryByText('stale agent')).not.toBeInTheDocument()
})
it('stale list response after filter change is ignored and previous request is aborted', async () => {
  let finish
  mock.list.mockImplementationOnce(() => new Promise(resolve => { finish = resolve }))
  render(<AuditLogPage />); await waitFor(() => expect(mock.list).toHaveBeenCalled())
  const signal = mock.list.mock.calls[0][1]
  fireEvent.change(screen.getByLabelText('Đối tượng'), { target: { value: 'Review' } })
  await screen.findByText('Synthetic admin'); expect(signal.aborted).toBe(true)
  await act(async () => finish(page([{ ...row, actorDisplayName: 'Stale actor' }]))); expect(screen.queryByText('Stale actor')).not.toBeInTheDocument()
})
it('empty and error states are explicit and reload uses existing API', async () => {
  mock.list.mockResolvedValueOnce(page([])); render(<AuditLogPage />); await screen.findByText('Không có nhật ký phù hợp.')
  mock.list.mockRejectedValueOnce(new Error('Cannot read audit'))
  fireEvent.click(screen.getByRole('button', { name: 'Làm mới danh sách' })); expect(await screen.findByRole('alert')).toHaveTextContent('Cannot read audit')
})
it('logout or account switch remount clears selected private detail', async () => {
  const view = render(<AuditLogPage />); await screen.findByText('Synthetic admin'); fireEvent.click(screen.getByText('Xem chi tiết')); await screen.findByText(row.id)
  mock.auth = { ...mock.auth, user: { id: 31 } }; view.rerender(<AuditLogPage />)
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
})
it('diff uses text nodes, marks additions/removals and never executes HTML', () => {
  render(<AuditLogDiffViewer oldValues='{"Old":1,"Changed":false}' newValues='{"Added":"<script>plain</script>","Changed":true}' />)
  expect(screen.getByText('<script>plain</script>')).toBeInTheDocument(); expect(document.querySelector('script')).toBeNull()
  expect(screen.getByText('Được thêm')).toBeInTheDocument(); expect(screen.getByText('Được loại bỏ')).toBeInTheDocument(); expect(screen.getByText('Đã thay đổi')).toBeInTheDocument()
})
it.each(['secret invalid json', '"bad"', '[1]'])('malformed diff fails closed without showing raw %s', value => {
  render(<AuditLogDiffViewer oldValues={value} newValues={null} />)
  expect(screen.getByText('Dữ liệu nhật ký không thể hiển thị.')).toBeInTheDocument(); expect(screen.queryByText(value)).not.toBeInTheDocument()
})
it('null snapshots do not invent before or after values', () => {
  render(<AuditLogDiffViewer oldValues={null} newValues={null} />)
  expect(screen.getByText('Không có dữ liệu trước thay đổi.')).toBeInTheDocument(); expect(screen.getByText('Không có dữ liệu sau thay đổi.')).toBeInTheDocument()
})
it('success and failure labels are accessible independent of color', () => {
  render(<><AuditLogStatus success /><AuditLogStatus success={false} /></>); expect(screen.getByText('Thành công')).toBeInTheDocument(); expect(screen.getByText('Thất bại')).toBeInTheDocument()
})
