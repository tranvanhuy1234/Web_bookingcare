import { render, screen, fireEvent, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { it, expect, vi } from 'vitest'
import SpecialtyCard from '../components/specialty/SpecialtyCard.jsx'
import SpecialtyStatusBadge from '../components/specialty/SpecialtyStatusBadge.jsx'
import SpecialtyFormModal from '../components/specialty/SpecialtyFormModal.jsx'
import SpecialtyImageUploader from '../components/specialty/SpecialtyImageUploader.jsx'
import SpecialtyFilters from '../components/specialty/SpecialtyFilters.jsx'
import { specialtyService } from '../services/specialtyService.js'
vi.mock('../services/specialtyService.js', () => ({
  specialtyService: { create: vi.fn(), update: vi.fn(), uploadImage: vi.fn(), removeImage: vi.fn() },
  specialtyImageUrl: value => value || null,
}))
const specialty = { id: 42, name: 'Tim mạch', slug: 'tim-mach', description: 'Nội dung', doctorCount: 0, isActive: true, isDeleted: false, imageUrl: null }
function dialog() { HTMLDialogElement.prototype.showModal = vi.fn(function () { this.setAttribute('open', '') }); HTMLDialogElement.prototype.close = vi.fn(function () { this.removeAttribute('open') }) }
it('public card links by slug and handles failed images without invented counts', () => {
  render(<MemoryRouter><SpecialtyCard specialty={{ ...specialty, imageUrl: '/safe.png' }} /></MemoryRouter>)
  expect(screen.getByRole('link')).toHaveAttribute('href', '/specialties/tim-mach')
  expect(screen.getByText('0 bác sĩ đang hoạt động')).toBeVisible()
  fireEvent.error(screen.getByAltText('Tim mạch'))
  expect(screen.getByLabelText('Ảnh minh họa chuyên khoa')).toBeVisible()
  fireEvent.error(screen.getByAltText('Tim mạch — ảnh minh họa'))
  expect(screen.getByLabelText('Chưa có hình ảnh')).toBeVisible()
})
it.each([
  [{ ...specialty }, 'Hoạt động'],
  [{ ...specialty, isActive: false }, 'Ngừng hoạt động'],
  [{ ...specialty, isDeleted: true }, 'Đã xóa'],
])('renders specialty state precedence', (s, text) => { render(<SpecialtyStatusBadge specialty={s} />); expect(screen.getByText(text)).toBeVisible() })
it('forwards filters and sorting for server queries', () => {
  const change = vi.fn()
  render(<SpecialtyFilters state={{ query: { keyword: '', isDeleted: false, sortBy: 'Name', sortDirection: 'ASC', pageSize: 10 }, change }} admin />)
  fireEvent.change(screen.getByLabelText('Tìm chuyên khoa'), { target: { value: 'tim' } })
  expect(change).toHaveBeenCalledWith('keyword', 'tim')
  fireEvent.change(screen.getByRole('combobox', { name: 'Bản ghi' }), { target: { value: 'true' } })
  expect(change).toHaveBeenCalledWith('isDeleted', true)
})
it('create success plus image failure retries only upload and preserves saved identity', async () => {
  dialog(); URL.createObjectURL = vi.fn().mockReturnValue('blob:specialty'); URL.revokeObjectURL = vi.fn()
  specialtyService.create.mockResolvedValue(specialty)
  specialtyService.uploadImage.mockRejectedValueOnce(new Error('Ảnh lỗi')).mockResolvedValueOnce({ imageUrl: '/safe.png' })
  const close = vi.fn()
  render(<MemoryRouter><SpecialtyFormModal onClose={close} onSaved={vi.fn()} /></MemoryRouter>)
  fireEvent.change(screen.getByLabelText('Tên chuyên khoa'), { target: { value: 'Tim mạch' } })
  expect(screen.getByText('tim-mach')).toBeVisible()
  fireEvent.change(screen.getByLabelText('Ảnh chuyên khoa (không bắt buộc)'), { target: { files: [new File(['synthetic'], 'safe.png', { type: 'image/png' })] } })
  fireEvent.click(screen.getByRole('button', { name: 'Lưu chuyên khoa', hidden: true }))
  expect(await screen.findByRole('alert', { hidden: true })).toHaveTextContent('Thông tin đã lưu nhưng ảnh chưa')
  expect(close).not.toHaveBeenCalled()
  fireEvent.click(screen.getByRole('button', { name: 'Thử lại tải ảnh', hidden: true }))
  await waitFor(() => expect(close).toHaveBeenCalled())
  expect(specialtyService.create).toHaveBeenCalledTimes(1)
  expect(specialtyService.uploadImage).toHaveBeenCalledTimes(2)
})
it('editing sends only name and description and shows the unchanged slug', async () => {
  dialog(); specialtyService.update.mockResolvedValue(specialty)
  render(<MemoryRouter><SpecialtyFormModal specialty={specialty} onClose={vi.fn()} onSaved={vi.fn()} /></MemoryRouter>)
  fireEvent.change(screen.getByLabelText('Tên chuyên khoa'), { target: { value: 'Tên mới' } })
  expect(screen.getByText('tim-mach')).toBeVisible()
  fireEvent.click(screen.getByRole('button', { name: 'Lưu chuyên khoa', hidden: true }))
  await waitFor(() => expect(specialtyService.update).toHaveBeenCalledWith(42, { name: 'Tên mới', description: 'Nội dung' }))
})
it('rejects unsupported image files before upload', () => {
  render(<SpecialtyImageUploader specialty={specialty} onSaved={vi.fn()} />)
  fireEvent.change(screen.getByLabelText('Chọn ảnh chuyên khoa'), { target: { files: [new File(['svg'], 'unsafe.svg')] } })
  expect(screen.getByRole('alert')).toHaveTextContent('tối đa 5 MB')
  expect(screen.getByRole('button', { name: 'Tải ảnh chuyên khoa' })).toBeDisabled()
})

