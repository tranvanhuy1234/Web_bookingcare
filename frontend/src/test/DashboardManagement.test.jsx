import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, expect, it, vi } from 'vitest'
import DashboardPage from '../components/dashboard/DashboardPage.jsx'
const mock = vi.hoisted(() => ({ get: vi.fn(), auth: { user: { id: 30, fullName: 'Synthetic' }, accessToken: 'fake' } }))
vi.mock('../services/dashboardService.js', () => ({ dashboardService: { get: mock.get } }))
vi.mock('../hooks/useAuth.js', () => ({ useAuth: () => mock.auth }))
const data = {
  role: 'Admin', fromDate: '2026-11-12', toDate: '2026-12-11', groupBy: 'day', today: '2026-12-11', generatedAtUtc: '2026-12-11T00:00:00Z',
  summary: { totalAppointments: 10, pending: 2, confirmed: 3, completed: 4, cancelled: 1, completionRate: 40 },
  byStatus: [{ status: 0, count: 2 }, { status: 2, count: 4 }], trend: [{ date: '2026-12-10', count: 6 }, { date: '2026-12-11', count: 4 }],
  bySpecialty: [{ specialtyId: 1, specialtyName: 'Synthetic specialty', count: 10 }], upcoming: [{ id: 50, appointmentCode: 'BC-SYNTHETIC', workDate: '2026-12-12', startTime: '08:00:00', endTime: '08:30:00', status: 1, specialtyName: 'Synthetic specialty' }],
  todayAppointments: 4, counts: { activeUsers: 5, activeDoctors: 2, activePatients: 2, activeSpecialties: 1 },
}
beforeEach(() => { vi.clearAllMocks(); mock.get.mockResolvedValue(data); mock.auth = { user: { id: 30, fullName: 'Synthetic' }, accessToken: 'fake' } })
function page(role = 'admin') { return render(<MemoryRouter><DashboardPage role={role} /></MemoryRouter>) }
it('loads server metrics, exposes admin counts and links without fetching details for each row', async () => {
  page(); await screen.findByText('40%'); expect(mock.get).toHaveBeenCalledTimes(1)
  expect(screen.getByText('Đang hoạt động tại thời điểm xem')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'BC-SYNTHETIC' })).toHaveAttribute('href', '/admin/appointments/50')
  expect(screen.getByRole('link', { name: /Nhật ký hoạt động/ })).toHaveAttribute('href', '/admin/audit-logs')
})
it.each(['doctor','patient'])('hides global counts for %s and uses its own route', async role => {
  page(role); await screen.findByText('40%')
  expect(mock.get.mock.calls[0][0]).toBe(role); expect(screen.queryByText('Đang hoạt động tại thời điểm xem')).not.toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'BC-SYNTHETIC' })).toHaveAttribute('href', '/' + role + '/appointments/50')
})
it('date/group filters apply only on submit and keep profile IDs out of request', async () => {
  page(); await screen.findByText('40%')
  fireEvent.change(screen.getByLabelText('Từ ngày'), { target: { value: '2026-12-01' } }); fireEvent.change(screen.getByLabelText('Đến hết ngày'), { target: { value: '2026-12-11' } })
  fireEvent.change(screen.getByLabelText('Nhóm xu hướng'), { target: { value: 'month' } })
  expect(mock.get).toHaveBeenCalledTimes(1); fireEvent.click(screen.getByRole('button', { name: 'Áp dụng' }))
  await waitFor(() => expect(mock.get.mock.calls.at(-1)[1]).toEqual({ fromDate: '2026-12-01', toDate: '2026-12-11', groupBy: 'month' }))
})
it('reversed dates are rejected locally and preset uses server clinic day', async () => {
  page(); await screen.findByText('40%')
  fireEvent.change(screen.getByLabelText('Từ ngày'), { target: { value: '2026-12-12' } }); fireEvent.change(screen.getByLabelText('Đến hết ngày'), { target: { value: '2026-12-11' } })
  fireEvent.click(screen.getByText('Áp dụng')); expect(screen.getByRole('alert')).toHaveTextContent('Ngày bắt đầu'); expect(mock.get).toHaveBeenCalledTimes(1)
  fireEvent.click(screen.getByRole('button', { name: '7 ngày' }))
  await waitFor(() => expect(mock.get.mock.calls.at(-1)[1]).toEqual({ fromDate: '2026-12-05', toDate: '2026-12-11', groupBy: 'day' }))
})
it('chart has accessible labels and a table alternative', async () => {
  page(); await screen.findByText('40%'); expect(screen.getByRole('list', { name: 'Lịch hẹn theo trạng thái' })).toBeInTheDocument()
  fireEvent.click(screen.getAllByRole('button', { name: 'Xem bảng số liệu' })[0]); expect(screen.getByRole('columnheader', { name: 'Số lịch hẹn' })).toBeInTheDocument()
})
it('zero dataset is an explicit empty state, not demo data', async () => {
  mock.get.mockResolvedValue({ ...data, summary: { totalAppointments: 0, pending: 0, confirmed: 0, completed: 0, cancelled: 0, completionRate: 0 }, byStatus: [], trend: [], bySpecialty: [], upcoming: [], counts: null })
  page(); expect(await screen.findByText('Chưa có lịch hẹn trong khoảng đã chọn. Bạn có thể đổi khoảng ngày.')).toBeInTheDocument(); expect(screen.queryByText('BC-SYNTHETIC')).not.toBeInTheDocument()
})
it('network error clears metrics instead of showing false zero and retry refetches', async () => {
  mock.get.mockRejectedValueOnce(new Error('Statistics unavailable')); page()
  await screen.findByText('Statistics unavailable'); expect(screen.queryByText('40%')).not.toBeInTheDocument()
  fireEvent.click(screen.getByRole('button', { name: 'Thử lại' })); await screen.findByText('40%')
})
it('filter change aborts prior request and late response cannot overwrite new result', async () => {
  let finish
  mock.get.mockImplementationOnce(() => new Promise(resolve => { finish = resolve }))
  page(); await waitFor(() => expect(mock.get).toHaveBeenCalled()); const signal = mock.get.mock.calls[0][2]
  fireEvent.click(screen.getByRole('button', { name: '7 ngày' })); await screen.findByText('40%'); expect(signal.aborted).toBe(true)
  await act(async () => finish({ ...data, summary: { ...data.summary, completionRate: 99 } })); expect(screen.queryByText('99%')).not.toBeInTheDocument()
})
it('account switch aborts pending requests and clears previous metrics', async () => {
  const view = page(); await screen.findByText('40%')
  mock.get.mockImplementationOnce(() => new Promise(() => {})); mock.auth = { ...mock.auth, user: { id: 31 } }
  view.rerender(<MemoryRouter><DashboardPage role="admin" /></MemoryRouter>)
  await waitFor(() => expect(screen.queryByText('40%')).not.toBeInTheDocument()); expect(screen.getByRole('status')).toHaveTextContent('Đang tải')
})
