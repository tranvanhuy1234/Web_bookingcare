import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth.js'
export default function RoleRoute({ roles }) {
  const auth = useAuth()
  return roles.some(role => auth.hasRole(role)) ? <Outlet /> : <Navigate to="/403" replace />
}
