import { chooseBookingDate } from './bookingTestHelpers.js'
import { render, screen, fireEvent, waitFor } from '@testing-library/react'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { beforeEach, it, expect, vi } from 'vitest'
import { useState } from 'react'
import DoctorDetailPage from '../pages/public/DoctorDetailPage.jsx'
import { doctorService } from '../services/doctorService.js'
import ScheduleForm from '../components/schedule/ScheduleForm.jsx'
import TimeSlotGrid from '../components/schedule/TimeSlotGrid.jsx'
import TimeSlotPreview from '../components/schedule/TimeSlotPreview.jsx'
import ScheduleCalendar from '../components/schedule/ScheduleCalendar.jsx'
import DoctorAvailability from '../components/schedule/DoctorAvailability.jsx'
import ScheduleDetail from '../components/schedule/ScheduleDetail.jsx'
import { useCalendar, useSchedules } from '../hooks/useSchedules.js'
import { scheduleService } from '../services/scheduleService.js'
import { previewSlots } from '../utils/timeUtils.js'
import { calendarRange, moveCalendar, addDays, clinicToday } from '../utils/dateUtils.js'
vi.mock('../services/scheduleService.js', () => ({ scheduleService: {
  doctor: { list: vi.fn(), detail: vi.fn(), update: vi.fn() }, admin: { list: vi.fn(), detail: vi.fn() },
  availableDates: vi.fn(), availableSlots: vi.fn(),
} }))
vi.mock('../services/doctorService.js', () => ({ doctorService: { detail: vi.fn(), adminList: vi.fn().mockResolvedValue({ items: [], hasNextPage: false }) } }))
const slot = { id: 40, doctorScheduleId: 30, startTime: '08:00:00', endTime: '08:30:00', status: 'Available', isBlocked: false, isBooked: false, isExpired: false, rowVersion: 'AAAAAAAAAAE=' }
const summary = { id: 30, doctorId: 20, doctorName: 'Bác sĩ An', workDate: '2026-12-10', isActive: true, totalSlots: 1, availableSlots: 1, bookedSlots: 0, blockedSlots: 0, expiredSlots: 0, rowVersion: 'AAAAAAAAAAE=' }
beforeEach(() => {
  vi.clearAllMocks()
  HTMLDialogElement.prototype.showModal=vi.fn(function(){this.setAttribute('open','')})
  HTMLDialogElement.prototype.close=vi.fn(function(){this.removeAttribute('open')})
  scheduleService.doctor.detail.mockResolvedValue({ summary, timeSlots: [slot], note: 'Ghi chú cũ' })
  scheduleService.availableDates.mockResolvedValue([])
  scheduleService.availableSlots.mockResolvedValue([])
})
it('preview preserves breaks and rejects overlapping or misaligned times', () => {
  const slots = previewSlots([{ startTime: '08:00', endTime: '11:30' }, { startTime: '13:30', endTime: '17:00' }])
  expect(slots).toHaveLength(14); expect(slots[7].startTime).toBe('13:30')
  expect(() => previewSlots([{ startTime: '08:15', endTime: '10:00' }])).toThrow()
  expect(() => previewSlots([{ startTime: '08:00', endTime: '10:00' }, { startTime: '09:00', endTime: '11:00' }])).toThrow(/giao nhau/)
})
it('calendar date arithmetic is stable across month and week boundaries', () => {
  expect(calendarRange('2026-12-09', 'week')).toEqual({ fromDate: '2026-12-07', toDate: '2026-12-13' })
  expect(calendarRange('2028-02-10', 'month').toDate).toBe('2028-02-29')
  expect(moveCalendar('2026-12-31', 'month', 1)).toBe('2027-01-01')
})
it('preview renders counts and inline validation', () => {
  const { rerender } = render(<TimeSlotPreview ranges={[{ startTime: '08:00', endTime: '11:30' }]} days={3} />)
  expect(screen.getByText(/Tổng 21 khung giờ/)).toBeVisible()
  rerender(<TimeSlotPreview ranges={[]} />)
  expect(screen.getByRole('alert')).toBeVisible()
})
it('single form submits one range request and does not invent slot IDs', async () => {
  const submit = vi.fn().mockResolvedValue({})
  render(<ScheduleForm onSubmit={submit} />)
  fireEvent.change(screen.getByLabelText('Ngày làm việc'), { target: { value: addDays(clinicToday(), 1) } })
  fireEvent.click(screen.getByRole('button', { name: 'Tạo lịch' }))
  await waitFor(() => expect(submit).toHaveBeenCalledTimes(1))
  expect(submit.mock.calls[0][0]).toMatchObject({ timeRanges: [{ startTime: '08:00', endTime: '11:30' }] })
  expect(submit.mock.calls[0][0]).not.toHaveProperty('doctorId')
})
it('invalid ranges block submission', () => {
  const submit = vi.fn(); render(<ScheduleForm onSubmit={submit} />)
  fireEvent.change(screen.getByLabelText('Bắt đầu 1'), { target: { value: '12:00' } })
  fireEvent.click(screen.getByRole('button', { name: 'Tạo lịch' }))
  expect(submit).not.toHaveBeenCalled(); expect(screen.getAllByRole('alert').length).toBeGreaterThan(0)
})
it('batch sends one request and preserves form on conflict', async () => {
  const submit = vi.fn().mockRejectedValue(Object.assign(new Error('Ngày bị trùng: 2026-12-10'), { status: 409 }))
  render(<ScheduleForm batch onSubmit={submit} />)
  const tomorrow = addDays(clinicToday(), 1)
  fireEvent.change(screen.getByLabelText('Từ ngày'), { target: { value: tomorrow } })
  fireEvent.change(screen.getByLabelText('Đến ngày'), { target: { value: addDays(tomorrow, 6) } })
  fireEvent.click(screen.getByRole('button', { name: 'Tạo toàn bộ lịch' }))
  await waitFor(() => expect(screen.getByRole('alert')).toHaveTextContent('Ngày bị trùng'))
  expect(submit).toHaveBeenCalledTimes(1)
  expect(screen.getByLabelText('Từ ngày')).toHaveValue(tomorrow)
})
it('booked and expired slots cannot be selected for mutation', () => {
  render(<TimeSlotGrid slots={[{ ...slot, isBooked: true, status: 'Booked' }, { ...slot, id: 41, startTime: '09:00:00', isExpired: true, status: 'Expired' }]} onSelect={vi.fn()} />)
  expect(screen.getByText('Đã có lịch hẹn')).toBeVisible()
  expect(screen.getByLabelText('Chọn 08:00')).toBeDisabled(); expect(screen.getByLabelText('Chọn 09:00')).toBeDisabled()
})
function CalendarHarness() { const calendar = useCalendar(); return <ScheduleCalendar calendar={calendar} schedules={[]} /> }
it('calendar switches month/week/day and renders empty days', async () => {
  render(<MemoryRouter><CalendarHarness /></MemoryRouter>)
  fireEvent.change(screen.getByLabelText('Ngày đang xem'), { target: { value: '2026-12-09' } })
  fireEvent.change(screen.getByLabelText('Chế độ xem'), { target: { value: 'week' } })
  expect(screen.getAllByText('Chưa có lịch.')).toHaveLength(7)
  fireEvent.change(screen.getByLabelText('Chế độ xem'), { target: { value: 'day' } })
  expect(screen.getAllByText('Chưa có lịch.')).toHaveLength(1)
  fireEvent.click(screen.getByRole('button', { name: 'Sau' }))
  expect(screen.getByLabelText('Ngày đang xem')).toHaveValue('2026-12-10')
})
function ListHarness() { const state = useSchedules({ fromDate: '2026-12-01', toDate: '2026-12-31' }); return <p>{state.loading ? 'loading' : state.error || state.data.map(s => s.id).join(',')}</p> }
it('calendar fetches all server pages', async () => {
  scheduleService.doctor.list.mockImplementation(q => Promise.resolve({ items: [{ id: q.pageNumber }], hasNextPage: q.pageNumber === 1 }))
  render(<ListHarness />)
  await screen.findByText('1,2')
  expect(scheduleService.doctor.list).toHaveBeenCalledTimes(2)
})
it('availability shows empty state without booking controls', async () => {
  render(<MemoryRouter><DoctorAvailability doctorId={20} /></MemoryRouter>)
  await screen.findByText('Chưa có lịch khám trong ngày này')
  expect(screen.getByRole('button', { name: 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM' })).toBeDisabled()
})
it('availability shows dates and public time ranges', async () => {
  const date = addDays(clinicToday(), 1)
  scheduleService.availableDates.mockResolvedValue([{ workDate: date, availableSlotCount: 1 }])
  scheduleService.availableSlots.mockResolvedValue([{ timeSlotId: 40, startTime: '08:00:00', endTime: '08:30:00' }])
  render(<MemoryRouter><DoctorAvailability doctorId={20} /></MemoryRouter>)
  chooseBookingDate(date)
  await screen.findByText('08:00–08:30')
  expect(scheduleService.availableSlots).toHaveBeenCalledWith(20, date, expect.any(AbortSignal))
})
it('availability renders API errors', async () => {
  scheduleService.availableSlots.mockRejectedValue(new Error('Không tải được lịch'))
  render(<MemoryRouter><DoctorAvailability doctorId={20} /></MemoryRouter>)
  expect(await screen.findByRole('alert')).toHaveTextContent('Không tải được lịch')
})
it('detail sends current row version and keeps note on 409 without retry', async () => {
  scheduleService.doctor.update.mockRejectedValue(Object.assign(new Error('Dữ liệu đã thay đổi'), { status: 409 }))
  render(<MemoryRouter><ScheduleDetail id={30} /></MemoryRouter>)
  const input = await screen.findByLabelText('Ghi chú')
  fireEvent.change(input, { target: { value: 'Ghi chú đang sửa' } })
  fireEvent.click(screen.getByRole('button', { name: 'Lưu ghi chú' }))
  await waitFor(() => expect(screen.getByRole('alert')).toHaveTextContent('Dữ liệu đã thay đổi'))
  expect(scheduleService.doctor.update).toHaveBeenCalledExactlyOnceWith(30, { note: 'Ghi chú đang sửa', rowVersion: summary.rowVersion })
  expect(input).toHaveValue('Ghi chú đang sửa')
})
function SwitchingAvailability() { const [doctor, setDoctor] = useState(20); return <><button onClick={() => setDoctor(21)}>Đổi bác sĩ</button><DoctorAvailability key={doctor} doctorId={doctor} /></> }
it('obsolete availability request is aborted when doctor changes', async () => {
  let signal
  scheduleService.availableSlots.mockImplementation((id, q, s) => { if (id === 20) { signal = s; return new Promise(() => {}) } return Promise.resolve([]) })
  render(<MemoryRouter><SwitchingAvailability /></MemoryRouter>)
  fireEvent.click(screen.getByText('Đổi bác sĩ'))
  await screen.findByText('Chưa có lịch khám trong ngày này')
  expect(signal.aborted).toBe(true)
})
it('public doctor detail integrates availability only after profile loads', async () => {
  doctorService.detail.mockResolvedValue({ doctorId: 20, fullName: 'Bác sĩ An', specialties: [], consultationFee: 200000, experienceYears: 5 })
  render(<MemoryRouter initialEntries={['/doctors/20']}><Routes><Route path="/doctors/:id" element={<DoctorDetailPage />} /></Routes></MemoryRouter>)
  expect(await screen.findByRole('heading', { name: 'Lịch khám' })).toBeVisible()
  await screen.findByText('Chưa có lịch khám trong ngày này')
})
