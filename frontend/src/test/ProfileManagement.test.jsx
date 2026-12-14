import { render, screen, fireEvent, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { it, expect, vi } from 'vitest'
import DoctorCard from '../components/doctor/DoctorCard.jsx'
import DoctorFormModal from '../components/doctor/DoctorFormModal.jsx'
import PatientFormModal from '../components/patient/PatientFormModal.jsx'
import PatientFields from '../components/patient/PatientFields.jsx'
import DoctorFilters from '../components/doctor/DoctorFilters.jsx'
import PatientFilters from '../components/patient/PatientFilters.jsx'
import { doctorService } from '../services/doctorService.js'
import { patientService } from '../services/patientService.js'
vi.mock('../services/doctorService.js', () => ({ doctorService: { create: vi.fn(), fromUser: vi.fn(), update: vi.fn() } }))
vi.mock('../services/patientService.js', () => ({ patientService: { create: vi.fn(), fromUser: vi.fn(), update: vi.fn() } }))
vi.mock('../hooks/useSpecialties.js', () => ({ useSpecialties: () => ({ query: { keyword: '' }, result: { items: [{ id: 1, name: 'Tim mạch' }], totalCount: 1, pageNumber: 1, totalPages: 1 }, change: vi.fn(), loading: false }) }))
function dialog() { HTMLDialogElement.prototype.showModal = vi.fn(function () { this.setAttribute('open', '') }); HTMLDialogElement.prototype.close = vi.fn() }
it('doctor card exposes public profile and availability links without creating bookings', () => {
  render(<MemoryRouter><DoctorCard doctor={{ doctorId: 7, fullName: 'Bác sĩ An', qualification: 'BS', experienceYears: 5, consultationFee: 100000, primarySpecialty: { name: 'Tim mạch' } }} /></MemoryRouter>)
  expect(screen.getByRole('link', { name: 'Xem bác sĩ' })).toHaveAttribute('href', '/doctors/7')
  expect(screen.getByRole('link', { name: 'Chọn lịch khám' })).toHaveAttribute('href', '/doctors/7#lich-kham')
  expect(screen.getByText(/5 năm kinh nghiệm/)).toBeVisible()
  expect(screen.queryByRole('button', { name: /đặt lịch/i })).not.toBeInTheDocument()
})
it('doctor wizard sends no data before the final step and submits account/profile/specialties once', async () => {
  dialog(); doctorService.create.mockResolvedValue({ id: 7 })
  render(<DoctorFormModal onClose={vi.fn()} onSaved={vi.fn()} />)
  fireEvent.change(screen.getByLabelText('Họ và tên'), { target: { value: 'Bác sĩ An' } })
  fireEvent.change(screen.getByLabelText('Email'), { target: { value: 'fake@example.invalid' } })
  fireEvent.change(screen.getByLabelText('Mật khẩu'), { target: { value: 'Bamboo river lantern 903!' } })
  fireEvent.change(screen.getByLabelText('Xác nhận mật khẩu'), { target: { value: 'Bamboo river lantern 903!' } })
  fireEvent.click(screen.getByRole('button', { name: 'Tiếp tục' }))
  expect(doctorService.create).not.toHaveBeenCalled()
  fireEvent.change(screen.getByLabelText('Bằng cấp'), { target: { value: 'BS' } })
  fireEvent.click(screen.getByRole('button', { name: 'Tiếp tục' }))
  expect(doctorService.create).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('checkbox', { name: 'Tim mạch' }))
  fireEvent.change(screen.getByRole('combobox', { name: 'Chuyên khoa chính' }), { target: { value: '1' } })
  fireEvent.click(screen.getByRole('button', { name: 'Lưu bác sĩ' }))
  await waitFor(() => expect(doctorService.create).toHaveBeenCalledTimes(1))
  expect(doctorService.create.mock.calls[0][0]).toMatchObject({ specialtyIds: [1], primarySpecialtyId: 1, profile: { qualification: 'BS' } })
})
it('patient from-user creation never sends password/account or status fields', async () => {
  dialog(); patientService.fromUser.mockResolvedValue({ id: 8 })
  render(<PatientFormModal onClose={vi.fn()} onSaved={vi.fn()} />)
  fireEvent.change(screen.getByRole('combobox', { name: 'Nguồn tài khoản' }), { target: { value: 'existing' } })
  fireEvent.change(screen.getByLabelText('UserId hiện có'), { target: { value: '123' } })
  fireEvent.click(screen.getByRole('button', { name: 'Lưu bệnh nhân' }))
  await waitFor(() => expect(patientService.fromUser).toHaveBeenCalledWith(123, { dateOfBirth: null, gender: null, address: null }))
})
it('patient gender zero is preserved rather than treated as missing', () => {
  const change = vi.fn()
  render(<PatientFields value={{ dateOfBirth: null, gender: null, address: null }} onChange={change} />)
  fireEvent.change(screen.getByRole('combobox', { name: 'Giới tính' }), { target: { value: '0' } })
  expect(change).toHaveBeenCalledWith({ dateOfBirth: null, gender: 0, address: null })
})
it('doctor filters delegate fee and experience filtering to server query', () => {
  const change = vi.fn()
  render(<DoctorFilters state={{ query: { keyword: '', sortBy: 'Name', sortDirection: 'ASC' }, change }} />)
  fireEvent.change(screen.getByLabelText('Giá từ'), { target: { value: '100000' } })
  expect(change).toHaveBeenCalledWith('minFee', '100000')
})
it('patient filters delegate age and gender rather than computing local result sets', () => {
  const change = vi.fn()
  render(<PatientFilters state={{ query: { keyword: '', sortBy: 'Name', sortDirection: 'ASC' }, change }} />)
  fireEvent.change(screen.getByLabelText('Tuổi từ'), { target: { value: '20' } })
  expect(change).toHaveBeenCalledWith('minAge', '20')
})

