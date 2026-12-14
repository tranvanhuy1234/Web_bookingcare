import { chooseBookingDate } from './bookingTestHelpers.js'
import AppointmentListPage from '../components/appointment/AppointmentListPage.jsx'
import PublicRoute from '../routes/PublicRoute.jsx'
import { AuthContext } from '../context/authContextValue.js'
import { beforeEach, it, expect, vi } from 'vitest'
import { render, screen, fireEvent, waitFor } from '@testing-library/react'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import BookingForm from '../components/appointment/BookingForm.jsx'
import AppointmentCard from '../components/appointment/AppointmentCard.jsx'
import { RescheduleAppointmentModal } from '../components/appointment/AppointmentActions.jsx'
import AppointmentActions from '../components/appointment/AppointmentActions.jsx'
import AppointmentDetail from '../components/appointment/AppointmentDetail.jsx'
import AppointmentTimeline from '../components/appointment/AppointmentTimeline.jsx'
import DoctorAvailability from '../components/schedule/DoctorAvailability.jsx'
import { appointmentService } from '../services/appointmentService.js'
import { scheduleService } from '../services/scheduleService.js'
import { doctorService } from '../services/doctorService.js'
import { patientService } from '../services/patientService.js'
import { clinicToday, addDays } from '../utils/dateUtils.js'
import { missingPatientFields } from '../hooks/useBooking.js'
import { bookingReturnUrl } from '../utils/bookingReturnUrl.js'
vi.mock('../services/appointmentService.js', () => ({ appointmentService: {
  patient: { create: vi.fn(), detail: vi.fn(), history: vi.fn(), transition: vi.fn(), reschedule: vi.fn() },
  doctor: { transition: vi.fn() }, admin: { transition: vi.fn(), list: vi.fn().mockResolvedValue({ items: [], totalCount: 0, pageNumber: 1, totalPages: 0 }) },
} }))
vi.mock('../services/doctorService.js', () => ({ doctorService: { detail: vi.fn(), adminList: vi.fn().mockResolvedValue({ items: [], hasNextPage: false }) } }))
vi.mock('../services/patientService.js', () => ({ patientService: { me: vi.fn(), list: vi.fn().mockResolvedValue({ items: [], hasNextPage: false }) } }))
vi.mock('../services/specialtyService.js', () => ({ specialtyService: { getAdminSpecialties: vi.fn().mockResolvedValue({ items: [], hasNextPage: false }) } }))
vi.mock('../services/scheduleService.js', () => ({ scheduleService: { availableDates: vi.fn(), availableSlots: vi.fn() } }))
const day = addDays(clinicToday(), 1)
const patient = { fullName: 'Bệnh nhân An', phoneNumber: '0912345678', dateOfBirth: '2000-01-01', gender: 0 }
const doctor = { doctorId: 20, fullName: 'Bác sĩ An', consultationFee: 200000, specialties: [{ id: 1, name: 'Tim mạch', isPrimary: true }], primarySpecialty: { id: 1 } }
const slot = { timeSlotId: 41, startTime: '09:00:00', endTime: '09:30:00' }
const appointment = { id: 51, appointmentCode: 'BC-CODE', doctorId: 20, specialtyId: 1, timeSlotId: 41, doctorName: 'Bác sĩ An', specialtyName: 'Tim mạch', workDate: day, startTime: '09:00:00', endTime: '09:30:00', status: 0, consultationFee: 200000, rowVersion: 'AAAAAAAAAAE=', canCancel: true }
beforeEach(() => {
  vi.clearAllMocks()
  doctorService.detail.mockResolvedValue(doctor); patientService.me.mockResolvedValue(patient)
  scheduleService.availableDates.mockResolvedValue([{ workDate: day, availableSlotCount: 1 }])
  scheduleService.availableSlots.mockResolvedValue([slot])
  appointmentService.patient.create.mockResolvedValue(appointment)
  appointmentService.patient.detail.mockResolvedValue(appointment)
  appointmentService.patient.history.mockResolvedValue({ items: [], totalCount: 0, pageNumber: 1, totalPages: 0 })
  HTMLDialogElement.prototype.showModal = vi.fn(function () { this.setAttribute('open', '') })
  HTMLDialogElement.prototype.close = vi.fn()
})
function booking() {
  return render(<MemoryRouter initialEntries={['/booking/20?specialtyId=1&slotId=41&date=' + day]}><Routes><Route path="/booking/:doctorId" element={<BookingForm doctorId={20} />} /><Route path="/booking/success/:id" element={<p>Trang kết quả hợp lệ</p>} /></Routes></MemoryRouter>)
}
async function review() {
  await screen.findByText('09:00–09:30')
  fireEvent.click(screen.getByRole('button', { name: 'Tiếp tục' }))
  fireEvent.change(screen.getByLabelText('Lý do khám'), { target: { value: 'Nội dung chỉ trong bộ nhớ' } })
  fireEvent.click(screen.getByRole('button', { name: 'Tiếp tục' }))
}
it('three steps send no create until final confirmation; fee and slot are explicit', async () => {
  booking(); await screen.findByText('09:00–09:30')
  fireEvent.submit(screen.getByRole('button', { name: 'Tiếp tục' }).closest('form'))
  expect(appointmentService.patient.create).not.toHaveBeenCalled()
  await review()
  expect(appointmentService.patient.create).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM' }))
  await screen.findByText('Trang kết quả hợp lệ')
  expect(appointmentService.patient.create).toHaveBeenCalledExactlyOnceWith({ doctorId: 20, specialtyId: 1, timeSlotId: 41, reason: 'Nội dung chỉ trong bộ nhớ', expectedConsultationFee: 200000 })
})
it('duplicate submit is prevented while pending', async () => {
  let done
  appointmentService.patient.create.mockImplementation(() => new Promise(resolve => { done = resolve }))
  booking(); await review()
  const button = screen.getByRole('button', { name: 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM' })
  fireEvent.click(button); fireEvent.click(button)
  await waitFor(() => expect(appointmentService.patient.create).toHaveBeenCalledTimes(1))
  expect(screen.getByRole('button', { name: 'Đang gửi yêu cầu...' })).toBeDisabled()
  done(appointment); await screen.findByText('Trang kết quả hợp lệ')
})
it('incomplete profile blocks review and links existing profile forms', async () => {
  patientService.me.mockResolvedValue({ ...patient, phoneNumber: null })
  booking(); await screen.findByText('09:00–09:30')
  fireEvent.click(screen.getByRole('button', { name: 'Tiếp tục' }))
  fireEvent.click(screen.getByRole('button', { name: 'Tiếp tục' }))
  expect(screen.getAllByRole('alert').some(e => e.textContent.includes('Số điện thoại'))).toBe(true)
  expect(screen.getByRole('link', { name: 'Thông tin tài khoản' })).toHaveAttribute('href', '/account/profile')
  expect(appointmentService.patient.create).not.toHaveBeenCalled()
})
it('gender zero counts as supplied without address/avatar', () => expect(missingPatientFields(patient)).toEqual([]))
it('changed fee shows old and new prices, requires a fresh explicit click', async () => {
  appointmentService.patient.create.mockRejectedValueOnce(Object.assign(new Error('Giá thay đổi'), { status: 409, problem: { errorCode: 'CONSULTATION_FEE_CHANGED', currentConsultationFee: 300000 } }))
  booking(); await review()
  fireEvent.click(screen.getByRole('button', { name: 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM' }))
  await waitFor(() => expect(screen.getByRole('alert')).toHaveTextContent('300.000'))
  expect(screen.getByRole('alert')).toHaveTextContent('200.000')
  expect(appointmentService.patient.create).toHaveBeenCalledTimes(1)
  fireEvent.click(screen.getByRole('button', { name: 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM' }))
  await screen.findByText('Trang kết quả hợp lệ')
  expect(appointmentService.patient.create.mock.calls[1][0].expectedConsultationFee).toBe(300000)
})
it('lost slot resets selection, reloads availability and keeps reason', async () => {
  appointmentService.patient.create.mockRejectedValue(Object.assign(new Error('Hết giờ trống'), { status: 409, problem: { errorCode: 'TIME_SLOT_NOT_AVAILABLE' } }))
  booking(); await review()
  fireEvent.click(screen.getByRole('button', { name: 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM' }))
  await screen.findByRole('alert')
  expect(await screen.findByLabelText('09:00–09:30')).not.toBeChecked()
  expect(appointmentService.patient.create).toHaveBeenCalledTimes(1)
  fireEvent.click(screen.getByLabelText('09:00–09:30'))
  fireEvent.click(screen.getByRole('button', { name: 'Tiếp tục' }))
  expect(screen.getByLabelText('Lý do khám')).toHaveValue('Nội dung chỉ trong bộ nhớ')
})
it('unknown network result asks to inspect appointments instead of retrying', async () => {
  appointmentService.patient.create.mockRejectedValue(Object.assign(new Error('Network'), { status: 0 }))
  booking(); await review()
  fireEvent.click(screen.getByRole('button', { name: 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Chưa xác định kết quả')
  expect(appointmentService.patient.create).toHaveBeenCalledTimes(1)
})
it('changing date resets old slot selection', async () => {
  scheduleService.availableDates.mockResolvedValue([{ workDate: day, availableSlotCount: 1 }, { workDate: addDays(day, 1), availableSlotCount: 1 }])
  booking(); await screen.findByText('09:00–09:30')
  expect(screen.getByLabelText('09:00–09:30')).toBeChecked()
  chooseBookingDate(addDays(day, 1))
  await screen.findByText('09:00–09:30')
  expect(screen.getByLabelText('09:00–09:30')).not.toBeChecked()
})
it('safe return URLs allow booking only and reject external/protocol-relative/backslash redirects', () => {
  expect(bookingReturnUrl('/booking/20?slotId=41')).toBe('/booking/20?slotId=41')
  for (const url of ['https://evil.invalid', '//evil.invalid', '/\\evil.invalid', '/admin', '/booking/0', 'javascript:alert(1)']) expect(bookingReturnUrl(url)).toBeNull()
})
it('public availability links include only identifiers/date for booking', async () => {
  render(<MemoryRouter><DoctorAvailability doctorId={20} specialties={doctor.specialties} /></MemoryRouter>)
  chooseBookingDate(day)
  fireEvent.click(await screen.findByLabelText('09:00–09:30'))
  expect(screen.getByRole('button', { name: 'GỬI YÊU CẦU ĐẶT LỊCH KHÁM' })).toBeEnabled()
  expect(appointmentService.patient.create).not.toHaveBeenCalled()
})
it('appointment card shows real status and saved price', () => {
  render(<MemoryRouter><AppointmentCard appointment={appointment} /></MemoryRouter>)
  expect(screen.getByText('Chờ xác nhận')).toBeVisible(); expect(screen.getByText('200.000 đ')).toBeVisible()
  expect(screen.queryByRole('button', { name: /xóa/i })).not.toBeInTheDocument()
})
it('success page loads appointment from backend after refresh', async () => {
  render(<MemoryRouter><AppointmentDetail role="patient" id={51} success /></MemoryRouter>)
  await screen.findByRole('heading', { name: 'Gửi yêu cầu đặt lịch thành công!' })
  expect(appointmentService.patient.detail).toHaveBeenCalledWith(51, expect.any(AbortSignal))
  expect(screen.getByRole('button', { name: 'Sao chép mã lịch hẹn' })).toBeVisible()
})
it('timeline renders server history only', async () => {
  appointmentService.patient.history.mockResolvedValue({ items: [{ id: 1, oldStatus: null, newStatus: 0, changedAt: '2026-12-09T00:00:00Z', changedBy: 'Bệnh nhân', note: 'Ghi chú server' }], pageNumber: 1, totalCount: 1, totalPages: 1 })
  render(<AppointmentTimeline role="patient" id={51} />)
  expect(await screen.findByText('Tạo mới → Chờ xác nhận')).toBeVisible()
  expect(screen.getByText('Ghi chú server')).toBeVisible()
})
it('cancel needs reason and sends original version, showing conflict without retry', async () => {
  appointmentService.patient.transition.mockRejectedValue(Object.assign(new Error('Phiên bản cũ'), { status: 409 }))
  render(<MemoryRouter><AppointmentActions role="patient" appointment={appointment} reload={vi.fn()} /></MemoryRouter>)
  fireEvent.click(screen.getByRole('button', { name: 'Hủy lịch' }))
  expect(screen.getByRole('button', { name: 'Xác nhận hủy lịch' })).toBeDisabled()
  fireEvent.change(screen.getByLabelText('Lý do hủy'), { target: { value: 'Thay đổi kế hoạch' } })
  fireEvent.click(screen.getByRole('button', { name: 'Xác nhận hủy lịch' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Phiên bản cũ')
  expect(appointmentService.patient.transition).toHaveBeenCalledExactlyOnceWith(51, 'cancel', { rowVersion: 'AAAAAAAAAAE=', cancellationReason: 'Thay đổi kế hoạch' })
})
it('terminal appointment exposes no write actions', () => {
  render(<MemoryRouter><AppointmentActions role="doctor" appointment={{ ...appointment, status: 2, canCancel: false }} reload={vi.fn()} /></MemoryRouter>)
  expect(screen.queryAllByRole('button')).toHaveLength(0)
})
it('reschedule fixes doctor/specialty and submits current fee and old row version', async () => {
  appointmentService.patient.reschedule.mockResolvedValue({ newAppointment: { ...appointment, id: 52 } })
  const saved = vi.fn()
  render(<RescheduleAppointmentModal role="patient" appointment={{ ...appointment, status: 1, timeSlotId: 40, consultationFee: 100000 }} onClose={vi.fn()} onSaved={saved} />)
  await screen.findByRole('option', { name: '09:00–09:30' })
  fireEvent.change(screen.getByLabelText('Khung giờ mới'), { target: { value: '41' } })
  fireEvent.change(screen.getByLabelText('Lý do đổi lịch'), { target: { value: 'Chuyển giờ khám' } })
  fireEvent.click(screen.getByRole('button', { name: 'Xác nhận đổi lịch' }))
  await waitFor(() => expect(saved).toHaveBeenCalled())
  expect(appointmentService.patient.reschedule).toHaveBeenCalledExactlyOnceWith(51, { newTimeSlotId: 41, reason: 'Chuyển giờ khám', expectedConsultationFee: 200000, rowVersion: 'AAAAAAAAAAE=' })
})
it('reschedule failure retains old appointment and displays conflict', async () => {
  appointmentService.patient.reschedule.mockRejectedValue(Object.assign(new Error('Giờ mới đã bị chiếm'), { status: 409, problem: { errorCode: 'TIME_SLOT_NOT_AVAILABLE' } }))
  const saved = vi.fn()
  render(<RescheduleAppointmentModal role="patient" appointment={{ ...appointment, status: 1, timeSlotId: 40 }} onClose={vi.fn()} onSaved={saved} />)
  await screen.findByRole('option', { name: '09:00–09:30' })
  fireEvent.change(screen.getByLabelText('Khung giờ mới'), { target: { value: '41' } })
  fireEvent.change(screen.getByLabelText('Lý do đổi lịch'), { target: { value: 'Chuyển giờ khám' } })
  fireEvent.click(screen.getByRole('button', { name: 'Xác nhận đổi lịch' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Giờ mới đã bị chiếm')
  expect(saved).not.toHaveBeenCalled(); expect(screen.getByText(/Lịch cũ: BC-CODE/)).toBeVisible()
})
it('authenticated public-route redirect preserves safe booking return after login', async () => {
  render(<AuthContext.Provider value={{ isAuthenticated: true, isLoading: false, roles: ['Patient'] }}><MemoryRouter initialEntries={[{ pathname: '/login', state: { returnTo: '/booking/20?slotId=41' } }]}><Routes><Route element={<PublicRoute />}><Route path="/login" element={<p>Login</p>} /></Route><Route path="/booking/:doctorId" element={<p>Booking return preserved</p>} /><Route path="/patient" element={<p>Wrong home redirect</p>} /></Routes></MemoryRouter></AuthContext.Provider>)
  await screen.findByText('Booking return preserved')
  expect(screen.queryByText('Wrong home redirect')).not.toBeInTheDocument()
})
it('admin historical filters do not restrict doctor and patient options to active profiles', async () => {
  render(<MemoryRouter><AppointmentListPage role="admin" /></MemoryRouter>)
  await screen.findByText('Không có lịch hẹn phù hợp.')
  await waitFor(() => expect(doctorService.adminList).toHaveBeenCalled())
  expect(doctorService.adminList.mock.calls.at(-1)[0]).not.toHaveProperty('isActive')
  expect(patientService.list.mock.calls.at(-1)[0]).not.toHaveProperty('isActive')
})
