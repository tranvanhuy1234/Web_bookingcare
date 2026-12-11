import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { expect, it, vi } from 'vitest'
import RegisterPage from '../pages/public/RegisterPage.jsx'
import LoginPage from '../pages/public/LoginPage.jsx'
import { AuthContext } from '../context/authContextValue.js'
import { authService } from '../services/authService.js'
vi.mock('../services/authService.js', () => ({ authService: { register: vi.fn() } }))
function LoginTarget() {
  const location = useLocation()
  return <><LoginPage /><span data-testid="router-state">{JSON.stringify(location.state)}</span></>
}
it('register redirects to login with email and notice but no password or verification action', async () => {
  authService.register.mockResolvedValue({ message: 'Đăng ký tài khoản thành công. Bạn có thể đăng nhập ngay.' })
  render(<AuthContext.Provider value={{ login: vi.fn() }}><MemoryRouter initialEntries={['/register']}><Routes>
    <Route path="/register" element={<RegisterPage />} /><Route path="/login" element={<LoginTarget />} />
  </Routes></MemoryRouter></AuthContext.Provider>)
  await userEvent.type(screen.getByLabelText('Họ và tên'), 'Nguyễn An')
  await userEvent.type(screen.getByLabelText('Email'), 'synthetic@example.invalid')
  await userEvent.type(screen.getByLabelText('Mật khẩu'), 'Bamboo river lantern 903!')
  await userEvent.type(screen.getByLabelText('Xác nhận mật khẩu'), 'Bamboo river lantern 903!')
  await userEvent.click(screen.getByRole('button', { name: 'Tạo tài khoản bệnh nhân' }))
  expect(await screen.findByRole('status')).toHaveTextContent('Bạn có thể đăng nhập ngay')
  expect(screen.getByLabelText('Email')).toHaveValue('synthetic@example.invalid')
  expect(screen.getByLabelText('Mật khẩu')).toHaveValue('')
  expect(screen.getByTestId('router-state')).not.toHaveTextContent('Bamboo')
  expect(screen.queryByRole('link', { name: /xác minh/i })).not.toBeInTheDocument()
})

