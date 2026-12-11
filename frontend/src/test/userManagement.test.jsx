import { describe, it, expect, vi, afterEach } from 'vitest'
import { render, screen, fireEvent, waitFor, act, renderHook } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import ProfileForm from '../components/user/ProfileForm.jsx'
import AvatarUploader from '../components/user/AvatarUploader.jsx'
import UserStatusBadge from '../components/user/UserStatusBadge.jsx'
import UserFilters from '../components/user/UserFilters.jsx'
import Pagination from '../components/common/Pagination.jsx'
import ConfirmDialog from '../components/common/ConfirmDialog.jsx'
import { useDebounce } from '../hooks/useDebounce.js'
import { syncProfile } from '../hooks/useUserProfile.js'
import { authRuntime } from '../services/authRuntime.js'
const profile = { id: 19, fullName: 'Nguyễn Ánh', email: 'fake@example.invalid', phoneNumber: '', roles: ['Patient'], avatarUrl: null }
afterEach(() => { vi.useRealTimers(); authRuntime.clear() })
describe('user management', () => {
  it('submits only editable profile fields after confirmation from backend', async () => {
    const save = vi.fn().mockResolvedValue(undefined)
    render(<ProfileForm profile={profile} onSave={save} />)
    fireEvent.change(screen.getByLabelText('Họ và tên'), { target: { value: 'Nguyễn Bình' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu thông tin' }))
    await waitFor(() => expect(save).toHaveBeenCalledWith({ fullName: 'Nguyễn Bình', phoneNumber: null }))
    expect(await screen.findByRole('status')).toHaveTextContent('Đã lưu')
  })
  it('shows a backend conflict without claiming success', async () => {
    render(<ProfileForm profile={profile} onSave={vi.fn().mockRejectedValue(new Error('Tài khoản đã xóa'))} />)
    fireEvent.click(screen.getByRole('button', { name: 'Lưu thông tin' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tài khoản đã xóa')
  })
  it('syncs name and avatar while preserving verified roles from session', () => {
    authRuntime.setSession({ accessToken: 'synthetic', user: profile })
    syncProfile({ ...profile, fullName: 'Tên mới', avatarUrl: '/uploads/avatars/test.png', roles: ['Admin'] })
    expect(authRuntime.session.user.fullName).toBe('Tên mới')
    expect(authRuntime.session.user.roles).toEqual(['Patient'])
  })
  it.each([
    [{ isDeleted: true }, 'Đã xóa mềm'],
    [{ isActive: false }, 'Ngừng hoạt động'],
    [{ isActive: true, isLocked: true }, 'Tạm khóa'],
    [{ isActive: true, isEmailVerified: false }, 'Hoạt động'],
    [{ isActive: true, isEmailVerified: true }, 'Hoạt động'],
  ])('renders status precedence %j', (user, label) => { render(<UserStatusBadge user={user} />); expect(screen.getByText(label)).toBeVisible() })
  it('debounces only after 400ms and cancels previous timeout', async () => {
    vi.useFakeTimers()
    const { result, rerender, unmount } = renderHook(({ value }) => useDebounce(value), { initialProps: { value: '' } })
    rerender({ value: 'ng' }); act(() => vi.advanceTimersByTime(300)); expect(result.current).toBe('')
    rerender({ value: 'nguyen' }); act(() => vi.advanceTimersByTime(399)); expect(result.current).toBe('')
    act(() => vi.advanceTimersByTime(1)); expect(result.current).toBe('nguyen'); unmount()
  })
  it('passes filters to the server query rather than filtering local records', () => {
    const change = vi.fn()
    render(<UserFilters query={{ keyword: '', sortBy: 'CreatedAt', sortDirection: 'DESC', pageSize: 10, isDeleted: false }} change={change} roles={[{ id: 3, name: 'Patient' }]} />)
    fireEvent.change(screen.getByLabelText('Vai trò'), { target: { value: '3' } }); expect(change).toHaveBeenCalledWith('roleId', '3')
    fireEvent.change(screen.getByLabelText('Tài khoản'), { target: { value: 'true' } }); expect(change).toHaveBeenCalledWith('isDeleted', true)
  })
  it('uses server pagination boundaries', () => {
    const change = vi.fn()
    render(<Pagination result={{ pageNumber: 1, totalPages: 2, totalCount: 11, hasPreviousPage: false, hasNextPage: true }} onChange={change} />)
    expect(screen.getByRole('button', { name: 'Trước' })).toBeDisabled()
    fireEvent.click(screen.getByRole('button', { name: 'Sau' })); expect(change).toHaveBeenCalledWith(2)
  })
  it('rejects invalid avatar and revokes preview URL after upload', async () => {
    const create = vi.fn().mockReturnValue('blob:preview'), revoke = vi.fn()
    URL.createObjectURL = create; URL.revokeObjectURL = revoke
    const upload = vi.fn().mockResolvedValue(undefined)
    render(<AvatarUploader profile={profile} onUpload={upload} onRemove={vi.fn()} />)
    const input = screen.getByLabelText('Chọn ảnh đại diện')
    fireEvent.change(input, { target: { files: [new File(['evil'], 'evil.svg')] } })
    expect(screen.getByRole('alert')).toHaveTextContent('tối đa 5 MB')
    const file = new File(['synthetic'], 'avatar.png', { type: 'image/png' })
    fireEvent.change(input, { target: { files: [file] } })
    expect(screen.getByAltText('Ảnh đại diện')).toHaveAttribute('src', 'blob:preview')
    fireEvent.click(screen.getByRole('button', { name: 'Tải ảnh lên' }))
    await waitFor(() => expect(upload).toHaveBeenCalledWith(file))
    await waitFor(() => expect(revoke).toHaveBeenCalledWith('blob:preview'))
  })
  it('disables confirmation while pending', () => {
    HTMLDialogElement.prototype.showModal = vi.fn(); HTMLDialogElement.prototype.close = vi.fn()
    render(<MemoryRouter><ConfirmDialog title="Vô hiệu hóa" busy onClose={vi.fn()} onConfirm={vi.fn()}>Phiên sẽ bị thu hồi.</ConfirmDialog></MemoryRouter>)
    expect(screen.getByRole('button', { name: 'Đang xử lý…', hidden: true })).toBeDisabled()
  })
})

