import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import LoginForm from './LoginForm.jsx'
import RegisterForm from './RegisterForm.jsx'
import { validateForm } from '../../utils/validation.js'

it('login uses controlled inputs and supports password visibility', async () => {
  const submit = vi.fn().mockResolvedValue('')
  render(<LoginForm onSubmit={submit} />)
  await userEvent.type(screen.getByLabelText('Email'), 'patient@example.invalid')
  const password = screen.getByLabelText('Mật khẩu')
  await userEvent.type(password, 'Bamboo river lantern 903!')
  expect(password).toHaveAttribute('type', 'password')
  await userEvent.click(screen.getByRole('button', { name: 'Hiện mật khẩu' }))
  expect(password).toHaveAttribute('type', 'text')
  await userEvent.click(screen.getByRole('button', { name: 'Đăng nhập' }))
  expect(submit).toHaveBeenCalledWith({ email: 'patient@example.invalid', password: 'Bamboo river lantern 903!' })
  expect(password).toHaveValue('')
})
it('register exposes no role selector and validates confirmation', () => {
  render(<RegisterForm onSubmit={vi.fn()} />)
  expect(screen.queryByRole('combobox')).not.toBeInTheDocument()
  expect(validateForm('register', { fullName: 'Patient', email: 'patient@example.invalid', password: 'Bamboo river lantern 903!', confirmPassword: 'different' })).toMatch('khớp')
})
it('shows safe server errors and releases loading state', async () => {
  render(<LoginForm onSubmit={vi.fn().mockRejectedValue(new Error('Thông tin không hợp lệ'))} />)
  await userEvent.type(screen.getByLabelText('Email'), 'patient@example.invalid')
  await userEvent.type(screen.getByLabelText('Mật khẩu'), 'Bamboo river lantern 903!')
  await userEvent.click(screen.getByRole('button', { name: 'Đăng nhập' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Thông tin không hợp lệ')
  expect(screen.getByRole('button', { name: 'Đăng nhập' })).toBeEnabled()
})
it.each(['short', '123456789012345'])('rejects weak password %s', password => {
  expect(validateForm('register', { fullName: 'Patient', email: 'patient@example.invalid', password, confirmPassword: password })).not.toBe('')
})
