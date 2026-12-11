import { StrictMode } from 'react'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { AuthContext } from '../context/authContextValue.js'
import { NotificationContext } from '../context/notificationContextValue.js'
import { NotificationProvider } from '../context/NotificationContext.jsx'
import { useNotifications } from '../hooks/useNotifications.js'
import NotificationItem from '../components/notification/NotificationItem.jsx'
import NotificationFilters from '../components/notification/NotificationFilters.jsx'
import NotificationsPage from '../pages/account/NotificationsPage.jsx'
import NotificationBell from '../components/notification/NotificationBell.jsx'
import { notificationRoute } from '../utils/notificationRouteUtils.js'
const mocks = vi.hoisted(() => ({ list: vi.fn(), count: vi.fn(), detail: vi.fn(), read: vi.fn(), readAll: vi.fn(), connect: vi.fn(), clients: [] }))
vi.mock('../services/notificationService.js', () => ({ notificationService: mocks }))
vi.mock('../services/signalRService.js', () => ({
  notificationIdentity: s => String(s.user.id) + ':' + s.accessToken,
  connectNotifications: options => { const client = { ...options, stop: vi.fn().mockResolvedValue() }; mocks.clients.push(client); mocks.connect(options); return client },
}))
const notice = { id: '9223372036854775807', title: '<b>Thông báo thử</b>', content: '<script>private</script>', appointmentId: 51, referenceType: 'Appointment.Patient', isRead: false, publishedAt: '2026-12-10T01:00:00Z' }
const auth = id => ({ user: { id, roles: ['Patient', 'Admin'] }, roles: ['Patient', 'Admin'], accessToken: 'session-' + id, isAuthenticated: true, isLoading: false })
function LocationProbe() { return <output data-testid="location">{useLocation().pathname}</output> }
function Probe() { const c = useNotifications(); return <><output data-testid="count">{c.unreadCount}</output><button onClick={c.markAllAsRead}>Read all probe</button><span>{c.notifications[0]?.title}</span></> }
function Root({ id = 10, strict = false }) {
  const tree = <AuthContext.Provider value={auth(id)}><NotificationProvider><Probe /></NotificationProvider></AuthContext.Provider>
  return strict ? <StrictMode>{tree}</StrictMode> : tree
}
beforeEach(() => {
  vi.clearAllMocks(); mocks.clients.length = 0
  mocks.list.mockResolvedValue({ items: [notice] }); mocks.count.mockResolvedValue({ unreadCount: 125 })
  mocks.detail.mockResolvedValue(notice); mocks.read.mockResolvedValue(); mocks.readAll.mockResolvedValue()
})
describe('Notification session isolation and authoritative REST state', () => {
  it('uses REST count and coalesces duplicate bigint signals into one detail/toast', async () => {
    render(<Root />); await screen.findByText('125')
    act(() => { mocks.clients[0].onEvent('NotificationReceived', { notificationId: notice.id }); mocks.clients[0].onEvent('NotificationReceived', { notificationId: notice.id }) })
    await waitFor(() => expect(mocks.detail).toHaveBeenCalledTimes(1))
    expect(mocks.detail.mock.calls[0][0]).toBe(notice.id)
    expect(screen.getByTestId('count')).toHaveTextContent('125')
    expect(document.querySelector('script')).toBeNull()
    expect(document.querySelector('.notification-toast b')).toBeNull()
  })
  it('does not turn numeric IDs or reconnect into notification toasts', async () => {
    render(<Root />); await screen.findByText('125')
    act(() => { mocks.clients[0].onEvent('NotificationReceived', { notificationId: 51 }); mocks.clients[0].onReconnect() })
    await waitFor(() => expect(mocks.list.mock.calls.length).toBeGreaterThan(1))
    expect(mocks.detail).not.toHaveBeenCalled()
  })
  it('reloads after read-all and accepts nonzero count from concurrent notifications', async () => {
    render(<Root />); await screen.findByText('125'); mocks.count.mockResolvedValue({ unreadCount: 2 })
    fireEvent.click(screen.getByText('Read all probe'))
    await waitFor(() => expect(screen.getByTestId('count')).toHaveTextContent('2'))
    expect(mocks.readAll).toHaveBeenCalledTimes(1)
  })
  it('aborts old account requests, stops connection and ignores late old response', async () => {
    let resolve
    mocks.list.mockImplementationOnce(() => new Promise(r => { resolve = r }))
    const view = render(<Root id={10} />); await waitFor(() => expect(mocks.clients).toHaveLength(1))
    const oldSignal = mocks.list.mock.calls[0][1], oldClient = mocks.clients[0]
    mocks.list.mockResolvedValue({ items: [{ ...notice, title: 'Account B' }] }); mocks.count.mockResolvedValue({ unreadCount: 3 })
    view.rerender(<Root id={20} />); await screen.findByText('Account B')
    await act(async () => resolve({ items: [{ ...notice, title: 'Old account secret' }] }))
    expect(oldSignal.aborted).toBe(true); expect(oldClient.stop).toHaveBeenCalledTimes(1)
    expect(screen.queryByText('Old account secret')).toBeNull()
    expect(screen.getByTestId('count')).toHaveTextContent('3')
  })
  it('StrictMode cleans each discarded connection and aborts all requests on unmount', async () => {
    const view = render(<StrictMode><Root /></StrictMode>); await screen.findByText('125')
    expect(mocks.clients.length).toBeGreaterThanOrEqual(2)
    expect(mocks.clients[0].stop).toHaveBeenCalledTimes(1)
    view.unmount(); expect(mocks.clients.at(-1).stop).toHaveBeenCalledTimes(1)
    expect(mocks.list.mock.calls.at(-1)[1].aborted).toBe(true)
  })
})
describe('Bell and safe navigation', () => {
  it('hides guest bell', () => { render(<NotificationBell />); expect(screen.queryByRole('button')).toBeNull() })
  it('renders 99+ badge and closes accessible dropdown on Escape', () => {
    const context = { active: true, notifications: [], unreadCount: 125, reload: vi.fn(), markAllAsRead: vi.fn(), connectionStatus: 'connected' }
    render(<MemoryRouter><NotificationContext.Provider value={context}><NotificationBell /></NotificationContext.Provider></MemoryRouter>)
    expect(screen.getByText('99+')).toBeInTheDocument()
    const button = screen.getByRole('button', { name: 'Thông báo, 125 chưa đọc' })
    fireEvent.click(button); expect(button).toHaveAttribute('aria-expanded', 'true')
    fireEvent.keyDown(document, { key: 'Escape' }); expect(button).toHaveAttribute('aria-expanded', 'false')
    expect(button).toHaveFocus()
  })
  it.each([
    ['Appointment.Patient', ['Admin', 'Patient'], '/patient/appointments/51'],
    ['Appointment.Doctor', ['Patient', 'Doctor'], '/doctor/appointments/51'],
    ['Appointment.Patient', ['Admin'], null],
    ['https://evil.example', ['Admin'], null],
    ['AppointmentNoShow.Patient', ['Patient'], '/patient/appointments/51'],
  ])('routes reference %s only within authorized recipient role', (referenceType, roles, expected) => {
    expect(notificationRoute({ ...notice, referenceType }, roles)).toBe(expected)
  })
})
it('item marks only on explicit click, keeps bigint id and displays action failure', async () => {
  const markAsRead = vi.fn().mockRejectedValue(new Error('Mất kết nối, thử tải lại'))
  render(<MemoryRouter><AuthContext.Provider value={auth(10)}><NotificationContext.Provider value={{ markAsRead }}><NotificationItem notification={notice} /></NotificationContext.Provider></AuthContext.Provider></MemoryRouter>)
  expect(markAsRead).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: /Thông báo thử/ }))
  await screen.findByText('Mất kết nối, thử tải lại')
  expect(markAsRead).toHaveBeenCalledExactlyOnceWith(notice.id)
})
it('filters expose read/type/date changes without client-side database loading', () => {
  const change = vi.fn()
  render(<NotificationFilters query={{}} change={change} />)
  fireEvent.change(screen.getByLabelText('Trạng thái đọc'), { target: { value: 'false' } })
  fireEvent.change(screen.getByLabelText('Loại thông báo'), { target: { value: '0' } })
  fireEvent.change(screen.getByLabelText('Từ ngày công bố'), { target: { value: '2026-12-10' } })
  expect(change.mock.calls).toEqual([['isRead', 'false'], ['type', '0'], ['fromDate', '2026-12-10']])
})
it('center loads one backend page, filters through REST and shows empty state', async () => {
  const c = { revision: 0, unreadCount: 0, markAllAsRead: vi.fn(), reload: vi.fn(), markAsRead: vi.fn() }
  mocks.list.mockResolvedValue({ items: [], pageNumber: 1, pageSize: 20, totalCount: 0, totalPages: 0 })
  render(<MemoryRouter><AuthContext.Provider value={auth(10)}><NotificationContext.Provider value={c}><NotificationsPage /></NotificationContext.Provider></AuthContext.Provider></MemoryRouter>)
  await screen.findByText('Chưa có thông báo phù hợp.')
  fireEvent.change(screen.getByLabelText('Trạng thái đọc'), { target: { value: 'false' } })
  await waitFor(() => expect(mocks.list.mock.calls.at(-1)[0]).toMatchObject({ isRead: 'false', pageNumber: 1, pageSize: 20 }))
})
it('a read response after the old account item unmounts cannot navigate the new account', async () => {
  let resolve
  const markAsRead = vi.fn(() => new Promise(r => { resolve = r }))
  function Tree({ show }) { return <MemoryRouter initialEntries={['/notifications']}><LocationProbe /><AuthContext.Provider value={auth(10)}><NotificationContext.Provider value={{ markAsRead }}>{show && <NotificationItem notification={notice} />}</NotificationContext.Provider></AuthContext.Provider></MemoryRouter> }
  const view = render(<Tree show />)
  fireEvent.click(screen.getByRole('button', { name: /Thông báo thử/ }))
  view.rerender(<Tree show={false} />)
  await act(async () => resolve())
  expect(screen.getByTestId('location')).toHaveTextContent('/notifications')
})
