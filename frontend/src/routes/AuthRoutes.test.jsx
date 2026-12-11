import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { expect, it } from 'vitest'
import { AuthContext } from '../context/authContextValue.js'
import ProtectedRoute from './ProtectedRoute.jsx'
import RoleRoute from './RoleRoute.jsx'
import PublicRoute from './PublicRoute.jsx'
function show(value, route, initial = '/secure') {
  render(<AuthContext.Provider value={value}><MemoryRouter initialEntries={[initial]}><Routes>
    <Route element={route}><Route path="/secure" element={<p>Protected content</p>} /></Route>
    <Route path="/login" element={<p>Login target</p>} /><Route path="/403" element={<p>Forbidden target</p>} />
    <Route path="/admin" element={<p>Admin target</p>} />
  </Routes></MemoryRouter></AuthContext.Provider>)
}
it('waits for session restoration before redirecting', () => {
  show({ isLoading: true }, <ProtectedRoute />)
  expect(screen.getByRole('status')).toHaveTextContent('Đang khôi phục')
  expect(screen.queryByText('Login target')).not.toBeInTheDocument()
})
it('redirects unauthenticated users to login', () => {
  show({ isLoading: false, isAuthenticated: false }, <ProtectedRoute />)
  expect(screen.getByText('Login target')).toBeInTheDocument()
})
it('allows a granted role among multiple roles', () => {
  show({ hasRole: role => ['Admin', 'Patient'].includes(role) }, <RoleRoute roles={['Admin']} />)
  expect(screen.getByText('Protected content')).toBeInTheDocument()
})
it('redirects insufficient role to 403', () => {
  show({ hasRole: () => false }, <RoleRoute roles={['Admin']} />)
  expect(screen.getByText('Forbidden target')).toBeInTheDocument()
})
it('guest routes redirect authenticated multi-role users using Admin priority', () => {
  show({ isLoading: false, isAuthenticated: true, roles: ['Patient', 'Admin'] }, <PublicRoute />)
  expect(screen.getByText('Admin target')).toBeInTheDocument()
})
